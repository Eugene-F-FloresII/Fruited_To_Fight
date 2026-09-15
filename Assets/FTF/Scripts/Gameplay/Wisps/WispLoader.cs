using System.Collections.Generic;
using System.Linq;
using Collection;
using Data;
using Shared.Events;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using Cysharp.Threading.Tasks;

namespace Gameplay.Wisps
{
    public class WispLoader : MonoBehaviour
    {
        [SerializeField] private List<Transform> _wispSpawnersList;

        private List<Transform> _occupiedSpawnersList = new List<Transform>();
        private WispConfig _wispConfig;
        private List<GameObject> _spawnedWispsList = new List<GameObject>();

        private void Awake()
        {
            ServiceLocator.Register(this);
        }

        private void OnEnable()
        {
            Events_Wisps.OnChosenWisp += InitializeWisp;
            Events_Game.OnGameRestarted += DespawnAllWisps;
            Events_Game.OnGameExited += DespawnAllWisps;
            Events_Character.OnPlayerDeath += DespawnAllWisps;
        }

        private void OnDisable()
        {
            Events_Wisps.OnChosenWisp -= InitializeWisp;
            Events_Game.OnGameRestarted -= DespawnAllWisps;
            Events_Game.OnGameExited -= DespawnAllWisps;
            Events_Character.OnPlayerDeath -= DespawnAllWisps;
        }

        private void OnDestroy()
        {
            ServiceLocator.Unregister<WispLoader>();
        }

        private void DespawnAllWisps()
        {
            foreach (var wisp in _spawnedWispsList)
            {
                if (wisp != null)
                {
                    Destroy(wisp);
                }
            }
            _spawnedWispsList.Clear();
            _occupiedSpawnersList.Clear();
        }

        private void InitializeWisp(string wisp)
        {
            PreparingWisp(wisp).Forget();
        }

        private async UniTask PreparingWisp(string wisp)
        {
            var handle = Addressables.LoadAssetAsync<WispConfig>(wisp);
            await handle.Task;

            if (handle.Status == AsyncOperationStatus.Succeeded)
            {
                _wispConfig = handle.Result;
                PreparedWisp(_wispConfig).Forget();
            }
            else
            {
                Debug.LogError($"Failed to load WispConfig with key '{wisp}'");
            }
        }

        private async UniTask PreparedWisp(WispConfig wispConfig)
        {
            GameObject wispPrefab = wispConfig.WispPrefab;

            if (wispPrefab == null)
            {
                Debug.LogError($"WispPrefab is null on {wispConfig.name}");
                return;
            }

            if (_wispSpawnersList == null || _wispSpawnersList.Count == 0)
            {
                Debug.LogError("Wisp Spawners List is empty or not assigned.");
                return;
            }

            if (IsAllWispSpawnersOccupied())
            {
                Debug.LogWarning("All wisp spawn points occupied, cannot spawn wisp.");
                return;
            }

            var availableSpawnersList = _wispSpawnersList.Except(_occupiedSpawnersList).ToList();
            Transform targetSpawner = availableSpawnersList[UnityEngine.Random.Range(0, availableSpawnersList.Count)];
            
            _occupiedSpawnersList.Add(targetSpawner);

            GameObject wispInstance = Instantiate(wispPrefab, targetSpawner.position, targetSpawner.rotation, targetSpawner);
            _spawnedWispsList.Add(wispInstance);
            Events_Wisps.OnSpawnedWisp?.Invoke(wispInstance);
        }

        /// <summary>
        /// Checks if all wisp spawners are currently occupied.
        /// </summary>
        /// <returns>True if all spawners are occupied, false otherwise.</returns>
        public bool IsAllWispSpawnersOccupied()
        {
            return _wispSpawnersList != null && _occupiedSpawnersList.Count >= _wispSpawnersList.Count;
        }
    }
}
