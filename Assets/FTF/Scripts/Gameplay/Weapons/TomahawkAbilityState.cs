using System;
using System.Collections.Generic;
using System.Threading;
using Collection;
using Cysharp.Threading.Tasks;
using Data;
using NaughtyAttributes;
using Shared.Enums;
using Shared.Events;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Pool;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Gameplay.Weapons
{
    /// <summary>
    /// Executes the Tomahawk, Fire Hawk, and Thunder Hawk Special Abilities using Addressables-backed ObjectPools,
    /// spiral out-and-in orbit physics, safe hero-clearance dismissal, and elemental VFX routing.
    /// </summary>
    public class TomahawkAbilityState : WeaponAbilityState
    {
        private float TargetRadius => _weaponConfig != null ? Mathf.Max(_minOrbitRadius, _weaponConfig.AbilityRadius) : 6f;
        private float SpinSpeed => _weaponConfig != null ? _weaponConfig.AbilitySpeed : 300f;
        private int ProjectileCount => _weaponConfig != null ? _weaponConfig.AbilitySpawnCount : 7;

        [Header("Addressables Special Prefabs")]
        [SerializeField] private AssetReferenceGameObject _baseSpecialPrefabRef;
        [SerializeField] private AssetReferenceGameObject _fireSpecialPrefabRef;
        [SerializeField] private AssetReferenceGameObject _thunderSpecialPrefabRef;

        [Header("Orbit Settings")]
        [SerializeField] private Transform _target;
        [SerializeField] private float _projectileScale = 1f;
        [SerializeField] private float _minOrbitRadius = 1.6f;
        [SerializeField] private float _spiralOutDuration = 0.75f;
        [SerializeField] private float _spiralInDuration = 0.75f;

        [Header("Audio")]
        [SerializeField] private AudioClip _summonSFX;
        [SerializeField] private AudioClip _apexPulseSFX;

        private readonly List<TomahawkSpecialProjectile> _activeProjectilesList = new List<TomahawkSpecialProjectile>();
        private readonly Dictionary<TomahawkSpecialProjectile, ObjectPool<TomahawkSpecialProjectile>> _projectileOwnersDict =
            new Dictionary<TomahawkSpecialProjectile, ObjectPool<TomahawkSpecialProjectile>>();
        private readonly Dictionary<TomahawkSpecialProjectile, float> _projectileAngleOffsetsDict =
            new Dictionary<TomahawkSpecialProjectile, float>();

        private readonly Dictionary<AfflictionType, AsyncOperationHandle<GameObject>> _variantHandlesDict =
            new Dictionary<AfflictionType, AsyncOperationHandle<GameObject>>();
        private readonly Dictionary<AfflictionType, ObjectPool<TomahawkSpecialProjectile>> _variantPoolsDict =
            new Dictionary<AfflictionType, ObjectPool<TomahawkSpecialProjectile>>();
        private Transform _poolParent;
        private bool _isExecuting;

        /// <summary>
        /// Registers this ability state and creates its world-space pool container.
        /// </summary>
        private void Awake()
        {
            ServiceLocator.Register(this);
            GameObject poolContainer = new GameObject("TomahawkSpecial_Pool");
            _poolParent = poolContainer.transform;
        }

        /// <summary>
        /// Cancels active loops and returns detached world-space projectiles when disabled.
        /// </summary>
        private void OnDisable()
        {
            CancelAbilityAndCooldown();
            ForceReturnAllActiveOP();
        }

        /// <summary>
        /// Cancels active loops, releases pooled instances and Addressables handles, and unregisters from ServiceLocator.
        /// </summary>
        private void OnDestroy()
        {
            if (ServiceLocator.TryGet<TomahawkAbilityState>() == this)
            {
                ServiceLocator.Unregister<TomahawkAbilityState>();
            }

            CancelAbilityAndCooldown();
            ForceReturnAllActiveOP();
            ReleasePoolsOPAddress();

            if (_poolParent != null)
            {
                Destroy(_poolParent.gameObject);
                _poolParent = null;
            }
        }

        /// <summary>
        /// Resolves the active affliction on the configured Tomahawk, defaulting to None.
        /// </summary>
        private AfflictionType GetActiveAfflictionType()
        {
            if (_weaponConfig == null || _weaponConfig.Afflictions == null || _weaponConfig.Afflictions.Count == 0)
            {
                return AfflictionType.None;
            }

            AfflictionConfig activeAffliction = _weaponConfig.Afflictions[0];
            return activeAffliction != null ? activeAffliction.Type : AfflictionType.None;
        }

        /// <summary>
        /// Normalizes an affliction type to its pooled Special projectile variant key so unmapped afflictions share the base pool.
        /// </summary>
        /// <param name="afflictionType">Active affliction type on the weapon config.</param>
        private AfflictionType ResolvePoolVariantKey(AfflictionType afflictionType)
        {
            switch (afflictionType)
            {
                case AfflictionType.Burn:
                    return AfflictionType.Burn;
                case AfflictionType.Lightning:
                    return AfflictionType.Lightning;
                default:
                    return AfflictionType.None;
            }
        }

        /// <summary>
        /// Resolves the Addressables prefab reference for the normalized Special projectile variant key.
        /// </summary>
        /// <param name="variantKey">Normalized variant key returned by ResolvePoolVariantKey.</param>
        private AssetReferenceGameObject GetSpecialPrefabRef(AfflictionType variantKey)
        {
            switch (variantKey)
            {
                case AfflictionType.Burn:
                    return _fireSpecialPrefabRef;
                case AfflictionType.Lightning:
                    return _thunderSpecialPrefabRef;
                default:
                    return _baseSpecialPrefabRef;
            }
        }

        /// <summary>
        /// Loads the requested Special projectile template via Addressables and initializes its ObjectPool.
        /// </summary>
        /// <param name="afflictionType">Active affliction type determining which Special prefab pool to load.</param>
        /// <param name="token">Cancellation token for the current activation.</param>
        private async UniTask<ObjectPool<TomahawkSpecialProjectile>> GetOrCreatePoolAsyncOPAddress(AfflictionType afflictionType, CancellationToken token)
        {
            AfflictionType variantKey = ResolvePoolVariantKey(afflictionType);

            if (_variantPoolsDict.TryGetValue(variantKey, out ObjectPool<TomahawkSpecialProjectile> existingPool) && existingPool != null)
            {
                return existingPool;
            }

            AssetReferenceGameObject prefabRef = GetSpecialPrefabRef(variantKey);
            if (prefabRef == null || !prefabRef.RuntimeKeyIsValid())
            {
                Debug.LogError($"[TomahawkAbilityState] Missing {variantKey} Special prefab AssetReference.", this);
                return null;
            }

            AsyncOperationHandle<GameObject> handle = Addressables.LoadAssetAsync<GameObject>(prefabRef);
            GameObject templatePrefab;

            try
            {
                templatePrefab = await handle.ToUniTask(cancellationToken: token);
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
                return null;
            }

            if (handle.Status != AsyncOperationStatus.Succeeded || templatePrefab == null)
            {
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
                Debug.LogError($"[TomahawkAbilityState] Failed to load {variantKey} Special prefab.", this);
                return null;
            }

            if (!templatePrefab.TryGetComponent(out TomahawkSpecialProjectile templateProjectile))
            {
                Addressables.Release(handle);
                Debug.LogError($"[TomahawkAbilityState] Loaded prefab '{templatePrefab.name}' lacks TomahawkSpecialProjectile.", this);
                return null;
            }

            if (_variantPoolsDict.TryGetValue(variantKey, out ObjectPool<TomahawkSpecialProjectile> concurrentPool) && concurrentPool != null)
            {
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
                return concurrentPool;
            }

            ObjectPool<TomahawkSpecialProjectile> pool = new ObjectPool<TomahawkSpecialProjectile>(
                createFunc: () =>
                {
                    TomahawkSpecialProjectile instance = Instantiate(templateProjectile, _poolParent);
                    instance.gameObject.SetActive(false);
                    return instance;
                },
                actionOnGet: projectile =>
                {
                    if (projectile != null)
                    {
                        projectile.transform.localScale = Vector3.one * _projectileScale;
                    }
                },
                actionOnRelease: projectile =>
                {
                    if (projectile != null)
                    {
                        projectile.ForceResetOP();
                        projectile.gameObject.SetActive(false);
                    }
                },
                actionOnDestroy: projectile =>
                {
                    if (projectile != null)
                    {
                        Destroy(projectile.gameObject);
                    }
                },
                collectionCheck: false,
                defaultCapacity: Mathf.Max(4, ProjectileCount),
                maxSize: Mathf.Max(16, ProjectileCount * 2));

            _variantHandlesDict[variantKey] = handle;
            _variantPoolsDict[variantKey] = pool;

            return pool;
        }

        /// <summary>
        /// Computes an orbit world position from a center point, angle in degrees, and radius.
        /// </summary>
        private Vector3 CalculateOrbitPosition(Vector3 center, float angleDegrees, float radius)
        {
            float angleRad = angleDegrees * Mathf.Deg2Rad;
            return center + new Vector3(Mathf.Cos(angleRad), Mathf.Sin(angleRad), 0f) * radius;
        }

        /// <summary>
        /// Updates orbiting projectile world positions around the player target using fixed per-projectile angle offsets.
        /// </summary>
        /// <param name="baseAngle">Current base orbit angle in degrees.</param>
        /// <param name="radius">Current orbit radius in world units.</param>
        private void UpdateProjectilesPosition(float baseAngle, float radius)
        {
            int count = _activeProjectilesList.Count;
            if (count == 0 || _target == null)
            {
                return;
            }

            Vector3 center = _target.position;
            for (int projectileIndex = 0; projectileIndex < count; projectileIndex++)
            {
                TomahawkSpecialProjectile projectile = _activeProjectilesList[projectileIndex];
                if (projectile == null)
                {
                    continue;
                }

                float angleOffset = _projectileAngleOffsetsDict.TryGetValue(projectile, out float storedOffset)
                    ? storedOffset
                    : 0f;
                projectile.transform.position = CalculateOrbitPosition(center, baseAngle + angleOffset, radius);
                projectile.transform.rotation = Quaternion.identity;
            }
        }

        /// <summary>
        /// Returns a single dismissed projectile back to its owning ObjectPool without shifting siblings' angles.
        /// </summary>
        /// <param name="projectile">Projectile whose Dismiss animation completed.</param>
        private void ReturnProjectileToPoolOP(TomahawkSpecialProjectile projectile)
        {
            if (projectile == null)
            {
                return;
            }

            _activeProjectilesList.Remove(projectile);
            _projectileAngleOffsetsDict.Remove(projectile);

            if (_projectileOwnersDict.TryGetValue(projectile, out ObjectPool<TomahawkSpecialProjectile> owningPool))
            {
                _projectileOwnersDict.Remove(projectile);
                owningPool?.Release(projectile);
            }
            else
            {
                projectile.ForceResetOP();
                projectile.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Immediately forces all active projectiles back to their owning pools.
        /// </summary>
        private void ForceReturnAllActiveOP()
        {
            for (int projectileIndex = _activeProjectilesList.Count - 1; projectileIndex >= 0; projectileIndex--)
            {
                TomahawkSpecialProjectile projectile = _activeProjectilesList[projectileIndex];
                if (projectile != null)
                {
                    ReturnProjectileToPoolOP(projectile);
                }
            }

            _activeProjectilesList.Clear();
            _projectileOwnersDict.Clear();
            _projectileAngleOffsetsDict.Clear();
        }

        /// <summary>
        /// Clears all variant ObjectPools and releases their Addressables template handles.
        /// </summary>
        private void ReleasePoolsOPAddress()
        {
            foreach (ObjectPool<TomahawkSpecialProjectile> pool in _variantPoolsDict.Values)
            {
                pool?.Clear();
            }
            _variantPoolsDict.Clear();

            foreach (AsyncOperationHandle<GameObject> handle in _variantHandlesDict.Values)
            {
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
            }
            _variantHandlesDict.Clear();
        }

        /// <summary>
        /// Cancels and disposes active ability and cooldown CancellationTokenSources.
        /// </summary>
        private void CancelAbilityAndCooldown()
        {
            if (_abilityCts != null)
            {
                CancellationTokenSource activeAbilityCts = _abilityCts;
                _abilityCts = null;
                activeAbilityCts.Cancel();
                activeAbilityCts.Dispose();
            }

            if (_cooldownCts != null)
            {
                CancellationTokenSource activeCooldownCts = _cooldownCts;
                _cooldownCts = null;
                activeCooldownCts.Cancel();
                activeCooldownCts.Dispose();
            }
        }

        /// <summary>
        /// Plays a one-shot SFX clip via Events_Sound if assigned.
        /// </summary>
        /// <param name="clip">Audio clip to play.</param>
        /// <param name="volume">Playback volume multiplier.</param>
        private void PlaySFX(AudioClip clip, float volume)
        {
            if (clip != null)
            {
                Events_Sound.PlaySoundWithVolume?.Invoke(clip, volume);
            }
        }

        /// <summary>
        /// Triggers the Tomahawk, Fire Hawk, or Thunder Hawk special ability sequence.
        /// </summary>
        [Button("Test Weapon Ability")]
        public override void UseWeaponAbility()
        {
            if (_weaponConfig == null)
            {
                Debug.LogError("[TomahawkAbilityState] WeaponConfig is NULL!", this);
                return;
            }

            if (_isExecuting)
            {
                return;
            }

            if (_abilityCts != null)
            {
                CancellationTokenSource previousCts = _abilityCts;
                _abilityCts = null;
                previousCts.Cancel();
                previousCts.Dispose();
            }

            _abilityCts = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
            UseWeaponAbilityAsync(_abilityCts.Token).Forget();
        }

        /// <summary>
        /// Runs the 4-phase spiral orbit sequence: Summon (outward) -> Vortex Hold (ApexPulse at peak) -> Spiral In -> Dismiss.
        /// </summary>
        /// <param name="token">Cancellation token for this execution.</param>
        public override async UniTask UseWeaponAbilityAsync(CancellationToken token)
        {
            if (_isExecuting)
            {
                return;
            }

            _isExecuting = true;

            try
            {
                AfflictionType activeAffliction = GetActiveAfflictionType();

                ObjectPool<TomahawkSpecialProjectile> pool = await GetOrCreatePoolAsyncOPAddress(activeAffliction, token);
                if (pool == null)
                {
                    return;
                }

                if (_target == null)
                {
                    Debug.LogWarning("[TomahawkAbilityState] Target transform is NULL; cannot spawn Special axes.", this);
                    return;
                }

                ForceReturnAllActiveOP();

                int spawnCount = Mathf.Max(1, ProjectileCount);
                float angleStep = 360f / spawnCount;
                float damageMultiplier = Mathf.Max(1f, _percentageIncrease);
                Vector3 spawnCenter = _target.position;

                for (int projectileIndex = 0; projectileIndex < spawnCount; projectileIndex++)
                {
                    TomahawkSpecialProjectile projectile = pool.Get();
                    if (projectile == null)
                    {
                        continue;
                    }

                    float angleOffset = projectileIndex * angleStep;
                    Vector3 initialPosition = CalculateOrbitPosition(spawnCenter, angleOffset, _minOrbitRadius);

                    _activeProjectilesList.Add(projectile);
                    _projectileOwnersDict[projectile] = pool;
                    _projectileAngleOffsetsDict[projectile] = angleOffset;
                    projectile.ActivateOP(initialPosition, _weaponConfig, damageMultiplier, activeAffliction, ReturnProjectileToPoolOP);
                }

                PlaySFX(_summonSFX, 0.85f);

                float duration = Mathf.Max(1f, _weaponConfig.AbilityDuration);
                float outerRadius = TargetRadius;
                float spiralOut = Mathf.Clamp(_spiralOutDuration, 0.25f, duration * 0.4f);
                float spiralIn = Mathf.Clamp(_spiralInDuration, 0.25f, duration * 0.4f);
                float startTime = Time.time;
                float currentAngle = 0f;
                bool triggeredApexPulse = false;

                while (!token.IsCancellationRequested && _target != null)
                {
                    float elapsed = Time.time - startTime;
                    if (elapsed >= duration)
                    {
                        break;
                    }

                    float currentRadius;
                    if (elapsed < spiralOut)
                    {
                        float progress = Mathf.Clamp01(elapsed / spiralOut);
                        float eased = 1f - (1f - progress) * (1f - progress);
                        currentRadius = Mathf.Lerp(_minOrbitRadius, outerRadius, eased);
                    }
                    else if (elapsed > duration - spiralIn)
                    {
                        float progress = Mathf.Clamp01((elapsed - (duration - spiralIn)) / spiralIn);
                        float eased = progress * progress;
                        currentRadius = Mathf.Lerp(outerRadius, _minOrbitRadius, eased);
                    }
                    else
                    {
                        currentRadius = outerRadius;
                    }

                    if (!triggeredApexPulse && elapsed >= spiralOut)
                    {
                        triggeredApexPulse = true;
                        PlaySFX(_apexPulseSFX, 0.9f);
                        for (int projectileIndex = 0; projectileIndex < _activeProjectilesList.Count; projectileIndex++)
                        {
                            _activeProjectilesList[projectileIndex]?.TriggerApexPulse();
                        }
                    }

                    currentAngle += SpinSpeed * Time.deltaTime;
                    UpdateProjectilesPosition(currentAngle, currentRadius);
                    await UniTask.Yield(PlayerLoopTiming.Update, token);
                }

                // dismiss cleanly at safe hero-clearance radius
                for (int projectileIndex = _activeProjectilesList.Count - 1; projectileIndex >= 0; projectileIndex--)
                {
                    _activeProjectilesList[projectileIndex]?.TriggerDismiss();
                }

                float dismissWaitStart = Time.time;
                while (_activeProjectilesList.Count > 0 && Time.time - dismissWaitStart < TomahawkSpecialProjectile.DismissFallbackDuration && !token.IsCancellationRequested)
                {
                    currentAngle += (SpinSpeed * 0.5f) * Time.deltaTime;
                    UpdateProjectilesPosition(currentAngle, _minOrbitRadius);
                    await UniTask.Yield(PlayerLoopTiming.Update, token);
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
            finally
            {
                ForceReturnAllActiveOP();
                _isExecuting = false;

                if (_abilityCts != null)
                {
                    CancellationTokenSource finishedAbilityCts = _abilityCts;
                    _abilityCts = null;
                    finishedAbilityCts.Cancel();
                    finishedAbilityCts.Dispose();
                }

                if (this != null && isActiveAndEnabled && _weaponConfig != null)
                {
                    if (_cooldownCts != null)
                    {
                        CancellationTokenSource previousCooldownCts = _cooldownCts;
                        _cooldownCts = null;
                        previousCooldownCts.Cancel();
                        previousCooldownCts.Dispose();
                    }

                    _cooldownCts = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
                    WeaponAbilityCooldown(_cooldownCts.Token).Forget();
                }
            }
        }

        /// <summary>
        /// Waits out the configured ability cooldown duration.
        /// </summary>
        /// <param name="token">Cancellation token for the cooldown task.</param>
        public override async UniTask WeaponAbilityCooldown(CancellationToken token)
        {
            try
            {
                await UniTask.Delay(TimeSpan.FromSeconds(_weaponConfig.AbilityCooldown), cancellationToken: token);
            }
            catch (OperationCanceledException)
            {
            }
        }

        /// <summary>
        /// Initializes the orbit target transform (player).
        /// </summary>
        /// <param name="target">Transform around which the Special axes orbit.</param>
        public override void Initialize(Transform target)
        {
            _target = target;
        }
    }
}
