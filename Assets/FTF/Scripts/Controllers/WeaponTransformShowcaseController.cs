using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Data;
using Data.Upgrades;
using Gameplay.UI;
using PrimeTween;
using Shared.Constants;
using Shared.Enums;
using Shared.Events;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.EventSystems;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.UI;

namespace Controllers
{
    /// <summary>
    /// Plays paused, unscaled-time elemental weapon transformation showcases with PrimeTween juice and Addressables configs.
    /// </summary>
    public class WeaponTransformShowcaseController : MonoBehaviour, IPointerClickHandler
    {
        [Header("Panel & Overlay References")]
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private Image _backdropDimmerImage;
        [SerializeField] private Image _impactFlashOverlayImage;
        [SerializeField] private Image _screenFlashOverlayImage;

        [Header("Transform & Shockwave References")]
        [SerializeField] private RectTransform _cameraShakeContainer;
        [SerializeField] private Image _shockwaveRingImage;
        [SerializeField] private Animator _shockwaveRingAnimator;
        [SerializeField] private Image _weaponTransformImage;
        [SerializeField] private Animator _weaponTransformAnimator;
        [SerializeField] private WeaponTransformEventRelay _eventRelay;

        [Header("Reveal Banner")]
        [SerializeField] private TMP_Text _revealTitleText;

        private static readonly int _playTransformStateHash = Animator.StringToHash("PlayTransform");
        private static readonly int _playIdleStateHash = Animator.StringToHash("PlayIdle");
        private static readonly int _idleHiddenStateHash = Animator.StringToHash("Idle_Hidden");
        private static readonly int _playRingStateHash = Animator.StringToHash("PlayRing");
        private static readonly Color _backdropBaseColor = new Color(0.0784f, 0.0549f, 0.1098f, 0f);
        private static readonly Color _impactColor1 = new Color(0.0941f, 0.0784f, 0.1451f, 0.94f);
        private static readonly Color _impactColor2 = new Color(0.2392f, 0.2078f, 0.3098f, 0.94f);

        private readonly List<WeaponTransformConfig> _configsList = new List<WeaponTransformConfig>();
        private readonly List<AsyncOperationHandle> _activeRunHandlesList = new List<AsyncOperationHandle>();
        private readonly List<Tween> _activeTweensList = new List<Tween>();

        private AsyncOperationHandle<IList<WeaponTransformConfig>> _configsHandle;
        private CancellationTokenSource _showcaseCts;
        private UniTaskCompletionSource _transformCompleteTcs;
        private UniTaskCompletionSource _tapDismissTcs;

        private WeaponTransformConfig _activeConfig;
        private WeaponConfig _pendingWeapon;
        private UpgradeAfflictionData _pendingAfflictionData;
        private Tween _cameraShakeTween;
        private Tween _floatBobTween;
        private Tween _weaponScaleTween;
        private Tween _revealScaleTween;
        private Tween _revealAlphaTween;
        private Vector3 _cameraShakeOrigin;
        private Vector3 _weaponRestLocalPos;
        private Vector2 _weaponRestSizeDelta;
        private float _previousTimeScale = 1f;
        private float _activePlaybackSpeed = 1f;
        private float _activeShockwaveClipLength = 0.54f;
        private bool _resetToNormalTimeScale;
        private bool _isPlaying;
        private bool _canTapDismiss;
        private bool _hasAppliedAffliction;

        /// <summary>
        /// Caches the resting local position of the shake container.
        /// </summary>
        private void Awake()
        {
            if (_cameraShakeContainer != null)
            {
                _cameraShakeOrigin = _cameraShakeContainer.localPosition;
            }

            if (_weaponTransformImage != null)
            {
                _weaponRestLocalPos = _weaponTransformImage.rectTransform.localPosition;
                _weaponRestSizeDelta = _weaponTransformImage.rectTransform.sizeDelta;
            }
        }

        /// <summary>
        /// Subscribes to upgrade showcase, game lifecycle, and Animation Event relay signals.
        /// </summary>
        private void OnEnable()
        {
            Events_Upgrades.OnTryPlayWeaponTransformShowcase += HandleTryPlayShowcase;
            Events_Upgrades.OnTryPlayWeaponTransformPreview += HandleTryPlayPreview;
            Events_Game.OnGameRestarted += HandleGameExitOrRestart;
            Events_Game.OnGameExited += HandleGameExitOrRestart;

            if (_eventRelay != null)
            {
                _eventRelay.OnFractureStartEvent += HandleFractureStart;
                _eventRelay.OnShatterBurstEvent += HandleShatterBurst;
                _eventRelay.OnShardsFloatEvent += HandleShardsFloat;
                _eventRelay.OnChargeStartEvent += HandleChargeStart;
                _eventRelay.OnVacuumHitstopEvent += HandleVacuumHitstop;
                _eventRelay.OnImpactFrame1Event += HandleImpactFrame1;
                _eventRelay.OnImpactFrame2Event += HandleImpactFrame2;
                _eventRelay.OnShockwaveBlastEvent += HandleShockwaveBlast;
                _eventRelay.OnRevealBannerEvent += HandleRevealBanner;
                _eventRelay.OnTransformCompleteEvent += HandleTransformComplete;
            }
        }

