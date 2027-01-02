using System;
using Data;
using Data.Upgrades;
using Shared.Enums;
using UnityEngine;

namespace Shared.Events
{
    /// <summary>
    /// Static event bus for upgrade panel activations, selections, and weapon transformation showcases.
    /// </summary>
    public static class Events_Upgrades 
    {
        public static bool IsWeaponTransformShowcaseActive { get; private set; }

        public static Action<UpgradesCategoryType, bool> OnHoveredUpgrade { get; set; }
        public static Action<UpgradesWeaponSlot> OnActiveUpgradeWeaponSlotChanged { get; set; }
        public static Action<UpgradesWeaponSlot, UpgradesCategoryType> OnUpgradeDataChanged { get; set; }
        public static Action<WeaponConfig, bool> OnChosenWeapon { get; set; }
        public static event Action<WeaponConfig> OnWeaponStatsUpdated;
        public static Action OnActivateUpgradePanel { get; set; }
        public static Action OnActivateUpgradeAfflictionPanel { get; set; }
        public static Action OnRoundStarted { get; set; }

        public static event Func<WeaponConfig, UpgradeAfflictionData, bool> OnTryPlayWeaponTransformShowcase;
        public static event Func<WeaponClass, AfflictionType, bool> OnTryPlayWeaponTransformPreview;
        public static event Func<string, bool> OnTryPlayWeaponTransformPreviewById;

        /// <summary>
        /// Resets static showcase state and delegates when Domain Reload is disabled.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            IsWeaponTransformShowcaseActive = false;
            OnHoveredUpgrade = null;
            OnActiveUpgradeWeaponSlotChanged = null;
            OnUpgradeDataChanged = null;
            OnChosenWeapon = null;
            OnWeaponStatsUpdated = null;
            OnActivateUpgradePanel = null;
            OnActivateUpgradeAfflictionPanel = null;
            OnRoundStarted = null;
            OnTryPlayWeaponTransformShowcase = null;
            OnTryPlayWeaponTransformPreview = null;
            OnTryPlayWeaponTransformPreviewById = null;
        }

        /// <summary>
        /// Notifies listeners that a WeaponConfig's effective stats were recalculated or reset.
        /// </summary>
        /// <param name="weaponConfig">WeaponConfig whose stats changed.</param>
        public static void RaiseWeaponStatsUpdated(WeaponConfig weaponConfig)
        {
            OnWeaponStatsUpdated?.Invoke(weaponConfig);
        }

        /// <summary>
        /// Updates the global flag indicating whether a weapon transformation showcase is currently playing.
        /// </summary>
        /// <param name="isActive">True while a showcase owns pause state and blocks regular pause input.</param>
        public static void SetWeaponTransformShowcaseActive(bool isActive)
        {
            IsWeaponTransformShowcaseActive = isActive;
        }

        /// <summary>
        /// Notifies showcase listeners to play a transformation sequence if a matching config exists.
        /// </summary>
        /// <param name="weapon">Target weapon configuration receiving the affliction.</param>
        /// <param name="data">Selected affliction upgrade data.</param>
        public static bool TryPlayWeaponTransformShowcase(WeaponConfig weapon, UpgradeAfflictionData data)
        {
            if (OnTryPlayWeaponTransformShowcase == null)
            {
                return false;
            }

            bool handled = false;
            Delegate[] invocationList = OnTryPlayWeaponTransformShowcase.GetInvocationList();
            for (int handlerIndex = 0; handlerIndex < invocationList.Length; handlerIndex++)
            {
                if (invocationList[handlerIndex] is Func<WeaponConfig, UpgradeAfflictionData, bool> handler && handler(weapon, data))
                {
                    handled = true;
                }
            }

            return handled;
        }

        /// <summary>
        /// Notifies showcase listeners to preview a transformation sequence without mutating any WeaponConfig.
        /// </summary>
        /// <param name="weaponClass">Weapon class to preview.</param>
        /// <param name="afflictionType">Elemental affliction evolution to preview.</param>
        public static bool TryPlayWeaponTransformPreview(WeaponClass weaponClass, AfflictionType afflictionType)
        {
            if (OnTryPlayWeaponTransformPreview == null)
            {
                return false;
            }

            bool handled = false;
            Delegate[] invocationList = OnTryPlayWeaponTransformPreview.GetInvocationList();
            for (int handlerIndex = 0; handlerIndex < invocationList.Length; handlerIndex++)
            {
                if (invocationList[handlerIndex] is Func<WeaponClass, AfflictionType, bool> handler && handler(weaponClass, afflictionType))
                {
                    handled = true;
                }
            }

            return handled;
        }

        /// <summary>
        /// Notifies showcase listeners to preview a transformation sequence by its non-elemental ShowcaseId.
        /// </summary>
        /// <param name="showcaseId">Configured ShowcaseId key (e.g., ShowcaseIds.DeathHawk).</param>
        public static bool TryPlayWeaponTransformPreviewById(string showcaseId)
        {
            if (string.IsNullOrWhiteSpace(showcaseId) || OnTryPlayWeaponTransformPreviewById == null)
            {
                return false;
            }

            bool handled = false;
            Delegate[] invocationList = OnTryPlayWeaponTransformPreviewById.GetInvocationList();
            for (int handlerIndex = 0; handlerIndex < invocationList.Length; handlerIndex++)
            {
                if (invocationList[handlerIndex] is Func<string, bool> handler && handler(showcaseId))
                {
                    handled = true;
                }
            }

            return handled;
        }
    }
}
