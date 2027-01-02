using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Shared.Events;
using UnityEngine;

namespace Gameplay.Enemies
{
    public class EnemyVisuals : MonoBehaviour
    {
        private static readonly int VelocityXHash = Animator.StringToHash("VelocityX");
        private static readonly int VelocityYHash = Animator.StringToHash("VelocityY");

        [Header("Material References")]
        [SerializeField] private Material _hitMaterial;
        [SerializeField] private Material _defaultMaterial;

        [Header("References")]
        [SerializeField] private Animator _animator;
        [SerializeField] private SpriteRenderer _spriteRenderer;

        private EnemyStats _enemyStats;
        private CancellationTokenSource _hitEffectCts;
        private Color _defaultTintColor = Color.white;
        private bool _hasCapturedDefaultTint;

        /// <summary>
        /// Ensures SpriteRenderer is cached and captures its authored default tint color.
        /// </summary>
        private void Awake()
        {
            CaptureDefaultTintIfNeeded();
        }

        private void OnDisable()
        {
            if (_hitEffectCts != null)
            {
                _hitEffectCts.Cancel();
                _hitEffectCts.Dispose();
                _hitEffectCts = null;
            }

            if (_spriteRenderer != null)
            {
                if (_defaultMaterial != null)
                {
                    _spriteRenderer.material = _defaultMaterial;
                }
                CaptureDefaultTintIfNeeded();
                _spriteRenderer.color = _defaultTintColor;
            }
        }

        /// <summary>
        /// Lazily captures the authored SpriteRenderer tint regardless of Awake execution order.
        /// </summary>
        private void CaptureDefaultTintIfNeeded()
        {
            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponent<SpriteRenderer>();
            }

            if (!_hasCapturedDefaultTint && _spriteRenderer != null)
            {
                _defaultTintColor = _spriteRenderer.color;
                _hasCapturedDefaultTint = true;
            }
        }

        /// <summary>
        /// Flashes the hit material briefly on the enemy SpriteRenderer.
        /// </summary>
        private async UniTask HitEffectAsync(CancellationToken token)
        {
            if (_hitMaterial != null && _spriteRenderer != null)
            {
                try
                {
                    _spriteRenderer.material = _hitMaterial;
                    await UniTask.Delay(150, cancellationToken: token);
                    if (_spriteRenderer != null)
                        _spriteRenderer.material = _defaultMaterial;
                }
                catch (OperationCanceledException)
                {
                }
                catch (Exception e) when (e is MissingReferenceException || e is ObjectDisposedException)
                {
                    Debug.Log("Entity Dead");
                }
            }
        }

        /// <summary>
        /// Initializes the reference to EnemyStats for config-driven audio.
        /// </summary>
        public void Initialize(EnemyStats enemyStats)
        {
            _enemyStats = enemyStats;
        }

        /// <summary>
        /// Plays the configured hit sound effect and triggers the brief hit flash material.
        /// </summary>
        public void PlayHitEffectAndSound()
        {
            if (_enemyStats != null && _enemyStats.Config != null && _enemyStats.Config.HitSFX != null)
            {
                Events_Sound.PlaySoundWithVolume?.Invoke(_enemyStats.Config.HitSFX, _enemyStats.Config.HitSFXVolume);
            }

            if (_hitEffectCts != null)
            {
                _hitEffectCts.Cancel();
                _hitEffectCts.Dispose();
            }
            _hitEffectCts = new CancellationTokenSource();
            HitEffectAsync(_hitEffectCts.Token).Forget();
        }

        /// <summary>
        /// Sets directional movement parameters on the Animator BlendTree.
        /// </summary>
        public void SetAnimationVelocity(float x, float y)
        {
            if (_animator != null)
            {
                _animator.SetFloat(VelocityXHash, x);
                _animator.SetFloat(VelocityYHash, y);
            }
        }

        /// <summary>
        /// Sets the Animator playback speed multiplier.
        /// </summary>
        public void SetAnimationSpeed(float speed)
        {
            if (_animator != null)
            {
                _animator.speed = speed;
            }
        }

        /// <summary>
        /// Fires a cached trigger parameter on the Animator.
        /// </summary>
        public void SetTrigger(int triggerHash)
        {
            if (_animator != null)
            {
                _animator.SetTrigger(triggerHash);
            }
        }

        /// <summary>
        /// Clears a cached trigger parameter on the Animator.
        /// </summary>
        public void ResetTrigger(int triggerHash)
        {
            if (_animator != null)
            {
                _animator.ResetTrigger(triggerHash);
            }
        }

        /// <summary>
        /// Sets a cached boolean parameter on the Animator.
        /// </summary>
        public void SetBool(int paramHash, bool value)
        {
            if (_animator != null)
            {
                _animator.SetBool(paramHash, value);
            }
        }

        /// <summary>
        /// Sets a cached float parameter on the Animator.
        /// </summary>
        public void SetFloat(int paramHash, float value)
        {
            if (_animator != null)
            {
                _animator.SetFloat(paramHash, value);
            }
        }

        /// <summary>
        /// Returns true if the assigned Animator Controller defines a parameter matching the given hash.
        /// </summary>
        public bool HasAnimatorParameter(int paramHash)
        {
            if (_animator == null || _animator.runtimeAnimatorController == null)
            {
                return false;
            }

            foreach (AnimatorControllerParameter param in _animator.parameters)
            {
                if (param.nameHash == paramHash)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Applies a multiplicative tint color to the enemy sprite.
        /// </summary>
        public void SetTintColor(Color tintColor)
        {
            CaptureDefaultTintIfNeeded();
            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = tintColor;
            }
        }

        /// <summary>
        /// Restores the authored sprite tint color captured before any runtime tint change.
        /// </summary>
        public void ResetTintColor()
        {
            CaptureDefaultTintIfNeeded();
            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = _defaultTintColor;
            }
        }

        /// <summary>
        /// Sets horizontal sprite mirroring on the SpriteRenderer.
        /// </summary>
        public void SetFlipX(bool flipX)
        {
            if (_spriteRenderer != null)
            {
                _spriteRenderer.flipX = flipX;
            }
        }

#if UNITY_EDITOR
        /// <summary>
        /// Wires material, Animator, and SpriteRenderer references from Editor builder scripts.
        /// </summary>
        public void EditorSetup(Material hit, Material def, Animator anim, SpriteRenderer sr)
        {
            _hitMaterial = hit;
            _defaultMaterial = def;
            _animator = anim;
            _spriteRenderer = sr;
        }
#endif
    }
}
