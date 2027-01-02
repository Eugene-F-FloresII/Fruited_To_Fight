using System;
using System.Threading;
using Controllers;
using Cysharp.Threading.Tasks;
using Shared.Enums;
using Shared.Events;
using UnityEngine;

namespace Gameplay.Weapons
{
    /// <summary>
    /// Spawner implementation for the Tomahawk projectile weapon with attack-speed-scaled Animator choreography.
    /// </summary>
    public class TomahawkSpawner : ProjectileSpawner
    {
        private const float AttackClipDuration = 34f / 60f;
        private const float LaunchNormalizedTime = 15f / 34f;

        [Header("Audio")]
        [SerializeField] private AudioClip _audioClip;

        [Header("Animation")]
        [SerializeField] private Animator _spawnerAnimator;

        private static readonly int _attackSpeedParamHash = Animator.StringToHash("AttackSpeed");
        private static readonly int _attackStateHash = Animator.StringToHash("Tomahawk_Attack");
        private static readonly int _idleStateHash = Animator.StringToHash("Tomahawk_Idle");
        private static readonly int _fireAttackStateHash = Animator.StringToHash("FireHawk_v1_Attack");
        private static readonly int _fireIdleStateHash = Animator.StringToHash("FireHawk_v1_Idle");
        private static readonly int _thunderAttackStateHash = Animator.StringToHash("ThunderHawk_v1_Attack");
        private static readonly int _thunderIdleStateHash = Animator.StringToHash("ThunderHawk_v1_Idle");

        private int _activeIdleStateHash = _idleStateHash;
        private int _activeAttackStateHash = _attackStateHash;

        /// <summary>
        /// Unsubscribes from stat updates and cancels any in-flight attack wind-up when this spawner is disabled.
        /// </summary>
        protected override void OnDisable()
        {
            base.OnDisable();
            StopAttackLoop();
        }

        /// <summary>
        /// Spawns a level-scaled fan-spread volley of pooled tomahawk projectiles aimed at targetPosition.
        /// </summary>
        /// <param name="targetPosition">World-space target position to aim the volley toward.</param>
        private void FireProjectileVolley(Vector2 targetPosition)
        {
            Vector2 directionToTarget = targetPosition - (Vector2)transform.position;
            float baseAngle = Mathf.Atan2(directionToTarget.y, directionToTarget.x) * Mathf.Rad2Deg;

            int weaponLevel = (_weaponConfig != null && _weaponConfig.WeaponLevel != null)
                ? _weaponConfig.WeaponLevel.Value
                : 0;
            int projectileCount = weaponLevel == 0 ? 1 : 1 + (weaponLevel + 1) / 2;
            bool playedVolleySound = false;

            for (int projectileIndex = 0; projectileIndex < projectileCount; projectileIndex++)
            {
                float angleOffset = 0f;
                if (projectileIndex > 0)
                {
                    int spreadMultiplier = (projectileIndex + 1) / 2;
                    angleOffset = (projectileIndex % 2 != 0) ? 15f * spreadMultiplier : -15f * spreadMultiplier;
                }

                float finalAngle = baseAngle + angleOffset;
                Quaternion rotation = Quaternion.Euler(0f, 0f, finalAngle + _projectileRotationOffset);

                GameObject tomahawk = GetPooledObject();

                if (tomahawk != null)
                {
                    tomahawk.transform.position = transform.position;
                    tomahawk.transform.rotation = rotation;
                    tomahawk.SetActive(true);

                    if (tomahawk.TryGetComponent(out Rigidbody2D projectileBody))
                    {
                        Vector2 direction = new Vector2(
                            Mathf.Cos(finalAngle * Mathf.Deg2Rad),
                            Mathf.Sin(finalAngle * Mathf.Deg2Rad));
                        float projectileSpeed = _weaponConfig != null ? _weaponConfig.WeaponSpeed : 10f;
                        projectileBody.linearVelocity = direction * projectileSpeed;

                        if (!playedVolleySound && _audioClip != null)
                        {
                            Events_Sound.PlaySound?.Invoke(_audioClip);
                            playedVolleySound = true;
                        }
                    }
                    else
                    {
                        Debug.LogWarning($"{nameof(TomahawkSpawner)} spawned projectile without Rigidbody2D.", this);
                        tomahawk.SetActive(false);
                    }
                }
            }
        }

        /// <summary>
        /// Resolves native Animator Idle and Attack state hashes for supported Tomahawk evolutions.
        /// </summary>
        /// <param name="afflictionType">Active affliction type on the weapon.</param>
        /// <param name="idleStateHash">Resolved Idle state hash.</param>
        /// <param name="attackStateHash">Resolved Attack state hash.</param>
        private bool TryResolveAnimatorStates(AfflictionType afflictionType, out int idleStateHash, out int attackStateHash)
        {
            switch (afflictionType)
            {
                case AfflictionType.None:
                    idleStateHash = _idleStateHash;
                    attackStateHash = _attackStateHash;
                    return true;
                case AfflictionType.Burn:
                    idleStateHash = _fireIdleStateHash;
                    attackStateHash = _fireAttackStateHash;
                    return true;
                case AfflictionType.Lightning:
                    idleStateHash = _thunderIdleStateHash;
                    attackStateHash = _thunderAttackStateHash;
                    return true;
                default:
                    idleStateHash = _idleStateHash;
                    attackStateHash = _attackStateHash;
                    return false;
            }
        }

