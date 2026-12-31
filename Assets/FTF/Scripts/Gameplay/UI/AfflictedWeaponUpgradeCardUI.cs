using System;
using System.Collections.Generic;
using Data;
using Shared.Enums;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gameplay.UI
{
    /// <summary>
    /// Maps an affliction type to the icon and title displayed on a weapon upgrade card.
    /// </summary>
    [Serializable]
    public struct AfflictedWeaponCardVisual
    {
        public AfflictionType AfflictionType;
        public Sprite IconSprite;
        public Texture IconTexture;
        public string TitleText;
    }

    /// <summary>
    /// Updates a weapon upgrade card's icon and title automatically when the weapon gains or resets an affliction.
    /// </summary>
    public class AfflictedWeaponUpgradeCardUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private WeaponConfig _weaponConfig;
        [SerializeField] private Image _iconImage;
        [SerializeField] private RawImage _iconRawImage;
        [SerializeField] private TMP_Text _titleText;

        [Header("Visual Mappings")]
        [SerializeField] private List<AfflictedWeaponCardVisual> _visualsList = new List<AfflictedWeaponCardVisual>();

        /// <summary>
        /// Subscribes to weapon affliction changes and immediately syncs card visuals.
        /// </summary>
        private void OnEnable()
        {
            if (_weaponConfig != null)
            {
                _weaponConfig.OnAfflictionsChanged += RefreshVisuals;
            }

            RefreshVisuals();
        }

        /// <summary>
        /// Unsubscribes from weapon affliction changes when disabled or destroyed.
        /// </summary>
        private void OnDisable()
        {
            if (_weaponConfig != null)
            {
                _weaponConfig.OnAfflictionsChanged -= RefreshVisuals;
            }
        }

        /// <summary>
        /// Resolves the active affliction on the configured weapon, defaulting to None.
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
        /// Finds the visual mapping matching the requested affliction, falling back to None if available.
        /// </summary>
        /// <param name="afflictionType">Affliction type to resolve.</param>
        /// <param name="matchedVisual">Resolved visual mapping.</param>
        private bool TryFindVisual(AfflictionType afflictionType, out AfflictedWeaponCardVisual matchedVisual)
        {
            bool hasFallback = false;
            AfflictedWeaponCardVisual fallbackVisual = default;

            for (int i = 0; i < _visualsList.Count; i++)
            {
                AfflictedWeaponCardVisual entry = _visualsList[i];
                if (entry.AfflictionType == afflictionType)
                {
                    matchedVisual = entry;
                    return true;
                }

                if (entry.AfflictionType == AfflictionType.None)
                {
                    fallbackVisual = entry;
                    hasFallback = true;
                }
            }

            matchedVisual = fallbackVisual;
            return hasFallback;
        }

        /// <summary>
        /// Applies the matching affliction icon and title text to the card UI elements.
        /// </summary>
        public void RefreshVisuals()
        {
            AfflictionType activeAffliction = GetActiveAfflictionType();
            if (!TryFindVisual(activeAffliction, out AfflictedWeaponCardVisual visual))
            {
                return;
            }

            if (_iconImage != null && visual.IconSprite != null)
            {
                _iconImage.sprite = visual.IconSprite;
            }

            if (_iconRawImage != null && visual.IconTexture != null)
            {
                _iconRawImage.texture = visual.IconTexture;
            }

            if (_titleText != null && !string.IsNullOrEmpty(visual.TitleText))
            {
                _titleText.text = visual.TitleText;
            }
        }
    }
}
