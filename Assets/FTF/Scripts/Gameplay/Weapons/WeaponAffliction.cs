using System.Collections.Generic;
using Shared.Enums;
using UnityEngine;

namespace Gameplay.Weapons
{
    /// <summary>
    /// Controls weapon affliction VFX objects, Animator layers, and default trail visibility.
    /// </summary>
    public class WeaponAffliction : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Animator _animator;

        [Header("Affliction GameObjects VFXs")]
        [Tooltip("Index 0: None, 1: Burn, 2: Ice, 3: Weakness, 4: Lightning")]
        [SerializeField] private List<GameObject> _weaponAfflictions;
        [SerializeField] private GameObject _defaultTrail;

        private AfflictionType _activeAffliction = AfflictionType.None;
        private int _fireLayerIndex = -1;
        private int _lightningLayerIndex = -1;
        private bool _layerIndicesCached;

        /// <summary>
        /// Caches Animator layer indices once on initialization to avoid string lookups on pooled spawns.
        /// </summary>
        private void Awake()
        {
            EnsureLayerIndicesCached();
        }

        /// <summary>
        /// Lazily caches Animator layer indices so OnEnable calls on freshly instantiated clones never read -1.
        /// </summary>
        private void EnsureLayerIndicesCached()
        {
            if (_layerIndicesCached || _animator == null)
            {
                return;
            }

            _fireLayerIndex = _animator.GetLayerIndex("Fire Affliction");
            _lightningLayerIndex = _animator.GetLayerIndex("Lightning Affliction");
            _layerIndicesCached = true;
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

            if (afflictionType == AfflictionType.None)
            {
                return;
            }

            EnsureLayerIndicesCached();

            int layerIndex = afflictionType switch
            {
                AfflictionType.Burn => _fireLayerIndex,
                AfflictionType.Lightning => _lightningLayerIndex,
                _ => -2
            };

            if (layerIndex == -2)
            {
                return;
            }

            if (layerIndex > 0)
            {
                _animator.SetLayerWeight(layerIndex, weight);
            }
            else
            {
                Debug.LogError($"[WeaponAffliction] Layer for '{afflictionType}' not found or is base layer (index: {layerIndex}) on {gameObject.name}", this);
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
                AfflictionType.Lightning => _weaponAfflictions.Count > 4 ? _weaponAfflictions[4] : null,
                _ => null
            };
        }

        /// <summary>
        /// Enables or disables the VFX, trail, and Animator layer for an affliction type.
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
                }
            }
        }

        /// <summary>
        /// Disables all affliction VFX GameObjects, resets active affliction state and default trail, and zeroes non-base Animator layers.
        /// </summary>
        public void DisableAllVisuals()
        {
            _activeAffliction = AfflictionType.None;

            if (_defaultTrail != null)
            {
                _defaultTrail.SetActive(false);
            }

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
