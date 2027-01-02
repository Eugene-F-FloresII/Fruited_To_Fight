using System;
using System.Collections.Generic;
using System.Threading;
using Collection;
using Controllers;
using Cysharp.Threading.Tasks;
using Data;
using Managers;
using Shared.Enums;
using Shared.Events;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Pool;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Gameplay.Weapons
{
    /// <summary>
    /// Handles Staff_v2 native Animator choreography and Option 1 connected tiled bouncing-laser chains.
    /// Escalates beam count and bounces per level (Lv 0: 1x2 -> Lv 3: 2x4 -> Lv 5+: 3x6).
    /// </summary>
    public class StaffSpawner : ProjectileSpawner
    {
        private const float AttackClipDuration = 0.56f;
        private const float LaunchNormalizedTime = 0.25f / 0.56f;
        private const float SpecialCastClipDuration = 0.68f;

        [Header("Animation & Muzzle")]
        [SerializeField] private Animator _spawnerAnimator;
        [SerializeField] private Transform _muzzlePoint;

        [Header("Audio")]
        [SerializeField] private AudioClip _audioClip;

        [Header("Connected Laser Prefabs (Addressables)")]
        [SerializeField] private AssetReferenceGameObject _laserBeamPrefabRef;
        [SerializeField] private AssetReferenceGameObject _bounceNodePrefabRef;

        [Header("Option 1 Bounce Settings")]
        [SerializeField] private float _bounceSearchRadius = 5.5f;
        [SerializeField] private float _hopDelaySeconds = 0.025f;
        [SerializeField] private float _beamHoldSeconds = 0.28f;
        [SerializeField] private LayerMask _enemyLayerMask;

        private static readonly int _attackSpeedParamHash = Animator.StringToHash("AttackSpeed");
        private static readonly int _idleStateHash = Animator.StringToHash("Staff_Idle");
        private static readonly int _attackStateHash = Animator.StringToHash("Staff_Attack");
        private static readonly int _specialCastStateHash = Animator.StringToHash("Staff_SpecialCast");
        private static readonly List<Collider2D> _overlapResultsList = new List<Collider2D>();

        private readonly List<EnemyController> _volleyTargetsList = new List<EnemyController>();

        private ObjectPool<StaffLaserBeamSegment> _beamPool;
        private ObjectPool<StaffBounceNodeFX> _nodePool;
        private AsyncOperationHandle<GameObject> _beamHandle;
        private AsyncOperationHandle<GameObject> _nodeHandle;
        private Transform _vfxPoolParent;
        private CancellationTokenSource _specialCastCts;
        private CancellationTokenSource _chainCts;
        private float _initialWeaponRange;
        private float _baseBounceSearchRadius;
        private int _specialCastVersion;
        private bool _isCastingSpecial;

        /// <summary>
        /// Caches base range values, registers this spawner for SpecialCast coordination, and creates its VFX pool root.
        /// </summary>
        protected override void Awake()
        {
            _baseBounceSearchRadius = _bounceSearchRadius;
            UpgradesManager upgradesManager = ServiceLocator.TryGet<UpgradesManager>();
            if (upgradesManager != null && upgradesManager.TryGetInitialWeaponRange(_weaponConfig, out float baseRange))
            {
                _initialWeaponRange = baseRange;
            }
            else
            {
                _initialWeaponRange = _weaponConfig != null ? _weaponConfig.WeaponRange : 0f;
            }

            base.Awake();
            ServiceLocator.Register(this);
            GameObject poolRoot = new GameObject("StaffLaser_VFXPool");
            _vfxPoolParent = poolRoot.transform;
        }

        /// <summary>
        /// Cancels active attack, in-flight laser chains, and special cast animations when disabled.
        /// </summary>
        protected override void OnDisable()
        {
            base.OnDisable();
            StopAttackLoop();
            CancelChainTasks();
            _specialCastVersion++;
            CancelSpecialCast();
            _isCastingSpecial = false;
        }

        /// <summary>
        /// Unregisters from ServiceLocator and releases pooled VFX instances and Addressables handles.
        /// </summary>
        protected override void OnDestroy()
        {
            if (ServiceLocator.TryGet<StaffSpawner>() == this)
            {
                ServiceLocator.Unregister<StaffSpawner>();
            }

            base.OnDestroy();
            CancelChainTasks();
            _specialCastVersion++;
            CancelSpecialCast();
            ReleaseVFXPoolsOPAddress();

            if (_vfxPoolParent != null)
            {
                Destroy(_vfxPoolParent.gameObject);
                _vfxPoolParent = null;
            }
        }

        /// <summary>
        /// Skips base ProjectileSpawner pooling because Option 1 laser chains use Addressables-backed VFX pools.
        /// </summary>
        protected override void PoolObjects()
        {
        }

        /// <summary>
        /// Updates acquisition range and proportionally scales enemy-to-enemy bounce search radius.
        /// </summary>
        protected override void UpdateWeaponStats()
        {
            base.UpdateWeaponStats();
            if (_initialWeaponRange > 0.001f && _baseBounceSearchRadius > 0.001f)
            {
                _bounceSearchRadius = _baseBounceSearchRadius * (CurrentRange / _initialWeaponRange);
            }
        }

        /// <summary>
        /// Lazily loads the tiled laser beam and bounce node prefabs via Addressables and initializes their pools.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        private async UniTask<bool> EnsureVFXPoolsLoadedAsyncOPAddress(CancellationToken token)
        {
            if (_beamPool == null)
            {
                if (_laserBeamPrefabRef == null || !_laserBeamPrefabRef.RuntimeKeyIsValid())
                {
                    Debug.LogError("[StaffSpawner] Missing _laserBeamPrefabRef Addressable reference.", this);
                    return false;
                }

                AsyncOperationHandle<GameObject> handle = Addressables.LoadAssetAsync<GameObject>(_laserBeamPrefabRef);
                GameObject template;
                try
                {
                    template = await handle.ToUniTask(cancellationToken: token);
                }
                catch (OperationCanceledException)
                {
                    if (handle.IsValid())
                    {
                        Addressables.Release(handle);
                    }
                    throw;
                }
                catch (Exception exception)
                {
                    if (handle.IsValid())
                    {
                        Addressables.Release(handle);
                    }
                    Debug.LogException(exception, this);
                    return false;
                }

                if (handle.Status != AsyncOperationStatus.Succeeded || template == null || !template.TryGetComponent(out StaffLaserBeamSegment beamTemplate))
                {
                    if (handle.IsValid())
                    {
                        Addressables.Release(handle);
                    }
                    Debug.LogError("[StaffSpawner] Failed to load StaffLaserBeamSegment template.", this);
                    return false;
                }

                if (_beamPool != null)
                {
                    if (handle.IsValid())
                    {
                        Addressables.Release(handle);
                    }
                }
                else
                {
                    _beamHandle = handle;
                    _beamPool = new ObjectPool<StaffLaserBeamSegment>(
                        createFunc: () =>
                        {
                            StaffLaserBeamSegment instance = Instantiate(beamTemplate, _vfxPoolParent);
                            instance.gameObject.SetActive(false);
                            return instance;
                        },
                        actionOnRelease: segment =>
                        {
                            if (segment != null)
                            {
                                segment.ForceResetOP();
                                segment.gameObject.SetActive(false);
                            }
                        },
                        actionOnDestroy: segment =>
                        {
                            if (segment != null)
                            {
                                Destroy(segment.gameObject);
                            }
                        },
                        collectionCheck: false,
                        defaultCapacity: 12,
                        maxSize: 40);
                }
            }

            if (_nodePool == null)
            {
                if (_bounceNodePrefabRef == null || !_bounceNodePrefabRef.RuntimeKeyIsValid())
                {
                    Debug.LogError("[StaffSpawner] Missing _bounceNodePrefabRef Addressable reference.", this);
                    return false;
                }

                AsyncOperationHandle<GameObject> handle = Addressables.LoadAssetAsync<GameObject>(_bounceNodePrefabRef);
                GameObject template;
                try
                {
                    template = await handle.ToUniTask(cancellationToken: token);
                }
                catch (OperationCanceledException)
                {
                    if (handle.IsValid())
                    {
                        Addressables.Release(handle);
                    }
                    throw;
                }
                catch (Exception exception)
                {
                    if (handle.IsValid())
                    {
                        Addressables.Release(handle);
                    }
                    Debug.LogException(exception, this);
                    return false;
                }

                if (handle.Status != AsyncOperationStatus.Succeeded || template == null || !template.TryGetComponent(out StaffBounceNodeFX nodeTemplate))
                {
                    if (handle.IsValid())
                    {
                        Addressables.Release(handle);
                    }
                    Debug.LogError("[StaffSpawner] Failed to load StaffBounceNodeFX template.", this);
                    return false;
                }

                if (_nodePool != null)
                {
                    if (handle.IsValid())
                    {
                        Addressables.Release(handle);
                    }
                }
                else
                {
                    _nodeHandle = handle;
                    _nodePool = new ObjectPool<StaffBounceNodeFX>(
                        createFunc: () =>
                        {
                            StaffBounceNodeFX instance = Instantiate(nodeTemplate, _vfxPoolParent);
                            instance.gameObject.SetActive(false);
                            return instance;
                        },
                        actionOnRelease: node =>
                        {
                            if (node != null)
                            {
                                node.ForceResetOP();
                                node.gameObject.SetActive(false);
                            }
                        },
                        actionOnDestroy: node =>
                        {
                            if (node != null)
                            {
                                Destroy(node.gameObject);
                            }
                        },
                        collectionCheck: false,
                        defaultCapacity: 12,
                        maxSize: 40);
                }
            }

            return true;
        }

        /// <summary>
        /// Releases all pooled VFX instances and Addressables handles.
        /// </summary>
        private void ReleaseVFXPoolsOPAddress()
        {
            _beamPool?.Clear();
            _beamPool = null;
            _nodePool?.Clear();
            _nodePool = null;

            if (_beamHandle.IsValid())
            {
                Addressables.Release(_beamHandle);
            }

            if (_nodeHandle.IsValid())
            {
                Addressables.Release(_nodeHandle);
            }
        }

        /// <summary>
        /// Fires a single Option 1 connected bouncing laser chain starting from the Staff crystal muzzle.
        /// </summary>
        /// <param name="startTarget">First enemy hit by this beam fork.</param>
        /// <param name="maxBounces">Maximum number of bounces after the first hit.</param>
        /// <param name="token">Cancellation token tied to spawner enable/destroy lifecycle.</param>
        private async UniTask FireConnectedLaserChainAsyncOP(EnemyController startTarget, int maxBounces, CancellationToken token)
        {
            if (startTarget == null || startTarget.IsDead || !startTarget.gameObject.activeInHierarchy)
            {
                return;
            }

            try
            {
                Transform originTransform = _muzzlePoint != null ? _muzzlePoint : transform;
                Vector3 originFallback = originTransform.position;
                List<EnemyController> hitList = new List<EnemyController>();

                EnemyController currentTarget = startTarget;
                Transform currentStartTransform = originTransform;
                Vector3 currentStartFallback = originFallback;

                int totalHops = maxBounces + 1;
                for (int hopIndex = 0; hopIndex < totalHops; hopIndex++)
                {
                    if (token.IsCancellationRequested || currentTarget == null || currentTarget.IsDead || !currentTarget.gameObject.activeInHierarchy)
                    {
                        break;
                    }

                    hitList.Add(currentTarget);
                    Transform targetTransform = currentTarget.transform;
                    Vector3 targetPosition = targetTransform.position;

                    SpawnBounceNodeOP(targetPosition);
                    ApplyLaserHit(currentTarget, currentStartFallback);

                    bool targetStillLive = currentTarget != null && !currentTarget.IsDead && currentTarget.gameObject.activeInHierarchy;
                    Transform liveTargetTransform = targetStillLive ? targetTransform : null;

                    float remainingHold = _beamHoldSeconds + Mathf.Max(0f, (totalHops - 1 - hopIndex) * _hopDelaySeconds);
                    StaffLaserBeamSegment segment = _beamPool?.Get();
                    if (segment != null)
                    {
                        segment.ActivateOP(
                            currentStartTransform,
                            currentStartFallback,
                            liveTargetTransform,
                            targetPosition,
                            remainingHold,
                            ReleaseBeamSegmentOP);
                    }

                    if (hopIndex >= maxBounces)
                    {
                        break;
                    }

                    if (_hopDelaySeconds > 0.001f)
                    {
                        await UniTask.Delay(TimeSpan.FromSeconds(_hopDelaySeconds), cancellationToken: token);
                    }

                    EnemyController nextTarget = FindNextBounceTarget(targetPosition, hitList);
                    if (nextTarget == null)
                    {
                        break;
                    }

                    bool startStillLive = currentTarget != null && !currentTarget.IsDead && currentTarget.gameObject.activeInHierarchy;
                    currentStartTransform = startStillLive ? targetTransform : null;
                    currentStartFallback = targetPosition;
                    currentTarget = nextTarget;
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        /// <summary>
        /// Applies Staff laser damage, knockback, and active afflictions to a single enemy target.
        /// </summary>
        /// <param name="target">Enemy struck by the beam.</param>
        /// <param name="sourcePosition">Origin world position of the incoming hop for knockback direction.</param>
        private void ApplyLaserHit(EnemyController target, Vector3 sourcePosition)
        {
            if (target == null || _weaponConfig == null)
            {
                return;
            }

            AfflictionType primaryAffliction = AfflictionType.None;
            if (_weaponConfig.Afflictions != null)
            {
                for (int afflictionIndex = 0; afflictionIndex < _weaponConfig.Afflictions.Count; afflictionIndex++)
                {
                    AfflictionConfig affliction = _weaponConfig.Afflictions[afflictionIndex];
                    if (affliction != null)
                    {
                        target.ApplyAffliction(affliction);
                        if (primaryAffliction == AfflictionType.None)
                        {
                            primaryAffliction = affliction.Type;
                        }
                    }
                }
            }

            target.TakeDamage(
                _weaponConfig.WeaponDamage,
                sourcePosition,
                _weaponConfig.WeaponKnockback,
                DamageSourceInfo.FromWeapon(WeaponClass.Staff, primaryAffliction));
        }

        /// <summary>
        /// Finds the closest live enemy within _bounceSearchRadius that has not been hit by this chain.
        /// </summary>
        /// <param name="fromPosition">Current bounce point in world space.</param>
        /// <param name="hitList">Enemies already struck by the current chain.</param>
        private EnemyController FindNextBounceTarget(Vector3 fromPosition, List<EnemyController> hitList)
        {
            _overlapResultsList.Clear();
            ContactFilter2D filter = new ContactFilter2D
            {
                useTriggers = true,
                useLayerMask = _enemyLayerMask.value != 0,
                layerMask = _enemyLayerMask
            };
            Physics2D.OverlapCircle(fromPosition, _bounceSearchRadius, filter, _overlapResultsList);

            EnemyController bestTarget = null;
            float bestDistSqr = float.MaxValue;

            for (int hitIndex = 0; hitIndex < _overlapResultsList.Count; hitIndex++)
            {
                Collider2D hitCollider = _overlapResultsList[hitIndex];
                if (hitCollider == null || !hitCollider.TryGetComponent(out EnemyController enemy))
                {
                    continue;
                }

                if (enemy == null || enemy.IsDead || !enemy.gameObject.activeInHierarchy || hitList.Contains(enemy))
                {
                    continue;
                }

                float distSqr = ((Vector2)enemy.transform.position - (Vector2)fromPosition).sqrMagnitude;
                if (distSqr < bestDistSqr)
                {
                    bestDistSqr = distSqr;
                    bestTarget = enemy;
                }
            }

            return bestTarget;
        }

        /// <summary>
        /// Copies live, non-dead enemies from source into destination so synchronous kill events cannot mutate iteration.
        /// </summary>
        /// <param name="source">Enemy list from ProjectileSpawner.GetSortedEnemies().</param>
        /// <param name="destination">Reusable target snapshot list.</param>
        private static void SnapshotAliveEnemies(List<EnemyController> source, List<EnemyController> destination)
        {
            destination.Clear();
            for (int enemyIndex = 0; enemyIndex < source.Count; enemyIndex++)
            {
                EnemyController enemy = source[enemyIndex];
                if (enemy != null && !enemy.IsDead && enemy.gameObject.activeInHierarchy)
                {
                    destination.Add(enemy);
                }
            }
        }

        /// <summary>
        /// Spawns a pooled BounceNode starburst at the given world position.
        /// </summary>
        /// <param name="worldPosition">Target world position for the starburst.</param>
        private void SpawnBounceNodeOP(Vector3 worldPosition)
        {
            StaffBounceNodeFX node = _nodePool?.Get();
            if (node != null)
            {
                node.ActivateOP(worldPosition, ReleaseBounceNodeOP);
            }
        }

        /// <summary>
        /// Releases a finished beam segment back to its pool.
        /// </summary>
        private void ReleaseBeamSegmentOP(StaffLaserBeamSegment segment)
        {
            _beamPool?.Release(segment);
        }

        /// <summary>
        /// Releases a finished bounce-node starburst back to its pool.
        /// </summary>
        private void ReleaseBounceNodeOP(StaffBounceNodeFX node)
        {
            _nodePool?.Release(node);
        }

        /// <summary>
        /// Resets the spawner Animator back to Staff_Idle at natural playback speed.
        /// </summary>
        private void ResetAnimatorToIdle()
        {
            if (this == null || _spawnerAnimator == null || !_spawnerAnimator.isActiveAndEnabled)
            {
                return;
            }

            _spawnerAnimator.SetFloat(_attackSpeedParamHash, 1f);
            _spawnerAnimator.Play(_idleStateHash, 0, 0f);
        }

        /// <summary>
        /// Cancels and disposes the CancellationTokenSource backing in-flight bouncing-laser chains.
        /// </summary>
        private void CancelChainTasks()
        {
            if (_chainCts == null)
            {
                return;
            }

            CancellationTokenSource activeCts = _chainCts;
            _chainCts = null;
            activeCts.Cancel();
            activeCts.Dispose();
        }

        /// <summary>
        /// Returns a live CancellationToken tied to spawner enable/destroy rather than StopAttackLoop.
        /// </summary>
        private CancellationToken GetChainCancellationToken()
        {
            if (_chainCts == null || _chainCts.IsCancellationRequested)
            {
                CancelChainTasks();
                _chainCts = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
            }

            return _chainCts.Token;
        }

        /// <summary>
        /// Cancels and disposes the active SpecialCast CancellationTokenSource.
        /// </summary>
        private void CancelSpecialCast()
        {
            if (_specialCastCts == null)
            {
                return;
            }

            CancellationTokenSource activeCts = _specialCastCts;
            _specialCastCts = null;
            activeCts.Cancel();
            activeCts.Dispose();
        }

        /// <summary>
        /// Plays the 8-frame Staff_v2_SpecialCast slam sequence without interruption from regular attacks.
        /// </summary>
        /// <param name="castVersion">Version token preventing cancelled casts from resetting newer casts.</param>
        /// <param name="token">Cancellation token for the special cast.</param>
        private async UniTask PlaySpecialCastAsync(int castVersion, CancellationToken token)
        {
            _isCastingSpecial = true;
            try
            {
                if (_spawnerAnimator != null && _spawnerAnimator.isActiveAndEnabled)
                {
                    _spawnerAnimator.SetFloat(_attackSpeedParamHash, 1f);
                    _spawnerAnimator.Play(_specialCastStateHash, 0, 0f);
                }

                await UniTask.Delay(TimeSpan.FromSeconds(SpecialCastClipDuration), cancellationToken: token);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                if (_specialCastVersion == castVersion)
                {
                    _isCastingSpecial = false;
                    ResetAnimatorToIdle();
                }
            }
        }

        /// <summary>
        /// Executes the Staff_v2 attack loop, firing Option 1 connected tiled bouncing laser chains at F3* (0.25s).
        /// </summary>
        /// <param name="token">Cancellation token for cleaning up async task on destroy.</param>
        protected override async UniTask AttackEnemyAsync(CancellationToken token)
        {
            try
            {
                bool loaded = await EnsureVFXPoolsLoadedAsyncOPAddress(token);
                if (!loaded)
                {
                    StopAttackLoop();
                    return;
                }

                while (!token.IsCancellationRequested)
                {
                    if (_isCastingSpecial)
                    {
                        await UniTask.Yield(PlayerLoopTiming.Update, token);
                        continue;
                    }

                    SnapshotAliveEnemies(GetSortedEnemies(), _volleyTargetsList);
                    if (_volleyTargetsList.Count == 0)
                    {
                        StopAttackLoop();
                        return;
                    }

                    float attackCooldown = GetEffectiveAttackSpeed();
                    bool useAnimator = _spawnerAnimator != null && _spawnerAnimator.isActiveAndEnabled;
                    float cycleStartTime = Time.time;

                    if (useAnimator)
                    {
                        float animationSpeed = attackCooldown < AttackClipDuration
                            ? AttackClipDuration / attackCooldown
                            : 1f;
                        float scaledLaunchDelay = (AttackClipDuration * LaunchNormalizedTime) / animationSpeed;

                        _spawnerAnimator.SetFloat(_attackSpeedParamHash, animationSpeed);
                        _spawnerAnimator.Play(_attackStateHash, 0, 0f);

                        await UniTask.Delay(TimeSpan.FromSeconds(scaledLaunchDelay), cancellationToken: token);
                    }

                    if (_isCastingSpecial)
                    {
                        continue;
                    }

                    SnapshotAliveEnemies(GetSortedEnemies(), _volleyTargetsList);
                    if (_volleyTargetsList.Count == 0)
                    {
                        StopAttackLoop();
                        return;
                    }

                    int weaponLevel = (_weaponConfig != null && _weaponConfig.WeaponLevel != null)
                        ? _weaponConfig.WeaponLevel.Value
                        : 0;
                    GetOption1Params(weaponLevel, out int beamCount, out int bouncesPerBeam);

                    Transform muzzleTransform = _muzzlePoint != null ? _muzzlePoint : transform;
                    SpawnBounceNodeOP(muzzleTransform.position);

                    if (_audioClip != null)
                    {
                        Events_Sound.PlaySound?.Invoke(_audioClip);
                    }

                    CancellationToken chainToken = GetChainCancellationToken();
                    int targetCount = _volleyTargetsList.Count;
                    for (int beamIndex = 0; beamIndex < beamCount; beamIndex++)
                    {
                        EnemyController startTarget = null;
                        for (int offset = 0; offset < targetCount; offset++)
                        {
                            EnemyController candidate = _volleyTargetsList[(beamIndex + offset) % targetCount];
                            if (candidate != null && !candidate.IsDead && candidate.gameObject.activeInHierarchy)
                            {
                                startTarget = candidate;
                                break;
                            }
                        }

                        if (startTarget == null)
                        {
                            break;
                        }

                        FireConnectedLaserChainAsyncOP(startTarget, bouncesPerBeam, chainToken).Forget();
                    }

                    float remainingCooldown = attackCooldown - (Time.time - cycleStartTime);
                    if (remainingCooldown > 0f)
                    {
                        await UniTask.Delay(TimeSpan.FromSeconds(remainingCooldown), cancellationToken: token);
                    }
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                StopAttackLoop();
            }
            finally
            {
                if (!_isCastingSpecial)
                {
                    ResetAnimatorToIdle();
                }
            }
        }

        /// <summary>
        /// Triggers the Base Staff SpecialCast slam animation on the spawner Animator.
        /// </summary>
        public void PlaySpecialCastAnimation()
        {
            CancelSpecialCast();
            int castVersion = ++_specialCastVersion;
            _specialCastCts = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
            PlaySpecialCastAsync(castVersion, _specialCastCts.Token).Forget();
        }

        /// <summary>
        /// Maps the current weapon level to Option 1 beam count and bounce count per beam.
        /// </summary>
        /// <param name="weaponLevel">Current Staff level from SOAP Int_StaffLevel.</param>
        /// <param name="beamCount">Simultaneous beams forked from the staff crystal muzzle.</param>
        /// <param name="bouncesPerBeam">Maximum enemy-to-enemy bounces per beam (hits = bounces + 1).</param>
        public static void GetOption1Params(int weaponLevel, out int beamCount, out int bouncesPerBeam)
        {
            switch (weaponLevel)
            {
                case 0:
                    beamCount = 1;
                    bouncesPerBeam = 2;
                    break;
                case 1:
                    beamCount = 1;
                    bouncesPerBeam = 3;
                    break;
                case 2:
                    beamCount = 1;
                    bouncesPerBeam = 4;
                    break;
                case 3:
                    beamCount = 2;
                    bouncesPerBeam = 4;
                    break;
                case 4:
                    beamCount = 2;
                    bouncesPerBeam = 5;
                    break;
                default:
                    beamCount = 3;
                    bouncesPerBeam = 6;
                    break;
            }
        }
    }
}
