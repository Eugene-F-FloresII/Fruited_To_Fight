using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Gameplay.Weapons
{
    /// <summary>
    /// Modular pooled sprite segment for a single connected, horizontally tiled Staff arcane laser beam.
    /// Uses SpriteRenderer.drawMode = Tiled with LeftCenter pivot (0, 0.5) so zero pixel stretching occurs.
    /// </summary>
    public class StaffLaserBeamSegment : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SpriteRenderer _beamRenderer;
        [SerializeField] private Animator _beamAnimator;

        [Header("Beam Settings")]
        [SerializeField] private float _beamHeightWorld = 1f;
        [SerializeField] private float _unrollDuration = 0.025f;

        private static readonly int _beamStateHash = Animator.StringToHash("Staff_v2_LaserBeam");

        private Transform _startTransform;
        private Transform _endTransform;
        private Vector3 _startFallbackPosition;
        private Vector3 _endFallbackPosition;
        private float _elapsedLifetime;
        private bool _isActive;
        private CancellationTokenSource _lifetimeCts;
        private Action<StaffLaserBeamSegment> _onCompleteCallback;

        /// <summary>
        /// Cancels active beam timers when disabled.
        /// </summary>
        private void OnDisable()
        {
            CancelLifetime();
            _isActive = false;
        }

        /// <summary>
        /// Keeps both endpoints tethered and smoothly unrolls the tiled beam without pixel stretching.
        /// </summary>
        private void Update()
        {
            if (!_isActive)
            {
                return;
            }

            _elapsedLifetime += Time.deltaTime;
            UpdateGeometry();
        }

        /// <summary>
        /// Updates world position, rotation, and tiled width from live endpoints with unroll progression.
        /// </summary>
        private void UpdateGeometry()
        {
            if (_beamRenderer == null)
            {
                return;
            }

            Vector3 startPosition;
            if (_startTransform != null && _startTransform.gameObject.activeInHierarchy)
            {
                startPosition = _startTransform.position;
            }
            else
            {
                _startTransform = null;
                startPosition = _startFallbackPosition;
            }

            Vector3 endPosition;
            if (_endTransform != null && _endTransform.gameObject.activeInHierarchy)
            {
                endPosition = _endTransform.position;
            }
            else
            {
                _endTransform = null;
                endPosition = _endFallbackPosition;
            }

            _startFallbackPosition = startPosition;
            _endFallbackPosition = endPosition;

            Vector2 delta = endPosition - startPosition;
            float targetDistance = delta.magnitude;

            transform.position = startPosition;
            if (targetDistance > 0.0001f)
            {
                transform.right = delta / targetDistance;
            }

            float unrollFactor = _unrollDuration > 0.0001f
                ? Mathf.Clamp01(_elapsedLifetime / _unrollDuration)
                : 1f;
            _beamRenderer.size = new Vector2(targetDistance * unrollFactor, _beamHeightWorld);
        }

        /// <summary>
        /// Holds the beam active for the requested lifetime and notifies its owning pool upon completion.
        /// </summary>
        /// <param name="lifetimeSeconds">Total active duration before releasing back to pool.</param>
        /// <param name="token">Cancellation token bound to this activation.</param>
        private async UniTask RunLifetimeAsyncOP(float lifetimeSeconds, CancellationToken token)
        {
            try
            {
                await UniTask.Delay(TimeSpan.FromSeconds(Mathf.Max(0.05f, lifetimeSeconds)), cancellationToken: token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (this != null && _isActive)
            {
                Action<StaffLaserBeamSegment> callback = _onCompleteCallback;
                ForceResetOP();
                callback?.Invoke(this);
            }
        }

        /// <summary>
        /// Cancels and disposes the active lifetime CancellationTokenSource.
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
        /// Activates this pooled tiled laser segment tethered between start and end targets.
        /// </summary>
        /// <param name="startTransform">Live origin transform (muzzle or previous enemy); may be null.</param>
        /// <param name="startFallbackPosition">Fallback world position if origin transform becomes inactive.</param>
        /// <param name="endTransform">Live destination enemy transform; may be null.</param>
        /// <param name="endFallbackPosition">Fallback world position if destination transform becomes inactive.</param>
        /// <param name="lifetimeSeconds">Total visible duration in seconds.</param>
        /// <param name="onComplete">Pool release callback invoked when lifetime finishes.</param>
        public void ActivateOP(
            Transform startTransform,
            Vector3 startFallbackPosition,
            Transform endTransform,
            Vector3 endFallbackPosition,
            float lifetimeSeconds,
            Action<StaffLaserBeamSegment> onComplete)
        {
            CancelLifetime();

            _startTransform = startTransform;
            _endTransform = endTransform;
            _startFallbackPosition = startFallbackPosition;
            _endFallbackPosition = endFallbackPosition;
            _elapsedLifetime = 0f;
            _onCompleteCallback = onComplete;
            _isActive = true;

            gameObject.SetActive(true);
            UpdateGeometry();

            if (_beamAnimator != null && _beamAnimator.isActiveAndEnabled)
            {
                _beamAnimator.Play(_beamStateHash, 0, 0f);
            }

            _lifetimeCts = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
            RunLifetimeAsyncOP(lifetimeSeconds, _lifetimeCts.Token).Forget();
        }

        /// <summary>
        /// Immediately cancels timers and clears references so the segment returns cleanly to its ObjectPool.
        /// </summary>
        public void ForceResetOP()
        {
            CancelLifetime();
            _isActive = false;
            _startTransform = null;
            _endTransform = null;
            _onCompleteCallback = null;

            if (_beamRenderer != null)
            {
                _beamRenderer.size = new Vector2(0f, _beamHeightWorld);
            }
        }
    }
}
