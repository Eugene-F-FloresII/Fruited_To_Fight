using System.Collections.Generic;
using Shared.Enums;
using UnityEngine;

namespace Gameplay.Weapons
{
    /// <summary>
    /// Controls weapon affliction VFX objects, Animator layers, default trail visibility, and optional base aura material swapping.
    /// </summary>
    public class WeaponAffliction : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Animator _animator;

        [Header("Affliction GameObjects VFXs")]
        [Tooltip("Index 0: None, 1: Burn, 2: Ice, 3: Weakness")]
        [SerializeField] private List<GameObject> _weaponAfflictions;
        [SerializeField] private GameObject _defaultTrail;

        [Header("Sprite Aura Material")]
        [SerializeField] private SpriteRenderer _weaponSpriteRenderer;
        [SerializeField] private Material _baseAuraMaterial;
        [SerializeField] private Material _defaultSpriteMaterial;

        private AfflictionType _activeAffliction = AfflictionType.None;

        /// <summary>
        /// Swaps the weapon sprite material between the base aura material and default sprite material.
        /// </summary>
        /// <param name="afflictionType">Currently active affliction type.</param>
        private void ApplyAfflictionMaterial(AfflictionType afflictionType)
        {
            if (_weaponSpriteRenderer == null)
            {
                return;
            }

            Material targetMaterial = afflictionType == AfflictionType.None
                ? _baseAuraMaterial
                : _defaultSpriteMaterial;

            if (targetMaterial != null)
            {
                _weaponSpriteRenderer.sharedMaterial = targetMaterial;
            }
        }

        /// <summary>
        /// Sets the Animator layer weight for the specified affliction type.
        /// </summary>
        /// <param name="afflictionType">Affliction type whose layer weight should be updated.</param>
        /// <param name="weight">Target Animator layer weight.</param>
        private void SetLayerWeight(AfflictionType afflictionType, float weight)
        {
            if (_animator == null)
            {
                Debug.LogError($"[WeaponAffliction] Animator is null on {gameObject.name}", this);
                return;
            }

            string layerName = afflictionType switch
            {
                AfflictionType.None => "No Affliction",
                AfflictionType.Burn => "Fire Affliction",
                _ => null
            };

            if (layerName == null)
            {
                Debug.LogWarning($"[WeaponAffliction] No layer mapping for {afflictionType}", this);
                return;
            }

            if (layerName == "No Affliction")
            {
                return;
            }

            int layerIndex = _animator.GetLayerIndex(layerName);
            if (layerIndex > 0)
            {
                _animator.SetLayerWeight(layerIndex, weight);
            }
            else
            {
                Debug.LogError($"[WeaponAffliction] Layer '{layerName}' not found or is base layer (index: {layerIndex}) on {gameObject.name}", this);
            }
        }

        /// <summary>
        /// Resolves the VFX GameObject mapped to the specified affliction type.
        /// </summary>
        /// <param name="afflictionType">Affliction type to look up.</param>
        private GameObject GetAffliction(AfflictionType afflictionType)
        {
            if (_weaponAfflictions == null)
            {
                return null;
            }

            return afflictionType switch
            {
                AfflictionType.None => _weaponAfflictions.Count > 0 ? _weaponAfflictions[0] : null,
                AfflictionType.Burn => _weaponAfflictions.Count > 1 ? _weaponAfflictions[1] : null,
                AfflictionType.Ice => _weaponAfflictions.Count > 2 ? _weaponAfflictions[2] : null,
                AfflictionType.Weakness => _weaponAfflictions.Count > 3 ? _weaponAfflictions[3] : null,
                _ => null
            };
        }

        /// <summary>
        /// Enables or disables the VFX, trail, Animator layer, and aura material for an affliction type.
        /// </summary>
        /// <param name="afflictionType">Affliction type to toggle.</param>
        /// <param name="isActive">True to activate the affliction visual; false to disable it.</param>
        public void ToggleVisual(AfflictionType afflictionType, bool isActive)
        {
            if (isActive)
            {
                DisableAllVisuals();
                _activeAffliction = afflictionType;

                if (_defaultTrail != null)
                {
                    _defaultTrail.SetActive(afflictionType == AfflictionType.None);
                }

                GameObject afflictionObject = GetAffliction(afflictionType);
                if (afflictionObject != null)
                {
                    afflictionObject.SetActive(true);
                }

                ApplyAfflictionMaterial(afflictionType);
                SetLayerWeight(afflictionType, 1f);
            }
            else
            {
                GameObject afflictionObject = GetAffliction(afflictionType);
                if (afflictionObject != null)
                {
                    afflictionObject.SetActive(false);
                }

                SetLayerWeight(afflictionType, 0f);

                if (afflictionType == AfflictionType.None)
                {
                    if (_defaultTrail != null)
                    {
                        _defaultTrail.SetActive(false);
                    }
                }
                else if (afflictionType == _activeAffliction)
                {
                    _activeAffliction = AfflictionType.None;

                    if (_defaultTrail != null)
                    {
                        _defaultTrail.SetActive(true);
                    }

                    GameObject noneObject = GetAffliction(AfflictionType.None);
                    if (noneObject != null)
                    {
                        noneObject.SetActive(true);
                    }

                    ApplyAfflictionMaterial(AfflictionType.None);
                }
            }
        }

        /// <summary>
        /// Disables all affliction VFX GameObjects and resets non-base Animator layer weights to zero.
        /// </summary>
        public void DisableAllVisuals()
        {
            if (_weaponAfflictions != null)
            {
                foreach (GameObject visual in _weaponAfflictions)
                {
                    if (visual != null)
                    {
                        visual.SetActive(false);
                    }
                }
            }

            if (_animator != null)
            {
                for (int layerIndex = 1; layerIndex < _animator.layerCount; layerIndex++)
                {
                    _animator.SetLayerWeight(layerIndex, 0f);
                }
            }
        }
    }
}