        /// <summary>
        /// Unsubscribes from all global and relay events.
        /// </summary>
        private void OnDisable()
        {
            Events_Upgrades.OnTryPlayWeaponTransformShowcase -= HandleTryPlayShowcase;
            Events_Upgrades.OnTryPlayWeaponTransformPreview -= HandleTryPlayPreview;
            Events_Game.OnGameRestarted -= HandleGameExitOrRestart;
            Events_Game.OnGameExited -= HandleGameExitOrRestart;

            if (_eventRelay != null)
            {
                _eventRelay.OnFractureStartEvent -= HandleFractureStart;
                _eventRelay.OnShatterBurstEvent -= HandleShatterBurst;
                _eventRelay.OnShardsFloatEvent -= HandleShardsFloat;
                _eventRelay.OnChargeStartEvent -= HandleChargeStart;
                _eventRelay.OnVacuumHitstopEvent -= HandleVacuumHitstop;
                _eventRelay.OnImpactFrame1Event -= HandleImpactFrame1;
                _eventRelay.OnImpactFrame2Event -= HandleImpactFrame2;
                _eventRelay.OnShockwaveBlastEvent -= HandleShockwaveBlast;
                _eventRelay.OnRevealBannerEvent -= HandleRevealBanner;
                _eventRelay.OnTransformCompleteEvent -= HandleTransformComplete;
            }

            if (_isPlaying)
            {
                ApplyAfflictionOnce();
                CancelShowcase();
                Time.timeScale = _resetToNormalTimeScale ? 1f : _previousTimeScale;
            }
        }

        /// <summary>
        /// Hides showcase visuals and preloads WeaponTransformConfig assets via Addressables.
        /// </summary>
        private void Start()
        {
            ResetVisualsImmediate();
            LoadConfigsAsyncAddress().Forget();
        }

        /// <summary>
        /// Cancels any running showcase, guarantees unpaused timeScale, and releases Addressables handles.
        /// </summary>
        private void OnDestroy()
        {
            _resetToNormalTimeScale = true;
            _pendingWeapon = null;
            _pendingAfflictionData = null;
            CancelShowcase();

            if (_isPlaying || Events_Upgrades.IsWeaponTransformShowcaseActive)
            {
                Time.timeScale = 1f;
                Events_Upgrades.SetWeaponTransformShowcaseActive(false);
                _isPlaying = false;
            }

            ReleaseActiveRunHandlesAddress();

            if (_configsHandle.IsValid())
            {
                Addressables.Release(_configsHandle);
                _configsHandle = default;
            }

            _configsList.Clear();
        }

        /// <summary>
        /// Loads all WeaponTransformConfig assets labeled with AddressableLabels.WeaponTransformConfig.
        /// </summary>
        private async UniTask LoadConfigsAsyncAddress()
        {
            AsyncOperationHandle<IList<IResourceLocation>> locationsHandle =
                Addressables.LoadResourceLocationsAsync(AddressableLabels.WeaponTransformConfig, typeof(WeaponTransformConfig));

            try
            {
                IList<IResourceLocation> locations =
                    await locationsHandle.ToUniTask(cancellationToken: this.GetCancellationTokenOnDestroy());

                if (locationsHandle.Status != AsyncOperationStatus.Succeeded || locations == null || locations.Count == 0)
                {
                    return;
                }

                _configsHandle = Addressables.LoadAssetsAsync<WeaponTransformConfig>(locations, null);
                IList<WeaponTransformConfig> loadedConfigs =
                    await _configsHandle.ToUniTask(cancellationToken: this.GetCancellationTokenOnDestroy());

                if (_configsHandle.Status == AsyncOperationStatus.Succeeded && loadedConfigs != null)
                {
                    _configsList.Clear();
                    for (int configIndex = 0; configIndex < loadedConfigs.Count; configIndex++)
                    {
                        WeaponTransformConfig config = loadedConfigs[configIndex];
                        if (config != null)
                        {
                            _configsList.Add(config);
                        }
                    }
                }
                else
                {
                    if (_configsHandle.IsValid())
                    {
                        Addressables.Release(_configsHandle);
                        _configsHandle = default;
                    }
                    Debug.LogError($"Failed to load WeaponTransformConfig assets with label '{AddressableLabels.WeaponTransformConfig}'.", this);
                }
            }
            catch (OperationCanceledException)
            {
                if (_configsHandle.IsValid())
                {
                    Addressables.Release(_configsHandle);
                    _configsHandle = default;
                }
            }
            catch (Exception exception)
            {
                if (_configsHandle.IsValid())
                {
                    Addressables.Release(_configsHandle);
                    _configsHandle = default;
                }
                Debug.LogException(exception, this);
            }
            finally
            {
                if (locationsHandle.IsValid())
                {
                    Addressables.Release(locationsHandle);
                }
            }
        }

