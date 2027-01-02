using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Shared.Events;
using UnityEngine;

namespace Gameplay.Enemies
{
    /// <summary>
    /// Pooled exploding apple hazard spawned by the Rot-Apple Zombie Boss during its near-death attack.
    /// Shows a ground warning telegraph matching the blast radius, plays Sprout -> accelerating Pulse -> Explode,
    /// notifies the boss loop on detonation, and returns to its ObjectPool.
    /// </summary>
    public class RotAppleHazard : MonoBehaviour
    {
        private static readonly int PulseSpeedHash = Animator.StringToHash("PulseSpeed");
        private static readonly int ExplodeTriggerHash = Animator.StringToHash("Explode");
        private static readonly int SproutStateHash = Animator.StringToHash("RotAppleHazard_Sprout");

        private const float SproutDurationSeconds = 0.40f;
        private const float ExplodeFallbackSeconds = 0.75f;
        private const float WarningSpriteRadiusLocalUnits = 30.5f / 32f;
        private const float MinPulseSpeed = 1.2f;
        private const float MaxPulseSpeed = 2.8f;
        private const float MinFillScale = 0.08f;
        private const float WarningFlashThreshold = 0.72f;
        private const float WarningFlashFrequency = 26f;

        [Header("Hazard Components")]
        [SerializeField] private Animator _animator;

        [Header("Warning Telegraph")]
        [SerializeField] private Transform _warningRoot;
        [SerializeField] private SpriteRenderer _warningOuterRing;
        [SerializeField] private SpriteRenderer _warningInnerFill;

        private Controllers.PlayerController _targetPlayer;
        private float _pulseDuration = 0.6f;
        private float _explosionRadius = 2.2f;
        private float _damage = 25f;
        private float _shakeForce = 0.9f;
        private AudioClip _explodeSFX;
        private Color _ringColor = new Color(1f, 0.16f, 0.22f, 0.92f);
        private Color _fillColor = new Color(1f, 0.18f, 0.22f, 0.38f);
        private Color _flashColor = new Color(1f, 0.95f, 0.46f, 0.95f);
        private CancellationTokenSource _fuseCts;
        private bool _hasExploded;
        private bool _hasNotifiedDetonated;
        private Action _onDetonated;
        private Action<RotAppleHazard> _onReturnToPoolOP;

        /// <summary>
        /// Cancels any active fuse task, hides the telegraph, notifies listeners, and clears pooled delegates.
        /// </summary>
        private void OnDisable()
        {
            CancelFuse();
            SetWarningVisible(false);
            NotifyDetonatedOnce();
            _targetPlayer = null;
            _onReturnToPoolOP = null;
        }

        /// <summary>
        /// Cancels and disposes the fuse timer cancellation token source.
        /// </summary>
        private void CancelFuse()
        {
            if (_fuseCts != null)
            {
                _fuseCts.Cancel();
                _fuseCts.Dispose();
                _fuseCts = null;
            }
        }

        /// <summary>
        /// Shows or hides the ground warning telegraph root.
        /// </summary>
        private void SetWarningVisible(bool isVisible)
        {
            if (_warningRoot != null)
            {
                _warningRoot.gameObject.SetActive(isVisible);
            }
        }

        /// <summary>
        /// Invokes the detonation callback at most once per hazard activation cycle.
        /// </summary>
        private void NotifyDetonatedOnce()
        {
            if (_hasNotifiedDetonated)
            {
                return;
            }

            _hasNotifiedDetonated = true;
            Action callback = _onDetonated;
            _onDetonated = null;
            callback?.Invoke();
        }

        /// <summary>
        /// Scales the warning telegraph root so its outer ring matches the world-space explosion radius 1:1.
        /// </summary>
        private void ConfigureWarningTelegraph()
        {
            if (_warningRoot == null)
            {
                return;
            }

            SetWarningVisible(true);

            float parentScale = Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.x));
            float targetLocalScale = _explosionRadius / (WarningSpriteRadiusLocalUnits * parentScale);
            _warningRoot.localScale = new Vector3(targetLocalScale, targetLocalScale, 1f);

            if (_warningOuterRing != null)
            {
                _warningOuterRing.color = _ringColor;
            }

