using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Gameplay.Enemies;
using Shared.Events;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Pool;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Controllers
{
    /// <summary>
    /// Controller for the Rot-Apple Zombie Boss ("Blightcore").
    /// Orchestrates Ground Slam AoE, 50% HP Enrage Transform + Aura, permanent 25% HP Near-Death Root
    /// spawning sequential player-tracking exploding apple bombs via Addressables, and deferred Death collapse.
    /// </summary>
    public class RotAppleBossController : BossController
    {
        private enum RotAppleBossActionState
        {
            Chasing,
            GroundSlam,
            EnrageTransform,
            NearDeathRoot,
            Dying
        }

        private static readonly int AttackTriggerHash = Animator.StringToHash("Attack");
        private static readonly int RootStartTriggerHash = Animator.StringToHash("RootStart");
        private static readonly int IsRootedBoolHash = Animator.StringToHash("IsRooted");
        private static readonly int FacingXFloatHash = Animator.StringToHash("FacingX");

        protected override bool CanBeKnockedBack => _actionState == RotAppleBossActionState.Chasing && !IsDying;
        protected override bool CanBeFrozen => _actionState == RotAppleBossActionState.Chasing && !IsDying;
        protected override bool IsInCustomBossState => _actionState != RotAppleBossActionState.Chasing;

        [Header("Rot-Apple Boss References")]
        [SerializeField] private Transform _slamHitOrigin;

        private RotAppleBossActionState _actionState = RotAppleBossActionState.Chasing;
        private float _slamCooldownTimer;
        private bool _pendingEnrage;
        private bool _isBombLoopActive;
        private CancellationTokenSource _actionCts;

        private AsyncOperationHandle<GameObject> _hazardAssetHandle;
        private bool _hasLoadedHazardHandle;
        private GameObject _hazardTemplatePrefab;
        private ObjectPool<RotAppleHazard> _hazardPoolOP;
        private List<RotAppleHazard> _activeHazardsList = new List<RotAppleHazard>();
        private Transform _hazardPoolRootOP;

        /// <summary>
        /// Resets action states and cooldown timers whenever the boss is enabled.
        /// </summary>
        protected override void OnBossEnable()
        {
            base.OnBossEnable();
            _actionState = RotAppleBossActionState.Chasing;
            _slamCooldownTimer = 0.8f;
            _pendingEnrage = false;
            _isBombLoopActive = false;

            if (_enemyVisuals != null)
            {
                _enemyVisuals.SetBool(IsRootedBoolHash, false);
                _enemyVisuals.SetFloat(FacingXFloatHash, 1f);
            }
        }

        /// <summary>
        /// Cancels pending action timers and returns any active pooled hazards when disabled.
        /// </summary>
        protected override void OnBossDisable()
        {
            _isBombLoopActive = false;
            CancelActionCts();
            ReleaseAllActiveHazardsOP();
            base.OnBossDisable();
        }

        /// <summary>
        /// Cleans up pooled hazards and releases cached Addressable handles on destroy.
        /// </summary>
        protected override void OnDestroy()
        {
            CancelActionCts();
            ReleaseAllActiveHazardsOP();

            if (_hazardPoolOP != null)
            {
                _hazardPoolOP.Dispose();
                _hazardPoolOP = null;
            }

            if (_hazardPoolRootOP != null)
            {
                Destroy(_hazardPoolRootOP.gameObject);
                _hazardPoolRootOP = null;
            }

            if (_hasLoadedHazardHandle && _hazardAssetHandle.IsValid())
            {
                Addressables.Release(_hazardAssetHandle);
                _hasLoadedHazardHandle = false;
            }

            base.OnDestroy();
        }

        /// <summary>
        /// Updates boss attack/phase cooldowns and triggers phase transitions while chasing.
        /// </summary>
        protected override void OnBossFixedUpdate()
        {
            if (IsDying || _actionState == RotAppleBossActionState.Dying)
            {
                return;
            }

            if (_slamCooldownTimer > 0f)
            {
                _slamCooldownTimer -= Time.fixedDeltaTime;
            }

            if (_actionState != RotAppleBossActionState.Chasing)
            {
                ResetVelocity();
                return;
            }

            if (IsFrozen)
            {
                return;
            }

            CheckPhaseThresholds();

            if (_pendingEnrage)
            {
                EnterEnrageTransformState();
                return;
            }

            if (TargetPlayer == null || BossConfig == null)
            {
                return;
            }

            float healthRatio = MaxHealth > 0f ? CurrentHealth / MaxHealth : 1f;
            if (healthRatio <= BossConfig.NearDeathHealthPercent)
            {
                EnterNearDeathRootState();
                return;
            }

            float distanceToPlayer = Vector2.Distance(transform.position, TargetPlayer.transform.position);
            if (_slamCooldownTimer <= 0f && distanceToPlayer <= BossConfig.SlamTriggerRange)
            {
                EnterGroundSlamState();
            }
        }

        /// <summary>
        /// Checks phase thresholds on every hit so enrage triggers promptly at 50% HP.
        /// </summary>
        protected override void HandleHit()
        {
            base.HandleHit();
            CheckPhaseThresholds();
        }

        /// <summary>
        /// Locks the boss into Dying state, stops the bomb loop, clears active bombs, and triggers base death logic.
        /// </summary>
        protected override void HandleDeath()
        {
            _actionState = RotAppleBossActionState.Dying;
            _pendingEnrage = false;
            _isBombLoopActive = false;
            CancelActionCts();
            ReleaseAllActiveHazardsOP();

            if (_enemyVisuals != null)
            {
                _enemyVisuals.SetBool(IsRootedBoolHash, false);
                _enemyVisuals.ResetTrigger(AttackTriggerHash);
                _enemyVisuals.ResetTrigger(EnrageTriggerHash);
                _enemyVisuals.ResetTrigger(RootStartTriggerHash);
            }

            base.HandleDeath();
        }

        /// <summary>
        /// Flags pending enrage once health crosses the configured half-health threshold.
        /// </summary>
        private void CheckPhaseThresholds()
        {
            if (IsEnraged || IsDying || CurrentHealth <= 0f || BossConfig == null || MaxHealth <= 0f)
            {
                return;
            }

            float healthRatio = CurrentHealth / MaxHealth;
            if (healthRatio <= BossConfig.EnrageHealthPercent)
            {
                _pendingEnrage = true;
                if (_actionState == RotAppleBossActionState.Chasing && !IsFrozen)
                {
                    EnterEnrageTransformState();
                }
            }
        }

        /// <summary>
        /// Begins the Heavy Two-Handed Ground Slam attack facing the player.
        /// </summary>
        private void EnterGroundSlamState()
        {
            EnsureChaseState();
            _actionState = RotAppleBossActionState.GroundSlam;
            ResetVelocity();

            float facingX = TargetPlayer.transform.position.x >= transform.position.x ? 1f : -1f;
            if (_enemyVisuals != null)
            {
                _enemyVisuals.SetFloat(FacingXFloatHash, facingX);
                _enemyVisuals.SetTrigger(AttackTriggerHash);
            }

            float cooldown = BossConfig.SlamCooldown * (IsEnraged ? BossConfig.EnrageAttackCooldownMultiplier : 1f);
            _slamCooldownTimer = cooldown;

            RestartActionCts();
            ActionSafetyTimeoutAsync(1.1f, RotAppleBossActionState.GroundSlam, _actionCts.Token).Forget();
        }

        /// <summary>
        /// Begins the one-shot Enrage Transform roar at 50% HP.
        /// </summary>
        private void EnterEnrageTransformState()
        {
            EnsureChaseState();
            _pendingEnrage = false;
            _actionState = RotAppleBossActionState.EnrageTransform;
            ResetVelocity();

            if (_enemyVisuals != null)
            {
                _enemyVisuals.SetTrigger(EnrageTriggerHash);
            }

            RestartActionCts();
            ActionSafetyTimeoutAsync(1.2f, RotAppleBossActionState.EnrageTransform, _actionCts.Token).Forget();
        }

        /// <summary>
        /// Permanently roots the boss in place and begins channeling sequential player-tracking apple bombs.
        /// </summary>
        private void EnterNearDeathRootState()
        {
            EnsureChaseState();
            _actionState = RotAppleBossActionState.NearDeathRoot;
            _isBombLoopActive = false;
            ResetVelocity();

            if (BossConfig != null && BossConfig.RootSFX != null)
            {
                Events_Sound.PlaySoundWithVolume?.Invoke(BossConfig.RootSFX, 0.85f);
            }

            if (_enemyVisuals != null)
            {
                _enemyVisuals.SetBool(IsRootedBoolHash, true);
                _enemyVisuals.SetTrigger(RootStartTriggerHash);
            }

            RestartActionCts();
            EnsureBombLoopStartedFallbackAsync(0.6f, _actionCts.Token).Forget();
        }

        /// <summary>
        /// Starts the sequential bomb loop if the NearDeathRoot Animation Event was missed or delayed.
        /// </summary>
        private async UniTask EnsureBombLoopStartedFallbackAsync(float delaySeconds, CancellationToken token)
        {
            try
            {
                await UniTask.Delay(TimeSpan.FromSeconds(delaySeconds), cancellationToken: token);
                StartSequentialBombLoop();
            }
            catch (OperationCanceledException)
            {
            }
        }

        /// <summary>
        /// Guarded entry point that starts the sequential apple bomb loop once while permanently rooted.
        /// </summary>
        private void StartSequentialBombLoop()
        {
            if (IsDying || _isBombLoopActive || _actionState != RotAppleBossActionState.NearDeathRoot)
            {
                return;
            }

            _isBombLoopActive = true;
            if (_actionCts == null)
            {
                RestartActionCts();
            }

            RunSequentialPlayerBombLoopAsyncOPAddress(_actionCts.Token).Forget();
        }

        /// <summary>
        /// Ensures an action state always exits back to Chasing if an Animation Event is interrupted.
        /// </summary>
        private async UniTask ActionSafetyTimeoutAsync(float delaySeconds, RotAppleBossActionState expectedState, CancellationToken token)
        {
            try
            {
                await UniTask.Delay(TimeSpan.FromSeconds(delaySeconds), cancellationToken: token);
                if (_actionState == expectedState && !IsDying)
                {
                    if (_enemyVisuals != null)
                    {
                        if (expectedState == RotAppleBossActionState.GroundSlam)
                        {
                            _enemyVisuals.ResetTrigger(AttackTriggerHash);
                        }
                        else if (expectedState == RotAppleBossActionState.EnrageTransform)
                        {
                            _enemyVisuals.ResetTrigger(EnrageTriggerHash);
                        }
                    }

                    if (expectedState == RotAppleBossActionState.EnrageTransform && !IsEnraged)
                    {
                        TriggerEnragePhase();
                    }

                    _actionState = RotAppleBossActionState.Chasing;
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        /// <summary>
        /// Loads the exploding apple hazard prefab via Addressables and initializes its ObjectPool.
        /// </summary>
        private async UniTask<bool> EnsureHazardPoolLoadedAsyncOPAddress(CancellationToken token)
        {
            if (BossConfig == null || BossConfig.ExplodingApplePrefab == null || !BossConfig.ExplodingApplePrefab.RuntimeKeyIsValid())
            {
                Debug.LogWarning("[RotAppleBossController] ExplodingApplePrefab Addressable reference is missing.", this);
                return false;
            }

            if (_hazardPoolOP != null)
            {
                return true;
            }

            try
            {
                if (!_hasLoadedHazardHandle)
                {
                    _hazardAssetHandle = BossConfig.ExplodingApplePrefab.LoadAssetAsync<GameObject>();
                    _hasLoadedHazardHandle = true;
                }

                if (_hazardAssetHandle.IsValid() && !_hazardAssetHandle.IsDone)
                {
                    await _hazardAssetHandle.ToUniTask().AttachExternalCancellation(token);
                }
            }
            catch (OperationCanceledException)
            {
                return false;
            }
            catch (Exception exception)
            {
                if (this != null)
                {
                    Debug.LogWarning($"[RotAppleBossController] Failed loading exploding apple hazard prefab: {exception.Message}", this);
                }
                return false;
            }

            if (this == null || token.IsCancellationRequested || IsDying || !gameObject.activeInHierarchy ||
                !_hasLoadedHazardHandle || !_hazardAssetHandle.IsValid() || _hazardAssetHandle.Status != AsyncOperationStatus.Succeeded)
            {
                return false;
            }

            _hazardTemplatePrefab = _hazardAssetHandle.Result;
            if (_hazardTemplatePrefab == null)
            {
                return false;
            }

            if (_hazardPoolOP != null)
            {
                return true;
            }

            if (_hazardPoolRootOP == null)
            {
                GameObject poolRootObj = new GameObject("Pool_RotAppleHazards");
                _hazardPoolRootOP = poolRootObj.transform;
            }

            _hazardPoolOP = new ObjectPool<RotAppleHazard>(
                createFunc: CreateHazardOP,
                actionOnGet: hazard => hazard.gameObject.SetActive(true),
                actionOnRelease: hazard =>
                {
                    if (hazard != null)
                    {
                        hazard.gameObject.SetActive(false);
                    }
                },
                actionOnDestroy: hazard =>
                {
                    if (hazard != null)
                    {
                        Destroy(hazard.gameObject);
                    }
                },
                collectionCheck: false,
                defaultCapacity: 6,
                maxSize: 12
            );

            return true;
        }

        /// <summary>
        /// Instantiates a new pooled RotAppleHazard instance under the pool root container.
        /// </summary>
        private RotAppleHazard CreateHazardOP()
        {
            GameObject instance = Instantiate(_hazardTemplatePrefab, _hazardPoolRootOP);
            instance.SetActive(false);
            RotAppleHazard hazard = instance.GetComponent<RotAppleHazard>();
            if (hazard == null)
            {
                hazard = instance.AddComponent<RotAppleHazard>();
            }
            return hazard;
        }

        /// <summary>
        /// Repeatedly plants one exploding apple bomb at the player's feet, waits for detonation, and repeats until boss death.
        /// </summary>
        private async UniTask RunSequentialPlayerBombLoopAsyncOPAddress(CancellationToken token)
        {
            try
            {
                bool poolReady = await EnsureHazardPoolLoadedAsyncOPAddress(token);
                if (!poolReady || token.IsCancellationRequested || IsDying || this == null || !gameObject.activeInHierarchy)
                {
                    return;
                }

                while (!token.IsCancellationRequested && !IsDying && _actionState == RotAppleBossActionState.NearDeathRoot && this != null && gameObject.activeInHierarchy)
                {
                    if (TargetPlayer == null || !TargetPlayer.gameObject.activeInHierarchy || BossConfig == null)
                    {
                        await UniTask.Delay(TimeSpan.FromMilliseconds(200), cancellationToken: token);
                        continue;
                    }

                    Vector3 spawnPosition = new Vector3(TargetPlayer.transform.position.x, TargetPlayer.transform.position.y, 0f);
                    RotAppleHazard hazard = _hazardPoolOP.Get();
                    hazard.transform.position = spawnPosition;
                    hazard.transform.rotation = Quaternion.identity;

                    if (!_activeHazardsList.Contains(hazard))
                    {
                        _activeHazardsList.Add(hazard);
                    }

                    UniTaskCompletionSource detonatedTcs = new UniTaskCompletionSource();
                    hazard.Initialize(
                        TargetPlayer,
                        BossConfig.HazardPulseDuration,
                        BossConfig.HazardExplosionRadius,
                        BossConfig.HazardDamage,
                        BossConfig.HazardShakeForce,
                        BossConfig.HazardExplodeSFX,
                        BossConfig.HazardWarningSFX,
                        BossConfig.HazardWarningSFXVolume,
                        BossConfig.HazardWarningRingColor,
                        BossConfig.HazardWarningFillColor,
                        BossConfig.HazardWarningFlashColor,
                        () => detonatedTcs.TrySetResult(),
                        ReleaseHazardOP
                    );

                    await detonatedTcs.Task.AttachExternalCancellation(token);

                    if (BossConfig != null && BossConfig.HazardNextSpawnDelay > 0f)
                    {
                        await UniTask.Delay(TimeSpan.FromSeconds(BossConfig.HazardNextSpawnDelay), cancellationToken: token);
                    }
                }
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                if (_actionCts != null && _actionCts.Token == token)
                {
                    _isBombLoopActive = false;
                }
            }
        }

        /// <summary>
        /// Returns a finished exploding apple hazard cleanly to its ObjectPool.
        /// </summary>
        private void ReleaseHazardOP(RotAppleHazard hazard)
        {
            if (hazard == null || !_activeHazardsList.Remove(hazard))
            {
                return;
            }

            if (_hazardPoolOP != null && hazard.gameObject.activeSelf)
            {
                _hazardPoolOP.Release(hazard);
            }
            else
            {
                hazard.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Releases all currently active pooled hazards back to the pool.
        /// </summary>
        private void ReleaseAllActiveHazardsOP()
        {
            for (int index = _activeHazardsList.Count - 1; index >= 0; index--)
            {
                RotAppleHazard hazard = _activeHazardsList[index];
                if (hazard != null && hazard.gameObject.activeSelf && _hazardPoolOP != null)
                {
                    _hazardPoolOP.Release(hazard);
                }
            }
            _activeHazardsList.Clear();
        }

        /// <summary>
        /// Cancels the previous action cancellation token source and creates a fresh one.
        /// </summary>
        private void RestartActionCts()
        {
            CancelActionCts();
            _actionCts = new CancellationTokenSource();
        }

        /// <summary>
        /// Cancels and disposes the active action cancellation token source.
        /// </summary>
        private void CancelActionCts()
        {
            if (_actionCts != null)
            {
                _actionCts.Cancel();
                _actionCts.Dispose();
                _actionCts = null;
            }
        }

        /// <summary>
        /// Advances toward the player and drives Animator direction from normalized movement delta.
        /// </summary>
        public override void MoveTowardsPlayer()
        {
            base.MoveTowardsPlayer();

            if (TargetPlayer != null && _enemyVisuals != null)
            {
                Vector2 direction = (Vector2)TargetPlayer.transform.position - (Vector2)transform.position;
                if (direction.sqrMagnitude > 0.0001f)
                {
                    direction.Normalize();
                    _enemyVisuals.SetAnimationVelocity(direction.x, direction.y);
                    _enemyVisuals.SetFloat(FacingXFloatHash, direction.x >= 0f ? 1f : -1f);
                }
            }
        }

        /// <summary>
        /// Animation Event callback fired on Attack F3* to resolve the Ground Slam AoE shockwave hit.
        /// </summary>
        public void OnSlamImpactEvent()
        {
            if (IsDying || BossConfig == null)
            {
                return;
            }

            AudioClip clip = BossConfig.SlamSFX != null ? BossConfig.SlamSFX : BossConfig.HitSFX;
            if (clip != null)
            {
                Events_Sound.PlaySoundWithVolume?.Invoke(clip, BossConfig.SlamSFXVolume);
            }

            Events_Character.RequestShake(BossConfig.SlamShakeForce);

            Vector2 origin = _slamHitOrigin != null ? (Vector2)_slamHitOrigin.position : (Vector2)transform.position;
            if (TargetPlayer != null && TargetPlayer.HealthComponent != null)
            {
                float distance = Vector2.Distance(origin, TargetPlayer.transform.position);
                if (distance <= BossConfig.SlamHitRadius)
                {
                    TargetPlayer.HealthComponent.TakeDamage(BossConfig.SlamDamage);
                }
            }
        }

        /// <summary>
        /// Animation Event callback fired at the end of Attack to resume chasing or immediately enrage.
        /// </summary>
        public void OnAttackCompleteEvent()
        {
            if (IsDying || _actionState != RotAppleBossActionState.GroundSlam)
            {
                return;
            }

            CancelActionCts();
            if (_pendingEnrage)
            {
                EnterEnrageTransformState();
            }
            else
            {
                _actionState = RotAppleBossActionState.Chasing;
            }
        }

        /// <summary>
        /// Animation Event callback fired on EnrageTransform F3* to burst into enraged state and aura.
        /// </summary>
        public void OnEnragePeakEvent()
        {
            if (IsDying)
            {
                return;
            }

            if (BossConfig != null && BossConfig.EnrageSFX != null)
            {
                Events_Sound.PlaySoundWithVolume?.Invoke(BossConfig.EnrageSFX, 0.9f);
            }

            Events_Character.RequestShake(1.2f);
            TriggerEnragePhase();
        }

        /// <summary>
        /// Animation Event callback fired at the end of EnrageTransform to resume chasing.
        /// </summary>
        public void OnEnrageCompleteEvent()
        {
            if (IsDying || _actionState != RotAppleBossActionState.EnrageTransform)
            {
                return;
            }

            CancelActionCts();
            if (!IsEnraged)
            {
                TriggerEnragePhase();
            }

            _actionState = RotAppleBossActionState.Chasing;
        }

        /// <summary>
        /// Animation Event callback fired on NearDeathRoot F3* to begin the sequential exploding apple bomb loop.
        /// </summary>
        public void OnRootedSpawnHazardsEvent()
        {
            StartSequentialBombLoop();
        }

        /// <summary>
        /// Legacy Animation Event retained safely as a no-op since NearDeathRoot now persists until boss death.
        /// </summary>
        public void OnRootExitCompleteEvent()
        {
        }

#if UNITY_EDITOR
        /// <summary>
        /// Wires Rot-Apple boss child references from Editor builder scripts.
        /// </summary>
        public void EditorSetupRotAppleReferences(Transform slamHitOrigin)
        {
            _slamHitOrigin = slamHitOrigin;
        }
#endif
    }
}
