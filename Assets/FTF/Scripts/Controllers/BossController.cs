using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Data;
using Shared.Events;
using UnityEngine;

namespace Controllers
{
    /// <summary>
    /// Universal base controller for bosses supporting deferred death animations,
    /// half-health enrage visuals/speed boosts, and knockback protection during boss actions.
    /// </summary>
    public class BossController : EnemyController
    {
        protected static readonly int DeathTriggerHash = Animator.StringToHash("Death");
        protected static readonly int EnrageTriggerHash = Animator.StringToHash("Enrage");

        protected override bool CanBeKnockedBack => !IsDying;
        protected override bool CanBeFrozen => !IsDying;

        [Header("Boss References")]
        [SerializeField] private GameObject _enrageAuraObject;
        [SerializeField] private Collider2D _bossCollider;
        [SerializeField] private float _deathFallbackDelay = 1.1f;

        protected EnemyBossConfig BossConfig;
        protected bool IsEnraged;
        protected bool IsDying;
        protected bool HasDeathAnimation;

        private CancellationTokenSource _deathFallbackCts;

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
        /// Resets universal boss lifecycle flags, collider, tint, enrage aura, and deferred death state.
        /// </summary>
        protected override void OnBossEnable()
        {
            IsEnraged = false;
            IsDying = false;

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

            HasDeathAnimation = _enemyVisuals != null && _enemyVisuals.HasAnimatorParameter(DeathTriggerHash);
            if (_enemyHealth != null)
            {
                _enemyHealth.DeferDeactivationOnDeath = HasDeathAnimation;
            }

            if (BossConfig == null && _enemyStats != null)
            {
                BossConfig = _enemyStats.Config as EnemyBossConfig;
            }
        }

        /// <summary>
        /// Cancels any pending death fallback task when the boss is disabled.
        /// </summary>
        protected override void OnBossDisable()
        {
            CancelDeathFallback();
        }

        /// <summary>
        /// Cancels pending tasks on destruction.
        /// </summary>
        protected override void OnDestroy()
        {
            CancelDeathFallback();
            base.OnDestroy();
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
        /// Handles boss death: disables combat collision, plays Death clip if present,
        /// notifies listeners, and defers deactivation until completion (or timeout fallback).
        /// </summary>
        protected override void HandleDeath()
        {
            if (IsDying)
            {
                return;
            }

            IsDying = true;
            base.HandleDeath();

            if (_bossCollider != null)
            {
                _bossCollider.enabled = false;
            }

            ResetVelocity();
            SetAnimationSpeed(1f);

            if (_enrageAuraObject != null)
            {
                _enrageAuraObject.SetActive(false);
            }

            if (_enemyVisuals != null)
            {
                _enemyVisuals.ResetTintColor();
            }

            Events_Boss.OnBossDiedEvent?.Invoke(this, BossConfig);

            if (HasDeathAnimation && _enemyVisuals != null)
            {
                _enemyVisuals.SetTrigger(DeathTriggerHash);
                StartDeathFallback();
            }
            else if (_enemyHealth != null && _enemyHealth.DeferDeactivationOnDeath)
            {
                _enemyHealth.FinalizeDeactivation();
            }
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
        /// Starts a safety delay that finalizes deactivation if the Death Animation Event never fires.
        /// </summary>
        private void StartDeathFallback()
        {
            CancelDeathFallback();
            _deathFallbackCts = new CancellationTokenSource();
            DeathFallbackAsync(_deathFallbackCts.Token).Forget();
        }

        /// <summary>
        /// Waits for the fallback timeout before forcing boss deactivation.
        /// </summary>
        private async UniTask DeathFallbackAsync(CancellationToken token)
        {
            try
            {
                await UniTask.Delay(TimeSpan.FromSeconds(_deathFallbackDelay), cancellationToken: token);
                if (this != null && gameObject.activeSelf && _enemyHealth != null)
                {
                    _enemyHealth.FinalizeDeactivation();
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        /// <summary>
        /// Cancels and disposes the active death fallback token source.
        /// </summary>
        private void CancelDeathFallback()
        {
            if (_deathFallbackCts != null)
            {
                _deathFallbackCts.Cancel();
                _deathFallbackCts.Dispose();
                _deathFallbackCts = null;
            }
        }

        /// <summary>
        /// Assigns the boss configuration ScriptableObject immediately after spawning.
        /// </summary>
        public virtual void ApplyBossConfig(EnemyBossConfig bossConfig)
        {
            BossConfig = bossConfig;
        }

        /// <summary>
        /// Animation Event callback invoked on the final frame of the Death clip.
        /// </summary>
        public void OnDeathAnimationCompleteEvent()
        {
            CancelDeathFallback();
            if (_enemyHealth != null)
            {
                _enemyHealth.FinalizeDeactivation();
            }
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