            if (_warningInnerFill != null)
            {
                _warningInnerFill.transform.localScale = new Vector3(MinFillScale, MinFillScale, 1f);
                _warningInnerFill.color = new Color(_fillColor.r, _fillColor.g, _fillColor.b, _fillColor.a * 0.65f);
            }
        }

        /// <summary>
        /// Updates the expanding inner fill circle and final-quarter warning flash.
        /// </summary>
        private void UpdateWarningVisuals(float totalNormalized, float elapsedSeconds)
        {
            float fillScale = Mathf.Lerp(MinFillScale, 1.0f, totalNormalized);
            if (_warningInnerFill != null)
            {
                _warningInnerFill.transform.localScale = new Vector3(fillScale, fillScale, 1f);
            }

            bool isFlashing = totalNormalized >= WarningFlashThreshold && Mathf.Sin(elapsedSeconds * WarningFlashFrequency) > 0f;
            if (_warningOuterRing != null)
            {
                _warningOuterRing.color = isFlashing ? _flashColor : _ringColor;
            }

            if (_warningInnerFill != null)
            {
                float fillAlpha = Mathf.Lerp(_fillColor.a * 0.65f, Mathf.Min(0.65f, _fillColor.a * 1.45f), totalNormalized);
                Color baseFillColor = isFlashing ? _flashColor : _fillColor;
                _warningInnerFill.color = new Color(baseFillColor.r, baseFillColor.g, baseFillColor.b, isFlashing ? Mathf.Max(0.55f, fillAlpha) : fillAlpha);
            }
        }

        /// <summary>
        /// Drives the unified sprout + pulse fuse timer, ground warning telegraph, explosion trigger, and safety fallback.
        /// </summary>
        private async UniTask RunFuseCycleAsync(CancellationToken token)
        {
            try
            {
                float pulseDuration = Mathf.Max(0.1f, _pulseDuration);
                float totalFuseDuration = SproutDurationSeconds + pulseDuration;
                float elapsed = 0f;
                bool hasValidAnimator = _animator != null && _animator.runtimeAnimatorController != null;

                while (elapsed < totalFuseDuration)
                {
                    await UniTask.Yield(PlayerLoopTiming.Update, token);

                    elapsed += Time.deltaTime;
                    float totalNormalized = Mathf.Clamp01(elapsed / totalFuseDuration);
                    UpdateWarningVisuals(totalNormalized, elapsed);

                    if (elapsed >= SproutDurationSeconds && hasValidAnimator)
                    {
                        float pulseNormalized = Mathf.Clamp01((elapsed - SproutDurationSeconds) / pulseDuration);
                        _animator.SetFloat(PulseSpeedHash, Mathf.Lerp(MinPulseSpeed, MaxPulseSpeed, pulseNormalized));
                    }
                }

                if (hasValidAnimator)
                {
                    _animator.SetTrigger(ExplodeTriggerHash);
                    await UniTask.Delay(TimeSpan.FromSeconds(ExplodeFallbackSeconds), cancellationToken: token);
                }

                OnExplosionImpactEvent();
                OnExplosionCompleteEvent();
            }
            catch (OperationCanceledException)
            {
            }
        }

        /// <summary>
        /// Initializes and starts this pooled exploding apple hazard and its warning telegraph.
        /// </summary>
        public void Initialize(
            Controllers.PlayerController targetPlayer,
            float pulseDuration,
            float explosionRadius,
            float damage,
            float shakeForce,
            AudioClip explodeSFX,
            AudioClip warningSFX,
            float warningSFXVolume,
            Color ringColor,
            Color fillColor,
            Color flashColor,
            Action onDetonated,
            Action<RotAppleHazard> onReturnToPoolOP)
        {
            _targetPlayer = targetPlayer;
            _pulseDuration = pulseDuration;
            _explosionRadius = explosionRadius;
            _damage = damage;
            _shakeForce = shakeForce;
            _explodeSFX = explodeSFX;
            _ringColor = ringColor;
            _fillColor = fillColor;
            _flashColor = flashColor;
            _onDetonated = onDetonated;
            _onReturnToPoolOP = onReturnToPoolOP;
            _hasExploded = false;
            _hasNotifiedDetonated = false;

            if (warningSFX != null)
            {
                Events_Sound.PlaySoundWithVolume?.Invoke(warningSFX, warningSFXVolume);
            }

            ConfigureWarningTelegraph();

            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                _animator.ResetTrigger(ExplodeTriggerHash);
                _animator.SetFloat(PulseSpeedHash, MinPulseSpeed);
                _animator.Play(SproutStateHash, 0, 0f);
                _animator.Update(0f);
            }

            CancelFuse();
            _fuseCts = new CancellationTokenSource();
            RunFuseCycleAsync(_fuseCts.Token).Forget();
        }

        /// <summary>
        /// Animation Event callback fired on Explode F1* to hide the warning, deal AoE blast damage, and notify detonation.
        /// </summary>
        public void OnExplosionImpactEvent()
        {
            if (_hasExploded)
            {
                return;
            }

            _hasExploded = true;
            SetWarningVisible(false);

            if (_explodeSFX != null)
            {
                Events_Sound.PlaySoundWithVolume?.Invoke(_explodeSFX, 0.85f);
            }

            Events_Character.RequestShake(_shakeForce);

            Vector2 blastOrigin = _warningRoot != null ? (Vector2)_warningRoot.position : (Vector2)transform.position;
            if (_targetPlayer != null && _targetPlayer.HealthComponent != null)
            {
                float distance = Vector2.Distance(blastOrigin, _targetPlayer.transform.position);
                if (distance <= _explosionRadius)
                {
                    _targetPlayer.HealthComponent.TakeDamage(_damage);
                }
            }

            NotifyDetonatedOnce();
        }

        /// <summary>
        /// Animation Event callback fired at the end of Explode to return this hazard to its pool.
        /// </summary>
        public void OnExplosionCompleteEvent()
        {
            CancelFuse();
            SetWarningVisible(false);
            NotifyDetonatedOnce();

            if (_onReturnToPoolOP != null)
            {
                _onReturnToPoolOP.Invoke(this);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

#if UNITY_EDITOR
        /// <summary>
        /// Wires Animator and warning telegraph child references from Editor builder scripts.
        /// </summary>
        public void EditorSetup(Animator animator, Transform warningRoot, SpriteRenderer warningOuterRing, SpriteRenderer warningInnerFill)
        {
            _animator = animator;
            _warningRoot = warningRoot;
            _warningOuterRing = warningOuterRing;
            _warningInnerFill = warningInnerFill;
        }
#endif
    }
}