        /// <summary>
        /// Attempts to start a showcase when a matching WeaponTransformConfig exists for the purchased upgrade.
        /// </summary>
        /// <param name="weapon">Weapon configuration receiving the affliction.</param>
        /// <param name="data">Selected affliction upgrade data.</param>
        private bool HandleTryPlayShowcase(WeaponConfig weapon, UpgradeAfflictionData data)
        {
            if (_isPlaying || weapon == null || data == null)
            {
                return false;
            }

            WeaponTransformConfig matchingConfig = FindMatchingConfig(weapon.WeaponClass, data.AfflictionType);
            if (matchingConfig == null)
            {
                return false;
            }

            PlayShowcaseAsyncAddress(matchingConfig, weapon, data).Forget();
            return true;
        }

        /// <summary>
        /// Attempts to start a preview-only showcase for the given weapon class and affliction without mutating WeaponConfig.
        /// </summary>
        /// <param name="weaponClass">Weapon class to preview.</param>
        /// <param name="afflictionType">Elemental affliction evolution to preview.</param>
        private bool HandleTryPlayPreview(WeaponClass weaponClass, AfflictionType afflictionType)
        {
            if (_isPlaying)
            {
                return false;
            }

            WeaponTransformConfig matchingConfig = FindMatchingConfig(weaponClass, afflictionType);
            if (matchingConfig == null)
            {
                return false;
            }

            PlayShowcaseAsyncAddress(matchingConfig, null, null).Forget();
            return true;
        }

        /// <summary>
        /// Looks up a loaded WeaponTransformConfig matching the weapon class and affliction type.
        /// </summary>
        /// <param name="weaponClass">Weapon class being evolved.</param>
        /// <param name="afflictionType">Target elemental affliction.</param>
        private WeaponTransformConfig FindMatchingConfig(WeaponClass weaponClass, AfflictionType afflictionType)
        {
            for (int configIndex = 0; configIndex < _configsList.Count; configIndex++)
            {
                WeaponTransformConfig config = _configsList[configIndex];
                if (config != null && config.WeaponClass == weaponClass && config.AfflictionType == afflictionType)
                {
                    return config;
                }
            }

            return null;
        }

