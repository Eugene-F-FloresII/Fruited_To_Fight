using Shared.Enums;

namespace Gameplay.Weapons
{
    /// <summary>
    /// Projectile weapon implementation for the thrown Tomahawk with automatic affliction visual syncing.
    /// </summary>
    public class Tomahawk : ProjectileWeapon
    {
        /// <summary>
        /// Updates projectile aura material, trail, motes, and Animator layer to match the active affliction.
        /// </summary>
        public override void RefreshAfflictionVisuals()
        {
            if (_weaponAffliction == null || _weaponConfig == null || _weaponConfig.Afflictions == null)
            {
                return;
            }

            AfflictionType currentAffliction = (_weaponConfig.Afflictions.Count > 0 && _weaponConfig.Afflictions[0] != null)
                ? _weaponConfig.Afflictions[0].Type
                : AfflictionType.None;

            _weaponAffliction.ToggleVisual(currentAffliction, true);
        }
    }
}
