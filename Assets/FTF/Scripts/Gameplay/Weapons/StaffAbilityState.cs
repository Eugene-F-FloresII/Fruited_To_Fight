using System;
using System.Collections.Generic;
using System.Threading;
using Collection;
using Controllers;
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
    /// Handles the Base Staff special ability: a +500% (6x) 360-degree Arcane Shockwave Nova around the player.
    /// Loads StaffSpecialNova via Addressables, pools instances cleanly, and syncs damage to detonation frame 0.32s.
    /// </summary>
    public class StaffAbilityState : WeaponAbilityState
    {
        private float NovaRadius
        {
            get
            {
                float baseRadius = _weaponConfig != null ? _weaponConfig.AbilityRadius : 8f;
                int weaponLevel = (_weaponConfig != null && _weaponConfig.WeaponLevel != null)
                    ? Mathf.Max(0, _weaponConfig.WeaponLevel.Value)
                    : 0;
                return baseRadius + (weaponLevel * _radiusPerLevel);
            }
        }

        [Header("Special Nova (Addressables)")]
        [SerializeField] private AssetReferenceGameObject _novaPrefabRef;
        [SerializeField] private Transform _target;
        [SerializeField] private float _radiusPerLevel = 0.5f;

        /// <summary>
        /// Configured additional blast radius gained per Staff upgrade level.
        /// </summary>
        public float RadiusPerLevel => _radiusPerLevel;

        [Header("Audio & Juice")]
        [SerializeField] private AudioClip _chargeSFX;
        [SerializeField] private AudioClip _detonateSFX;
        [SerializeField] private float _knockbackMultiplier = 2f;
        [SerializeField] private float _shakeIntensity = 0.35f;
        [SerializeField] private LayerMask _enemyLayerMask;

        private static readonly List<Collider2D> _overlapResultsList = new List<Collider2D>();

        private readonly HashSet<EnemyController> _hitEnemiesSet = new HashSet<EnemyController>();

        private ObjectPool<StaffSpecialNova> _novaPool;
        private AsyncOperationHandle<GameObject> _novaHandle;
        private Transform _poolParent;
        private StaffSpecialNova _activeNova;
        private bool _isExecuting;

        /// <summary>
        /// Registers this ability state and initializes its world-space pool root.
        /// </summary>
        private void Awake()
        {
            ServiceLocator.Register(this);
            GameObject poolRoot = new GameObject("StaffSpecialNova_Pool");
            _poolParent = poolRoot.transform;
        }

        /// <summary>
        /// Cancels active ability and cooldown tasks and recalls any active world-space nova when disabled.
        /// </summary>
        private void OnDisable()
        {
            CancelAbilityAndCooldown();
            ForceReturnActiveNovaOP();
            _isExecuting = false;
        }

        /// <summary>
        /// Unregisters safely, cancels running tasks, recalls any active nova, and releases Addressables handles.
        /// </summary>
        private void OnDestroy()
        {
            if (ServiceLocator.TryGet<StaffAbilityState>() == this)
            {
                ServiceLocator.Unregister<StaffAbilityState>();
            }

            CancelAbilityAndCooldown();
            ForceReturnActiveNovaOP();
            ReleaseNovaPoolOPAddress();

            if (_poolParent != null)
            {
                Destroy(_poolParent.gameObject);
                _poolParent = null;
            }
        }

        /// <summary>
        /// Lazily loads the StaffSpecialNova prefab via Addressables and creates its ObjectPool.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        private async UniTask<ObjectPool<StaffSpecialNova>> GetOrCreateNovaPoolAsyncOPAddress(CancellationToken token)
        {
            if (_novaPool != null)
            {
                return _novaPool;
            }

            if (_novaPrefabRef == null || !_novaPrefabRef.RuntimeKeyIsValid())
            {
                Debug.LogError("[StaffAbilityState] Missing _novaPrefabRef Addressable reference.", this);
                return null;
            }

            AsyncOperationHandle<GameObject> handle = Addressables.LoadAssetAsync<GameObject>(_novaPrefabRef);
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

            if (handle.Status != AsyncOperationStatus.Succeeded || templatePrefab == null || !templatePrefab.TryGetComponent(out StaffSpecialNova novaTemplate))
            {
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
                Debug.LogError("[StaffAbilityState] Failed to load StaffSpecialNova template prefab.", this);
                return null;
            }

            if (_novaPool != null)
            {
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
                return _novaPool;
            }

            _novaHandle = handle;
            _novaPool = new ObjectPool<StaffSpecialNova>(
                createFunc: () =>
                {
                    StaffSpecialNova instance = Instantiate(novaTemplate, _poolParent);
                    instance.gameObject.SetActive(false);
                    return instance;
                },
                actionOnRelease: nova =>
                {
                    if (nova != null)
                    {
                        nova.ForceResetOP();
                        nova.gameObject.SetActive(false);
                    }
                },
                actionOnDestroy: nova =>
                {
                    if (nova != null)
                    {
                        Destroy(nova.gameObject);
                    }
                },
                collectionCheck: false,
                defaultCapacity: 2,
                maxSize: 4);

            return _novaPool;
        }

        /// <summary>
        /// Deals +500% (or configured _percentageIncrease) AoE damage and radial knockback to all enemies inside blastRadius.
        /// </summary>
        /// <param name="blastCenter">World-space detonation center.</param>
        /// <param name="blastRadius">World-space blast radius captured when the nova started charging.</param>
        private void DetonateArcaneNova(Vector3 blastCenter, float blastRadius)
        {
            if (_weaponConfig == null)
            {
                return;
            }

            if (_detonateSFX != null)
            {
                Events_Sound.PlaySound?.Invoke(_detonateSFX);
            }

            if (_shakeIntensity > 0f)
            {
                Events_Character.RequestShake(_shakeIntensity);
            }

            _overlapResultsList.Clear();
            ContactFilter2D filter = new ContactFilter2D
            {
                useTriggers = true,
                useLayerMask = _enemyLayerMask.value != 0,
                layerMask = _enemyLayerMask
            };
            Physics2D.OverlapCircle(blastCenter, blastRadius, filter, _overlapResultsList);

            _hitEnemiesSet.Clear();
            float multiplier = Mathf.Max(1f, _percentageIncrease);
            float damage = _weaponConfig.WeaponDamage * multiplier;
            float knockback = _weaponConfig.WeaponKnockback * _knockbackMultiplier;

            AfflictionType primaryAffliction = AfflictionType.None;
            if (_weaponConfig.Afflictions != null && _weaponConfig.Afflictions.Count > 0 && _weaponConfig.Afflictions[0] != null)
            {
                primaryAffliction = _weaponConfig.Afflictions[0].Type;
            }

            for (int hitIndex = 0; hitIndex < _overlapResultsList.Count; hitIndex++)
            {
                Collider2D hitCollider = _overlapResultsList[hitIndex];
                if (hitCollider == null || !hitCollider.TryGetComponent(out EnemyController enemy))
                {
                    continue;
                }

                if (enemy == null || enemy.IsDead || !enemy.gameObject.activeInHierarchy || !_hitEnemiesSet.Add(enemy))
                {
                    continue;
                }

                if (_weaponConfig.Afflictions != null)
                {
                    for (int afflictionIndex = 0; afflictionIndex < _weaponConfig.Afflictions.Count; afflictionIndex++)
                    {
                        AfflictionConfig affliction = _weaponConfig.Afflictions[afflictionIndex];
                        if (affliction != null)
                        {
                            enemy.ApplyAffliction(affliction);
                        }
                    }
                }

                enemy.TakeDamage(
                    damage,
                    blastCenter,
                    knockback,
                    DamageSourceInfo.FromWeapon(WeaponClass.Staff, primaryAffliction));
            }
        }

        /// <summary>
        /// Immediately returns any active world-space nova back to its pool so it cannot detonate after cancellation.
        /// </summary>
        private void ForceReturnActiveNovaOP()
        {
            if (_activeNova == null)
            {
                return;
            }

            StaffSpecialNova activeInstance = _activeNova;
            _activeNova = null;
            ReleaseNovaOP(activeInstance);
        }

        /// <summary>
        /// Releases a finished nova instance back to its pool.
        /// </summary>
        private void ReleaseNovaOP(StaffSpecialNova nova)
        {
            _novaPool?.Release(nova);
        }

        /// <summary>
        /// Clears the nova pool and releases its Addressables template handle.
        /// </summary>
        private void ReleaseNovaPoolOPAddress()
        {
            _novaPool?.Clear();
            _novaPool = null;

            if (_novaHandle.IsValid())
            {
                Addressables.Release(_novaHandle);
            }
        }

        /// <summary>
        /// Cancels and disposes running ability and cooldown CancellationTokenSources.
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
        /// Triggers the Base Staff +500% 360-degree Arcane Shockwave Nova special ability.
        /// </summary>
        [Button("Test Weapon Ability")]
        public override void UseWeaponAbility()
        {
            if (_weaponConfig == null)
            {
                Debug.LogError("[StaffAbilityState] WeaponConfig is NULL!", this);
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
        /// Asynchronously spawns the pooled StaffSpecialNova, plays Staff_SpecialCast, and detonates at 0.32s.
        /// </summary>
        /// <param name="token">Cancellation token for this activation.</param>
        public override async UniTask UseWeaponAbilityAsync(CancellationToken token)
        {
            if (_isExecuting)
            {
                return;
            }

            _isExecuting = true;

            try
            {
                ObjectPool<StaffSpecialNova> pool = await GetOrCreateNovaPoolAsyncOPAddress(token);
                if (pool == null)
                {
                    return;
                }

                Transform centerTarget = _target != null ? _target : transform;
                ServiceLocator.TryGet<StaffSpawner>()?.PlaySpecialCastAnimation();

                if (_chargeSFX != null)
                {
                    Events_Sound.PlaySound?.Invoke(_chargeSFX);
                }

                StaffSpecialNova nova = pool.Get();
                if (nova == null)
                {
                    return;
                }

                _activeNova = nova;
                float castRadius = NovaRadius;
                bool completed = false;
                nova.ActivateOP(
                    centerTarget,
                    castRadius,
                    onDetonate: () =>
                    {
                        if (this == null || !isActiveAndEnabled)
                        {
                            return;
                        }

                        Vector3 center = centerTarget != null ? centerTarget.position : transform.position;
                        DetonateArcaneNova(center, castRadius);
                    },
                    onComplete: instance =>
                    {
                        completed = true;
                        if (_activeNova == instance)
                        {
                            _activeNova = null;
                        }
                        ReleaseNovaOP(instance);
                    });

                await UniTask.WaitUntil(() => completed || this == null, cancellationToken: token);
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
                ForceReturnActiveNovaOP();
                _isExecuting = false;

                if (_abilityCts != null && _abilityCts.Token == token)
                {
                    CancellationTokenSource finishedCts = _abilityCts;
                    _abilityCts = null;
                    finishedCts.Dispose();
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
        /// <param name="token">Cancellation token.</param>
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
        /// Initializes the target transform (player) that the Arcane Shockwave Nova centers on.
        /// </summary>
        /// <param name="target">Player transform.</param>
        public override void Initialize(Transform target)
        {
            _target = target;
        }
    }
}