        /// <summary>
        /// Runs the complete paused unscaled-time transformation sequence and restores state in finally.
        /// </summary>
        /// <param name="config">Matched transformation configuration asset.</param>
        /// <param name="weapon">Weapon configuration to upgrade behind the impact flash.</param>
        /// <param name="data">Affliction upgrade data containing the Addressables affliction key.</param>
        private async UniTaskVoid PlayShowcaseAsyncAddress(
            WeaponTransformConfig config,
            WeaponConfig weapon,
            UpgradeAfflictionData data)
        {
            CancelShowcase();
            _showcaseCts = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
            CancellationToken token = _showcaseCts.Token;

            _isPlaying = true;
            _canTapDismiss = false;
            _hasAppliedAffliction = false;
            _activeConfig = config;
            _pendingWeapon = weapon;
            _pendingAfflictionData = data;
            _activePlaybackSpeed = Mathf.Clamp(config.PlaybackSpeed > 0f ? config.PlaybackSpeed : 1f, 0.25f, 2f);
            _transformCompleteTcs = new UniTaskCompletionSource();
            _tapDismissTcs = null;

            _previousTimeScale = Time.timeScale;
            _resetToNormalTimeScale = false;
            Events_Upgrades.SetWeaponTransformShowcaseActive(true);
            Time.timeScale = 0f;

            if (_canvasGroup != null)
            {
                _canvasGroup.blocksRaycasts = true;
            }

            try
            {
                if (config.TransformAnimatorRef == null || !config.TransformAnimatorRef.RuntimeKeyIsValid())
                {
                    Debug.LogError($"WeaponTransformConfig '{config.name}' is missing TransformAnimatorRef.", this);
                    ApplyAfflictionOnce();
                    return;
                }

                AsyncOperationHandle<RuntimeAnimatorController> transformCtrlHandle =
                    config.TransformAnimatorRef.LoadAssetAsync<RuntimeAnimatorController>();
                _activeRunHandlesList.Add(transformCtrlHandle);
                RuntimeAnimatorController transformController = await transformCtrlHandle.ToUniTask(cancellationToken: token);

                if (transformController == null)
                {
                    Debug.LogError($"WeaponTransformConfig '{config.name}' failed to load TransformAnimatorRef.", this);
                    ApplyAfflictionOnce();
                    return;
                }

                RuntimeAnimatorController shockwaveController = null;
                if (config.ShockwaveAnimatorRef != null && config.ShockwaveAnimatorRef.RuntimeKeyIsValid())
                {
                    AsyncOperationHandle<RuntimeAnimatorController> shockwaveCtrlHandle =
                        config.ShockwaveAnimatorRef.LoadAssetAsync<RuntimeAnimatorController>();
                    _activeRunHandlesList.Add(shockwaveCtrlHandle);
                    shockwaveController = await shockwaveCtrlHandle.ToUniTask(cancellationToken: token);
                }

                Material shockwaveMaterial = null;
                if (config.ShockwaveMaterialRef != null && config.ShockwaveMaterialRef.RuntimeKeyIsValid())
                {
                    AsyncOperationHandle<Material> shockwaveMatHandle =
                        config.ShockwaveMaterialRef.LoadAssetAsync<Material>();
                    _activeRunHandlesList.Add(shockwaveMatHandle);
                    shockwaveMaterial = await shockwaveMatHandle.ToUniTask(cancellationToken: token);
                }

                _activeShockwaveClipLength = GetMaxClipLength(shockwaveController, 0.54f);

                if (token.IsCancellationRequested)
                {
                    return;
                }

                PrepareVisualsForStart(config, transformController, shockwaveController, shockwaveMaterial);

                if (_canvasGroup != null)
                {
                    _canvasGroup.alpha = 1f;
                    _canvasGroup.interactable = true;
                    _canvasGroup.blocksRaycasts = true;
                }

                if (_backdropDimmerImage != null)
                {
                    TrackTween(Tween.Alpha(_backdropDimmerImage, 0f, 0.72f, 0.15f, Ease.OutQuad, useUnscaledTime: true));
                }

                if (_weaponTransformAnimator != null)
                {
                    _weaponTransformAnimator.speed = _activePlaybackSpeed;
                    _weaponTransformAnimator.Play(_playTransformStateHash, 0, 0f);
                    _weaponTransformAnimator.Update(0f);
                }
                else
                {
                    ApplyAfflictionOnce();
                    _transformCompleteTcs.TrySetResult();
                }

                float transformClipLength = GetMaxClipLength(transformController, 5.265f);
                float safetyTimeoutSeconds = (transformClipLength + 0.8f) / _activePlaybackSpeed;
                await UniTask.WhenAny(
                    _transformCompleteTcs.Task,
                    UniTask.Delay(TimeSpan.FromSeconds(safetyTimeoutSeconds), DelayType.UnscaledDeltaTime, cancellationToken: token));

                ApplyAfflictionOnce();
                TryPlayRevealIdleLoop();

                _canTapDismiss = true;
                _tapDismissTcs = new UniTaskCompletionSource();
                float holdDuration = Mathf.Max(0.1f, config.RevealHoldSeconds);
                await UniTask.WhenAny(
                    _tapDismissTcs.Task,
                    UniTask.Delay(TimeSpan.FromSeconds(holdDuration), DelayType.UnscaledDeltaTime, cancellationToken: token));

                _canTapDismiss = false;
                float exitDuration = Mathf.Max(0.1f, config.ExitFadeDuration);
                if (_cameraShakeContainer != null)
                {
                    _cameraShakeTween.Stop();
                    _cameraShakeContainer.localPosition = _cameraShakeOrigin;
                    TrackTween(Tween.Scale(
                        _cameraShakeContainer,
                        Vector3.one * Mathf.Max(1f, config.ExitZoomScale),
                        exitDuration,
                        Ease.InCubic,
                        useUnscaledTime: true));
                }

                if (_revealTitleText != null)
                {
                    _revealScaleTween.Stop();
                    _revealScaleTween = Tween.Scale(
                        _revealTitleText.rectTransform,
                        Vector3.one * 1.25f,
                        exitDuration,
                        Ease.InCubic,
                        useUnscaledTime: true);
                    TrackTween(_revealScaleTween);
                }

                if (_canvasGroup != null)
                {
                    Tween fadeOutTween = Tween.Alpha(_canvasGroup, 0f, exitDuration, Ease.InQuad, useUnscaledTime: true);
                    TrackTween(fadeOutTween);
                    await fadeOutTween.ToYieldInstruction().ToUniTask(cancellationToken: token);
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                ApplyAfflictionOnce();
                Debug.LogException(exception, this);
            }
            finally
            {
                StopAllTrackedTweens();
                ResetVisualsImmediate();
                DetachRunAssets();
                ReleaseActiveRunHandlesAddress();

                _activeConfig = null;
                _pendingWeapon = null;
                _pendingAfflictionData = null;
                _transformCompleteTcs = null;
                _tapDismissTcs = null;
                _activePlaybackSpeed = 1f;
                _activeShockwaveClipLength = 0.54f;
                _canTapDismiss = false;
                _isPlaying = false;

                Time.timeScale = _resetToNormalTimeScale ? 1f : _previousTimeScale;
                _resetToNormalTimeScale = false;
                Events_Upgrades.SetWeaponTransformShowcaseActive(false);
                DisposeShowcaseCts();
            }
        }

        /// <summary>
        /// Configures all child UI elements, animators, colors, and text before starting playback.
        /// </summary>
        private void PrepareVisualsForStart(
            WeaponTransformConfig config,
            RuntimeAnimatorController transformController,
            RuntimeAnimatorController shockwaveController,
            Material shockwaveMaterial)
        {
            if (_cameraShakeContainer != null)
            {
                _cameraShakeContainer.localPosition = _cameraShakeOrigin;
                _cameraShakeContainer.localScale = Vector3.one;
            }

            if (_backdropDimmerImage != null)
            {
                _backdropDimmerImage.color = _backdropBaseColor;
                _backdropDimmerImage.raycastTarget = true;
            }

            if (_impactFlashOverlayImage != null)
            {
                Color impactClear = _impactColor1;
                impactClear.a = 0f;
                _impactFlashOverlayImage.color = impactClear;
            }

            if (_screenFlashOverlayImage != null)
            {
                Color flashClear = config.ScreenFlashColor;
                flashClear.a = 0f;
                _screenFlashOverlayImage.color = flashClear;
            }

            if (_weaponTransformImage != null)
            {
                _weaponTransformImage.rectTransform.localPosition = _weaponRestLocalPos;
                _weaponTransformImage.rectTransform.sizeDelta = _weaponRestSizeDelta;
                _weaponTransformImage.rectTransform.localScale = Vector3.one;
                _weaponTransformImage.enabled = true;
            }

            if (_weaponTransformAnimator != null)
            {
                _weaponTransformAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
                _weaponTransformAnimator.speed = _activePlaybackSpeed;
                _weaponTransformAnimator.runtimeAnimatorController = transformController;
                _weaponTransformAnimator.Rebind();
                _weaponTransformAnimator.Update(0f);
            }

            if (_shockwaveRingImage != null)
            {
                _shockwaveRingImage.enabled = false;
                _shockwaveRingImage.rectTransform.localScale = Vector3.one;
                _shockwaveRingImage.color = config.ShockwaveTintColor;
                _shockwaveRingImage.material = shockwaveMaterial;
            }

            if (_shockwaveRingAnimator != null)
            {
                _shockwaveRingAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
                _shockwaveRingAnimator.speed = _activePlaybackSpeed;
                _shockwaveRingAnimator.runtimeAnimatorController = shockwaveController;
            }

            if (_revealTitleText != null)
            {
                _revealTitleText.text = config.RevealTitle;
                Color titleHiddenColor = config.RevealTitleColor;
                titleHiddenColor.a = 0f;
                _revealTitleText.color = titleHiddenColor;
                _revealTitleText.rectTransform.localScale = Vector3.one * 0.6f;
            }
        }

        /// <summary>
        /// Immediately hides the showcase overlay and restores default child transforms.
        /// </summary>
        private void ResetVisualsImmediate()
        {
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 0f;
                _canvasGroup.interactable = false;
                _canvasGroup.blocksRaycasts = false;
            }

            if (_cameraShakeContainer != null)
            {
                _cameraShakeContainer.localPosition = _cameraShakeOrigin;
                _cameraShakeContainer.localScale = Vector3.one;
            }

            if (_backdropDimmerImage != null)
            {
                _backdropDimmerImage.color = _backdropBaseColor;
                _backdropDimmerImage.raycastTarget = false;
            }

            if (_impactFlashOverlayImage != null)
            {
                Color impactClear = _impactColor1;
                impactClear.a = 0f;
                _impactFlashOverlayImage.color = impactClear;
            }

            if (_screenFlashOverlayImage != null)
            {
                Color flashColor = _screenFlashOverlayImage.color;
                flashColor.a = 0f;
                _screenFlashOverlayImage.color = flashColor;
            }

            if (_shockwaveRingImage != null)
            {
                _shockwaveRingImage.enabled = false;
                _shockwaveRingImage.sprite = null;
                _shockwaveRingImage.rectTransform.localScale = Vector3.one;
            }

            if (_weaponTransformImage != null)
            {
                _weaponTransformImage.enabled = false;
                _weaponTransformImage.sprite = null;
                _weaponTransformImage.rectTransform.localPosition = _weaponRestLocalPos;
                _weaponTransformImage.rectTransform.sizeDelta = _weaponRestSizeDelta;
                _weaponTransformImage.rectTransform.localScale = Vector3.one;
            }

            if (_revealTitleText != null)
            {
                Color titleColor = _revealTitleText.color;
                titleColor.a = 0f;
                _revealTitleText.color = titleColor;
                _revealTitleText.rectTransform.localScale = Vector3.one * 0.6f;
            }
        }

