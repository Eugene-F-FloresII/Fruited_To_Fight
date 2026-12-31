using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Data;
using Gameplay;
using Shared.Enums;
using Shared.Events;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;

namespace Controllers
{
    /// <summary>
    /// Maps a weapon class and active affliction combination to its Special Ability HUD icon sprite.
    /// </summary>
    [Serializable]
    public struct AfflictionWeaponIconMapping
    {
        public WeaponClass WeaponClass;
        public AfflictionType AfflictionType;
        public Sprite Icon;
    }

    /// <summary>
    /// Manages the Special Ability HUD buttons and live-swaps weapon icons when elemental afflictions are applied.
    /// </summary>
    public class SpecialAbilityUIController : MonoBehaviour
    {
        [Header("Button References")]
        [SerializeField] private Button _firstButton;
        [SerializeField] private Button _secondButton;
        [SerializeField] private Image _firstButtonSprite;
        [SerializeField] private Image _secondButtonSprite;

        [Header("Icon List")]
        [SerializeField] private List<Sprite> _iconList = new List<Sprite>();
        [SerializeField] private List<WeaponClass> _weaponClass = new List<WeaponClass>();
        [SerializeField] private List<AfflictionWeaponIconMapping> _afflictionIconList = new List<AfflictionWeaponIconMapping>();

        private readonly Dictionary<WeaponClass, Sprite> _specialAbilityDict = new Dictionary<WeaponClass, Sprite>();
        private readonly List<AsyncOperationHandle<WeaponConfig>> _loadedHandlesList = new List<AsyncOperationHandle<WeaponConfig>>();
        private readonly HashSet<string> _loadedKeys = new HashSet<string>();

        private CanvasGroup _canvasGroup;
        private WeaponConfig _firstWeaponConfig;
        private WeaponConfig _secondWeaponConfig;
        private int _overwriteIndex;
        private int _loadGeneration;

        /// <summary>
        /// Caches CanvasGroup and builds the base weapon icon lookup dictionary.
        /// </summary>
        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            InitializeSpecialAbilityIcons();
        }

        /// <summary>
        /// Subscribes to weapon selection, game lifecycle, and any already-assigned weapon affliction events.
        /// </summary>
        private void OnEnable()
        {
            Events_Weapons.OnChosenWeapon += PrepareSpecialAbility;
            Events_Game.OnGameRestarted += ResetSlots;
            Events_Game.OnGameExited += ResetSlots;

            if (_firstWeaponConfig != null)
            {
                _firstWeaponConfig.OnAfflictionsChanged -= RefreshAllSlotIcons;
                _firstWeaponConfig.OnAfflictionsChanged += RefreshAllSlotIcons;
            }

            if (_secondWeaponConfig != null)
            {
                _secondWeaponConfig.OnAfflictionsChanged -= RefreshAllSlotIcons;
                _secondWeaponConfig.OnAfflictionsChanged += RefreshAllSlotIcons;
            }

            RefreshAllSlotIcons();
        }

        /// <summary>
        /// Unsubscribes from weapon selection, game lifecycle, and weapon affliction events.
        /// </summary>
        private void OnDisable()
        {
            Events_Weapons.OnChosenWeapon -= PrepareSpecialAbility;
            Events_Game.OnGameRestarted -= ResetSlots;
            Events_Game.OnGameExited -= ResetSlots;

            if (_firstWeaponConfig != null)
            {
                _firstWeaponConfig.OnAfflictionsChanged -= RefreshAllSlotIcons;
            }

            if (_secondWeaponConfig != null)
            {
                _secondWeaponConfig.OnAfflictionsChanged -= RefreshAllSlotIcons;
            }
        }

        /// <summary>
        /// Cleans up weapon subscriptions and releases all cached Addressables handles.
        /// </summary>
        private void OnDestroy()
        {
            ResetSlots();
            ReleaseLoadedHandlesAddress();
        }

        /// <summary>
        /// Populates the base WeaponClass-to-Sprite dictionary from serialized Inspector lists.
        /// </summary>
        private void InitializeSpecialAbilityIcons()
        {
            _specialAbilityDict.Clear();

            if (_iconList.Count != _weaponClass.Count)
            {
                Debug.LogError("Count of both lists are not the same value!", this);
                return;
            }

            for (int i = 0; i < _iconList.Count; i++)
            {
                _specialAbilityDict[_weaponClass[i]] = _iconList[i];
            }
        }

