using System;
using System.Collections.Generic;
using Collection;
using Controllers;
using Cysharp.Threading.Tasks;
using Data;
using NaughtyAttributes;
using Shared.Enums;
using Shared.Events;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Managers
{
    public class EnemyBossSpawnManager : MonoBehaviour
    {
        [Serializable]
        public struct BossVariantSettings
        {
            public AssetReferenceT<EnemyBossConfig> ConfigReference;
            public int SpawnRound;
            public bool SpawnOnDivisibleRound;
        }

        public bool IsInitialized => _isInitialized;

        [Header("Boss Spawn References")]
        [SerializeField] private List<BossVariantSettings> _bossVariants;
        [SerializeField] private Camera _camera;

        [Header("Spawn Settings")]
        [SerializeField] private SpawnMode _spawnMode = SpawnMode.CameraEdge;
        [SerializeField] [ShowIf("_spawnMode", SpawnMode.AroundTarget)] private float _minSpawnDistance = 10f;
        [SerializeField] [ShowIf("_spawnMode", SpawnMode.AroundTarget)] private float _maxSpawnDistance = 15f;

        private PlayerController _playerController;
        private Dictionary<int, EnemyBossConfig> _loadedConfigs = new();
        private Dictionary<int, List<EnemyController>> _bossPoolByIdOP = new();
        private List<GameObject> _instantiatedBossesList = new();
        private bool _isInitialized;

        /// <summary>
        /// Registers this manager with the ServiceLocator.
        /// </summary>
        private void Awake()
        {
            ServiceLocator.Register(this);
        }

        /// <summary>
        /// Subscribes to game start to cache the active PlayerController.
        /// </summary>
        private void OnEnable()
        {
            Events_Game.OnGameStarted += InitializePlayer;
        }

        /// <summary>
        /// Unsubscribes from game start events.
        /// </summary>
        private void OnDisable()
        {
            Events_Game.OnGameStarted -= InitializePlayer;
        }

        /// <summary>
        /// Begins loading configured boss Addressables and caches the main camera.
        /// </summary>
        private void Start()
        {
            LoadBossConfigsAsyncAddress().Forget();
            _camera = Camera.main;
        }

        /// <summary>
        /// Releases loaded boss config handles, destroys pooled boss objects, and unregisters service.
        /// </summary>
        private void OnDestroy()
        {
            if (_bossVariants != null)
            {
                foreach (var variant in _bossVariants)
                {
                    if (variant.ConfigReference != null && variant.ConfigReference.IsValid())
                    {
                        variant.ConfigReference.ReleaseAsset();
                    }
                }
            }

            foreach (var boss in _instantiatedBossesList)
            {
                if (boss != null)
                {
                    Destroy(boss);
                }
            }

            _instantiatedBossesList.Clear();
            _bossPoolByIdOP.Clear();
            ServiceLocator.Unregister<EnemyBossSpawnManager>();
        }

        /// <summary>
        /// Caches the player reference raised by OnGameStarted.
        /// </summary>
        private void InitializePlayer(PlayerController player)
        {
            _playerController = player;
        }

        /// <summary>
        /// Loads unique valid boss configurations via Addressables and always marks initialized.
        /// </summary>
        private async UniTaskVoid LoadBossConfigsAsyncAddress()
        {
            try
            {
                if (_bossVariants == null || _bossVariants.Count == 0)
                {
                    return;
                }

                HashSet<string> queuedGuids = new();
                List<UniTask<EnemyBossConfig>> loadTasks = new();

                foreach (var variant in _bossVariants)
                {
                    AssetReferenceT<EnemyBossConfig> configRef = variant.ConfigReference;
                    if (configRef == null || !configRef.RuntimeKeyIsValid())
                    {
                        continue;
                    }

                    string guid = configRef.AssetGUID;
                    if (!string.IsNullOrEmpty(guid) && !queuedGuids.Add(guid))
                    {
                        continue;
                    }

                    if (configRef.IsValid())
                    {
                        if (configRef.Asset is EnemyBossConfig cachedConfig)
                        {
                            _loadedConfigs[cachedConfig.EnemyID] = cachedConfig;
                        }
                        continue;
                    }

                    loadTasks.Add(configRef.LoadAssetAsync<EnemyBossConfig>().ToUniTask());
                }

                if (loadTasks.Count > 0)
                {
                    EnemyBossConfig[] configs = await UniTask.WhenAll(loadTasks);
                    if (this == null)
                    {
                        return;
                    }

                    foreach (var config in configs)
                    {
                        if (config != null)
                        {
                            _loadedConfigs[config.EnemyID] = config;
                        }
                    }
                }
            }
            catch (Exception exception)
            {
                if (this != null)
                {
                    Debug.LogWarning($"[EnemyBossSpawnManager] Failed loading one or more boss configs: {exception.Message}", this);
                }
            }
            finally
            {
                if (this != null)
                {
                    _isInitialized = true;
                }
            }
        }

        /// <summary>
        /// Reuses an inactive pooled boss matching EnemyID or instantiates a new one.
        /// </summary>
        private EnemyController GetOrCreateBossOP(EnemyBossConfig config)
        {
            if (!_bossPoolByIdOP.TryGetValue(config.EnemyID, out List<EnemyController> poolList))
            {
                poolList = new List<EnemyController>();
                _bossPoolByIdOP[config.EnemyID] = poolList;
            }

            for (int index = poolList.Count - 1; index >= 0; index--)
            {
                EnemyController candidate = poolList[index];
                if (candidate == null)
                {
                    poolList.RemoveAt(index);
                    continue;
                }

                if (!candidate.gameObject.activeSelf)
                {
                    return candidate;
                }
            }

            EnemyController newBoss = Instantiate(config.EnemyPrefab);
            poolList.Add(newBoss);
            _instantiatedBossesList.Add(newBoss.gameObject);
            return newBoss;
        }

        /// <summary>
        /// Spawns or reuses a boss instance, wires config and scaled runtime stats, and fires OnBossSpawned.
        /// </summary>
        private bool SpawnBossInstanceOP(EnemyBossConfig config, EnemyStatMultipliers multipliers, Vector2? overridePosition = null)
        {
            if (config == null || config.EnemyPrefab == null)
            {
                return false;
            }

            EnemyController boss = GetOrCreateBossOP(config);
            Transform bossTransform = boss.gameObject.transform;
            bossTransform.position = overridePosition.HasValue
                ? overridePosition.Value
                : (_spawnMode == SpawnMode.CameraEdge ? GetEdgeSpawnPosition() : GetAroundTargetSpawnPosition());
            bossTransform.rotation = Quaternion.identity;

            boss.InitializePlayer(_playerController);

            if (boss is BossController bossController)
            {
                bossController.ApplyBossConfig(config);
            }

            EnemyRuntimeStats scaledStats = new EnemyRuntimeStats(
                config.EnemyHealth * multipliers.HealthMultiplier,
                config.EnemyDamage * multipliers.DamageMultiplier,
                config.EnemyMoveSpeed * multipliers.MoveSpeedMultiplier,
                config.EnemyAtkSpeed * multipliers.AttackSpeedMultiplier,
                config.EnemyKnockbackForce * multipliers.KnockbackMultiplier
            );

            boss.ApplyRuntimeStats(scaledStats);
            boss.gameObject.SetActive(true);
            Events_Boss.OnBossSpawned?.Invoke(boss, config);
            return true;
        }

        /// <summary>
        /// Finds the boss configuration assigned to the requested round number.
        /// </summary>
        private EnemyBossConfig GetBossConfigForRound(int currentRound)
        {
            foreach (var variant in _bossVariants)
            {
                if (variant.ConfigReference != null && variant.ConfigReference.Asset is EnemyBossConfig config)
                {
                    if (variant.SpawnOnDivisibleRound)
                    {
                        if (variant.SpawnRound > 0 && currentRound % variant.SpawnRound == 0)
                        {
                            return config;
                        }
                    }
                    else
                    {
                        if (currentRound == variant.SpawnRound)
                        {
                            return config;
                        }
                    }
                }
            }
            return null;
        }

        /// <summary>
        /// Returns a random spawn position in a ring around the player.
        /// </summary>
        private Vector2 GetAroundTargetSpawnPosition()
        {
            if (_playerController == null)
            {
                return GetEdgeSpawnPosition();
            }

            Vector2 center = _playerController.transform.position;
            float angle = UnityEngine.Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float distance = UnityEngine.Random.Range(_minSpawnDistance, _maxSpawnDistance);

            return center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
        }

        /// <summary>
        /// Returns a random spawn position just outside the active camera viewport.
        /// </summary>
        private Vector2 GetEdgeSpawnPosition()
        {
            float height = _camera.orthographicSize;
            float width = height * _camera.aspect;
            float margin = 2f;

            Vector3 camPos = _camera.transform.position;
            int side = UnityEngine.Random.Range(0, 4);

            return side switch
            {
                0 => new Vector2(UnityEngine.Random.Range(camPos.x - width - margin, camPos.x + width + margin), camPos.y + height + margin), // top
                1 => new Vector2(camPos.x + width + margin, UnityEngine.Random.Range(camPos.y - height - margin, camPos.y + height + margin)), // right
                2 => new Vector2(UnityEngine.Random.Range(camPos.x - width - margin, camPos.x + width + margin), camPos.y - height - margin), // bottom
                _ => new Vector2(camPos.x - width - margin, UnityEngine.Random.Range(camPos.y - height - margin, camPos.y + height + margin)), // left
            };
        }

        /// <summary>
        /// Spawns the configured boss for the specified round using the given stat multipliers.
        /// </summary>
        public bool SpawnBoss(int currentRound, EnemyStatMultipliers multipliers)
        {
            if (!_isInitialized)
            {
                Debug.LogWarning("EnemyBossSpawnManager is not initialized yet.", this);
                return false;
            }

            if (_camera == null)
            {
                _camera = Camera.main;
            }

            if (_camera == null || _playerController == null)
            {
                Debug.LogWarning("EnemyBossSpawnManager is missing camera or player reference.", this);
                return false;
            }

            EnemyBossConfig config = GetBossConfigForRound(currentRound);
            if (config == null) return false;

            return SpawnBossInstanceOP(config, multipliers);
        }

        /// <summary>
        /// Spawns a configured boss matching BossName immediately near the player for debugging/playtesting.
        /// </summary>
        public bool SpawnBossByName(string bossName)
        {
            if (string.IsNullOrEmpty(bossName))
            {
                return false;
            }

            if (_camera == null)
            {
                _camera = Camera.main;
            }

            if (_playerController == null)
            {
                _playerController = ServiceLocator.TryGet<PlayerController>();
            }

            if (_playerController == null)
            {
                Debug.LogWarning("[EnemyBossSpawnManager] Cannot spawn boss by name: PlayerController not found.", this);
                return false;
            }

            EnemyBossConfig matchedConfig = null;
            foreach (var pair in _loadedConfigs)
            {
                if (pair.Value != null && string.Equals(pair.Value.BossName, bossName, StringComparison.OrdinalIgnoreCase))
                {
                    matchedConfig = pair.Value;
                    break;
                }
            }

            if (matchedConfig == null && _bossVariants != null)
            {
                foreach (var variant in _bossVariants)
                {
                    if (variant.ConfigReference != null && variant.ConfigReference.Asset is EnemyBossConfig config &&
                        string.Equals(config.BossName, bossName, StringComparison.OrdinalIgnoreCase))
                    {
                        matchedConfig = config;
                        break;
                    }
                }
            }

            if (matchedConfig == null)
            {
                Debug.LogWarning($"[EnemyBossSpawnManager] Boss '{bossName}' was not found in loaded boss variants.", this);
                return false;
            }

            EnemyStatMultipliers defaultMultipliers = new EnemyStatMultipliers(1f, 1f, 1f, 1f, 1f);
            Vector2 nearPlayerPosition = (Vector2)_playerController.transform.position + new Vector2(5.5f, 0f);
            return SpawnBossInstanceOP(matchedConfig, defaultMultipliers, nearPlayerPosition);
        }

        /// <summary>
        /// Returns the first tracked BossController that is active and alive.
        /// </summary>
        public BossController GetFirstActiveAliveBoss()
        {
            foreach (var pair in _bossPoolByIdOP)
            {
                List<EnemyController> poolList = pair.Value;
                for (int index = 0; index < poolList.Count; index++)
                {
                    if (poolList[index] is BossController boss && boss != null && boss.gameObject.activeInHierarchy && !boss.IsDead && boss.CurrentHealth > 0f)
                    {
                        return boss;
                    }
                }
            }

            return null;
        }
    }
}