        /// <summary>
        /// Resets Animators to Idle_Hidden and detaches dynamically loaded runtime controllers/materials.
        /// </summary>
        private void DetachRunAssets()
        {
            if (_weaponTransformAnimator != null)
            {
                if (_weaponTransformAnimator.isActiveAndEnabled && _weaponTransformAnimator.runtimeAnimatorController != null)
                {
                    _weaponTransformAnimator.Play(_idleHiddenStateHash, 0, 0f);
                }
                _weaponTransformAnimator.speed = 1f;
                _weaponTransformAnimator.runtimeAnimatorController = null;
            }

            if (_shockwaveRingAnimator != null)
            {
                if (_shockwaveRingAnimator.isActiveAndEnabled && _shockwaveRingAnimator.runtimeAnimatorController != null)
                {
                    _shockwaveRingAnimator.Play(_idleHiddenStateHash, 0, 0f);
                }
                _shockwaveRingAnimator.speed = 1f;
                _shockwaveRingAnimator.runtimeAnimatorController = null;
            }

            if (_shockwaveRingImage != null)
            {
                _shockwaveRingImage.sprite = null;
                _shockwaveRingImage.material = null;
            }

            if (_weaponTransformImage != null)
            {
                _weaponTransformImage.sprite = null;
                _weaponTransformImage.enabled = false;
            }
        }

