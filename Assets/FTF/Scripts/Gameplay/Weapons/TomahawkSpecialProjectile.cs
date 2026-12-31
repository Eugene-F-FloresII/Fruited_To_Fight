using System;
using System.Collections.Generic;
using System.Threading;
using Controllers;
using Cysharp.Threading.Tasks;
using Data;
using PrimeTween;
using Shared.Enums;
using Shared.Events;
using UnityEngine;

namespace Gameplay.Weapons
{
    /// <summary>
    /// Pooled orbiting Tomahawk Special projectile supporting Summon, SawVortex slicing, ApexPulse bursts,
    /// elemental VFX toggles (Base/Lightning/Fire), and Dismiss pool return.
    /// </summary>
    public class TomahawkSpecialProjectile : MonoBehaviour
    {
        public const float DismissFallbackDuration = 0.35f;

        [Header("Component References")]
        [SerializeField] private Animator _animator;
        [SerializeField] private TomahawkSpecialEventRelay _eventRelay;
        [SerializeField] private CircleCollider2D _hitCollider;
        [SerializeField] private Transform _visualTransform;

        [Header("Modular VFX Modules")]
        [SerializeField] private GameObject _baseTrailObject;
        [SerializeField] private GameObject _lightningAfflictionObject;
        [SerializeField] private GameObject _fireAfflictionObject;

        [Header("Combat Settings")]
        [SerializeField] private float _hitInterval = 0.25f;
        [SerializeField] private float _apexPulseDamageMultiplier = 1f;
        [SerializeField] private float _apexPulseRadiusMultiplier = 1f;
        [SerializeField] private float _apexPulseScaleMultiplier = 1.3f;
        [SerializeField] private float _apexPulsePopDuration = 0.22f;
        [SerializeField] private LayerMask _enemyLayerMask;

        private static readonly int _summonStateHash = Animator.StringToHash("Summon");
        private static readonly int _dismissTriggerHash = Animator.StringToHash("Dismiss");

        private readonly Dictionary<int, float> _enemyNextHitTimeDict = new Dictionary<int, float>();
        private readonly List<Collider2D> _overlapResultsList = new List<Collider2D>(16);
        private readonly HashSet<int> _pulseHitIds = new HashSet<int>();

        private ContactFilter2D _enemyContactFilter;
        private Sequence _apexPulseSequence;
        private Vector3 _baseVisualScale = Vector3.one;
        private WeaponConfig _weaponConfig;
        private AfflictionType _activeAffliction = AfflictionType.None;
        private CancellationTokenSource _dismissCts;
        private float _damageMultiplier = 1f;
        private bool _isDismissing;
        private bool _hasTriggeredApexPulse;
        private bool _hasCachedBaseVisualScale;

        private Action<TomahawkSpecialProjectile> _onDismissFinished;

        /// <summary>
        /// Initializes the reusable ContactFilter2D for zero-allocation ApexPulse queries and caches the base visual scale.
        /// </summary>
        private void Awake()
        {
            _enemyContactFilter = new ContactFilter2D
            {
                useLayerMask = _enemyLayerMask.value != 0,
                layerMask = _enemyLayerMask,
                useTriggers = true
            };

            CacheBaseVisualScaleIfNeeded();
        }

        /// <summary>
        /// Subscribes to Dismiss Animation Event relay callbacks.
        /// </summary>
        private void OnEnable()
        {
            if (_eventRelay != null)
            {
                _eventRelay.OnDismissCompleteEvent += HandleDismissComplete;
            }
        }

        /// <summary>
        /// Unsubscribes from relay callbacks, stops any active pulse visual tween, and cancels any pending dismiss fallback task.
        /// </summary>
        private void OnDisable()
        {
            if (_eventRelay != null)
            {
                _eventRelay.OnDismissCompleteEvent -= HandleDismissComplete;
            }

            StopApexPulseVisual();
            CancelDismissTimer();
        }

        /// <summary>
        /// Slices enemies on initial overlap while honoring per-enemy hit intervals.
        /// </summary>
        /// <param name="other">Collider entering the vortex trigger.</param>
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_isDismissing || _weaponConfig == null)
            {
                return;
            }