        /// <summary>
        /// Resets the spawner Animator cleanly back to the active evolution's Idle state at natural playback speed.
        /// </summary>
        private void ResetAnimatorToIdle()
        {
            if (this == null || _spawnerAnimator == null || !_spawnerAnimator.isActiveAndEnabled)
            {
                return;
            }

            _spawnerAnimator.SetFloat(_attackSpeedParamHash, 1f);
            _spawnerAnimator.Play(_activeIdleStateHash, 0, 0f);
        }

        /// <summary>
        /// Asynchronously executes the attack loop, scaling the attack animation with WeaponAtkSpeed
        /// and spawning fan-spread tomahawk projectiles on launch frame F3*.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        protected override async UniTask AttackEnemyAsync(CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    EnemyController initialTarget = GetNearestEnemy();

                    if (initialTarget == null)
                    {
                        StopAttackLoop();
                        return;
                    }

                    float attackCooldown = GetEffectiveAttackSpeed();
                    bool useAttackAnimation = _spawnerAnimator != null && _spawnerAnimator.isActiveAndEnabled;

                    if (useAttackAnimation)
                    {
                        float cycleStartTime = Time.time;
                        float animationSpeed = attackCooldown < AttackClipDuration
                            ? AttackClipDuration / attackCooldown
                            : 1f;
                        float scaledLaunchDelay = (AttackClipDuration * LaunchNormalizedTime) / animationSpeed;
                        Vector2 fallbackTargetPosition = initialTarget.transform.position;

                        _spawnerAnimator.SetFloat(_attackSpeedParamHash, animationSpeed);
                        _spawnerAnimator.Play(_activeAttackStateHash, 0, 0f);

                        await UniTask.Delay(TimeSpan.FromSeconds(scaledLaunchDelay), cancellationToken: token);

                        EnemyController launchTarget = GetNearestEnemy();
                        Vector2 targetPosition = launchTarget != null
                            ? (Vector2)launchTarget.transform.position
                            : fallbackTargetPosition;

                        FireProjectileVolley(targetPosition);

                        float remainingCooldown = attackCooldown - (Time.time - cycleStartTime);
                        if (remainingCooldown > 0f)
                        {
                            await UniTask.Delay(TimeSpan.FromSeconds(remainingCooldown), cancellationToken: token);
                        }
                    }
                    else
                    {
                        FireProjectileVolley(initialTarget.transform.position);
                        await UniTask.Delay(TimeSpan.FromSeconds(attackCooldown), cancellationToken: token);
                    }
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                StopAttackLoop();
            }
            finally
            {
                ResetAnimatorToIdle();
            }
        }

        /// <summary>
        /// Routes Base Tomahawk, Fire Hawk, and Thunder Hawk (plus unmapped afflictions) to the native Animator
        /// and falls back to WeaponAfflictionSprite only for explicitly mapped non-Animator elements.
        /// </summary>
        public override void RefreshAfflictionVisuals()
        {
            if (_weaponConfig == null || _weaponConfig.Afflictions == null)
            {
                return;
            }

            AfflictionType currentAffliction = (_weaponConfig.Afflictions.Count > 0 && _weaponConfig.Afflictions[0] != null)
                ? _weaponConfig.Afflictions[0].Type
                : AfflictionType.None;

            bool hasAnimatorState = TryResolveAnimatorStates(currentAffliction, out int idleStateHash, out int attackStateHash);
            bool useSpawnerAnimator = hasAnimatorState
                || _weaponAfflictionSprite == null
                || !_weaponAfflictionSprite.HasSpritesFor(currentAffliction);

            if (useSpawnerAnimator)
            {
                _activeIdleStateHash = hasAnimatorState ? idleStateHash : _idleStateHash;
                _activeAttackStateHash = hasAnimatorState ? attackStateHash : _attackStateHash;

                if (_weaponAfflictionSprite != null)
                {
                    _weaponAfflictionSprite.StopAnimation();
                }

                if (_spawnerAnimator != null)
                {
                    _spawnerAnimator.enabled = true;
                    ResetAnimatorToIdle();
                }

                if (_weaponAffliction != null)
                {
                    _weaponAffliction.ToggleVisual(currentAffliction, true);
                }

                return;
            }

            if (_spawnerAnimator != null)
            {
                _spawnerAnimator.enabled = false;
            }

            base.RefreshAfflictionVisuals();
        }
    }
}
