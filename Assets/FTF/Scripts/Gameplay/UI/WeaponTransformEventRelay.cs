using System;
using UnityEngine;

namespace Gameplay.UI
{
    /// <summary>
    /// Relays Unity Animation Events from the weapon transformation Animator via instance C# events.
    /// </summary>
    public class WeaponTransformEventRelay : MonoBehaviour
    {
        public event Action OnFractureStartEvent;
        public event Action OnShatterBurstEvent;
        public event Action OnShardsFloatEvent;
        public event Action OnChargeStartEvent;
        public event Action OnVacuumHitstopEvent;
        public event Action OnImpactFrame1Event;
        public event Action OnImpactFrame2Event;
        public event Action OnShockwaveBlastEvent;
        public event Action OnRevealBannerEvent;
        public event Action OnTransformCompleteEvent;

        /// <summary>
        /// Fired when the weapon first begins fracturing (F1).
        /// </summary>
        public void OnFractureStart()
        {
            OnFractureStartEvent?.Invoke();
        }

        /// <summary>
        /// Fired when the weapon shatters into floating shards (F3).
        /// </summary>
        public void OnShatterBurst()
        {
            OnShatterBurstEvent?.Invoke();
        }

        /// <summary>
        /// Fired when broken shards suspend and float in zero-G before elemental wisps arrive (F4).
        /// </summary>
        public void OnShardsFloat()
        {
            OnShardsFloatEvent?.Invoke();
        }

        /// <summary>
        /// Fired when elemental wisps begin spiraling inward (F5).
        /// </summary>
        public void OnChargeStart()
        {
            OnChargeStartEvent?.Invoke();
        }

        /// <summary>
        /// Fired during the pre-impact vacuum hitstop beat (F8).
        /// </summary>
        public void OnVacuumHitstop()
        {
            OnVacuumHitstopEvent?.Invoke();
        }

        /// <summary>
        /// Fired on the first monochrome anime impact frame (F10*).
        /// </summary>
        public void OnImpactFrame1()
        {
            OnImpactFrame1Event?.Invoke();
        }

        /// <summary>
        /// Fired on the second monochrome anime impact frame (F11*).
        /// </summary>
        public void OnImpactFrame2()
        {
            OnImpactFrame2Event?.Invoke();
        }

        /// <summary>
        /// Fired on the elemental impact blast frame (F15*).
        /// </summary>
        public void OnShockwaveBlast()
        {
            OnShockwaveBlastEvent?.Invoke();
        }

        /// <summary>
        /// Fired when the reveal title banner pops in (F19).
        /// </summary>
        public void OnRevealBanner()
        {
            OnRevealBannerEvent?.Invoke();
        }

        /// <summary>
        /// Fired at the end of the transformation clip.
        /// </summary>
        public void OnTransformComplete()
        {
            OnTransformCompleteEvent?.Invoke();
        }
    }
}