        /// <summary>
        /// Hands off seamlessly from F19 (96x96) to the flickering elemental Idle loop (64x64) with zero pixel shift.
        /// </summary>
        private void TryPlayRevealIdleLoop()
        {
            if (_weaponTransformAnimator == null
                || !_weaponTransformAnimator.isActiveAndEnabled
                || _weaponTransformAnimator.runtimeAnimatorController == null
                || !_weaponTransformAnimator.HasState(0, _playIdleStateHash))
            {
                return;
            }

            if (_weaponTransformImage != null)
            {
                _weaponTransformImage.rectTransform.sizeDelta = _weaponRestSizeDelta * (64f / 96f);
            }

            _weaponTransformAnimator.speed = 1f;
            _weaponTransformAnimator.Play(_playIdleStateHash, 0, 0f);
            _weaponTransformAnimator.Update(0f);
        }

        /// <summary>
        /// Applies the pending weapon affliction once behind the impact flash.
        /// </summary>
        private void ApplyAfflictionOnce()
        {
            if (_hasAppliedAffliction || _pendingWeapon == null || _pendingAfflictionData == null)
            {
                return;
            }

            _hasAppliedAffliction = true;
            _pendingWeapon.AddAffliction(_pendingAfflictionData.AfflictionKey).Forget();
        }

        /// <summary>
        /// Releases all Addressables handles acquired during the current showcase run.
        /// </summary>
        private void ReleaseActiveRunHandlesAddress()
        {
            for (int handleIndex = 0; handleIndex < _activeRunHandlesList.Count; handleIndex++)
            {
                AsyncOperationHandle handle = _activeRunHandlesList[handleIndex];
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
            }

            _activeRunHandlesList.Clear();
        }

        /// <summary>
        /// Tracks a PrimeTween instance so it can be cleanly stopped on cancel or teardown.
        /// </summary>
        /// <param name="tween">Tween instance to track.</param>
        private void TrackTween(Tween tween)
        {
            _activeTweensList.Add(tween);
        }

        /// <summary>
        /// Returns the longest clip duration in the supplied AnimatorController, or fallbackSeconds if empty.
        /// </summary>
        /// <param name="controller">Loaded transformation AnimatorController.</param>
        /// <param name="fallbackSeconds">Fallback duration when no clips are present.</param>
        private float GetMaxClipLength(RuntimeAnimatorController controller, float fallbackSeconds)
        {
            if (controller == null)
            {
                return fallbackSeconds;
            }

            AnimationClip[] clips = controller.animationClips;
            if (clips == null || clips.Length == 0)
            {
                return fallbackSeconds;
            }

            float maxLength = 0f;
            for (int clipIndex = 0; clipIndex < clips.Length; clipIndex++)
            {
                AnimationClip clip = clips[clipIndex];
                if (clip != null && clip.length > maxLength)
                {
                    maxLength = clip.length;
                }
            }

            return maxLength > 0f ? maxLength : fallbackSeconds;
        }

        /// <summary>
        /// Stops every tracked PrimeTween and clears the list.
        /// </summary>
        private void StopAllTrackedTweens()
        {
            _cameraShakeTween.Stop();
            _floatBobTween.Stop();
            _weaponScaleTween.Stop();
            _revealScaleTween.Stop();
            _revealAlphaTween.Stop();

            for (int tweenIndex = 0; tweenIndex < _activeTweensList.Count; tweenIndex++)
            {
                _activeTweensList[tweenIndex].Stop();
            }

            _activeTweensList.Clear();
        }

        /// <summary>
        /// Clears deferred affliction state, forces timeScale restoration to 1f, and cancels any active showcase on restart/exit.
        /// </summary>
        private void HandleGameExitOrRestart()
        {
            _resetToNormalTimeScale = true;
            _pendingWeapon = null;
            _pendingAfflictionData = null;
            CancelShowcase();
        }

        /// <summary>
        /// Stops any in-flight camera shake and snaps the container back to its origin before starting a new shake.
        /// </summary>
        /// <param name="strength">Local position shake amplitude.</param>
        /// <param name="baseDuration">Shake duration authored at 1.0x playback speed.</param>
        /// <param name="frequency">Oscillation frequency.</param>
        private void StartCameraShake(Vector3 strength, float baseDuration, float frequency)
        {
            if (_cameraShakeContainer == null)
            {
                return;
            }

            _cameraShakeTween.Stop();
            _cameraShakeContainer.localPosition = _cameraShakeOrigin;
            float scaledDuration = baseDuration / Mathf.Max(0.25f, _activePlaybackSpeed);
            _cameraShakeTween = Tween.ShakeLocalPosition(
                _cameraShakeContainer,
                strength,
                scaledDuration,
                frequency: frequency,
                useUnscaledTime: true);
            TrackTween(_cameraShakeTween);
        }

