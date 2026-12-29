using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Shared.Enums;
using UnityEngine;

namespace Gameplay.Weapons
{
    /// <summary>
    /// Maps an affliction type to the sprite sequence used when that affliction is active.
    /// </summary>
    [Serializable]
    public struct AfflictionSpriteMapping
    {
        public AfflictionType AfflictionType;
        public List<Sprite> Sprites;
    }

    /// <summary>
    /// Drives frame-by-frame affliction sprite playback on a weapon SpriteRenderer.
    /// </summary>
    public class WeaponAfflictionSprite : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SpriteRenderer _spriteRenderer;

        [Header("Affliction Sprites")]
        [SerializeField] private List<AfflictionSpriteMapping> _afflictionSprites = new();
        [SerializeField] private float _fps = 12f;

        private int _animationVersion;
        private List<Sprite> _activeSprites;

        /// <summary>
        /// Resumes the active affliction sprite loop when re-enabled.
        /// </summary>
        private void OnEnable()
        {
            if (_activeSprites != null && _activeSprites.Count > 0 && _spriteRenderer != null)
            {
                _animationVersion++;
                PlayAnimationAsync(_activeSprites, _animationVersion).Forget();
            }
        }

        /// <summary>
        /// Pauses the running sprite loop when disabled while preserving _activeSprites for re-enable.
        /// </summary>
        private void OnDisable()
        {
            _animationVersion++;
        }

        /// <summary>
        /// Plays the frame-by-frame sprite sequence asynchronously while the animation version remains current.
        /// </summary>
        /// <param name="sprites">Sprites to cycle through.</param>
        /// <param name="version">Version guard used to cancel stale loops.</param>
        private async UniTaskVoid PlayAnimationAsync(List<Sprite> sprites, int version)
        {
            int frameIndex = 0;
            int delayMilliseconds = Mathf.RoundToInt(1000f / Mathf.Max(1f, _fps));

            while (version == _animationVersion && this != null && isActiveAndEnabled && _spriteRenderer != null)
            {
                _spriteRenderer.sprite = sprites[frameIndex];
                frameIndex = (frameIndex + 1) % sprites.Count;

                bool isCanceled = await UniTask
                    .Delay(delayMilliseconds, cancellationToken: this.GetCancellationTokenOnDestroy())
                    .SuppressCancellationThrow();

                if (isCanceled)
                {
                    return;
                }
            }
        }

        /// <summary>
        /// Returns whether a non-empty sprite sequence is configured for the requested affliction type.
        /// </summary>
        /// <param name="type">Affliction type to check.</param>
        public bool HasSpritesFor(AfflictionType type)
        {
            if (_afflictionSprites == null)
            {
                return false;
            }

            foreach (AfflictionSpriteMapping mapping in _afflictionSprites)
            {
                if (mapping.AfflictionType == type && mapping.Sprites != null && mapping.Sprites.Count > 0)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Starts playing the sprite sequence mapped to the requested affliction type.
        /// </summary>
        /// <param name="type">Active weapon affliction type.</param>
        public void UpdateSprite(AfflictionType type)
        {
            if (_spriteRenderer == null)
            {
                Debug.LogWarning($"[WeaponAfflictionSprite] SpriteRenderer is null on {gameObject.name}", this);
                return;
            }

            if (_afflictionSprites == null)
            {
                StopAnimation();
                Debug.LogWarning($"[WeaponAfflictionSprite] Affliction sprite list is null on {gameObject.name}", this);
                return;
            }

            foreach (AfflictionSpriteMapping mapping in _afflictionSprites)
            {
                if (mapping.AfflictionType == type)
                {
                    if (mapping.Sprites == null || mapping.Sprites.Count == 0)
                    {
                        StopAnimation();
                        Debug.LogWarning($"[WeaponAfflictionSprite] No sprites assigned for {type}", this);
                        return;
                    }

                    _activeSprites = mapping.Sprites;
                    _animationVersion++;
                    PlayAnimationAsync(mapping.Sprites, _animationVersion).Forget();
                    return;
                }
            }

            StopAnimation();
            Debug.LogWarning($"[WeaponAfflictionSprite] No sprite mapping found for AfflictionType: {type} on {gameObject.name}", this);
        }

        /// <summary>
        /// Cancels any active sprite-swap loop and clears cached sprites so an Animator can drive the SpriteRenderer cleanly.
        /// </summary>
        public void StopAnimation()
        {
            _activeSprites = null;
            _animationVersion++;
        }
    }
}
