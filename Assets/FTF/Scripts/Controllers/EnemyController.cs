using System;
using System.Threading;
using Collection.EnemyStateMachine;
using Collection.StateMachine;
using Cysharp.Threading.Tasks;
using Data;
using Gameplay.Enemies;
using Gameplay.Weapons;
using Obvious.Soap;
using Shared.Enums;
using Shared.Events;
using UnityEngine;

namespace Controllers
{
    [RequireComponent(typeof(EnemyHealth))]
    [RequireComponent(typeof(EnemyStats))]
    [RequireComponent(typeof(EnemyMovement))]
    [RequireComponent(typeof(EnemyVisuals))]
    [RequireComponent(typeof(EnemyAfflictionHandler))]
    public class EnemyController : MonoBehaviour
    {
        protected static readonly int DeathTriggerHash = Animator.StringToHash("Death");

        public float CurrentHealth => _enemyHealth != null ? _enemyHealth.CurrentHealth : 0f;
        public float MaxHealth => _enemyHealth != null ? _enemyHealth.MaxHealth : 0f;
        public bool IsDead => _enemyHealth != null && _enemyHealth.IsDead;
        protected bool IsFrozen => StateMachine != null && StateMachine.CurrentState == FrozenState;
        protected virtual bool CanBeKnockedBack => !IsDying;
        protected virtual bool CanBeFrozen => !IsDying;
        protected virtual bool IsInCustomBossState => false;

        public EnemyChaseState ChaseState { get; private set; }
        public EnemyKnockbackState KnockbackState { get; private set; }
        public EnemyFrozenState FrozenState { get; private set; }

        [Header("Enemy References")]
        [SerializeField] private IntVariable _activeEnemyCount;
        [SerializeField] private DefendingController _defendingController;
        [SerializeField] private Collider2D _enemyCollider;
        [SerializeField] private float _deathFallbackDelay = 1.1f;

        [Header("Components")]
        [SerializeField] protected EnemyHealth _enemyHealth;
        [SerializeField] protected EnemyStats _enemyStats;
        [SerializeField] protected EnemyMovement _enemyMovement;
        [SerializeField] protected EnemyVisuals _enemyVisuals;
        [SerializeField] protected EnemyAfflictionHandler _enemyAfflictionHandler;

        // State Machine
        protected StateMachine StateMachine;
        protected PlayerController TargetPlayer;
        protected bool IsDying;
        protected bool HasDeathAnimation;

        private bool _hasCachedDeathAnimation;
        private CancellationTokenSource _deathFallbackCts;

        /// <summary>
        /// Initializes state machine, caches optional collider, and initializes enemy components.
        /// </summary>
        private void Awake()
        {
            StateMachine = new StateMachine();
            ChaseState = new EnemyChaseState(this, StateMachine);
            KnockbackState = new EnemyKnockbackState(this, StateMachine);
            FrozenState = new EnemyFrozenState(this, StateMachine);

            if (_enemyStats != null)
            {
                _enemyStats.LoadEnemyConfigAsyncAddress().Forget();

                if (_enemyHealth != null)
                {
                    _enemyHealth.Initialize(_enemyStats);
                }

                if (_enemyVisuals != null)
                {
                    _enemyVisuals.Initialize(_enemyStats);
                }
            }

            if (_enemyCollider == null)
            {
                _enemyCollider = GetComponent<Collider2D>();
            }

            OnBossAwake();
        }

