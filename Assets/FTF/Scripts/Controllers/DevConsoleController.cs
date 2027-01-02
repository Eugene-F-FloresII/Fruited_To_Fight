using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Gameplay.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;
using Obvious.Soap;
using Data;
using Collection;
using Managers;
using Shared.Constants;
using Shared.Enums;
using Shared.Events;

namespace Controllers
{
    public class DevConsoleController : MonoBehaviour
    {
        private static DevConsoleController _instance;

        [Header("UI References")]
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private Transform _contentContainer;
        [SerializeField] private GameObject _buttonPrefab;

        [Header("SOAP References")]
        [SerializeField] private IntVariable _seedsCollected;
        [SerializeField] private IntVariable _enemiesDefeated;
        [SerializeField] private IntVariable _currentRounds;
        [SerializeField] private CurrencyConfig _currencyConfig;
        [SerializeField] private List<IntVariable> _permaUpgradeVariables = new List<IntVariable>();

        private bool _isOpen;
        private bool _isEquippingThunderHawk;

        private struct DevConsoleCommand
        {
            public string Name;
            public string ActionText;
            public System.Action Callback;

            public DevConsoleCommand(string name, string actionText, System.Action callback)
            {
                Name = name;
                ActionText = actionText;
                Callback = callback;
            }
        }

        private List<DevConsoleCommand> _commands = new List<DevConsoleCommand>();

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);

