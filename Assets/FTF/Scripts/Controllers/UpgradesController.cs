using System;
using System.Collections.Generic;
using System.Threading;
using Collection;
using Data;
using Gameplay.Wisps;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using Cysharp.Threading.Tasks;
using Data.Upgrades;
using Managers;
using Obvious.Soap;
using PrimeTween;
using Shared.Enums;
using Shared.Events;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Controllers
{
    public class UpgradesController : MonoBehaviour
    {
        [Header("Seed Collection")]
        [SerializeField] private IntVariable _seedCollected;

        [Header("Animation Settings")] 
        [SerializeField] private float _animationDuration = 0.5f;

        [Header("Upgrades Settings")] 
        [SerializeField] private List<UpgradeData> _upgradesList;
        [SerializeField] private int _maxButtons;
        [SerializeField] private Transform _transform;
        [SerializeField] private bool _debugUpgrades;
        [SerializeField] private List<string> _wispUpgradeKeys = new List<string> { "LightningWispUpgrade" };
        private UpgradeData _damageUpgrade;
        
        private UpgradesManager _upgradesManager;
        private CanvasGroup _canvasGroup;
        private bool _canChoose;
        private int _randomIndex;
        private Button _button;
        
       

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
        }

        private void Start()
        {
            _upgradesManager = ServiceLocator.Get<UpgradesManager>();

            _canChoose = true;
            _canvasGroup.alpha = 0f;
            _canvasGroup.interactable  = false;
            _canvasGroup.blocksRaycasts = false;
            if (_seedCollected != null)
            {
                _seedCollected.Value = 0;
            }
            LoadBaseUpgrades();
        }

        private void OnEnable()
        {
            Events_Upgrades.OnActivateUpgradePanel += TurnOnCanvasGroup;
            Events_Upgrades.OnRoundStarted += TurnOffCanvasGroup;
            Events_Game.OnGameRestarted += OnGameRestarted;
            Events_Game.OnGameExited += OnGameRestarted;
            Events_Weapons.OnChosenWeapon += InitializeUpgrade;
        }

        private void OnDisable()
        {
            Events_Upgrades.OnActivateUpgradePanel -= TurnOnCanvasGroup;
            Events_Upgrades.OnRoundStarted -= TurnOffCanvasGroup;
            Events_Game.OnGameRestarted -= OnGameRestarted;
            Events_Game.OnGameExited -= OnGameRestarted;
            Events_Weapons.OnChosenWeapon -= InitializeUpgrade;
        }

        private void LoadBaseUpgrades()
        {
            PrepareUpgrade("DamageUpgrade").Forget();
            PrepareUpgrade("RangeUpgrade").Forget();
            PrepareUpgrade("SpeedUpgrade").Forget();
            foreach (var key in _wispUpgradeKeys)
            {
                PrepareUpgrade(key).Forget();
            }
        }
        
        private void OnGameRestarted()
        {
            if (_seedCollected != null)
            {
                _canChoose = true;
                _seedCollected.Value = 0;
                TurnOffCanvasGroup();
                ClearUpgradesList();
            }
        }

        private void ClearUpgradesList()
        {
            if (_upgradesList != null)
            {
                _upgradesList.Clear();
            }
        }

        private void ClearUpgrades()
        {
            if (_transform == null) return;
            foreach (Transform child in _transform)
            {
                Destroy(child.gameObject);
            }
        }

        private async UniTask SpawnUpgrades()
        {
            if (_upgradesList == null || _upgradesList.Count == 0) return;

            ClearUpgrades();

            // Create separate lists of available (non-maxed) regular upgrades and fillable upgrades
            List<UpgradeData> availableRegular = new List<UpgradeData>();
            List<UpgradeData> availableFillable = new List<UpgradeData>();
            List<UpgradeData> unownedWisps = new List<UpgradeData>();

            var wispLoader = ServiceLocator.TryGet<WispLoader>();
            bool isSpawnersFull = wispLoader != null && wispLoader.IsAllWispSpawnersOccupied();

            foreach (var upgrade in _upgradesList)
            {
                if (!upgrade.GetUpgradeLevelMaxed())
                {
                    if (upgrade.Category == UpgradesCategoryType.Damage ||
                        upgrade.Category == UpgradesCategoryType.Range ||
                        upgrade.Category == UpgradesCategoryType.Speed)
                    {
                        availableFillable.Add(upgrade);
                    }
                    else if (upgrade.IsWisp)
                    {
                        if (upgrade.UpgradeLevel.Value > 0)
                        {
                            availableRegular.Add(upgrade);
                        }
                        else if (!isSpawnersFull)
                        {
                            unownedWisps.Add(upgrade);
                        }
                    }
                    else
                    {
                        availableRegular.Add(upgrade);
                    }
                }
            }

            if (unownedWisps.Count > 0)
            {
                int index = Random.Range(0, unownedWisps.Count);
                availableRegular.Add(unownedWisps[index]);
            }

            List<UpgradeData> selectedUpgrades = new List<UpgradeData>();

            // 1. Select as many regular upgrades as possible up to _maxButtons
            while (selectedUpgrades.Count < _maxButtons && availableRegular.Count > 0)
            {
                int index = Random.Range(0, availableRegular.Count);
                selectedUpgrades.Add(availableRegular[index]);
                availableRegular.RemoveAt(index);
            }

            // 2. If we need more upgrades to reach _maxButtons, fill the remaining slots with fillable upgrades
            while (selectedUpgrades.Count < _maxButtons && availableFillable.Count > 0)
            {
                int index = Random.Range(0, availableFillable.Count);
                selectedUpgrades.Add(availableFillable[index]);
                availableFillable.RemoveAt(index);
            }

            // 3. Spawn buttons for the selected upgrades
            for (int i = 0; i < selectedUpgrades.Count; i++)
            {
                var upgrade = selectedUpgrades[i];
                _button = Instantiate(upgrade.ButtonPrefab, _transform);

                if (_seedCollected != null && _seedCollected.Value < upgrade.GetSeedPriceUpgrade())
                {
                    _button.interactable = false;
                }

                if (upgrade.IsWisp)
                {
                    _button.onClick.AddListener(() => BuyGenericWispUpgrade(upgrade));
                }
                else
                {
                    switch (upgrade.Category)
                    {
                        case UpgradesCategoryType.Damage:
                            _button.onClick.AddListener(BuyDamageUpgrade);
                            break;
                        case UpgradesCategoryType.Range:
                            _button.onClick.AddListener(BuyRangeUpgrade);
                            break;
                        case UpgradesCategoryType.Speed:
                            _button.onClick.AddListener(BuySpeedUpgrade);
                            break;
                        case UpgradesCategoryType.Tomahawk:
                            _button.onClick.AddListener(BuyTomahawkUpgrade);
                            break;
                        case UpgradesCategoryType.Staff:
                            _button.onClick.AddListener(BuyStaffUpgrade);
                            break;
                    }
                }

                await UniTask.Delay(TimeSpan.FromSeconds(0.5f), cancellationToken: this.GetCancellationTokenOnDestroy());
            }
        }
        
        public async void TurnOffCanvasGroup()
        {
            if (_canvasGroup == null) return;
            
            await Tween.Alpha(_canvasGroup, 0f, _animationDuration).ToUniTask(this);
            
            if (_canvasGroup != null)
            {
                _canvasGroup.interactable = false;
                _canvasGroup.blocksRaycasts = false;
                ClearUpgrades();
            }
        }
        
        public async void TurnOnCanvasGroup()
        {
            if (_canvasGroup == null) return;
            
            _canChoose = true;
            _canvasGroup.interactable  = true;
            _canvasGroup.blocksRaycasts = true;
            await Tween.Alpha(_canvasGroup, 1f, _animationDuration).ToUniTask(this);
            await SpawnUpgrades();
        }
        
        public void BuyDamageUpgrade()
        {
            if (!_canChoose) return;
            if (_upgradesManager == null) return;

            int newSeed = _upgradesManager.UpgradeDamage(_seedCollected.Value);
    
            if (newSeed != _seedCollected.Value) 
            {
                _seedCollected.Value = newSeed;
                _canChoose = false;
                TurnOffCanvasGroup();
            }
        }

        public void BuyRangeUpgrade()
        {
            if (!_canChoose) return;
            if (_upgradesManager == null) return;

            int newSeed = _upgradesManager.UpgradeRange(_seedCollected.Value);
    
            if (newSeed != _seedCollected.Value) 
            {
                _seedCollected.Value = newSeed;
                _canChoose = false;
                TurnOffCanvasGroup();
                
            }
        }

        public void BuySpeedUpgrade()
        {
            if (!_canChoose) return;
            if (_upgradesManager == null) return;

            int newSeed = _upgradesManager.UpgradeSpeed(_seedCollected.Value);
    
            if (newSeed != _seedCollected.Value) // ✅ only close if purchase succeeded
            {
                _seedCollected.Value = newSeed;
                _canChoose = false;
                TurnOffCanvasGroup();
            }
        }

        public void BuyTomahawkUpgrade()
        {
            if (!_canChoose) return;
            if (_upgradesManager == null) return;

            int newSeed = _upgradesManager.UpgradeTomahawk(_seedCollected.Value);
    
            if (newSeed != _seedCollected.Value) // ✅ only close if purchase succeeded
            {
                _seedCollected.Value = newSeed;
                _canChoose = false;
                TurnOffCanvasGroup();
            }
        }

        /// <summary>
        /// Attempts to purchase the Staff upgrade and updates UI state on success.
        /// </summary>
        public void BuyStaffUpgrade()
        {
            if (!_canChoose) return;
            if (_upgradesManager == null) return;

            int newSeed = _upgradesManager.UpgradeStaff(_seedCollected.Value);
    
            if (newSeed != _seedCollected.Value) // only close if purchase succeeded
            {
                _seedCollected.Value = newSeed;
                _canChoose = false;
                TurnOffCanvasGroup();
            }
        }

        public void BuyGenericWispUpgrade(UpgradeData wispUpgrade)
        {
            if (!_canChoose) return;
            if (_upgradesManager == null) return;

            int newSeed = _upgradesManager.UpgradeWisp(wispUpgrade, _seedCollected.Value);
    
            if (newSeed != _seedCollected.Value) 
            {
                _seedCollected.Value = newSeed;
                _canChoose = false;
                TurnOffCanvasGroup();
            }
        }

        private void InitializeUpgrade(string key)
        {
            PrepareUpgrade(key).Forget();
        }

        private void PreparedUpgrade(UpgradeData upgrade)
        {
            if (upgrade == null) return;

            if (!_upgradesList.Contains(upgrade))
            {
                _upgradesList.Add(upgrade);
                upgrade.SetInitialDataValues();
            }
        }

        private async UniTask PrepareUpgrade(string upgradeKey)
        {
            var handle = Addressables.LoadAssetAsync<UpgradeData>(upgradeKey);
            await handle.Task;

            if (handle.Status == AsyncOperationStatus.Succeeded)
            {
                PreparedUpgrade(handle.Result);
            }
            else
            {
                Debug.LogError($"Failed to load UpgradeData with key '{upgradeKey}'");
            }
        } 

       
    }
    
}