        /// <summary>
        /// Resolves the active affliction type on a weapon configuration, defaulting to None.
        /// </summary>
        /// <param name="weaponConfig">Weapon configuration to inspect.</param>
        private AfflictionType GetActiveAfflictionType(WeaponConfig weaponConfig)
        {
            if (weaponConfig == null || weaponConfig.Afflictions == null || weaponConfig.Afflictions.Count == 0)
            {
                return AfflictionType.None;
            }

            AfflictionConfig activeAffliction = weaponConfig.Afflictions[0];
            return activeAffliction != null ? activeAffliction.Type : AfflictionType.None;
        }

        /// <summary>
        /// Returns the affliction-specific sprite when configured, falling back to the base weapon icon.
        /// </summary>
        /// <param name="weaponConfig">Weapon configuration whose icon should be resolved.</param>
        private Sprite GetSpecialAbilityIcon(WeaponConfig weaponConfig)
        {
            if (weaponConfig == null)
            {
                return null;
            }

            WeaponClass weaponClass = weaponConfig.WeaponClass;
            AfflictionType activeAffliction = GetActiveAfflictionType(weaponConfig);

            if (activeAffliction != AfflictionType.None)
            {
                for (int i = 0; i < _afflictionIconList.Count; i++)
                {
                    AfflictionWeaponIconMapping mapping = _afflictionIconList[i];
                    if (mapping.WeaponClass == weaponClass && mapping.AfflictionType == activeAffliction && mapping.Icon != null)
                    {
                        return mapping.Icon;
                    }
                }
            }

            if (_specialAbilityDict.TryGetValue(weaponClass, out Sprite sprite))
            {
                return sprite;
            }

            Debug.LogWarning($"No icon found for weapon class: {weaponClass}", this);
            return null;
        }

        /// <summary>
        /// Refreshes the sprites on both HUD ability buttons to match their active weapon afflictions.
        /// </summary>
        private void RefreshAllSlotIcons()
        {
            if (_firstWeaponConfig != null && _firstButtonSprite != null)
            {
                _firstButtonSprite.sprite = GetSpecialAbilityIcon(_firstWeaponConfig);
            }

            if (_secondWeaponConfig != null && _secondButtonSprite != null)
            {
                _secondButtonSprite.sprite = GetSpecialAbilityIcon(_secondWeaponConfig);
            }
        }

        /// <summary>
        /// Clears assigned weapon slot references, button bindings, sprites, and releases cached Addressables handles.
        /// </summary>
        private void ResetSlots()
        {
            if (_firstWeaponConfig != null)
            {
                _firstWeaponConfig.OnAfflictionsChanged -= RefreshAllSlotIcons;
                _firstWeaponConfig = null;
            }

            if (_secondWeaponConfig != null)
            {
                _secondWeaponConfig.OnAfflictionsChanged -= RefreshAllSlotIcons;
                _secondWeaponConfig = null;
            }

            ClearSlotButton(_firstButton, _firstButtonSprite);
            ClearSlotButton(_secondButton, _secondButtonSprite);

            _overwriteIndex = 0;
            ReleaseLoadedHandlesAddress();
        }

        /// <summary>
        /// Removes click listeners, clears icon sprite, and nulls weapon config on a HUD slot button.
        /// </summary>
        /// <param name="button">Target slot button.</param>
        /// <param name="iconImage">Icon Image inside the slot button.</param>
        private void ClearSlotButton(Button button, Image iconImage)
        {
            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                if (button.TryGetComponent(out SpecialAbilityInteractable interactable))
                {
                    interactable.InitializeWeaponConfig(null);
                }
            }

