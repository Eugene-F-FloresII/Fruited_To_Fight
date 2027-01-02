using Data;
using Shared.Events;
using UnityEngine;

namespace Controllers
{
    /// <summary>
    /// Universal base controller for bosses supporting half-health enrage visuals/speed boosts
    /// and boss death events on top of EnemyController's deferred death animation lifecycle.
    /// </summary>
    public class BossController : EnemyController
    {
        protected static readonly int EnrageTriggerHash = Animator.StringToHash("Enrage");

        [Header("Boss References")]
        [SerializeField] private GameObject _enrageAuraObject;
        [SerializeField] private Collider2D _bossCollider;

        protected EnemyBossConfig BossConfig;
        protected bool IsEnraged;

        /// <summary>
        /// Caches optional collider reference.
        /// </summary>
        protected override void OnBossAwake()
        {
            if (_bossCollider == null)
            {
                _bossCollider = GetComponent<Collider2D>();
            }
        }

        /// <summary>
        /// Resets boss-specific lifecycle flags, collider, tint, enrage aura, and config reference.
        /// </summary>
        protected override void OnBossEnable()
        {
            IsEnraged = false;

            if (_bossCollider != null)
            {
                _bossCollider.enabled = true;
            }

            if (_enrageAuraObject != null)
            {
                _enrageAuraObject.SetActive(false);
            }

            if (_enemyVisuals != null)
            {
                _enemyVisuals.ResetTintColor();
            }

            if (BossConfig == null && _enemyStats != null)
            {
                BossConfig = _enemyStats.Config as EnemyBossConfig;
            }
        }

        /// <summary>
        /// Scales base move speed by the configured enrage multiplier while enraged.
        /// </summary>
        protected override float GetEffectiveMoveSpeed()
        {
            float baseSpeed = base.GetEffectiveMoveSpeed();
            if (IsEnraged && BossConfig != null)
            {
                return baseSpeed * BossConfig.EnrageMoveSpeedMultiplier;
            }

            return baseSpeed;
        }

        /// <summary>
        /// Disables boss collision, clears enrage visuals/tint, and notifies boss death listeners
        /// before EnemyController triggers the Death animation.
        /// </summary>
        protected override void OnBeforeDeathAnimation()
        {
            if (_bossCollider != null)
            {
                _bossCollider.enabled = false;
            }

            if (_enrageAuraObject != null)
            {
                _enrageAuraObject.SetActive(false);
            }

            if (_enemyVisuals != null)
            {
                _enemyVisuals.ResetTintColor();
            }

            Events_Boss.OnBossDiedEvent?.Invoke(this, BossConfig);
        }

        /// <summary>
        /// Activates universal enraged state: turns on aura, applies tint, and raises boss enrage event.
        /// </summary>
        protected virtual void TriggerEnragePhase()
        {
            if (IsEnraged || IsDying)
            {
                return;
            }

            IsEnraged = true;

            if (_enrageAuraObject != null)
            {
                _enrageAuraObject.SetActive(true);
            }

            if (_enemyVisuals != null && BossConfig != null)
            {
                _enemyVisuals.SetTintColor(BossConfig.EnrageTintColor);
            }

            Events_Boss.OnBossEnragedEvent?.Invoke(this, BossConfig);
        }

        /// <summary>
        /// Assigns the boss configuration ScriptableObject immediately after spawning.
        /// </summary>
        public virtual void ApplyBossConfig(EnemyBossConfig bossConfig)
        {
            BossConfig = bossConfig;
        }

#if UNITY_EDITOR
        /// <summary>
        /// Wires boss-specific child references inside Editor builder scripts.
        /// </summary>
        public void EditorSetupBossReferences(GameObject enrageAuraObject, Collider2D bossCollider)
        {
            _enrageAuraObject = enrageAuraObject;
            _bossCollider = bossCollider;
        }
#endif
    }
}
