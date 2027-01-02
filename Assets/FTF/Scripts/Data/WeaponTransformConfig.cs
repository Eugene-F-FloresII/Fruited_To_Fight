using System;
using System.Collections.Generic;
using Shared.Enums;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Data
{
    /// <summary>
    /// Defines a single optional intro VFX strike (such as Thunder Hawk's 5-strike storm intro) played alongside PlayTransform.
    /// </summary>
    [Serializable]
    public class IntroStrikeBeat
    {
        [Min(0f)]
        public float DelaySeconds;
        public float OffsetX;
        public float OffsetY = 68f;
        [Min(0f)]
        public float ShakeStrength = 8f;
        [Range(0f, 1f)]
        public float FlashAlpha = 0.22f;
        public bool PlayShatterSfx;
    }

    /// <summary>
    /// Data-driven configuration for mid-run elemental weapon transformation showcases.
    /// </summary>
    [CreateAssetMenu(menuName = "Data/Create Weapon Transform Config", fileName = "WeaponTransformConfig")]
    public class WeaponTransformConfig : ScriptableObject
    {
        [Header("Matching Key")]
        public WeaponClass WeaponClass;
        public AfflictionType AfflictionType;
        [Tooltip("Optional non-elemental lookup key (e.g., DeathHawk) when AfflictionType is None.")]
        public string ShowcaseId;

        [Header("Addressables Visuals")]
        public AssetReferenceT<RuntimeAnimatorController> TransformAnimatorRef;
        public AssetReferenceT<RuntimeAnimatorController> ShockwaveAnimatorRef;
        public AssetReferenceT<Material> ShockwaveMaterialRef;
        public AssetReferenceT<RuntimeAnimatorController> IntroBoltAnimatorRef;

        [Header("Full-Screen Modular Layers (Optional)")]
        public AssetReferenceT<RuntimeAnimatorController> FloorStripAnimatorRef;
        public bool UseInvertedTopCanopy;
        public Color FloorSkirtColor = new Color(1f, 0.9137f, 0.2863f, 1f);
        public Color CanopySkirtColor = new Color(0.0941f, 0.0784f, 0.1451f, 1f);
        public AssetReferenceT<RuntimeAnimatorController> SwarmWispAnimatorRef;
        public bool WispsRiseFromFloor = true;
        public bool FullScreenSpanBolts;
        public bool EnableExecutionerScytheAct;
        public AssetReferenceT<RuntimeAnimatorController> ScytheAnimatorRef;
        public AssetReferenceT<RuntimeAnimatorController> CleaveSlashAnimatorRef;
        public AssetReferenceT<RuntimeAnimatorController> ScytheShardAnimatorRef;

        [Header("Intro Lightning Strikes (Optional)")]
        public List<IntroStrikeBeat> IntroStrikeBeatsList = new List<IntroStrikeBeat>();

        [Header("Styling & Timing")]
        public Color ShockwaveTintColor = Color.white;
        public string RevealTitle = "FIRE HAWK!";
        public Color RevealTitleColor = new Color(1f, 0.9137f, 0.2863f, 1f);
        public string RevealSubtitle = string.Empty;
        public Color RevealSubtitleColor = new Color(1f, 0.9922f, 0.8745f, 1f);
        public Color ScreenFlashColor = new Color(1f, 0.949f, 0.698f, 1f);
        public Color ImpactColor2 = new Color(0.2392f, 0.2078f, 0.3098f, 1f);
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
