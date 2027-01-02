using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Gameplay.Weapons
{
    /// <summary>
    /// Modular pooled VFX burst played at the Staff crystal muzzle and each laser bounce corner.
    /// Plays Staff_v2_BounceNode (6 frames @ 25 FPS = 0.24s) with Animation Event + UniTask fallback.
    /// </summary>
    public class StaffBounceNodeFX : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SpriteRenderer _nodeRenderer;
        [SerializeField] private Animator _nodeAnimator;

        [Header("Settings")]
        [SerializeField] private float _fallbackDuration = 0.26f;

        private static readonly int _bounceNodeStateHash = Animator.StringToHash("Staff_v2_BounceNode");

        private CancellationTokenSource _lifetimeCts;
        private bool _isPlaying;
        private Action<StaffBounceNodeFX> _onCompleteCallback;

        /// <summary>
        /// Cancels pending fallback timers when disabled.
        /// </summary>
        private void OnDisable()
        {
            CancelLifetime();
            _isPlaying = false;
        }

        /// <summary>
        /// Safety fallback in case the Animation Event does not fire before the clip completes.
        /// </summary>
        /// <param name="token">Cancellation token bound to this activation.</param>
        private async UniTask WaitFallbackCompleteAsyncOP(CancellationToken token)
        {
            try
            {
                await UniTask.Delay(TimeSpan.FromSeconds(Mathf.Max(0.05f, _fallbackDuration)), cancellationToken: token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (this != null && _isPlaying)
            {
                CompletePlaybackOP();
            }
        }

        /// <summary>
        /// Releases this node back to its owning ObjectPool exactly once.
        /// </summary>
        private void CompletePlaybackOP()
        {
            if (!_isPlaying)
            {
                return;
            }

            Action<StaffBounceNodeFX> callback = _onCompleteCallback;
            ForceResetOP();
            callback?.Invoke(this);
        }

        /// <summary>
        /// Cancels and disposes the active fallback CancellationTokenSource.
        /// </summary>
        private void CancelLifetime()
        {
            if (_lifetimeCts == null)
            {
                return;
            }

            CancellationTokenSource activeCts = _lifetimeCts;
            _lifetimeCts = null;
            activeCts.Cancel();
            activeCts.Dispose();
        }

        /// <summary>
        /// Spawns and plays the 6-frame bounce-node starburst at the specified world position.
        /// </summary>
        /// <param name="worldPosition">World position of the muzzle or enemy bounce corner.</param>
        /// <param name="onComplete">Pool release callback invoked once playback completes.</param>
        public void ActivateOP(Vector3 worldPosition, Action<StaffBounceNodeFX> onComplete)
        {
            CancelLifetime();

            transform.position = worldPosition;
            _onCompleteCallback = onComplete;
            _isPlaying = true;
            gameObject.SetActive(true);

            if (_nodeRenderer != null)
            {
                _nodeRenderer.enabled = true;
            }

            if (_nodeAnimator != null && _nodeAnimator.isActiveAndEnabled)
            {
                _nodeAnimator.Play(_bounceNodeStateHash, 0, 0f);
            }

            _lifetimeCts = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
            WaitFallbackCompleteAsyncOP(_lifetimeCts.Token).Forget();
        }

        /// <summary>
        /// Animation Event hook fired at the end of Staff_v2_BounceNode.anim.
        /// </summary>
        public void OnBounceNodeComplete()
        {
            CompletePlaybackOP();
        }

        /// <summary>
        /// Immediately cancels playback and clears callbacks before returning to the ObjectPool.
        /// </summary>
        public void ForceResetOP()
        {
            CancelLifetime();
            _isPlaying = false;
            _onCompleteCallback = null;
        }
    }
}