        /// <summary>
        /// Resets pooled enemy lifecycle state, health, collider, and death trigger when re-enabled.
        /// </summary>
        protected virtual void OnEnable()
        {
            IsDying = false;

            if (_enemyCollider != null)
            {
                _enemyCollider.enabled = true;
            }

            if (_enemyHealth != null)
            {
                _enemyHealth.OnHitEvent += HandleHit;
                _enemyHealth.OnDeathEvent += HandleDeath;
            }

            if (_activeEnemyCount != null) _activeEnemyCount.Value++;

            if (_enemyStats != null)
            {
                _enemyStats.ResetStatsFromConfig();
                if (_enemyHealth != null && (_enemyHealth.CurrentHealth <= 0f || _enemyHealth.IsDead))
                {
                    _enemyHealth.InitializeHealth(_enemyStats.MaxHealth);
                }
            }

            if (!_hasCachedDeathAnimation && _enemyVisuals != null)
            {
                HasDeathAnimation = _enemyVisuals.HasAnimatorParameter(DeathTriggerHash);
                _hasCachedDeathAnimation = true;
            }

            if (HasDeathAnimation && _enemyVisuals != null)
            {
                _enemyVisuals.ResetTrigger(DeathTriggerHash);
            }

            if (_enemyHealth != null)
            {
                _enemyHealth.DeferDeactivationOnDeath = HasDeathAnimation;
            }

            StateMachine.ChangeState(ChaseState);
            OnBossEnable();
        }

        /// <summary>
        /// Cancels pending death fallback, clears afflictions, unsubscribes events, and decrements active count.
        /// </summary>
        protected virtual void OnDisable()
        {
            CancelDeathFallback();
            OnBossDisable();

            if (_enemyAfflictionHandler != null)
            {
                _enemyAfflictionHandler.ClearAllAfflictions();
            }

            if (_enemyHealth != null)
            {
                _enemyHealth.OnHitEvent -= HandleHit;
                _enemyHealth.OnDeathEvent -= HandleDeath;
            }

            if (_activeEnemyCount != null) _activeEnemyCount.Value--;
        }

        /// <summary>
        /// Steps boss hooks and executes the enemy state machine while alive and outside custom boss states.
        /// </summary>
        private void FixedUpdate()
        {
            OnBossFixedUpdate();
            if (!IsInCustomBossState && !IsDying)
            {
                StateMachine.Execute();
            }
        }

        /// <summary>
        /// Cancels pending death fallback and ensures event unsubscription on destruction.
        /// </summary>
        protected virtual void OnDestroy()
        {
            CancelDeathFallback();

            if (_enemyHealth != null)
            {
                _enemyHealth.OnHitEvent -= HandleHit;
                _enemyHealth.OnDeathEvent -= HandleDeath;
            }
        }

        /// <summary>
        /// Extension hook called at the end of Awake for boss subclasses.
        /// </summary>
        protected virtual void OnBossAwake() { }

        /// <summary>
        /// Extension hook called at the end of OnEnable for boss subclasses.
        /// </summary>
        protected virtual void OnBossEnable() { }

        /// <summary>
        /// Extension hook called at the start of OnDisable for boss subclasses.
        /// </summary>
        protected virtual void OnBossDisable() { }

        /// <summary>
        /// Extension hook called during FixedUpdate for boss subclasses.
        /// </summary>
        protected virtual void OnBossFixedUpdate() { }

        /// <summary>
        /// Exits temporary states such as Frozen or Knockback back to ChaseState and restores playback speed.
        /// </summary>
        protected void EnsureChaseState()
        {
            if (StateMachine != null && StateMachine.CurrentState != ChaseState)
            {
                StateMachine.ChangeState(ChaseState);
            }

            SetAnimationSpeed(1f);
        }

        /// <summary>
        /// Returns the effective move speed used while chasing the player.
        /// </summary>
        protected virtual float GetEffectiveMoveSpeed()
        {
            return _enemyStats != null ? _enemyStats.CurrentSpeed : 0f;
        }