            if (_canvasGroup == null)
            {
                _canvasGroup = GetComponent<CanvasGroup>();
            }
        }

        private void Start()
        {
            if (_contentContainer == null)
            {
                _contentContainer = transform.Find("Canvas/DevConsolePanel/ScrollMenu/Content");
            }

            SetConsoleActive(false);
            RegisterAllCommands();
            PopulateConsoleUI();
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.backquoteKey.wasPressedThisFrame)
            {
                ToggleConsole();
            }
        }

        private void ToggleConsole()
        {
            SetConsoleActive(!_isOpen);
        }

        private void SetConsoleActive(bool active)
        {
            _isOpen = active;
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = active ? 1f : 0f;
                _canvasGroup.blocksRaycasts = active;
                _canvasGroup.interactable = active;
            }
        }

        private void RegisterAllCommands()
        {
            _commands.Clear();
            _commands.Add(new DevConsoleCommand("Add +100 Seeds", "Add", () => AddSeeds(100)));
            _commands.Add(new DevConsoleCommand("Add +1000 Seeds", "Add", () => AddSeeds(1000)));
            _commands.Add(new DevConsoleCommand("God Mode (Invincible)", "Toggle", ToggleGodMode));
            _commands.Add(new DevConsoleCommand("Kill All Enemies", "Kill", KillAllEnemies));
            _commands.Add(new DevConsoleCommand("Skip Round / Next Round", "Skip", SkipRound));
            _commands.Add(new DevConsoleCommand("Heal Player to Full", "Heal", HealPlayerToFull));
            _commands.Add(new DevConsoleCommand("Reset Gameplay Upgrades", "Reset", ResetGameplayUpgrades));
            _commands.Add(new DevConsoleCommand("Set Skeletal Leafs to 9999", "Cheat", SetSkeletalLeafCurrency));
            _commands.Add(new DevConsoleCommand("Reset Permanent Upgrades", "Reset", ResetPermanentUpgrades));
            _commands.Add(new DevConsoleCommand("Show Results Panel (5k/100/20)", "Show", TriggerResultPanelCheat));
            _commands.Add(new DevConsoleCommand("Spawn Lightning Wisp", "Spawn", SpawnLightningWisp));
            _commands.Add(new DevConsoleCommand("Play Fire Hawk Showcase", "Play", PlayFireHawkShowcase));
            _commands.Add(new DevConsoleCommand("Play Thunder Hawk Showcase", "Play", PlayThunderHawkShowcase));
            _commands.Add(new DevConsoleCommand("Play Death Hawk Showcase", "Play", PlayDeathHawkShowcase));
            _commands.Add(new DevConsoleCommand("Equip Thunder Hawk", "Equip", EquipThunderHawk));
            _commands.Add(new DevConsoleCommand("Trigger Tomahawk Special", "Cast", TriggerTomahawkSpecial));
            _commands.Add(new DevConsoleCommand("Trigger Staff Special", "Cast", TriggerStaffSpecial));
            _commands.Add(new DevConsoleCommand("Spawn Blightcore Boss", "Spawn", SpawnBlightcoreBoss));
            _commands.Add(new DevConsoleCommand("Damage Boss -25% HP", "Hit", DamageActiveBossQuarter));
        }

        private void PopulateConsoleUI()
        {
            if (_contentContainer == null || _buttonPrefab == null)
            {
                Debug.LogWarning("[DevConsole] Container or Button Prefab reference is missing!");
                return;
            }

            // Clean up any existing children
            foreach (Transform child in _contentContainer)
            {
                Destroy(child.gameObject);
            }

            foreach (var cmd in _commands)
            {
                GameObject btnObj = Instantiate(_buttonPrefab, _contentContainer);
                btnObj.name = $"Btn_{cmd.Name.Replace(" ", "_")}";

                // Set Description Text (Txt_DevConsoleText)
                var labelText = btnObj.transform.Find("Txt_DevConsoleText")?.GetComponent<TMPro.TextMeshProUGUI>();
                if (labelText != null)
                {
                    labelText.text = cmd.Name;
                }

                // Set Action Text (Btn_DevConsoleCommand/Text (TMP))
                var actionText = btnObj.transform.Find("Btn_DevConsoleCommand/Text (TMP)")?.GetComponent<TMPro.TextMeshProUGUI>();
                if (actionText != null)
                {
                    actionText.text = cmd.ActionText;
                }

                // Setup Click Listener
                var button = btnObj.transform.Find("Btn_DevConsoleCommand")?.GetComponent<UnityEngine.UI.Button>();
                if (button != null)
                {
                    var callback = cmd.Callback;
                    button.onClick.AddListener(() =>
                    {
                        callback?.Invoke();
                    });
                }
            }
        }

        // --- DEV COMMAND HANDLERS ---

        private void AddSeeds(int amount)
        {
            if (_seedsCollected != null)
            {
                _seedsCollected.Value += amount;
                Debug.Log($"[DevConsole] Added {amount} seeds. Total: {_seedsCollected.Value}");
            }
            else
            {
                Debug.LogWarning("[DevConsole] SeedsCollected IntVariable reference not assigned.");
            }
        }

        private void ToggleGodMode()
        {
            var player = ServiceLocator.TryGet<PlayerController>();
            if (player != null && player.HealthComponent != null)
            {
                player.HealthComponent.IsInvincible = !player.HealthComponent.IsInvincible;
                Debug.Log($"[DevConsole] God Mode toggled. Invincible = {player.HealthComponent.IsInvincible}");
            }
            else
            {
                Debug.LogWarning("[DevConsole] PlayerController or PlayerHealth not found in current scene.");
            }
        }

        private void KillAllEnemies()
        {
            var enemies = FindObjectsByType<EnemyController>(FindObjectsSortMode.None);
            int count = 0;
            foreach (var enemy in enemies)
            {
                if (enemy.gameObject.activeInHierarchy)
                {
                    enemy.KillEnemy();
                    count++;
                }
            }
            Debug.Log($"[DevConsole] Killed {count} active enemies.");
        }

        private void SkipRound()
        {
            var roundManager = ServiceLocator.TryGet<RoundManager>();
            if (roundManager != null)
            {
                roundManager.SkipRound();
                Debug.Log("[DevConsole] Skip Round triggered on RoundManager.");
            }
            else
            {
                Debug.LogWarning("[DevConsole] RoundManager not found in current scene.");
            }
        }

        private void HealPlayerToFull()
        {
            var player = ServiceLocator.TryGet<PlayerController>();
            if (player != null && player.HealthComponent != null)
            {
                player.HealthComponent.HealPlayer(player.HealthComponent.MaxHealth);
                Debug.Log("[DevConsole] Player health restored to full.");
            }
            else
            {
                Debug.LogWarning("[DevConsole] PlayerController or PlayerHealth not found in current scene.");
            }
        }

        private void ResetGameplayUpgrades()
        {
            var upgradesManager = ServiceLocator.TryGet<UpgradesManager>();
            if (upgradesManager != null)
            {
                upgradesManager.ResetAllUpgrades();
                Debug.Log("[DevConsole] Reset run upgrades on UpgradesManager.");
            }
            else
            {
                Debug.LogWarning("[DevConsole] UpgradesManager not found in current scene.");
            }
        }

        private void SetSkeletalLeafCurrency()
        {
            if (_currencyConfig != null && _currencyConfig.SkeletalLeafCurrency != null)
            {
                _currencyConfig.SkeletalLeafCurrency.Value = 9999;
                Debug.Log($"[DevConsole] SkeletalLeafCurrency set to {_currencyConfig.SkeletalLeafCurrency.Value}");
            }
            else
            {
                Debug.LogWarning("[DevConsole] CurrencyConfig or SkeletalLeafCurrency reference not assigned.");
            }
        }

        private void ResetPermanentUpgrades()
        {
            // 1. Reset backend SOAP variables directly in memory
            int resetCount = 0;
            foreach (var variable in _permaUpgradeVariables)
            {
                if (variable != null)
                {
                    variable.Value = 1;
                    resetCount++;
                }
            }

            // 2. Reset active/inactive UI controllers in the scene
            var uiControllers = FindObjectsByType<UpgradeItemController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var controller in uiControllers)
            {
                controller.ResetUpgrade();
            }

            Debug.Log($"[DevConsole] Reset {resetCount} permanent upgrade SOAP variables and updated {uiControllers.Length} UI items.");
        }

        private void TriggerResultPanelCheat()
        {
            if (_enemiesDefeated != null)
            {
                _enemiesDefeated.Value = 5000;
            }
            if (_seedsCollected != null)
            {
                _seedsCollected.Value = 100;
            }
            if (_currentRounds != null)
            {
                _currentRounds.Value = 20;
            }

            SetConsoleActive(false);
            Events_Game.OnShowResultPanel?.Invoke(true);
        }

        private void SpawnLightningWisp()
        {
            var mgr = Collection.ServiceLocator.TryGet<Managers.UpgradesManager>();
            if (mgr != null)
            {
                mgr.CheatWispUpgrade(Shared.Enums.UpgradesCategoryType.LightningWisp);
                Debug.Log("[DevConsole] Tried to spawn Lightning Wisp via UpgradesManager.");
            }
            else
            {
                Debug.LogWarning("[DevConsole] UpgradesManager not found. Falling back to direct event.");
                Events_Wisps.OnChosenWisp?.Invoke("LightningWisp");
            }
        }

        /// <summary>
        /// Closes the Dev Console and previews the Base Tomahawk to Fire Hawk transformation showcase.
        /// </summary>
        private void PlayFireHawkShowcase()
        {
            PlayTomahawkShowcasePreview(AfflictionType.Burn, "Fire Hawk");
        }

        /// <summary>
        /// Closes the Dev Console and previews the Base Tomahawk to Thunder Hawk transformation showcase.
        /// </summary>
        private void PlayThunderHawkShowcase()
        {
            PlayTomahawkShowcasePreview(AfflictionType.Lightning, "Thunder Hawk");
        }

        /// <summary>
        /// Closes the Dev Console and previews the non-elemental Base Tomahawk to Death Hawk transformation showcase.
        /// </summary>
        private void PlayDeathHawkShowcase()
        {
            SetConsoleActive(false);

            bool played = Events_Upgrades.TryPlayWeaponTransformPreviewById(ShowcaseIds.DeathHawk);
            if (!played)
            {
                Debug.LogWarning("[DevConsole] Death Hawk Showcase could not start. Make sure you are in Gameplay (UICanvas loaded) and no showcase is currently playing.");
            }
        }

        /// <summary>
        /// Closes the Dev Console and requests a transformation showcase preview for the given Tomahawk affliction variant.
        /// </summary>
        /// <param name="afflictionType">Target affliction preview variant.</param>
        /// <param name="variantLabel">Human-readable label for warning logs.</param>
        private void PlayTomahawkShowcasePreview(AfflictionType afflictionType, string variantLabel)
        {
            SetConsoleActive(false);

            bool played = Events_Upgrades.TryPlayWeaponTransformPreview(WeaponClass.Tomahawk, afflictionType);
            if (!played)
            {
                Debug.LogWarning($"[DevConsole] {variantLabel} Showcase could not start. Make sure you are in Gameplay (UICanvas loaded) and no showcase is currently playing.");
            }
        }

        /// <summary>
        /// Attempts to find the currently active Tomahawk WeaponConfig registered in UpgradesManager.
        /// </summary>
        /// <param name="tomahawkConfig">Active Tomahawk configuration when found; otherwise null.</param>
        private bool TryGetActiveTomahawkConfig(out WeaponConfig tomahawkConfig)
        {
            tomahawkConfig = null;
            UpgradesManager upgradesManager = ServiceLocator.TryGet<UpgradesManager>();
            if (upgradesManager == null)
            {
                return false;
            }

            if (upgradesManager.FirstWeaponConfig != null && upgradesManager.FirstWeaponConfig.WeaponClass == WeaponClass.Tomahawk)
            {
                tomahawkConfig = upgradesManager.FirstWeaponConfig;
                return true;
            }

            if (upgradesManager.SecondWeaponConfig != null && upgradesManager.SecondWeaponConfig.WeaponClass == WeaponClass.Tomahawk)
            {
                tomahawkConfig = upgradesManager.SecondWeaponConfig;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Closes the Dev Console and applies the Lightning affliction to the active Tomahawk to equip Thunder Hawk.
        /// </summary>
        private void EquipThunderHawk()
        {
            SetConsoleActive(false);

            if (_isEquippingThunderHawk)
            {
                return;
            }

            if (!TryGetActiveTomahawkConfig(out WeaponConfig tomahawkConfig))
            {
                Debug.LogWarning("[DevConsole] Active Tomahawk not found in UpgradesManager. Equip Tomahawk in Gameplay first.");
                return;
            }

            if (tomahawkConfig.Afflictions == null)
            {
                tomahawkConfig.Afflictions = new List<AfflictionConfig>();
            }
            else if (tomahawkConfig.Afflictions.Count == 1
                     && tomahawkConfig.Afflictions[0] != null
                     && tomahawkConfig.Afflictions[0].Type == AfflictionType.Lightning)
            {
                Debug.Log("[DevConsole] Thunder Hawk (LightningAffliction) is already equipped on active Tomahawk.");
                return;
            }

            EquipThunderHawkAsyncAddress(tomahawkConfig).Forget();
        }

        /// <summary>
        /// Resets active Tomahawk afflictions and loads LightningAffliction via Addressables without overlapping requests.
        /// </summary>
        /// <param name="tomahawkConfig">Active Tomahawk WeaponConfig to mutate.</param>
        private async UniTaskVoid EquipThunderHawkAsyncAddress(WeaponConfig tomahawkConfig)
        {
            _isEquippingThunderHawk = true;
            try
            {
                tomahawkConfig.ResetAfflictions();
                await tomahawkConfig.AddAffliction(AddressableLabels.LightningAffliction);
                Debug.Log("[DevConsole] Equipped Thunder Hawk (LightningAffliction) on active Tomahawk.");
            }
            finally
            {
                _isEquippingThunderHawk = false;
            }
        }

        /// <summary>
        /// Closes the Dev Console and triggers the Tomahawk Special Ability (base, Fire Hawk, or Thunder Hawk).
        /// </summary>
        private void TriggerTomahawkSpecial()
        {
            SetConsoleActive(false);

            TomahawkAbilityState abilityState = ServiceLocator.TryGet<TomahawkAbilityState>();
            if (abilityState != null)
            {
                abilityState.UseWeaponAbility();
                Debug.Log("[DevConsole] Triggered Tomahawk Special via TomahawkAbilityState.");
                return;
            }

            Events_Weapons.OnUsedSpecialAbility?.Invoke(WeaponClass.Tomahawk);
            Debug.Log("[DevConsole] TomahawkAbilityState not found directly; invoked Events_Weapons.OnUsedSpecialAbility(Tomahawk).");
        }

        /// <summary>
        /// Closes the Dev Console and triggers the Base Staff +500% Arcane Shockwave Nova special ability.
        /// </summary>
        private void TriggerStaffSpecial()
        {
            SetConsoleActive(false);

            StaffAbilityState abilityState = ServiceLocator.TryGet<StaffAbilityState>();
            if (abilityState != null)
            {
                abilityState.UseWeaponAbility();
                Debug.Log("[DevConsole] Triggered Staff Special via StaffAbilityState.");
                return;
            }

            Events_Weapons.OnUsedSpecialAbility?.Invoke(WeaponClass.Staff);
            Debug.Log("[DevConsole] StaffAbilityState not found directly; invoked Events_Weapons.OnUsedSpecialAbility(Staff).");
        }

        /// <summary>
        /// Closes the Dev Console and spawns the Rot-Apple Zombie Boss ("Blightcore") near the player.
        /// </summary>
        private void SpawnBlightcoreBoss()
        {
            SetConsoleActive(false);

            EnemyBossSpawnManager bossManager = ServiceLocator.TryGet<EnemyBossSpawnManager>();
            if (bossManager == null)
            {
                Debug.LogWarning("[DevConsole] EnemyBossSpawnManager not found in current scene.");
                return;
            }

            if (bossManager.SpawnBossByName("Blightcore"))
            {
                Debug.Log("[DevConsole] Spawned Blightcore Boss near player.");
            }
        }

        /// <summary>
        /// Deals 25% max health damage to the first active alive BossController to step through boss phases.
        /// </summary>
        private void DamageActiveBossQuarter()
        {
            EnemyBossSpawnManager bossManager = ServiceLocator.TryGet<EnemyBossSpawnManager>();
            if (bossManager == null)
            {
                Debug.LogWarning("[DevConsole] EnemyBossSpawnManager not found in current scene.");
                return;
            }

            BossController boss = bossManager.GetFirstActiveAliveBoss();
            if (boss == null)
            {
                Debug.LogWarning("[DevConsole] No active alive BossController found in current scene.");
                return;
            }

            float chunk = Mathf.Ceil(boss.MaxHealth * 0.25f);
            boss.TakeDamage(chunk);
            Debug.Log($"[DevConsole] Dealt {chunk} damage to {boss.name}. HP now: {boss.CurrentHealth}/{boss.MaxHealth}");
        }

        // --- AUTOMATIC INSTANTIATION ---
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InitializeDevConsole()
        {
            // Check if already instantiated
            if (_instance != null) return;

            // Load and instantiate from resources folder
            GameObject prefab = Resources.Load<GameObject>("DevConsoleCanvas");
            if (prefab != null)
            {
                Instantiate(prefab);
                Debug.Log("[DevConsole] DevConsoleCanvas successfully instantiated dynamically.");
            }
            else
            {
                Debug.LogError("[DevConsole] DevConsoleCanvas prefab could not be loaded from Resources. Please check path Assets/Resources/DevConsoleCanvas.prefab.");
            }
        }
    }
}
