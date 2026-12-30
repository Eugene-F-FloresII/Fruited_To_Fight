using UnityEngine;

namespace Gameplay.Weapons
{
    /// <summary>
    /// Clears a serialized TrailRenderer when a pooled projectile or affliction trail is enabled or disabled.
    /// </summary>
    public class WeaponTrailResetterOP : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TrailRenderer _trailRenderer;

        /// <summary>
        /// Clears any leftover trail geometry when the pooled trail activates at a new spawn position.
        /// </summary>
        private void OnEnable()
        {
            ClearTrailOP();
        }

        /// <summary>
        /// Clears trail geometry when the pooled trail deactivates and returns to the pool.
        /// </summary>
        private void OnDisable()
        {
            ClearTrailOP();
        }

        /// <summary>
        /// Immediately clears all cached positions from the assigned TrailRenderer.
        /// </summary>
        public void ClearTrailOP()
        {
            if (_trailRenderer == null)
            {
                return;
            }

            _trailRenderer.Clear();
        }
    }
}
