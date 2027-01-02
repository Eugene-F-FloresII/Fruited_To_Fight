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

        [Header("Intro Bolt VFX Pool (Optional)")]
        [SerializeField] private List<Image> _introBoltImagesList = new List<Image>();
        [SerializeField] private List<Animator> _introBoltAnimatorsList = new List<Animator>();

        [Header("Full-Screen Modular Layer References (Optional)")]
        [SerializeField] private RectTransform _floorStripContainer;
        [SerializeField] private List<Image> _floorTileImagesList = new List<Image>();
        [SerializeField] private List<Animator> _floorTileAnimatorsList = new List<Animator>();
        [SerializeField] private Image _floorSkirtImage;
        [SerializeField] private RectTransform _canopyStripContainer;
        [SerializeField] private List<Image> _canopyTileImagesList = new List<Image>();
        [SerializeField] private List<Animator> _canopyTileAnimatorsList = new List<Animator>();
        [SerializeField] private Image _canopySkirtImage;
        [SerializeField] private List<Image> _swarmWispImagesList = new List<Image>();
        [SerializeField] private List<Animator> _swarmWispAnimatorsList = new List<Animator>();
        [SerializeField] private Image _scytheImage;
        [SerializeField] private Animator _scytheAnimator;
        [SerializeField] private Image _cleaveSlashImage;
        [SerializeField] private Animator _cleaveSlashAnimator;
        [SerializeField] private List<Image> _scytheShardImagesList = new List<Image>();
        [SerializeField] private List<Animator> _scytheShardAnimatorsList = new List<Animator>();

        [Header("Reveal Banner")]
        [SerializeField] private TMP_Text _revealTitleText;
        [SerializeField] private TMP_Text _revealSubtitleText;

        private static readonly int _playTransformStateHash = Animator.StringToHash("PlayTransform");
        private static readonly int _playIdleStateHash = Animator.StringToHash("PlayIdle");
        private static readonly int _idleHiddenStateHash = Animator.StringToHash("Idle_Hidden");
        private static readonly int _playRingStateHash = Animator.StringToHash("PlayRing");
        private static readonly int _playBoltStateHash = Animator.StringToHash("PlayBolt");
        private static readonly int _playLoopStateHash = Animator.StringToHash("PlayLoop");
        private static readonly int _playScytheStateHash = Animator.StringToHash("PlayScythe");
        private static readonly int _playCleaveStateHash = Animator.StringToHash("PlayCleave");
        private static readonly int _playShardStateHash = Animator.StringToHash("PlayShard");
        private static readonly Color _backdropBaseColor = new Color(0.0784f, 0.0549f, 0.1098f, 0f);
        private static readonly Color _impactColor1 = new Color(0.0941f, 0.0784f, 0.1451f, 1f);
        private static readonly Color _impactColor2 = new Color(0.2392f, 0.2078f, 0.3098f, 1f);
        private static readonly List<float> _floorWispOrbitAnglesList = new List<float> { -2.55f, -2.05f, 2.55f, 2.05f, -0.58f, -1.08f, 0.58f, 1.08f };
        private static readonly List<float> _floorWispStartXsList = new List<float> { -420f, -300f, -180f, -70f, 70f, 180f, 300f, 420f };

        private readonly List<WeaponTransformConfig> _configsList = new List<WeaponTransformConfig>();
        private readonly List<AsyncOperationHandle> _activeRunHandlesList = new List<AsyncOperationHandle>();
        private readonly List<Tween> _activeTweensList = new List<Tween>();
        private readonly List<Tween> _modularTweensList = new List<Tween>();

        private AsyncOperationHandle<IList<WeaponTransformConfig>> _configsHandle;
        private CancellationTokenSource _showcaseCts;
        private CancellationTokenSource _preImpactCts;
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
        private Vector2 _introBoltRestSizeDelta = new Vector2(256f, 384f);
        private Vector2 _introBoltRestAnchoredPos = new Vector2(0f, 68f);
        private float _previousTimeScale = 1f;
        private float _activePlaybackSpeed = 1f;
        private float _activeShockwaveClipLength = 0.54f;
        private float _activeIntroBoltClipLength = 0.36f;
        private float _activeScytheClipLength = 0.56f;
        private float _activeCleaveClipLength = 0.22f;
        private float _activeShardClipLength = 0.48f;
        private bool _hasFloorLayerLoaded;
        private bool _hasCanopyLayerLoaded;
        private bool _hasWispLayerLoaded;
        private bool _hasScytheLayerLoaded;
        private bool _hasCleaveLayerLoaded;
        private bool _hasShardLayerLoaded;
        private bool _hasStartedFloorWisps;
        private bool _hasStartedScytheAct;
        private bool _wasInterruptedOnDisable;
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

            if (_introBoltImagesList != null && _introBoltImagesList.Count > 0 && _introBoltImagesList[0] != null)
            {
                _introBoltRestSizeDelta = _introBoltImagesList[0].rectTransform.sizeDelta;
                _introBoltRestAnchoredPos = _introBoltImagesList[0].rectTransform.anchoredPosition;
            }
        }

        /// <summary>
        /// Subscribes to upgrade showcase, game lifecycle, and Animation Event relay signals.
        /// </summary>
        private void OnEnable()
        {
            Events_Upgrades.OnTryPlayWeaponTransformShowcase += HandleTryPlayShowcase;
            Events_Upgrades.OnTryPlayWeaponTransformPreview += HandleTryPlayPreview;
            Events_Upgrades.OnTryPlayWeaponTransformPreviewById += HandleTryPlayPreviewById;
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
            Events_Upgrades.OnTryPlayWeaponTransformPreviewById -= HandleTryPlayPreviewById;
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
                _wasInterruptedOnDisable = true;
                ApplyAfflictionOnce();
                CancelShowcase();
                Events_Upgrades.SetWeaponTransformShowcaseActive(false);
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

            if (_isPlaying || _wasInterruptedOnDisable || Events_Upgrades.IsWeaponTransformShowcaseActive)
            {
                Time.timeScale = 1f;
                Events_Upgrades.SetWeaponTransformShowcaseActive(false);
                _isPlaying = false;
                _wasInterruptedOnDisable = false;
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
        /// Attempts to start a preview-only showcase for the given non-elemental ShowcaseId without mutating WeaponConfig.
        /// </summary>
        /// <param name="showcaseId">Configured ShowcaseId key (e.g., ShowcaseIds.DeathHawk).</param>
        private bool HandleTryPlayPreviewById(string showcaseId)
        {
            if (_isPlaying || string.IsNullOrWhiteSpace(showcaseId))
            {
                return false;
            }

            WeaponTransformConfig matchingConfig = FindMatchingConfigById(showcaseId);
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
            if (afflictionType == AfflictionType.None)
            {
                return null;
            }

            for (int configIndex = 0; configIndex < _configsList.Count; configIndex++)
            {
                WeaponTransformConfig config = _configsList[configIndex];
                if (config != null
                    && string.IsNullOrWhiteSpace(config.ShowcaseId)
                    && config.WeaponClass == weaponClass
                    && config.AfflictionType == afflictionType)
                {
                    return config;
                }
            }

            return null;
        }

        /// <summary>
        /// Looks up a loaded WeaponTransformConfig matching the given non-elemental ShowcaseId.
        /// </summary>
        /// <param name="showcaseId">Configured ShowcaseId key.</param>
        private WeaponTransformConfig FindMatchingConfigById(string showcaseId)
        {
            for (int configIndex = 0; configIndex < _configsList.Count; configIndex++)
            {
                WeaponTransformConfig config = _configsList[configIndex];
                if (config != null && string.Equals(config.ShowcaseId, showcaseId, StringComparison.OrdinalIgnoreCase))
                {
                    return config;
                }
            }

            return null;
        }

        /// <summary>
        /// Loads an optional RuntimeAnimatorController Addressables reference and tracks its handle for release.
        /// </summary>
        /// <param name="reference">Optional Addressables controller reference.</param>
        /// <param name="token">Cancellation token for the current showcase run.</param>
        private async UniTask<RuntimeAnimatorController> LoadOptionalControllerAsyncAddress(
            AssetReferenceT<RuntimeAnimatorController> reference,
            CancellationToken token)
        {
            if (reference == null || !reference.RuntimeKeyIsValid())
            {
                return null;
            }

            AsyncOperationHandle<RuntimeAnimatorController> handle = reference.LoadAssetAsync<RuntimeAnimatorController>();
            _activeRunHandlesList.Add(handle);
            return await handle.ToUniTask(cancellationToken: token);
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
            _preImpactCts = CancellationTokenSource.CreateLinkedTokenSource(_showcaseCts.Token);
            CancellationToken token = _showcaseCts.Token;

            _isPlaying = true;
            _wasInterruptedOnDisable = false;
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

                RuntimeAnimatorController shockwaveController =
                    await LoadOptionalControllerAsyncAddress(config.ShockwaveAnimatorRef, token);

                Material shockwaveMaterial = null;
                if (config.ShockwaveMaterialRef != null && config.ShockwaveMaterialRef.RuntimeKeyIsValid())
                {
                    AsyncOperationHandle<Material> shockwaveMatHandle =
                        config.ShockwaveMaterialRef.LoadAssetAsync<Material>();
                    _activeRunHandlesList.Add(shockwaveMatHandle);
                    shockwaveMaterial = await shockwaveMatHandle.ToUniTask(cancellationToken: token);
                }

                RuntimeAnimatorController introBoltController =
                    await LoadOptionalControllerAsyncAddress(config.IntroBoltAnimatorRef, token);
                RuntimeAnimatorController floorStripController =
                    await LoadOptionalControllerAsyncAddress(config.FloorStripAnimatorRef, token);
                RuntimeAnimatorController swarmWispController =
                    await LoadOptionalControllerAsyncAddress(config.SwarmWispAnimatorRef, token);
                RuntimeAnimatorController scytheController =
                    await LoadOptionalControllerAsyncAddress(config.ScytheAnimatorRef, token);
                RuntimeAnimatorController cleaveSlashController =
                    await LoadOptionalControllerAsyncAddress(config.CleaveSlashAnimatorRef, token);
                RuntimeAnimatorController scytheShardController =
                    await LoadOptionalControllerAsyncAddress(config.ScytheShardAnimatorRef, token);

                _activeShockwaveClipLength = GetMaxClipLength(shockwaveController, 0.54f);
                _activeIntroBoltClipLength = GetMaxClipLength(introBoltController, 0.36f);
                _activeScytheClipLength = GetMaxClipLength(scytheController, 0.56f);
                _activeCleaveClipLength = GetMaxClipLength(cleaveSlashController, 0.22f);
                _activeShardClipLength = GetMaxClipLength(scytheShardController, 0.48f);

                _hasFloorLayerLoaded = floorStripController != null && _floorStripContainer != null;
                _hasCanopyLayerLoaded = _hasFloorLayerLoaded && config.UseInvertedTopCanopy && _canopyStripContainer != null;
                _hasWispLayerLoaded = swarmWispController != null
                    && _swarmWispImagesList != null && _swarmWispImagesList.Count > 0
                    && _swarmWispAnimatorsList != null && _swarmWispAnimatorsList.Count > 0;
                _hasScytheLayerLoaded = scytheController != null && _scytheImage != null && _scytheAnimator != null;
                _hasCleaveLayerLoaded = cleaveSlashController != null && _cleaveSlashImage != null && _cleaveSlashAnimator != null;
                _hasShardLayerLoaded = scytheShardController != null
                    && _scytheShardImagesList != null && _scytheShardImagesList.Count > 0
                    && _scytheShardAnimatorsList != null && _scytheShardAnimatorsList.Count > 0;
                _hasStartedFloorWisps = false;
                _hasStartedScytheAct = false;

                if (token.IsCancellationRequested)
                {
                    return;
                }

                PrepareVisualsForStart(
                    config,
                    transformController,
                    shockwaveController,
                    shockwaveMaterial,
                    introBoltController,
                    floorStripController,
                    swarmWispController,
                    scytheController,
                    cleaveSlashController,
                    scytheShardController);

                if (_canvasGroup != null)
                {
                    _canvasGroup.alpha = 1f;
                    _canvasGroup.interactable = true;
                    _canvasGroup.blocksRaycasts = true;
                }

                if (_backdropDimmerImage != null)
                {
                    TrackTween(Tween.Alpha(_backdropDimmerImage, 0f, 0.86f, 0.15f, Ease.OutQuad, useUnscaledTime: true));
                }

                StartModularIntroLayers(config);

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

                if (introBoltController != null && config.IntroStrikeBeatsList != null && config.IntroStrikeBeatsList.Count > 0 && _preImpactCts != null)
                {
                    PlayIntroStrikesAsync(config, _preImpactCts.Token).Forget();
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
                _activeIntroBoltClipLength = 0.36f;
                _hasFloorLayerLoaded = false;
                _hasCanopyLayerLoaded = false;
                _hasWispLayerLoaded = false;
                _hasScytheLayerLoaded = false;
                _hasCleaveLayerLoaded = false;
                _hasShardLayerLoaded = false;
                _hasStartedFloorWisps = false;
                _hasStartedScytheAct = false;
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
            Material shockwaveMaterial,
            RuntimeAnimatorController introBoltController,
            RuntimeAnimatorController floorStripController,
            RuntimeAnimatorController swarmWispController,
            RuntimeAnimatorController scytheController,
            RuntimeAnimatorController cleaveSlashController,
            RuntimeAnimatorController scytheShardController)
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
                if (_weaponTransformAnimator.isActiveAndEnabled)
                {
                    _weaponTransformAnimator.Rebind();
                    _weaponTransformAnimator.Update(0f);
                }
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

            PrepareIntroBoltSlots(introBoltController);
            PrepareTileStripSlots(_floorStripContainer, _floorTileImagesList, _floorTileAnimatorsList, _floorSkirtImage, _hasFloorLayerLoaded ? floorStripController : null, config.FloorSkirtColor, -256f);
            PrepareTileStripSlots(_canopyStripContainer, _canopyTileImagesList, _canopyTileAnimatorsList, _canopySkirtImage, _hasCanopyLayerLoaded ? floorStripController : null, config.CanopySkirtColor, 0f);
            PrepareSlotPool(_swarmWispImagesList, _swarmWispAnimatorsList, _hasWispLayerLoaded ? swarmWispController : null);
            PrepareSingleOverlaySlot(_scytheImage, _scytheAnimator, _hasScytheLayerLoaded ? scytheController : null);
            PrepareSingleOverlaySlot(_cleaveSlashImage, _cleaveSlashAnimator, _hasCleaveLayerLoaded ? cleaveSlashController : null);
            PrepareSlotPool(_scytheShardImagesList, _scytheShardAnimatorsList, _hasShardLayerLoaded ? scytheShardController : null);

            if (_revealTitleText != null)
            {
                _revealTitleText.text = config.RevealTitle;
                Color titleHiddenColor = config.RevealTitleColor;
                titleHiddenColor.a = 0f;
                _revealTitleText.color = titleHiddenColor;
                _revealTitleText.rectTransform.localScale = Vector3.one * 0.6f;
            }

            if (_revealSubtitleText != null)
            {
                _revealSubtitleText.text = config.RevealSubtitle ?? string.Empty;
                Color subtitleHiddenColor = config.RevealSubtitleColor;
                subtitleHiddenColor.a = 0f;
                _revealSubtitleText.color = subtitleHiddenColor;
                _revealSubtitleText.rectTransform.localScale = Vector3.one;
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

            HideAllIntroBoltsImmediate();
            HideAllModularLayersImmediate();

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

            if (_revealSubtitleText != null)
            {
                Color subtitleColor = _revealSubtitleText.color;
                subtitleColor.a = 0f;
                _revealSubtitleText.color = subtitleColor;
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

            DetachIntroBoltAssets();
            DetachTileStripAssets(_floorStripContainer, _floorTileImagesList, _floorTileAnimatorsList);
            DetachTileStripAssets(_canopyStripContainer, _canopyTileImagesList, _canopyTileAnimatorsList);
            DetachSlotPoolAssets(_swarmWispImagesList, _swarmWispAnimatorsList);
            DetachSingleOverlayAssets(_scytheImage, _scytheAnimator);
            DetachSingleOverlayAssets(_cleaveSlashImage, _cleaveSlashAnimator);
            DetachSlotPoolAssets(_scytheShardImagesList, _scytheShardAnimatorsList);

            if (_weaponTransformImage != null)
            {
                _weaponTransformImage.sprite = null;
                _weaponTransformImage.enabled = false;
            }
        }

        /// <summary>
        /// Configures optional pre-wired intro bolt slots with the loaded bolt AnimatorController.
        /// </summary>
        /// <param name="introBoltController">Optional loaded intro bolt controller.</param>
        private void PrepareIntroBoltSlots(RuntimeAnimatorController introBoltController)
        {
            int imageCount = _introBoltImagesList != null ? _introBoltImagesList.Count : 0;
            int animatorCount = _introBoltAnimatorsList != null ? _introBoltAnimatorsList.Count : 0;
            int slotCount = Mathf.Max(imageCount, animatorCount);

            for (int slotIndex = 0; slotIndex < slotCount; slotIndex++)
            {
                if (slotIndex < imageCount && _introBoltImagesList[slotIndex] != null)
                {
                    Image boltImage = _introBoltImagesList[slotIndex];
                    boltImage.enabled = false;
                    boltImage.sprite = null;
                    boltImage.rectTransform.sizeDelta = _introBoltRestSizeDelta;
                    boltImage.rectTransform.anchoredPosition = _introBoltRestAnchoredPos;
                    boltImage.rectTransform.localScale = Vector3.one;
                }

                if (slotIndex < animatorCount && _introBoltAnimatorsList[slotIndex] != null)
                {
                    Animator boltAnimator = _introBoltAnimatorsList[slotIndex];
                    boltAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
                    boltAnimator.speed = _activePlaybackSpeed;
                    boltAnimator.runtimeAnimatorController = introBoltController;
                    if (introBoltController != null && boltAnimator.isActiveAndEnabled)
                    {
                        boltAnimator.Rebind();
                        boltAnimator.Update(0f);
                    }
                }
            }
        }

        /// <summary>
        /// Immediately hides all pre-wired intro bolt images and clears their sprites.
        /// </summary>
        private void HideAllIntroBoltsImmediate()
        {
            if (_introBoltImagesList == null)
            {
                return;
            }

            for (int slotIndex = 0; slotIndex < _introBoltImagesList.Count; slotIndex++)
            {
                Image boltImage = _introBoltImagesList[slotIndex];
                if (boltImage != null)
                {
                    boltImage.enabled = false;
                    boltImage.sprite = null;
                    boltImage.rectTransform.sizeDelta = _introBoltRestSizeDelta;
                    boltImage.rectTransform.anchoredPosition = _introBoltRestAnchoredPos;
                }
            }
        }

        /// <summary>
        /// Resets intro bolt Animators to Idle_Hidden and detaches their dynamically loaded controller.
        /// </summary>
        private void DetachIntroBoltAssets()
        {
            if (_introBoltAnimatorsList != null)
            {
                for (int slotIndex = 0; slotIndex < _introBoltAnimatorsList.Count; slotIndex++)
                {
                    Animator boltAnimator = _introBoltAnimatorsList[slotIndex];
                    if (boltAnimator != null)
                    {
                        if (boltAnimator.isActiveAndEnabled && boltAnimator.runtimeAnimatorController != null)
                        {
                            boltAnimator.Play(_idleHiddenStateHash, 0, 0f);
                        }
                        boltAnimator.speed = 1f;
                        boltAnimator.runtimeAnimatorController = null;
                    }
                }
            }

            HideAllIntroBoltsImmediate();
        }

        /// <summary>
        /// Plays optional timed intro VFX strikes (e.g. Thunder Hawk's 5-strike storm intro) across pre-wired bolt slots.
        /// </summary>
        /// <param name="config">Active transformation config supplying strike beats and flash color.</param>
        /// <param name="token">Cancellation token for the current showcase run.</param>
        private async UniTaskVoid PlayIntroStrikesAsync(WeaponTransformConfig config, CancellationToken token)
        {
            if (_introBoltImagesList == null || _introBoltAnimatorsList == null)
            {
                return;
            }

            int slotCount = Mathf.Min(_introBoltImagesList.Count, _introBoltAnimatorsList.Count);
            if (slotCount == 0 || config == null || config.IntroStrikeBeatsList == null)
            {
                return;
            }

            try
            {
                float speedScale = Mathf.Max(0.25f, _activePlaybackSpeed);
                float startUnscaledTime = Time.unscaledTime;

                for (int beatIndex = 0; beatIndex < config.IntroStrikeBeatsList.Count; beatIndex++)
                {
                    IntroStrikeBeat beat = config.IntroStrikeBeatsList[beatIndex];
                    if (beat == null)
                    {
                        continue;
                    }

                    float targetUnscaledTime = startUnscaledTime + (beat.DelaySeconds / speedScale);
                    float waitSeconds = targetUnscaledTime - Time.unscaledTime;
                    if (waitSeconds > 0f)
                    {
                        await UniTask.Delay(TimeSpan.FromSeconds(waitSeconds), DelayType.UnscaledDeltaTime, cancellationToken: token);
                    }

                    if (token.IsCancellationRequested)
                    {
                        return;
                    }

                    int slotIndex = beatIndex % slotCount;
                    Image boltImage = _introBoltImagesList[slotIndex];
                    Animator boltAnimator = _introBoltAnimatorsList[slotIndex];
                    if (boltImage == null || boltAnimator == null || !boltAnimator.isActiveAndEnabled || boltAnimator.runtimeAnimatorController == null)
                    {
                        continue;
                    }

                    if (config.FullScreenSpanBolts)
                    {
                        float panelHeight = _cameraShakeContainer != null ? _cameraShakeContainer.rect.height : 1920f;
                        float targetHeight = Mathf.Max(960f, panelHeight - 120f);
                        float aspect = _introBoltRestSizeDelta.x / Mathf.Max(1f, _introBoltRestSizeDelta.y);
                        boltImage.rectTransform.sizeDelta = new Vector2(targetHeight * aspect, targetHeight);
                        boltImage.rectTransform.anchoredPosition = new Vector2(beat.OffsetX, 0f);
                    }
                    else
                    {
                        boltImage.rectTransform.sizeDelta = _introBoltRestSizeDelta;
                        boltImage.rectTransform.anchoredPosition = new Vector2(beat.OffsetX, beat.OffsetY);
                    }
                    boltImage.enabled = true;
                    boltAnimator.speed = speedScale;
                    boltAnimator.Play(_playBoltStateHash, 0, 0f);
                    boltAnimator.Update(0f);

                    HideImageAfterDelayAsync(boltImage, _activeIntroBoltClipLength / speedScale, token).Forget();

                    if (beat.ShakeStrength > 0f)
                    {
                        StartCameraShake(new Vector3(beat.ShakeStrength, beat.ShakeStrength * 0.65f, 0f), 0.14f, 30f);
                    }

                    if (beat.FlashAlpha > 0f && _screenFlashOverlayImage != null)
                    {
                        Color flashStart = config.ScreenFlashColor;
                        flashStart.a = beat.FlashAlpha;
                        _screenFlashOverlayImage.color = flashStart;
                        TrackModularTween(Tween.Alpha(_screenFlashOverlayImage, 0f, 0.16f / speedScale, Ease.OutQuad, useUnscaledTime: true));
                    }

                    if (beat.PlayShatterSfx)
                    {
                        PlaySFX(config.ShatterSfx, 0.55f);
                    }
                }
            }
            catch (OperationCanceledException)
            {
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

            _weaponScaleTween.Stop();
            if (_weaponTransformImage != null)
            {
                _weaponTransformImage.rectTransform.localScale = Vector3.one;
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
            StopAllModularTweens();
        }

        /// <summary>
        /// Stops every tracked modular layer tween so impact frames stay 100% pure monochrome.
        /// </summary>
        private void StopAllModularTweens()
        {
            for (int tweenIndex = 0; tweenIndex < _modularTweensList.Count; tweenIndex++)
            {
                _modularTweensList[tweenIndex].Stop();
            }

            _modularTweensList.Clear();
        }

        /// <summary>
        /// Tracks a modular layer tween so it can be cleanly cancelled before F10* monochrome impact.
        /// </summary>
        /// <param name="tween">Tween instance driving a modular overlay layer.</param>
        private void TrackModularTween(Tween tween)
        {
            _modularTweensList.Add(tween);
        }

        /// <summary>
        /// Prepares a tiled floor or canopy strip container before showcase start.
        /// </summary>
        private void PrepareTileStripSlots(
            RectTransform container,
            List<Image> tileImagesList,
            List<Animator> tileAnimatorsList,
            Image skirtImage,
            RuntimeAnimatorController controller,
            Color skirtColor,
            float hiddenAnchoredY)
        {
            if (container == null)
            {
                return;
            }

            bool hasController = controller != null;
            container.anchoredPosition = new Vector2(0f, hiddenAnchoredY);
            container.gameObject.SetActive(hasController);

            if (skirtImage != null)
            {
                skirtImage.color = skirtColor;
                skirtImage.enabled = hasController;
            }

            if (tileImagesList == null || tileAnimatorsList == null)
            {
                return;
            }

            int slotCount = Mathf.Min(tileImagesList.Count, tileAnimatorsList.Count);
            for (int slotIndex = 0; slotIndex < slotCount; slotIndex++)
            {
                Image tileImage = tileImagesList[slotIndex];
                Animator tileAnimator = tileAnimatorsList[slotIndex];
                if (tileImage != null)
                {
                    tileImage.enabled = hasController;
                    Color tileColor = Color.white;
                    tileColor.a = hasController ? 1f : 0f;
                    tileImage.color = tileColor;
                }

                if (tileAnimator != null)
                {
                    tileAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
                    tileAnimator.speed = _activePlaybackSpeed;
                    tileAnimator.runtimeAnimatorController = controller;
                    if (hasController && tileAnimator.isActiveAndEnabled)
                    {
                        tileAnimator.Rebind();
                        tileAnimator.Update(0f);
                    }
                }
            }
        }

        /// <summary>
        /// Prepares a pool of modular sprite slots (wisps or shards) with an optional AnimatorController.
        /// </summary>
        private void PrepareSlotPool(
            List<Image> imagesList,
            List<Animator> animatorsList,
            RuntimeAnimatorController controller)
        {
            int imageCount = imagesList != null ? imagesList.Count : 0;
            int animatorCount = animatorsList != null ? animatorsList.Count : 0;
            int slotCount = Mathf.Max(imageCount, animatorCount);

            for (int slotIndex = 0; slotIndex < slotCount; slotIndex++)
            {
                if (slotIndex < imageCount && imagesList[slotIndex] != null)
                {
                    Image slotImage = imagesList[slotIndex];
                    slotImage.enabled = false;
                    slotImage.sprite = null;
                    slotImage.color = Color.white;
                    slotImage.rectTransform.localRotation = Quaternion.identity;
                    slotImage.rectTransform.localScale = Vector3.one;
                }

                if (slotIndex < animatorCount && animatorsList[slotIndex] != null)
                {
                    Animator slotAnimator = animatorsList[slotIndex];
                    slotAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
                    slotAnimator.speed = _activePlaybackSpeed;
                    slotAnimator.runtimeAnimatorController = controller;
                    if (controller != null && slotAnimator.isActiveAndEnabled)
                    {
                        slotAnimator.Rebind();
                        slotAnimator.Update(0f);
                    }
                }
            }
        }

        /// <summary>
        /// Prepares a single optional overlay slot (scythe or cleave slash).
        /// </summary>
        private void PrepareSingleOverlaySlot(Image overlayImage, Animator overlayAnimator, RuntimeAnimatorController controller)
        {
            if (overlayImage != null)
            {
                overlayImage.enabled = false;
                overlayImage.sprite = null;
                overlayImage.color = Color.white;
                overlayImage.rectTransform.localPosition = _weaponRestLocalPos;
                overlayImage.rectTransform.localRotation = Quaternion.identity;
                overlayImage.rectTransform.localScale = Vector3.one;
            }

            if (overlayAnimator != null)
            {
                overlayAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
                overlayAnimator.speed = _activePlaybackSpeed;
                overlayAnimator.runtimeAnimatorController = controller;
                if (controller != null && overlayAnimator.isActiveAndEnabled)
                {
                    overlayAnimator.Rebind();
                    overlayAnimator.Update(0f);
                }
            }
        }

        /// <summary>
        /// Starts floor/canopy slide-in and Death Soul Wraith perimeter swarm at showcase start.
        /// </summary>
        /// <param name="config">Active transformation configuration.</param>
        private void StartModularIntroLayers(WeaponTransformConfig config)
        {
            float speedScale = Mathf.Max(0.25f, _activePlaybackSpeed);

            if (_hasFloorLayerLoaded && _floorStripContainer != null)
            {
                PlayLoopOnAnimators(_floorTileAnimatorsList, _playLoopStateHash, speedScale);
                TrackModularTween(Tween.UIAnchoredPositionY(
                    _floorStripContainer,
                    -256f,
                    -42f,
                    0.34f / speedScale,
                    Ease.OutQuad,
                    useUnscaledTime: true));
            }

            if (_hasCanopyLayerLoaded && _canopyStripContainer != null)
            {
                PlayLoopOnAnimators(_canopyTileAnimatorsList, _playLoopStateHash, speedScale);
                TrackModularTween(Tween.UIAnchoredPositionY(
                    _canopyStripContainer,
                    0f,
                    -214f,
                    0.34f / speedScale,
                    Ease.OutQuad,
                    useUnscaledTime: true));
            }

            if (config.EnableExecutionerScytheAct && _hasWispLayerLoaded)
            {
                StartPerimeterWispSwarm(speedScale);
            }
        }

        /// <summary>
        /// Plays a looping state in exact frame lockstep across tiled strip Animators (zero tile-joint seams).
        /// </summary>
        private void PlayLoopOnAnimators(List<Animator> animatorsList, int stateHash, float speedScale)
        {
            if (animatorsList == null)
            {
                return;
            }

            for (int index = 0; index < animatorsList.Count; index++)
            {
                Animator tileAnimator = animatorsList[index];
                if (tileAnimator != null && tileAnimator.isActiveAndEnabled && tileAnimator.runtimeAnimatorController != null)
                {
                    tileAnimator.speed = speedScale;
                    tileAnimator.Play(stateHash, 0, 0f);
                    tileAnimator.Update(0f);
                }
            }
        }

        /// <summary>
        /// Spawns Death Soul Wraiths emerging around the viewport perimeter into a clean staggered orbit.
        /// </summary>
        /// <param name="speedScale">Playback speed multiplier.</param>
        private void StartPerimeterWispSwarm(float speedScale)
        {
            int count = Mathf.Min(_swarmWispImagesList.Count, _swarmWispAnimatorsList.Count);
            for (int index = 0; index < count; index++)
            {
                Image wispImage = _swarmWispImagesList[index];
                Animator wispAnimator = _swarmWispAnimatorsList[index];
                if (wispImage == null || wispAnimator == null || !wispAnimator.isActiveAndEnabled || wispAnimator.runtimeAnimatorController == null)
                {
                    continue;
                }

                float angle = (Mathf.PI * 2f * index) / Mathf.Max(1, count);
                float startRadiusX = 520f;
                float startRadiusY = 480f;
                float orbitRadiusX = index % 2 == 0 ? 250f : 205f;
                float orbitRadiusY = index % 2 == 0 ? 175f : 140f;

                Vector3 startPos = new Vector3(
                    _weaponRestLocalPos.x + Mathf.Cos(angle) * startRadiusX,
                    _weaponRestLocalPos.y + Mathf.Sin(angle) * startRadiusY,
                    0f);
                Vector3 orbitPos = new Vector3(
                    _weaponRestLocalPos.x + Mathf.Cos(angle) * orbitRadiusX,
                    _weaponRestLocalPos.y + Mathf.Sin(angle) * orbitRadiusY,
                    0f);

                wispImage.rectTransform.localPosition = startPos;
                wispImage.rectTransform.localRotation = startPos.x > _weaponRestLocalPos.x ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
                Color startColor = Color.white;
                startColor.a = 0f;
                wispImage.color = startColor;
                wispImage.enabled = true;

                wispAnimator.speed = speedScale;
                wispAnimator.Play(_playLoopStateHash, 0, (index % 6) / 6f);
                wispAnimator.Update(0f);

                TrackModularTween(Tween.Alpha(wispImage, 1f, 0.22f / speedScale, Ease.OutQuad, useUnscaledTime: true));
                TrackModularTween(Tween.LocalPosition(wispImage.rectTransform, orbitPos, 0.42f / speedScale, Ease.OutQuad, useUnscaledTime: true));
            }
        }

        /// <summary>
        /// Surges the floor/canopy strips upward and launches 8 wisps rising from the floor into orbit around the cracked gem.
        /// </summary>
        private void StartFloorWispsRise()
        {
            if (_hasStartedFloorWisps || !_hasWispLayerLoaded)
            {
                return;
            }

            _hasStartedFloorWisps = true;
            float speedScale = Mathf.Max(0.25f, _activePlaybackSpeed);

            if (_hasFloorLayerLoaded && _floorStripContainer != null)
            {
                TrackModularTween(Tween.UIAnchoredPositionY(
                    _floorStripContainer,
                    0f,
                    0.24f / speedScale,
                    Ease.OutQuad,
                    useUnscaledTime: true));
            }

            if (_hasCanopyLayerLoaded && _canopyStripContainer != null)
            {
                TrackModularTween(Tween.UIAnchoredPositionY(
                    _canopyStripContainer,
                    -256f,
                    0.24f / speedScale,
                    Ease.OutQuad,
                    useUnscaledTime: true));
            }

            float panelHalfHeight = _cameraShakeContainer != null ? _cameraShakeContainer.rect.height * 0.5f : 540f;
            float spawnY = -panelHalfHeight + 120f;
            int count = Mathf.Min(_swarmWispImagesList.Count, _swarmWispAnimatorsList.Count);

            for (int index = 0; index < count; index++)
            {
                Image wispImage = _swarmWispImagesList[index];
                Animator wispAnimator = _swarmWispAnimatorsList[index];
                if (wispImage == null || wispAnimator == null || !wispAnimator.isActiveAndEnabled || wispAnimator.runtimeAnimatorController == null)
                {
                    continue;
                }

                float startX = _floorWispStartXsList[index % _floorWispStartXsList.Count];
                float angle = _floorWispOrbitAnglesList[index % _floorWispOrbitAnglesList.Count];
                float orbitRadiusX = index % 2 == 0 ? 255f : 210f;
                float orbitRadiusY = index % 2 == 0 ? 175f : 140f;
                Vector3 orbitPos = new Vector3(
                    _weaponRestLocalPos.x + Mathf.Cos(angle) * orbitRadiusX,
                    _weaponRestLocalPos.y + Mathf.Sin(angle) * orbitRadiusY,
                    0f);

                wispImage.rectTransform.localPosition = new Vector3(startX, spawnY, 0f);
                wispImage.rectTransform.localRotation = startX > 0f ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
                wispImage.color = Color.white;
                wispImage.enabled = true;

                wispAnimator.speed = speedScale;
                wispAnimator.Play(_playLoopStateHash, 0, (index % 6) / 6f);
                wispAnimator.Update(0f);

                TrackModularTween(Tween.LocalPosition(
                    wispImage.rectTransform,
                    orbitPos,
                    0.30f / speedScale,
                    Ease.OutQuad,
                    startDelay: (index * 0.02f) / speedScale,
                    useUnscaledTime: true));
            }
        }

        /// <summary>
        /// Runs Death Hawk's Executioner Scythe swoop, full-viewport Cleave Slash, and 6-shard scatter beat.
        /// </summary>
        /// <param name="token">Cancellation token for the current showcase run.</param>
        private async UniTaskVoid PlayDeathScytheActAsync(CancellationToken token)
        {
            if (!_hasScytheLayerLoaded || _scytheImage == null || _scytheAnimator == null || !_scytheAnimator.isActiveAndEnabled)
            {
                return;
            }

            try
            {
                float speedScale = Mathf.Max(0.25f, _activePlaybackSpeed);
                Vector3 startPos = _weaponRestLocalPos + new Vector3(520f, 220f, 0f);
                Vector3 strikePos = _weaponRestLocalPos + new Vector3(-20f, 10f, 0f);

                _scytheImage.rectTransform.localPosition = startPos;
                _scytheImage.rectTransform.localRotation = Quaternion.identity;
                _scytheImage.color = Color.white;
                _scytheImage.enabled = true;
                _scytheAnimator.speed = speedScale;
                _scytheAnimator.Play(_playScytheStateHash, 0, 0f);
                _scytheAnimator.Update(0f);

                Tween swoopTween = Tween.LocalPosition(
                    _scytheImage.rectTransform,
                    strikePos,
                    0.18f / speedScale,
                    Ease.InCubic,
                    useUnscaledTime: true);
                TrackModularTween(swoopTween);

                await UniTask.Delay(TimeSpan.FromSeconds(0.18f / speedScale), DelayType.UnscaledDeltaTime, cancellationToken: token);

                if (token.IsCancellationRequested)
                {
                    return;
                }

                // Hide the unbroken scythe at the exact moment it shatters into the 6 flying shards
                _scytheImage.enabled = false;

                if (_hasCleaveLayerLoaded && _cleaveSlashImage != null && _cleaveSlashAnimator != null && _cleaveSlashAnimator.isActiveAndEnabled)
                {
                    _cleaveSlashImage.rectTransform.localPosition = _weaponRestLocalPos;
                    _cleaveSlashImage.color = Color.white;
                    _cleaveSlashImage.enabled = true;
                    _cleaveSlashAnimator.speed = speedScale;
                    _cleaveSlashAnimator.Play(_playCleaveStateHash, 0, 0f);
                    _cleaveSlashAnimator.Update(0f);
                    HideImageAfterDelayAsync(_cleaveSlashImage, _activeCleaveClipLength / speedScale, token).Forget();
                }

                StartCameraShake(new Vector3(14f, 12f, 0f), 0.22f, 30f);

                if (_screenFlashOverlayImage != null && _activeConfig != null)
                {
                    Color slashFlash = _activeConfig.ScreenFlashColor;
                    slashFlash.a = 0.55f;
                    _screenFlashOverlayImage.color = slashFlash;
                    TrackModularTween(Tween.Alpha(_screenFlashOverlayImage, 0f, 0.16f / speedScale, Ease.OutQuad, useUnscaledTime: true));
                }

                if (_hasShardLayerLoaded)
                {
                    int shardCount = Mathf.Min(_scytheShardImagesList.Count, _scytheShardAnimatorsList.Count);
                    for (int index = 0; index < shardCount; index++)
                    {
                        Image shardImage = _scytheShardImagesList[index];
                        Animator shardAnimator = _scytheShardAnimatorsList[index];
                        if (shardImage == null || shardAnimator == null || !shardAnimator.isActiveAndEnabled || shardAnimator.runtimeAnimatorController == null)
                        {
                            continue;
                        }

                        float angle = (Mathf.PI * 2f * index) / Mathf.Max(1, shardCount) + 0.35f;
                        Vector3 scatterPos = _weaponRestLocalPos + new Vector3(Mathf.Cos(angle) * 210f, Mathf.Sin(angle) * 165f, 0f);

                        shardImage.rectTransform.localPosition = _weaponRestLocalPos;
                        shardImage.color = Color.white;
                        shardImage.enabled = true;
                        shardAnimator.speed = speedScale;
                        shardAnimator.Play(_playShardStateHash, 0, 0f);
                        shardAnimator.Update(0f);

                        TrackModularTween(Tween.LocalPosition(shardImage.rectTransform, scatterPos, 0.24f / speedScale, Ease.OutQuad, useUnscaledTime: true));
                    }
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        /// <summary>
        /// Stops in-flight rise/scatter tweens and pulls all active wisps (and scythe shards) straight into the gem center before F10*.
        /// </summary>
        private void DrainModularLayersIntoGem()
        {
            StopAllModularTweens();
            if (_scytheImage != null)
            {
                _scytheImage.enabled = false;
            }

            float speedScale = Mathf.Max(0.25f, _activePlaybackSpeed);

            if (_hasWispLayerLoaded)
            {
                for (int index = 0; index < _swarmWispImagesList.Count; index++)
                {
                    Image wispImage = _swarmWispImagesList[index];
                    if (wispImage != null && wispImage.enabled)
                    {
                        TrackModularTween(Tween.LocalPosition(
                            wispImage.rectTransform,
                            _weaponRestLocalPos,
                            0.24f / speedScale,
                            Ease.InCubic,
                            startDelay: (index * 0.015f) / speedScale,
                            useUnscaledTime: true));
                        TrackModularTween(Tween.Alpha(
                            wispImage,
                            0f,
                            0.24f / speedScale,
                            Ease.InQuad,
                            startDelay: (index * 0.015f) / speedScale,
                            useUnscaledTime: true));
                    }
                }
            }

            if (_hasShardLayerLoaded)
            {
                for (int index = 0; index < _scytheShardImagesList.Count; index++)
                {
                    Image shardImage = _scytheShardImagesList[index];
                    if (shardImage != null && shardImage.enabled)
                    {
                        TrackModularTween(Tween.LocalPosition(
                            shardImage.rectTransform,
                            _weaponRestLocalPos,
                            0.22f / speedScale,
                            Ease.InCubic,
                            useUnscaledTime: true));
                        TrackModularTween(Tween.Alpha(
                            shardImage,
                            0f,
                            0.22f / speedScale,
                            Ease.InQuad,
                            useUnscaledTime: true));
                    }
                }
            }

            if (_hasFloorLayerLoaded && _floorStripContainer != null)
            {
                TrackModularTween(Tween.UIAnchoredPositionY(
                    _floorStripContainer,
                    -220f,
                    0.28f / speedScale,
                    Ease.InCubic,
                    useUnscaledTime: true));
            }

            if (_hasCanopyLayerLoaded && _canopyStripContainer != null)
            {
                TrackModularTween(Tween.UIAnchoredPositionY(
                    _canopyStripContainer,
                    -36f,
                    0.28f / speedScale,
                    Ease.InCubic,
                    useUnscaledTime: true));
            }
        }

        /// <summary>
        /// Immediately hides all secondary modular layers and clears any screen flash alpha so F10*–F11* remain 100% pure monochrome.
        /// </summary>
        private void HideAllModularLayersImmediate()
        {
            StopAllModularTweens();
            HideAllIntroBoltsImmediate();

            if (_screenFlashOverlayImage != null)
            {
                Color flashClear = _screenFlashOverlayImage.color;
                flashClear.a = 0f;
                _screenFlashOverlayImage.color = flashClear;
            }

            if (_floorStripContainer != null)
            {
                _floorStripContainer.gameObject.SetActive(false);
            }

            if (_canopyStripContainer != null)
            {
                _canopyStripContainer.gameObject.SetActive(false);
            }

            DisableImagesList(_swarmWispImagesList);
            DisableImagesList(_scytheShardImagesList);

            if (_scytheImage != null)
            {
                _scytheImage.enabled = false;
            }

            if (_cleaveSlashImage != null)
            {
                _cleaveSlashImage.enabled = false;
            }
        }

        /// <summary>
        /// Disables all non-null Images inside the provided list.
        /// </summary>
        private void DisableImagesList(List<Image> imagesList)
        {
            if (imagesList == null)
            {
                return;
            }

            for (int index = 0; index < imagesList.Count; index++)
            {
                if (imagesList[index] != null)
                {
                    imagesList[index].enabled = false;
                }
            }
        }

        /// <summary>
        /// Detaches runtime AnimatorControllers and hides a tile strip container.
        /// </summary>
        private void DetachTileStripAssets(RectTransform container, List<Image> imagesList, List<Animator> animatorsList)
        {
            DetachSlotPoolAssets(imagesList, animatorsList);
            if (container != null)
            {
                container.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Resets Animators in a slot pool to Idle_Hidden, clears controllers, and hides sprites.
        /// </summary>
        private void DetachSlotPoolAssets(List<Image> imagesList, List<Animator> animatorsList)
        {
            if (animatorsList != null)
            {
                for (int index = 0; index < animatorsList.Count; index++)
                {
                    Animator slotAnimator = animatorsList[index];
                    if (slotAnimator != null)
                    {
                        if (slotAnimator.isActiveAndEnabled && slotAnimator.runtimeAnimatorController != null)
                        {
                            slotAnimator.Play(_idleHiddenStateHash, 0, 0f);
                        }
                        slotAnimator.speed = 1f;
                        slotAnimator.runtimeAnimatorController = null;
                    }
                }
            }

            if (imagesList != null)
            {
                for (int index = 0; index < imagesList.Count; index++)
                {
                    Image slotImage = imagesList[index];
                    if (slotImage != null)
                    {
                        slotImage.enabled = false;
                        slotImage.sprite = null;
                    }
                }
            }
        }

        /// <summary>
        /// Resets a single optional overlay Animator and hides its Image.
        /// </summary>
        private void DetachSingleOverlayAssets(Image overlayImage, Animator overlayAnimator)
        {
            if (overlayAnimator != null)
            {
                if (overlayAnimator.isActiveAndEnabled && overlayAnimator.runtimeAnimatorController != null)
                {
                    overlayAnimator.Play(_idleHiddenStateHash, 0, 0f);
                }
                overlayAnimator.speed = 1f;
                overlayAnimator.runtimeAnimatorController = null;
            }

            if (overlayImage != null)
            {
                overlayImage.enabled = false;
                overlayImage.sprite = null;
            }
        }

        /// <summary>
        /// Hides an optional Image slot after a scaled unscaled-time delay.
        /// </summary>
        private async UniTaskVoid HideImageAfterDelayAsync(Image targetImage, float delaySeconds, CancellationToken token)
        {
            try
            {
                await UniTask.Delay(TimeSpan.FromSeconds(Mathf.Max(0.05f, delaySeconds)), DelayType.UnscaledDeltaTime, cancellationToken: token);
                if (targetImage != null)
                {
                    targetImage.enabled = false;
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        /// <summary>
        /// Smoothly restores a subtle lingering floor/canopy glow after the F15* explosion beat.
        /// </summary>
        private void RestoreLingeringFloorAndCanopy()
        {
            float speedScale = Mathf.Max(0.25f, _activePlaybackSpeed);

            if (_hasFloorLayerLoaded && _floorStripContainer != null)
            {
                _floorStripContainer.gameObject.SetActive(true);
                _floorStripContainer.anchoredPosition = new Vector2(0f, -240f);
                SetImagesAlpha(_floorTileImagesList, 0.6f);
                PlayLoopOnAnimators(_floorTileAnimatorsList, _playLoopStateHash, speedScale);
                TrackModularTween(Tween.UIAnchoredPositionY(
                    _floorStripContainer,
                    -140f,
                    0.35f / speedScale,
                    Ease.OutQuad,
                    useUnscaledTime: true));
            }

            if (_hasCanopyLayerLoaded && _canopyStripContainer != null)
            {
                _canopyStripContainer.gameObject.SetActive(true);
                _canopyStripContainer.anchoredPosition = new Vector2(0f, -16f);
                SetImagesAlpha(_canopyTileImagesList, 0.65f);
                PlayLoopOnAnimators(_canopyTileAnimatorsList, _playLoopStateHash, speedScale);
                TrackModularTween(Tween.UIAnchoredPositionY(
                    _canopyStripContainer,
                    -116f,
                    0.35f / speedScale,
                    Ease.OutQuad,
                    useUnscaledTime: true));
            }
        }

        /// <summary>
        /// Sets alpha across all enabled Images in a list.
        /// </summary>
        private void SetImagesAlpha(List<Image> imagesList, float alpha)
        {
            if (imagesList == null)
            {
                return;
            }

            for (int index = 0; index < imagesList.Count; index++)
            {
                Image tileImage = imagesList[index];
                if (tileImage != null)
                {
                    tileImage.enabled = true;
                    Color tileColor = Color.white;
                    tileColor.a = alpha;
                    tileImage.color = tileColor;
                }
            }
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
            DisposePreImpactCts();
            if (_showcaseCts == null)
            {
                return;
            }

            _showcaseCts.Cancel();
            _transformCompleteTcs?.TrySetCanceled();
            _tapDismissTcs?.TrySetCanceled();
        }

        /// <summary>
        /// Cancels and disposes the linked pre-impact CancellationTokenSource so intro bolts/scythe never fire on or after F10*.
        /// </summary>
        private void DisposePreImpactCts()
        {
            if (_preImpactCts == null)
            {
                return;
            }

            CancellationTokenSource activePreImpactCts = _preImpactCts;
            _preImpactCts = null;
            activePreImpactCts.Cancel();
            activePreImpactCts.Dispose();
        }

        /// <summary>
        /// Cancels and disposes the active showcase CancellationTokenSource so losing delays never outlive the run.
        /// </summary>
        private void DisposeShowcaseCts()
        {
            DisposePreImpactCts();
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
        /// Plays the shatter burst shake, stronger shatter SFX, and launches modular floor wisps or Death scythe act (F3).
        /// </summary>
        private void HandleShatterBurst()
        {
            StartCameraShake(new Vector3(11f, 11f, 0f), 0.28f, 28f);

            if (_activeConfig != null)
            {
                PlaySFX(_activeConfig.ShatterSfx, 0.95f);

                if (_activeConfig.EnableExecutionerScytheAct && !_hasStartedScytheAct && _preImpactCts != null)
                {
                    _hasStartedScytheAct = true;
                    PlayDeathScytheActAsync(_preImpactCts.Token).Forget();
                }
                else if (_activeConfig.WispsRiseFromFloor)
                {
                    StartFloorWispsRise();
                }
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

            if (_activeConfig != null && _activeConfig.WispsRiseFromFloor)
            {
                StartFloorWispsRise();
            }
        }

        /// <summary>
        /// Stops shard hover bob, drains active modular layers into the gem, and plays charge SFX (F5).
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

            DrainModularLayersIntoGem();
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
        /// Hides all secondary layers and flashes dark-slate backdrop #181425 on anime impact frame 1 (F10*).
        /// </summary>
        private void HandleImpactFrame1()
        {
            DisposePreImpactCts();
            HideAllModularLayersImmediate();

            _weaponScaleTween.Stop();
            if (_weaponTransformImage != null)
            {
                _weaponTransformImage.rectTransform.localScale = Vector3.one;
            }

            if (_impactFlashOverlayImage != null)
            {
                _impactFlashOverlayImage.color = _impactColor1;
            }

            StartCameraShake(new Vector3(10f, 10f, 0f), 0.18f, 32f);
        }

        /// <summary>
        /// Shifts impact backdrop to opaque config.ImpactColor2 on impact frame 2 (F11*) and clears after 90ms.
        /// </summary>
        private void HandleImpactFrame2()
        {
            if (_impactFlashOverlayImage != null)
            {
                Color impact2 = _activeConfig != null ? _activeConfig.ImpactColor2 : _impactColor2;
                impact2.a = 1f;
                _impactFlashOverlayImage.color = impact2;
            }

            if (_showcaseCts != null)
            {
                ClearImpactFlashAfterDelayAsync(_showcaseCts.Token).Forget();
            }
        }

        /// <summary>
        /// Triggers the F15* impact blast, weapon swap, radial flash, elastic punch, heavy shake, shockwave ring, and lingering floor glow.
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
            RestoreLingeringFloorAndCanopy();

            if (_shockwaveRingImage != null && _shockwaveRingAnimator != null && _shockwaveRingAnimator.isActiveAndEnabled && _shockwaveRingAnimator.runtimeAnimatorController != null)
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
                    HideImageAfterDelayAsync(_shockwaveRingImage, _activeShockwaveClipLength / speedScale, _showcaseCts.Token).Forget();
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

            if (_revealSubtitleText != null && _activeConfig != null && !string.IsNullOrEmpty(_activeConfig.RevealSubtitle))
            {
                float speedScale = Mathf.Max(0.25f, _activePlaybackSpeed);
                TrackTween(Tween.Alpha(
                    _revealSubtitleText,
                    0f,
                    1f,
                    0.22f / speedScale,
                    Ease.OutQuad,
                    startDelay: 0.06f / speedScale,
                    useUnscaledTime: true));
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