            if (iconImage != null)
            {
                iconImage.sprite = null;
            }
        }

        /// <summary>
        /// Releases all cached WeaponConfig Addressables handles and invalidates in-flight loads.
        /// </summary>
        private void ReleaseLoadedHandlesAddress()
        {
            _loadGeneration++;

            for (int handleIndex = 0; handleIndex < _loadedHandlesList.Count; handleIndex++)
            {
                AsyncOperationHandle<WeaponConfig> handle = _loadedHandlesList[handleIndex];
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
            }

            _loadedHandlesList.Clear();
            _loadedKeys.Clear();
        }

        /// <summary>
        /// Assigns a chosen weapon configuration to an available or next-overwrite Special Ability HUD slot.
        /// </summary>
        /// <param name="weaponConfig">Chosen weapon configuration.</param>
        private void PrepareSpecialAbility(WeaponConfig weaponConfig)
        {
            if (weaponConfig == null)
            {
                return;
            }

            if (weaponConfig == _firstWeaponConfig || weaponConfig == _secondWeaponConfig)
            {
                RefreshAllSlotIcons();
                return;
            }

            if (_firstWeaponConfig == null && _firstButton != null)
            {
                AssignButton(_firstButton, _firstButtonSprite, ref _firstWeaponConfig, weaponConfig);
            }
            else if (_secondWeaponConfig == null && _secondButton != null)
            {
                AssignButton(_secondButton, _secondButtonSprite, ref _secondWeaponConfig, weaponConfig);
            }
            else if (_overwriteIndex == 0 && _firstButton != null)
            {
                AssignButton(_firstButton, _firstButtonSprite, ref _firstWeaponConfig, weaponConfig);
                _overwriteIndex = 1;
            }
            else if (_secondButton != null)
            {
                AssignButton(_secondButton, _secondButtonSprite, ref _secondWeaponConfig, weaponConfig);
                _overwriteIndex = 0;
            }
        }

        /// <summary>
        /// Loads a WeaponConfig from Addressables by key and binds it to a Special Ability HUD slot.
        /// </summary>
        /// <param name="specialKey">Addressables key or label for the WeaponConfig.</param>
        private void PrepareSpecialAbility(string specialKey)
        {
            if (string.IsNullOrEmpty(specialKey) || _loadedKeys.Contains(specialKey))
            {
                return;
            }

            _loadedKeys.Add(specialKey);
            LoadSpecialAbilityAsyncAddress(specialKey, _loadGeneration).Forget();
        }

        /// <summary>
        /// Asynchronously loads a WeaponConfig from Addressables with restart-safe generation guarding.
        /// </summary>
        /// <param name="specialKey">Addressables key or label for the WeaponConfig.</param>
        /// <param name="generation">Load generation token used to discard stale completions after reset.</param>
        private async UniTask LoadSpecialAbilityAsyncAddress(string specialKey, int generation)
        {
            AsyncOperationHandle<WeaponConfig> handle = Addressables.LoadAssetAsync<WeaponConfig>(specialKey);

            try
            {
                WeaponConfig loadedConfig = await handle.ToUniTask(cancellationToken: this.GetCancellationTokenOnDestroy());

                if (generation != _loadGeneration)
                {
                    if (handle.IsValid())
                    {
                        Addressables.Release(handle);
                    }
                    return;
                }

                if (handle.Status == AsyncOperationStatus.Succeeded && loadedConfig != null)
                {
                    _loadedHandlesList.Add(handle);
                    PrepareSpecialAbility(loadedConfig);
                }
                else
                {
                    _loadedKeys.Remove(specialKey);
                    if (handle.IsValid())
                    {
                        Addressables.Release(handle);
                    }
                    Debug.LogError($"Failed to load WeaponConfig with key '{specialKey}'.", this);
                }
            }
            catch (OperationCanceledException)
            {
                _loadedKeys.Remove(specialKey);
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
            }
            catch (Exception exception)
            {
                _loadedKeys.Remove(specialKey);
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
                Debug.LogException(exception, this);
            }
        }

        /// <summary>
        /// Binds a button, its interactable component, affliction listener, and HUD icon to a weapon slot.
        /// </summary>
        /// <param name="button">Target HUD button.</param>
        /// <param name="iconImage">Icon Image component inside the button.</param>
        /// <param name="slotWeaponConfig">Backing slot field to update and track.</param>
        /// <param name="weaponConfig">New weapon configuration to bind.</param>
        private void AssignButton(Button button, Image iconImage, ref WeaponConfig slotWeaponConfig, WeaponConfig weaponConfig)
        {
            if (button == null || weaponConfig == null)
            {
                return;
            }

            if (slotWeaponConfig != null)
            {
                slotWeaponConfig.OnAfflictionsChanged -= RefreshAllSlotIcons;
            }

            slotWeaponConfig = weaponConfig;
            slotWeaponConfig.OnAfflictionsChanged -= RefreshAllSlotIcons;
            slotWeaponConfig.OnAfflictionsChanged += RefreshAllSlotIcons;

            if (!button.TryGetComponent(out SpecialAbilityInteractable interactable))
            {
                interactable = button.gameObject.AddComponent<SpecialAbilityInteractable>();
            }

            interactable.InitializeWeaponConfig(weaponConfig);

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(interactable.UseSpecialAbility);

            if (iconImage != null)
            {
                iconImage.sprite = GetSpecialAbilityIcon(weaponConfig);
            }
        }

        /// <summary>
        /// Hides and disables interaction on the Special Ability HUD panel.
        /// </summary>
        public void TurnOffCanvasGroup()
        {
            if (_canvasGroup == null)
            {
                return;
            }

            _canvasGroup.alpha = 0f;
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;
        }

        /// <summary>
        /// Shows and enables interaction on the Special Ability HUD panel.
        /// </summary>
        public void TurnOnCanvasGroup()
        {
            if (_canvasGroup == null)
            {
                return;
            }

            _canvasGroup.alpha = 1f;
            _canvasGroup.blocksRaycasts = true;
            _canvasGroup.interactable = true;
        }
    }
}