            if (other.TryGetComponent(out EnemyController enemy))
            {
                TryDamageEnemy(enemy, 1f, false);
            }
        }

        /// <summary>
        /// Continues slicing enemies that remain inside the spinning vortex.
        /// </summary>
        /// <param name="other">Collider staying inside the vortex trigger.</param>
        private void OnTriggerStay2D(Collider2D other)
        {
            if (_isDismissing || _weaponConfig == null)
            {
                return;
            }

            if (other.TryGetComponent(out EnemyController enemy))
            {
                TryDamageEnemy(enemy, 1f, false);
            }
        }

        /// <summary>
        /// Attempts to apply damage and active afflictions to an enemy if its hit interval has elapsed.
        /// </summary>
        /// <param name="enemy">Target enemy controller.</param>
        /// <param name="extraDamageMultiplier">Additional multiplier for bursts such as ApexPulse.</param>
        /// <param name="ignoreInterval">True to bypass hit-interval cooldown (used by ApexPulse).</param>
        private void TryDamageEnemy(EnemyController enemy, float extraDamageMultiplier, bool ignoreInterval)
        {
            if (enemy == null || !enemy.gameObject.activeInHierarchy || _weaponConfig == null)
            {
                return;
            }

            int enemyId = enemy.GetInstanceID();
            float currentTime = Time.time;

            if (!ignoreInterval && _enemyNextHitTimeDict.TryGetValue(enemyId, out float nextAllowedTime) && currentTime < nextAllowedTime)
            {
                return;
            }

            _enemyNextHitTimeDict[enemyId] = currentTime + Mathf.Max(0.05f, _hitInterval);

            float finalDamage = _weaponConfig.WeaponDamage * _damageMultiplier * extraDamageMultiplier;
            enemy.TakeDamage(
                finalDamage,
                transform.position,
                _weaponConfig.WeaponKnockback,
                DamageSourceInfo.FromWeapon(WeaponClass.Tomahawk, _activeAffliction));

            if (enemy != null && enemy.gameObject.activeInHierarchy && _weaponConfig.Afflictions != null)
            {
                for (int afflictionIndex = 0; afflictionIndex < _weaponConfig.Afflictions.Count; afflictionIndex++)
                {
                    AfflictionConfig affliction = _weaponConfig.Afflictions[afflictionIndex];
                    if (affliction != null)
                    {
                        enemy.ApplyAffliction(affliction);
                    }
                }
            }
        }

        /// <summary>
        /// Executes the AoE ApexPulse burst using a non-allocating overlap query.
        /// </summary>
        private void HandleApexPulseImpact()
        {
            if (_isDismissing || _weaponConfig == null)
            {
                return;
            }

            float baseRadius = _hitCollider != null ? _hitCollider.radius : 1f;
            float scaleFactor = Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y));
            float pulseRadius = baseRadius * _apexPulseRadiusMultiplier * scaleFactor;
            Vector2 queryOrigin = _hitCollider != null
                ? (Vector2)transform.TransformPoint(_hitCollider.offset)
                : (Vector2)transform.position;

            _overlapResultsList.Clear();
            _pulseHitIds.Clear();

            int hitCount = Physics2D.OverlapCircle(
                queryOrigin,
                pulseRadius,
                _enemyContactFilter,
                _overlapResultsList);

            for (int hitIndex = 0; hitIndex < hitCount; hitIndex++)
            {
                Collider2D hitCollider = _overlapResultsList[hitIndex];
                if (hitCollider == null || !hitCollider.TryGetComponent(out EnemyController enemy))
                {
                    continue;
                }

                int enemyId = enemy.GetInstanceID();
                if (!_pulseHitIds.Add(enemyId))
                {
                    continue;
                }

                TryDamageEnemy(enemy, _apexPulseDamageMultiplier, true);
            }
        }

        /// <summary>
        /// Invokes the pool-return callback once Dismiss finishes.
        /// </summary>
        private void HandleDismissComplete()
        {
            FinishDismiss();
        }

        /// <summary>
        /// Completes dismissal exactly once and notifies the owning ObjectPool callback.
        /// </summary>
        private void FinishDismiss()
        {
            if (!_isDismissing)
            {
                return;
            }

            CancelDismissTimer();

            Action<TomahawkSpecialProjectile> callback = _onDismissFinished;
            _onDismissFinished = null;
            _isDismissing = false;
            callback?.Invoke(this);
        }

        /// <summary>
        /// Safety fallback timer returning the projectile to its pool if the Dismiss event is missed.
        /// </summary>
        /// <param name="token">Cancellation token tied to the current dismiss cycle.</param>
        private async UniTaskVoid DismissFallbackAsync(CancellationToken token)
        {
            try
            {
                await UniTask.Delay(TimeSpan.FromSeconds(DismissFallbackDuration), cancellationToken: token);
                FinishDismiss();
            }
            catch (OperationCanceledException)
            {
            }
        }

        /// <summary>
        /// Cancels and disposes the active dismiss fallback CancellationTokenSource.
        /// </summary>
        private void CancelDismissTimer()
        {
            if (_dismissCts == null)
            {
                return;
            }

            CancellationTokenSource activeCts = _dismissCts;
            _dismissCts = null;
            activeCts.Cancel();
            activeCts.Dispose();
        }

        /// <summary>
        /// Caches the authored localScale of the child visual transform once before any scale-pop tween mutates it.
        /// </summary>
        private void CacheBaseVisualScaleIfNeeded()
        {
            if (_hasCachedBaseVisualScale)
            {
                return;
            }

            if (_visualTransform == null && _animator != null && _animator.transform != transform)
            {
                _visualTransform = _animator.transform;
            }

            if (_visualTransform != null)
            {
                _baseVisualScale = _visualTransform.localScale;
                _hasCachedBaseVisualScale = true;
            }
        }

        /// <summary>
        /// Stops any active ApexPulse scale-pop sequence and restores the cached base visual scale.
        /// </summary>
        private void StopApexPulseVisual()
        {
            CacheBaseVisualScaleIfNeeded();

            if (_apexPulseSequence.isAlive)
            {
                _apexPulseSequence.Stop();
            }

            if (_hasCachedBaseVisualScale && _visualTransform != null)
            {
                _visualTransform.localScale = _baseVisualScale;
            }
        }

        /// <summary>
        /// Places and activates a pooled Special projectile at its spawn position, toggles elemental VFX, and plays Summon.
        /// </summary>
        /// <param name="spawnPosition">Initial world-space orbit position applied before enabling trails or colliders.</param>
        /// <param name="config">Owning Tomahawk WeaponConfig.</param>
        /// <param name="damageMultiplier">Ability damage multiplier from WeaponAbilityState.</param>
        /// <param name="activeAffliction">Current elemental affliction on the Tomahawk.</param>
        /// <param name="onDismissFinished">Callback invoked when Dismiss completes to return to pool.</param>
        public void ActivateOP(
            Vector3 spawnPosition,
            WeaponConfig config,
            float damageMultiplier,
            AfflictionType activeAffliction,
            Action<TomahawkSpecialProjectile> onDismissFinished)
        {
            CancelDismissTimer();
            StopApexPulseVisual();
            _enemyNextHitTimeDict.Clear();
            _weaponConfig = config;
            _damageMultiplier = damageMultiplier;
            _activeAffliction = activeAffliction;
            _onDismissFinished = onDismissFinished;
            _isDismissing = false;
            _hasTriggeredApexPulse = false;

            transform.position = spawnPosition;
            transform.rotation = Quaternion.identity;

            bool isFire = activeAffliction == AfflictionType.Burn;
            bool isLightning = activeAffliction == AfflictionType.Lightning;

            if (_fireAfflictionObject != null)
            {
                _fireAfflictionObject.SetActive(isFire);
            }

            if (_lightningAfflictionObject != null)
            {
                _lightningAfflictionObject.SetActive(isLightning);
            }

            if (_baseTrailObject != null)
            {
                _baseTrailObject.SetActive(!isLightning && !isFire);
            }

            if (_hitCollider != null)
            {
                _hitCollider.enabled = true;
            }

            gameObject.SetActive(true);

            if (_animator != null && _animator.isActiveAndEnabled)
            {
                _animator.ResetTrigger(_dismissTriggerHash);
                _animator.Play(_summonStateHash, 0, 0f);
                _animator.Update(0f);
            }
        }

        /// <summary>
        /// Fires the ApexPulse AoE burst and plays a snappy scale pop while keeping SawVortexLoop spinning continuously.
        /// </summary>
        public void TriggerApexPulse()
        {
            if (!isActiveAndEnabled || _isDismissing || _hasTriggeredApexPulse)
            {
                return;
            }

            _hasTriggeredApexPulse = true;
            HandleApexPulseImpact();
            StopApexPulseVisual();

            if (_visualTransform != null && _visualTransform.gameObject.activeInHierarchy && _apexPulseScaleMultiplier > 1.001f)
            {
                float clampedDuration = Mathf.Max(0.04f, _apexPulsePopDuration);
                float upDuration = clampedDuration * 0.35f;
                float downDuration = clampedDuration * 0.65f;
                Vector3 peakScale = _baseVisualScale * _apexPulseScaleMultiplier;

                _apexPulseSequence = Sequence.Create()
                    .Chain(Tween.Scale(_visualTransform, peakScale, upDuration, Ease.OutBack))
                    .Chain(Tween.Scale(_visualTransform, _baseVisualScale, downDuration, Ease.InOutQuad));
            }
        }

        /// <summary>
        /// Disables collision and plays the Dismiss shatter-recall animation before pool return.
        /// </summary>
        public void TriggerDismiss()
        {
            if (_isDismissing)
            {
                return;
            }

            _isDismissing = true;
            StopApexPulseVisual();

            if (_hitCollider != null)
            {
                _hitCollider.enabled = false;
            }

            if (_animator != null && _animator.isActiveAndEnabled)
            {
                _animator.SetTrigger(_dismissTriggerHash);
            }

            CancelDismissTimer();
            _dismissCts = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
            DismissFallbackAsync(_dismissCts.Token).Forget();
        }

        /// <summary>
        /// Resets pooled state immediately when force-returned on cancellation or teardown.
        /// </summary>
        public void ForceResetOP()
        {
            CancelDismissTimer();
            StopApexPulseVisual();
            _enemyNextHitTimeDict.Clear();
            _overlapResultsList.Clear();
            _pulseHitIds.Clear();
            _onDismissFinished = null;
            _weaponConfig = null;
            _isDismissing = false;
            _hasTriggeredApexPulse = false;

            if (_hitCollider != null)
            {
                _hitCollider.enabled = false;
            }

            if (_fireAfflictionObject != null)
            {
                _fireAfflictionObject.SetActive(false);
            }

            if (_lightningAfflictionObject != null)
            {
                _lightningAfflictionObject.SetActive(false);
            }

            if (_baseTrailObject != null)
            {
                _baseTrailObject.SetActive(false);
            }
        }
    }
}