        /// <summary>
        /// Plays an SFX clip through Events_Sound when non-null.
        /// </summary>
        /// <param name="clip">Audio clip to play.</param>
        /// <param name="volume">Relative playback volume multiplier.</param>
        private void PlaySFX(AudioClip clip, float volume)
        {
            if (clip != null)
            {
                Events_Sound.PlaySoundWithVolume?.Invoke(clip, volume);
            }
        }

        /// <summary>
        /// Cancels any active showcase sequence (for game restart, exit, or destroy).
        /// </summary>
        private void CancelShowcase()
        {
            if (_showcaseCts == null)
            {
                return;
            }

            _showcaseCts.Cancel();
            _transformCompleteTcs?.TrySetCanceled();
            _tapDismissTcs?.TrySetCanceled();
        }

        /// <summary>
        /// Cancels and disposes the active showcase CancellationTokenSource so losing delays never outlive the run.
        /// </summary>
        private void DisposeShowcaseCts()
        {
            if (_showcaseCts == null)
            {
                return;
            }

            CancellationTokenSource activeCts = _showcaseCts;
            _showcaseCts = null;
            activeCts.Cancel();
            activeCts.Dispose();
        }

        /// <summary>
        /// Clears the monochrome impact overlay after a short unscaled beat.
        /// </summary>
        /// <param name="token">Cancellation token for the current showcase run.</param>
        private async UniTaskVoid ClearImpactFlashAfterDelayAsync(CancellationToken token)
        {
            try
            {
                double delayMs = 90.0 / Mathf.Max(0.25f, _activePlaybackSpeed);
                await UniTask.Delay(TimeSpan.FromMilliseconds(delayMs), DelayType.UnscaledDeltaTime, cancellationToken: token);
                if (_impactFlashOverlayImage != null)
                {
                    Color clearColor = _impactColor2;
                    clearColor.a = 0f;
                    _impactFlashOverlayImage.color = clearColor;
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        /// <summary>
        /// Hides the shockwave ring after its scaled playback completes.
        /// </summary>
        /// <param name="token">Cancellation token for the current showcase run.</param>
        private async UniTaskVoid HideShockwaveRingAfterDelayAsync(CancellationToken token)
        {
            try
            {
                float delaySeconds = _activeShockwaveClipLength / Mathf.Max(0.25f, _activePlaybackSpeed);
                await UniTask.Delay(TimeSpan.FromSeconds(delaySeconds), DelayType.UnscaledDeltaTime, cancellationToken: token);
                if (_shockwaveRingImage != null)
                {
                    _shockwaveRingImage.enabled = false;
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        /// <summary>
        /// Plays the subtle fracture micro-tremor and shatter anticipation SFX (F1).
        /// </summary>
        private void HandleFractureStart()
        {
            StartCameraShake(new Vector3(6f, 6f, 0f), 0.25f, 26f);

            if (_activeConfig != null)
            {
                PlaySFX(_activeConfig.ShatterSfx, 0.6f);
            }
        }

        /// <summary>
        /// Plays the shatter burst shake and stronger shatter SFX (F3).
        /// </summary>
        private void HandleShatterBurst()
        {
            StartCameraShake(new Vector3(11f, 11f, 0f), 0.28f, 28f);

            if (_activeConfig != null)
            {
                PlaySFX(_activeConfig.ShatterSfx, 0.95f);
            }
        }

        /// <summary>
        /// Gently bobs the floating broken shards in zero-G before elemental wisps arrive (F4).
        /// </summary>
        private void HandleShardsFloat()
        {
            if (_weaponTransformImage == null)
            {
                return;
            }

            _floatBobTween.Stop();
            _weaponTransformImage.rectTransform.localPosition = _weaponRestLocalPos;
            float halfCycleDuration = 0.65f / Mathf.Max(0.25f, _activePlaybackSpeed);
            _floatBobTween = Tween.LocalPositionY(
                _weaponTransformImage.rectTransform,
                _weaponRestLocalPos.y + 10f,
                halfCycleDuration,
                Ease.InOutSine,
                cycles: 2,
                cycleMode: CycleMode.Yoyo,
                useUnscaledTime: true);
            TrackTween(_floatBobTween);
        }

        /// <summary>
        /// Stops shard hover bob and plays the elemental charge-up SFX as star wisps spiral inward (F5).
        /// </summary>
        private void HandleChargeStart()
        {
            _floatBobTween.Stop();
            if (_weaponTransformImage != null)
            {
                _weaponTransformImage.rectTransform.localPosition = _weaponRestLocalPos;
            }

            if (_activeConfig != null)
            {
                PlaySFX(_activeConfig.ChargeSfx, 0.75f);
            }
        }

        /// <summary>
        /// Applies the pre-impact vacuum squeeze scale beat (F8).
        /// </summary>
        private void HandleVacuumHitstop()
        {
            if (_weaponTransformImage != null)
            {
                _weaponScaleTween.Stop();
                float duration = 0.28f / Mathf.Max(0.25f, _activePlaybackSpeed);
                _weaponScaleTween = Tween.Scale(
                    _weaponTransformImage.rectTransform,
                    Vector3.one * 0.88f,
                    duration,
                    Ease.InQuad,
                    useUnscaledTime: true);
                TrackTween(_weaponScaleTween);
            }
        }

        /// <summary>
        /// Flashes dark-slate backdrop #181425 with a sharp jolt on anime impact frame 1 (F10*).
        /// </summary>
        private void HandleImpactFrame1()
        {
            if (_impactFlashOverlayImage != null)
            {
                _impactFlashOverlayImage.color = _impactColor1;
            }

            StartCameraShake(new Vector3(10f, 10f, 0f), 0.18f, 32f);
        }

        /// <summary>
        /// Shifts impact backdrop to #3D354F on impact frame 2 (F11*) and clears after 90ms.
        /// </summary>
        private void HandleImpactFrame2()
        {
            if (_impactFlashOverlayImage != null)
            {
                _impactFlashOverlayImage.color = _impactColor2;
            }

            if (_showcaseCts != null)
            {
                ClearImpactFlashAfterDelayAsync(_showcaseCts.Token).Forget();
            }
        }

        /// <summary>
        /// Triggers the F15* impact blast, weapon swap, radial flash, elastic punch, heavy shake, and shockwave ring.
        /// </summary>
        private void HandleShockwaveBlast()
        {
            ApplyAfflictionOnce();

            if (_activeConfig != null)
            {
                PlaySFX(_activeConfig.ImpactBlastSfx, 1.0f);
            }

            float speedScale = Mathf.Max(0.25f, _activePlaybackSpeed);

            if (_screenFlashOverlayImage != null && _activeConfig != null)
            {
                Color flashStart = _activeConfig.ScreenFlashColor;
                flashStart.a = 0.82f;
                _screenFlashOverlayImage.color = flashStart;
                TrackTween(Tween.Alpha(_screenFlashOverlayImage, 0f, 0.35f / speedScale, Ease.OutQuad, useUnscaledTime: true));
            }

            if (_weaponTransformImage != null)
            {
                _weaponScaleTween.Stop();
                _weaponTransformImage.rectTransform.localScale = Vector3.one * 1.26f;
                _weaponScaleTween = Tween.Scale(
                    _weaponTransformImage.rectTransform,
                    Vector3.one,
                    0.42f / speedScale,
                    Ease.OutBack,
                    useUnscaledTime: true);
                TrackTween(_weaponScaleTween);
            }

            StartCameraShake(new Vector3(20f, 20f, 0f), 0.48f, 24f);

            if (_shockwaveRingImage != null && _shockwaveRingAnimator != null && _shockwaveRingAnimator.runtimeAnimatorController != null)
            {
                _shockwaveRingImage.enabled = true;
                _shockwaveRingImage.rectTransform.localScale = Vector3.one * 1.05f;
                _shockwaveRingAnimator.speed = speedScale;
                _shockwaveRingAnimator.Play(_playRingStateHash, 0, 0f);
                _shockwaveRingAnimator.Update(0f);
                TrackTween(Tween.Scale(
                    _shockwaveRingImage.rectTransform,
                    Vector3.one * 2.60f,
                    _activeShockwaveClipLength / speedScale,
                    Ease.OutQuad,
                    useUnscaledTime: true));

                if (_showcaseCts != null)
                {
                    HideShockwaveRingAfterDelayAsync(_showcaseCts.Token).Forget();
                }
            }
        }

        /// <summary>
        /// Pops in the reveal title banner with OutBack scale and alpha fade (F19).
        /// </summary>
        private void HandleRevealBanner()
        {
            if (_activeConfig != null)
            {
                PlaySFX(_activeConfig.RevealSfx, 0.9f);
            }

            if (_revealTitleText != null)
            {
                float speedScale = Mathf.Max(0.25f, _activePlaybackSpeed);
                _revealScaleTween.Stop();
                _revealAlphaTween.Stop();
                _revealTitleText.rectTransform.localScale = Vector3.one * 0.6f;
                _revealScaleTween = Tween.Scale(
                    _revealTitleText.rectTransform,
                    Vector3.one,
                    0.24f / speedScale,
                    Ease.OutBack,
                    useUnscaledTime: true);
                _revealAlphaTween = Tween.Alpha(
                    _revealTitleText,
                    0f,
                    1f,
                    0.18f / speedScale,
                    Ease.OutQuad,
                    useUnscaledTime: true);
                TrackTween(_revealScaleTween);
                TrackTween(_revealAlphaTween);
            }
        }

        /// <summary>
        /// Signals that the transformation AnimationClip finished playing.
        /// </summary>
        private void HandleTransformComplete()
        {
            _transformCompleteTcs?.TrySetResult();
        }

        /// <summary>
        /// Allows optional early tap-to-dismiss strictly during the reveal hold window.
        /// </summary>
        /// <param name="eventData">Pointer click payload.</param>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (_canTapDismiss)
            {
                _tapDismissTcs?.TrySetResult();
            }
        }
    }
}
