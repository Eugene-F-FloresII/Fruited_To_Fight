using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Data
{
    [CreateAssetMenu(menuName = "Data/Create Enemy Boss Configuration", fileName = "EnemyBoss")]
    public class EnemyBossConfig : EnemyConfig
    {
        [Header("Boss Details")]
        public string BossName;
        public int BossLevel = 1;

        [Header("Boss Phase Thresholds")]
        public float EnrageHealthPercent = 0.5f;
        public float NearDeathHealthPercent = 0.25f;
        public float EnrageMoveSpeedMultiplier = 1.35f;
        public float EnrageAttackCooldownMultiplier = 0.7f;
        public Color EnrageTintColor = new Color(1f, 0.85f, 0.78f, 1f);
        public AudioClip EnrageSFX;

        [Header("Ground Slam Attack")]
        public float SlamTriggerRange = 3.2f;
        public float SlamHitRadius = 3.8f;
        public float SlamDamage = 35f;
        public float SlamCooldown = 3.0f;
        public float SlamShakeForce = 1.6f;
        public AudioClip SlamSFX;
        public float SlamSFXVolume = 0.85f;

        [Header("Near-Death Exploding Apples")]
        public AssetReferenceGameObject ExplodingApplePrefab;
        public float HazardPulseDuration = 0.6f;
        public float HazardExplosionRadius = 2.2f;
        public float HazardDamage = 25f;
        public float HazardShakeForce = 0.9f;
        public float HazardNextSpawnDelay = 0.15f;
        public AudioClip RootSFX;
        public AudioClip HazardExplodeSFX;
        public AudioClip HazardWarningSFX;
        public float HazardWarningSFXVolume = 0.45f;
        public Color HazardWarningRingColor = new Color(1f, 0.16f, 0.22f, 0.92f);
        public Color HazardWarningFillColor = new Color(1f, 0.18f, 0.22f, 0.38f);
        public Color HazardWarningFlashColor = new Color(1f, 0.95f, 0.46f, 0.95f);
    }
}
