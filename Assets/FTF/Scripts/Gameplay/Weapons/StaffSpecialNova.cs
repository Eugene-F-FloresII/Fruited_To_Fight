using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using PrimeTween;
using UnityEngine;

namespace Gameplay.Weapons
{
    /// <summary>
    /// Modular pooled VFX coordinator for the Base Staff Special Ability (+500% 360-deg Arcane Shockwave Nova).
    /// Synchronizes the Ground Rune Sigil (0.64s) with the expanding Shockwave Ring (0.48s) starting at 0.32s.
    /// </summary>
    public class StaffSpecialNova : MonoBehaviour
    {
        [Header("Ground Rune Sigil")]
        [SerializeField] private SpriteRenderer _sigilRenderer;
        [SerializeField] private Animator _sigilAnimator;

        [Header("Shockwave Ring")]
        [SerializeField] private Transform _shockwaveTransform;
        [SerializeField] private SpriteRenderer _shockwaveRenderer;
        [SerializeField] private Animator _shockwaveAnimator;

        [Header("Timing & Scale")]
        [SerializeField] private float _detonationDelay = 0.32f;
        [SerializeField] private float _shockwaveDuration = 0.48f;
        [SerializeField] private float _sigilDuration = 0.64f;
        [SerializeField] private float _shockwaveBaseWorldRadius = 2f;

        private static readonly int _sigilStateHash = Animator.StringToHash("StaffSpecial_v1_Sigil");
        private static readonly int _shockwaveStateHash = Animator.StringToHash("StaffSpecial_v1_Shockwave");

        private Transform _followTarget;
        private CancellationTokenSource _sequenceCts;
        private Tween _scaleTween;
        private bool _isPlaying;
        private Action<StaffSpecialNova> _onCompleteCallback;

        /// <summary>
        /// Cancels active tweens and timers when disabled.
        /// </summary>
        private void OnDisable()
        {
            StopSequence();
            _isPlaying = false;
        }

        /// <summary>
        /// Follows the caster transform while the ground rune sigil charges and detonates.
        /// </summary>
        private void Update()
        {
            if (_isPlaying && _followTarget != null)
            {
                transform.position = _followTarget.position;
            }
        }

        /// <summary>
        /// Runs the synchronized Ground Sigil -> Detonation Callback -> Expanding Shockwave Ring sequence.
        /// </summary>
        /// <param name="abilityRadius">Target world-space blast radius for shockwave scaling.</param>
        /// <param name="onDetonate">Callback invoked at exact detonation beat (0.32s) to apply +500% AoE damage.</param>
        /// <param name="token">Cancellation token bound to this activation.</param>
        private async UniTask RunNovaSequenceAsyncOP(float abilityRadius, Action onDetonate, CancellationToken token)
        {
            try
            {
                if (_sigilRenderer != null)
                {
                    _sigilRenderer.enabled = true;
                }

                if (_sigilAnimator != null && _sigilAnimator.isActiveAndEnabled)
                {
                    _sigilAnimator.Play(_sigilStateHash, 0, 0f);
                }

                if (_shockwaveRenderer != null)
                {
                    _shockwaveRenderer.enabled = false;
                }

                await UniTask.Delay(TimeSpan.FromSeconds(Mathf.Max(0.05f, _detonationDelay)), cancellationToken: token);

                onDetonate?.Invoke();

                if (_shockwaveRenderer != null)
                {
                    _shockwaveRenderer.enabled = true;
                }

                if (_shockwaveAnimator != null && _shockwaveAnimator.isActiveAndEnabled)
                {
                    _shockwaveAnimator.Play(_shockwaveStateHash, 0, 0f);
                }

                if (_shockwaveTransform != null)
                {
                    float targetScale = Mathf.Max(0.6f, abilityRadius / Mathf.Max(0.1f, _shockwaveBaseWorldRadius));
                    _shockwaveTransform.localScale = Vector3.one * 0.55f;
                    _scaleTween = Tween.Scale(
                        _shockwaveTransform,
                        startValue: Vector3.one * 0.55f,
                        endValue: Vector3.one * targetScale,
                        duration: Mathf.Max(0.1f, _shockwaveDuration),
                        ease: Ease.OutQuad);
                }

                float remainingSigil = Mathf.Max(0f, _sigilDuration - _detonationDelay);
                float tailDuration = Mathf.Max(_shockwaveDuration, remainingSigil);
                await UniTask.Delay(TimeSpan.FromSeconds(Mathf.Max(0.05f, tailDuration)), cancellationToken: token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (this != null && _isPlaying)
            {
                Action<StaffSpecialNova> callback = _onCompleteCallback;
                ForceResetOP();
                callback?.Invoke(this);
            }
        }

        /// <summary>
        /// Stops active PrimeTween and cancels the sequence CancellationTokenSource.
        /// </summary>
        private void StopSequence()
        {
            if (_scaleTween.isAlive)
            {
                _scaleTween.Stop();
            }

            if (_sequenceCts == null)
            {
                return;
            }

            CancellationTokenSource activeCts = _sequenceCts;
            _sequenceCts = null;
            activeCts.Cancel();
            activeCts.Dispose();
        }

        /// <summary>
        /// Starts the synchronized ground rune sigil and 360-degree crystalline shockwave nova.
        /// </summary>
        /// <param name="followTarget">Player or staff transform to center the nova on.</param>
        /// <param name="abilityRadius">World-space AoE blast radius.</param>
        /// <param name="onDetonate">Gameplay callback invoked at detonation frame (0.32s).</param>
        /// <param name="onComplete">Pool release callback invoked after both animations finish.</param>
        public void ActivateOP(Transform followTarget, float abilityRadius, Action onDetonate, Action<StaffSpecialNova> onComplete)
        {
            StopSequence();

            _followTarget = followTarget;
            _onCompleteCallback = onComplete;
            _isPlaying = true;

            if (_followTarget != null)
            {
                transform.position = _followTarget.position;
            }

            gameObject.SetActive(true);
            _sequenceCts = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
            RunNovaSequenceAsyncOP(abilityRadius, onDetonate, _sequenceCts.Token).Forget();
        }

        /// <summary>
        /// Immediately stops all visuals, tweens, and timers before returning to the ObjectPool.
        /// </summary>
        public void ForceResetOP()
        {
            StopSequence();
            _isPlaying = false;
            _followTarget = null;
            _onCompleteCallback = null;

            if (_sigilRenderer != null)
            {
                _sigilRenderer.enabled = false;
            }

            if (_shockwaveRenderer != null)
            {
                _shockwaveRenderer.enabled = false;
            }

            if (_shockwaveTransform != null)
            {
                _shockwaveTransform.localScale = Vector3.one;
            }
        }
    }
}