        /// <summary>
        /// Extension hook called after clearing afflictions/stopping movement and before triggering the Death clip.
        /// </summary>
        protected virtual void OnBeforeDeathAnimation() { }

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
        /// Waits for the fallback timeout before forcing enemy deactivation back to the pool.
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
        /// Clears active pooled affliction visuals, stops combat movement, plays Death clip if present,
        /// and defers deactivation until completion (or timeout fallback).
        /// </summary>
        protected virtual void HandleDeath()
        {
            if (IsDying)
            {
                return;
            }

            IsDying = true;

            if (_enemyAfflictionHandler != null)
            {
                _enemyAfflictionHandler.ClearAllAfflictions();
            }

            if (_enemyCollider != null)
            {
                _enemyCollider.enabled = false;
            }

            ResetVelocity();
            SetAnimationSpeed(1f);
            OnBeforeDeathAnimation();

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
        /// Plays hit visual flash and sound feedback when damaged.
        /// </summary>
        protected virtual void HandleHit()
        {
            if (_enemyVisuals != null)
            {
                _enemyVisuals.PlayHitEffectAndSound();
            }
        }

        /// <summary>
        /// Assigns the player target reference to this enemy and its movement component.
        /// </summary>
        public void InitializePlayer(PlayerController playerController)
        {
            TargetPlayer = playerController;
            if (_enemyMovement != null)
            {
                _enemyMovement.Initialize(playerController);
            }
        }

        /// <summary>
        /// Applies an affliction effect unless the enemy is already dead.
        /// </summary>
        public void ApplyAffliction(AfflictionConfig config)
        {
            if (IsDead)
            {
                return;
            }

            if (_enemyAfflictionHandler != null)
            {
                _enemyAfflictionHandler.ApplyAffliction(config, this);
            }
        }

        /// <summary>
        /// Enters FrozenState for the requested duration if the enemy allows freezing.
        /// </summary>
        public void Freeze(float duration)
        {
            if (!CanBeFrozen)
            {
                return;
            }

            FrozenState.SetParameters(duration);
            StateMachine.ChangeState(FrozenState);
        }

        /// <summary>
        /// Applies projectile damage and optional knockback.
        /// </summary>
        public void TakeDamage(float damage, ProjectileWeapon projectile)
        {
            if (projectile == null) return;

            if (CanBeKnockedBack)
            {
                Vector2 projectileDirection = projectile.transform.right;
                KnockbackState.SetParameters(projectileDirection * projectile.GetWeaponKnockback(), 0.3f);
                StateMachine.ChangeState(KnockbackState);
            }

            WeaponClass weaponClass = WeaponClass.None;
            AfflictionType afflictionType = AfflictionType.None;
            if (projectile.WeaponConfig != null)
            {
                weaponClass = projectile.WeaponConfig.WeaponClass;
                if (projectile.WeaponConfig.Afflictions != null && projectile.WeaponConfig.Afflictions.Count > 0)
                {
                    afflictionType = projectile.WeaponConfig.Afflictions[0].Type;
                }
            }

            if (_enemyHealth != null)
            {
                _enemyHealth.ApplyDamage(damage, DamageSourceInfo.FromWeapon(weaponClass, afflictionType));
            }
        }

        /// <summary>
        /// Applies directional damage and optional knockback using default source info.
        /// </summary>
        public void TakeDamage(float damage, Vector2 sourcePosition, float knockbackForce)
        {
            TakeDamage(damage, sourcePosition, knockbackForce, DamageSourceInfo.Default);
        }

        /// <summary>
        /// Applies directional damage and optional knockback with explicit source metadata.
        /// </summary>
        public void TakeDamage(float damage, Vector2 sourcePosition, float knockbackForce, DamageSourceInfo sourceInfo)
        {
            if (CanBeKnockedBack)
            {
                Vector2 knockbackDirection = ((Vector2)transform.position - sourcePosition).normalized;
                KnockbackState.SetParameters(knockbackDirection * knockbackForce, 0.3f);
                StateMachine.ChangeState(KnockbackState);
            }

            if (_enemyHealth != null)
            {
                _enemyHealth.ApplyDamage(damage, sourceInfo);
            }
        }

        /// <summary>
        /// Applies raw damage using default source info.
        /// </summary>
        public void TakeDamage(float damage)
        {
            if (_enemyHealth != null)
            {
                _enemyHealth.ApplyDamage(damage, DamageSourceInfo.Default);
            }
        }

        /// <summary>
        /// Applies raw damage with explicit source metadata.
        /// </summary>
        public void TakeDamage(float damage, DamageSourceInfo sourceInfo)
        {
            if (_enemyHealth != null)
            {
                _enemyHealth.ApplyDamage(damage, sourceInfo);
            }
        }

        /// <summary>
        /// Returns this enemy's configured knockback force against the player.
        /// </summary>
        public float GetKnockBackForce()
        {
            return _enemyStats != null ? _enemyStats.CurrentKnockbackForce : 0f;
        }

        /// <summary>
        /// Returns the rounded contact damage dealt by this enemy.
        /// </summary>
        public int GotHitByEnemy()
        {
            return _enemyStats != null ? Mathf.RoundToInt(_enemyStats.CurrentDamage) : 0;
        }

        /// <summary>
        /// Applies scaled runtime stats and re-initializes health.
        /// </summary>
        public void ApplyRuntimeStats(EnemyRuntimeStats runtimeStats)
        {
            if (_enemyStats != null)
            {
                _enemyStats.ApplyRuntimeStats(runtimeStats);
                if (_enemyHealth != null)
                {
                    _enemyHealth.InitializeHealth(_enemyStats.MaxHealth);
                }
            }
        }

        /// <summary>
        /// Kills this enemy immediately through EnemyHealth.
        /// </summary>
        public void KillEnemy()
        {
            if (_enemyHealth != null)
            {
                _enemyHealth.KillEnemy();
            }
        }

        /// <summary>
        /// Advances toward the assigned player at the effective move speed.
        /// </summary>
        public virtual void MoveTowardsPlayer()
        {
            if (_enemyMovement != null)
            {
                _enemyMovement.MoveTowardsPlayer(GetEffectiveMoveSpeed());
            }
        }

        /// <summary>
        /// Applies an impulse force to the enemy Rigidbody2D.
        /// </summary>
        public void ApplyImpulse(Vector2 force)
        {
            if (_enemyMovement != null)
            {
                _enemyMovement.ApplyImpulse(force);
            }
        }

        /// <summary>
        /// Stops linear velocity on the enemy Rigidbody2D.
        /// </summary>
        public void ResetVelocity()
        {
            if (_enemyMovement != null)
            {
                _enemyMovement.ResetVelocity();
            }
        }

        /// <summary>
        /// Animation Event callback invoked on the final frame of the Death clip.
        /// </summary>
        public void OnDeathAnimationCompleteEvent()
        {
            if (!IsDying)
            {
                return;
            }

            CancelDeathFallback();
            if (_enemyHealth != null)
            {
                _enemyHealth.FinalizeDeactivation();
            }
        }

        /// <summary>
        /// Updates the enemy Animator playback speed.
        /// </summary>
        public void SetAnimationSpeed(float speed)
        {
            if (_enemyVisuals != null)
            {
                _enemyVisuals.SetAnimationSpeed(speed);
            }
        }

#if UNITY_EDITOR
        /// <summary>
        /// Wires required component references from Editor builder scripts.
        /// </summary>
        public void EditorSetupComponents(
            EnemyHealth enemyHealth,
            EnemyStats enemyStats,
            EnemyMovement enemyMovement,
            EnemyVisuals enemyVisuals,
            EnemyAfflictionHandler enemyAfflictionHandler,
            Collider2D enemyCollider = null)
        {
            _enemyHealth = enemyHealth;
            _enemyStats = enemyStats;
            _enemyMovement = enemyMovement;
            _enemyVisuals = enemyVisuals;
            _enemyAfflictionHandler = enemyAfflictionHandler;
            _enemyCollider = enemyCollider != null ? enemyCollider : GetComponent<Collider2D>();
        }
#endif
    }
}