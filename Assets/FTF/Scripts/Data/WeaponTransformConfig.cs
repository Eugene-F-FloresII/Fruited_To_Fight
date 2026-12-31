using Shared.Enums;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Data
{
    /// <summary>
    /// Data-driven configuration for mid-run elemental weapon transformation showcases.
    /// </summary>
    [CreateAssetMenu(menuName = "Data/Create Weapon Transform Config", fileName = "WeaponTransformConfig")]
    public class WeaponTransformConfig : ScriptableObject
    {
        [Header("Matching Key")]
        public WeaponClass WeaponClass;
        public AfflictionType AfflictionType;

        [Header("Addressables Visuals")]
        public AssetReferenceT<RuntimeAnimatorController> TransformAnimatorRef;
        public AssetReferenceT<RuntimeAnimatorController> ShockwaveAnimatorRef;
        public AssetReferenceT<Material> ShockwaveMaterialRef;

        [Header("Styling & Timing")]
        public Color ShockwaveTintColor = Color.white;
        public string RevealTitle = "FIRE HAWK!";
        public Color RevealTitleColor = new Color(1f, 0.9137f, 0.2863f, 1f);
        public Color ScreenFlashColor = new Color(1f, 0.949f, 0.698f, 1f);
        [Tooltip("Animator speed multiplier: 1.0 = authored ~5.55s cinematic pacing, 0.5 = 2x slower, 2.0 = 2x faster.")]
        [Range(0.25f, 2f)]
        public float PlaybackSpeed = 1f;
        [Min(0.1f)]
        public float RevealHoldSeconds = 1f;
        [Min(1f)]
        public float ExitZoomScale = 1.65f;
        [Min(0.1f)]
        public float ExitFadeDuration = 0.45f;

        [Header("Audio")]
        public AudioClip ShatterSfx;
        public AudioClip ChargeSfx;
        public AudioClip ImpactBlastSfx;
        public AudioClip RevealSfx;
    }
}
