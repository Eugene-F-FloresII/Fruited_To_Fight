using System;
using UnityEngine;

namespace Gameplay.Weapons
{
    /// <summary>
    /// Relays Animation Events from a Tomahawk Special projectile Animator via instance C# events.
    /// </summary>
    public class TomahawkSpecialEventRelay : MonoBehaviour
    {
        public event Action OnApexPulseImpactEvent;
        public event Action OnDismissCompleteEvent;

        /// <summary>
        /// Fired on the peak pulse frame (F1*) of ApexPulse.
        /// </summary>
        public void OnApexPulseImpact()
        {
            OnApexPulseImpactEvent?.Invoke();
        }

        /// <summary>
        /// Fired near the end of the Dismiss shatter-recall clip.
        /// </summary>
        public void OnDismissComplete()
        {
            OnDismissCompleteEvent?.Invoke();
        }
    }
}
