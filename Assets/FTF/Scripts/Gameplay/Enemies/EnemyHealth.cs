using System;
using Data;
using Shared.Events;
using UnityEngine;

namespace Gameplay.Enemies
{
    public class EnemyHealth : MonoBehaviour
    {
        public float CurrentHealth => _currentHealth;
        public float MaxHealth => _maxHealth;
        public bool IsDead => _isDead;

        public bool DeferDeactivationOnDeath { get; set; }

        private EnemyStats _enemyStats;
        private float _currentHealth;
        private float _maxHealth;
        private bool _isDead;

        public Action OnDeathEvent { get; set; }
        public Action OnHitEvent { get; set; }

        /// <summary>
        /// Initializes the reference to EnemyStats for config-driven audio.
        /// </summary>
        public void Initialize(EnemyStats enemyStats)
        {
            _enemyStats = enemyStats;
        }

        /// <summary>
        /// Initializes maximum and current health and clears any previous death lock.
        /// </summary>
        public void InitializeHealth(float maxHealth)
        {
            _maxHealth = maxHealth;
            _currentHealth = maxHealth;
            _isDead = false;
        }

        /// <summary>
        /// Applies damage to the enemy and triggers death if health reaches zero.
        /// </summary>
        public void ApplyDamage(float damage, DamageSourceInfo sourceInfo)
        {
            if (_isDead)
            {
                return;
            }

            _currentHealth -= damage;
            Events_Enemy.OnEnemyHit?.Invoke(transform.position, Mathf.RoundToInt(damage), sourceInfo);

            OnHitEvent?.Invoke();

            if (_currentHealth <= 0)
            {
                KillEnemy();
            }
        }

        /// <summary>
        /// Plays death effects, notifies listeners, and optionally defers GameObject deactivation.
        /// </summary>
        public void KillEnemy()
        {
            if (_isDead)
            {
                return;
            }

            _currentHealth = 0f;
            _isDead = true;

            if (_enemyStats != null && _enemyStats.Config != null && _enemyStats.Config.DeathSFX != null)
            {
                Events_Sound.PlaySoundWithVolume?.Invoke(_enemyStats.Config.DeathSFX, _enemyStats.Config.DeathSFXVolume);
            }

            if (_enemyStats != null && _enemyStats.Config != null && _enemyStats.Config.DeathVFX != null && _enemyStats.Config.DeathVFX.RuntimeKeyIsValid())
            {
                Events_VFX.SpawnVFXEvent?.Invoke(_enemyStats.Config.DeathVFX, transform.position, Quaternion.identity, transform.lossyScale, _enemyStats.Config.DeathVFXDuration);
            }
            Events_Seed.OnEnemyDeath?.Invoke(transform);
            Events_Enemy.OnEnemyDeath?.Invoke();
            OnDeathEvent?.Invoke();

            if (!DeferDeactivationOnDeath)
            {
                gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Completes deferred deactivation after an enemy or boss death animation finishes.
        /// </summary>
        public void FinalizeDeactivation()
        {
            gameObject.SetActive(false);
        }
    }
}
