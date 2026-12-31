using System;
using System.Collections.Generic;
using System.Threading;
using Collection;
using Cysharp.Threading.Tasks;
using Data;
using Data.Upgrades;
using Managers;
using PrimeTween;
using Shared.Events;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Controllers
{
    /// <summary>
    /// Manages loading, presenting, and purchasing elemental affliction upgrade cards for equipped weapons.
    /// </summary>
    public class UpgradeAfflictionController : MonoBehaviour
    {
        [Header("Animation Settings")]
        [SerializeField] private float _animationDuration = 0.5f;

        [Header("Affliction Settings")]
        [SerializeField] private int _maxButtons = 3;
        [SerializeField] private Transform _transform;

        [SerializeField] private List<UpgradeAfflictionData> _afflictionList = new List<UpgradeAfflictionData>();

        private readonly List<AsyncOperationHandle<IList<UpgradeAfflictionData>>> _loadedHandlesList = new List<AsyncOperationHandle<IList<UpgradeAfflictionData>>>();
        private readonly HashSet<string> _loadedLabels = new HashSet<string>();

        private UpgradesManager _upgradesManager;
        private CanvasGroup _canvasGroup;
        private CancellationTokenSource _transitionCts;
        private Tween _activeFadeTween;
        private bool _canChoose;
        private int _loadGeneration;
        private int _transitionGeneration;

        /// <summary>
        /// Caches the CanvasGroup component attached to this panel.
        /// </summary>
        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
        }

        /// <summary>
        /// Subscribes to upgrade, game lifecycle, and weapon selection events.
        /// </summary>
        private void OnEnable()
        {
            Events_Upgrades.OnActivateUpgradeAfflictionPanel += TurnOnCanvasGroup;
            Events_Upgrades.OnRoundStarted += TurnOffCanvasGroup;
            Events_Game.OnGameRestarted += OnGameRestarted;
            Events_Game.OnGameExited += OnGameRestarted;
            Events_Weapons.OnChosenWeapon += OnWeaponChosen;
        }

        /// <summary>
        /// Unsubscribes from upgrade, game lifecycle, and weapon selection events.
        /// </summary>
        private void OnDisable()
        {
            Events_Upgrades.OnActivateUpgradeAfflictionPanel -= TurnOnCanvasGroup;
            Events_Upgrades.OnRoundStarted -= TurnOffCanvasGroup;
            Events_Game.OnGameRestarted -= OnGameRestarted;
            Events_Game.OnGameExited -= OnGameRestarted;
            Events_Weapons.OnChosenWeapon -= OnWeaponChosen;
        }

        /// <summary>
        /// Initializes panel visibility and resolves UpgradesManager from the ServiceLocator.
        /// </summary>
        private void Start()
        {
            _upgradesManager = ServiceLocator.Get<UpgradesManager>();

            _canChoose = true;
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 0f;
                _canvasGroup.interactable = false;
                _canvasGroup.blocksRaycasts = false;
            }
        }

        /// <summary>
        /// Cancels pending transitions and releases all cached Addressables handles when destroyed.
        /// </summary>
        private void OnDestroy()
        {
            CancelTransition();
            ReleaseLoadedAfflictionsAddress();
        }

        /// <summary>
        /// Cancels any active panel fade or card-spawning sequence.
        /// </summary>
        private void CancelTransition()
        {
            _transitionGeneration++;
            _activeFadeTween.Stop();

            if (_transitionCts == null)
            {
                return;
            }

            CancellationTokenSource activeCts = _transitionCts;
            _transitionCts = null;
            activeCts.Cancel();
            activeCts.Dispose();
        }

        /// <summary>
        /// Loads all affliction upgrade assets matching the chosen weapon Addressables label.
        /// </summary>
        /// <param name="key">Addressables label for the chosen weapon bundle.</param>
        private void OnWeaponChosen(string key)
        {
            if (string.IsNullOrEmpty(key) || _loadedLabels.Contains(key))
            {
                return;
            }

            _loadedLabels.Add(key);
            LoadAfflictionsAsyncAddress(key, _loadGeneration).Forget();
        }

        /// <summary>
        /// Loads every UpgradeAfflictionData tagged with the given Addressables label.
        /// </summary>
        /// <param name="label">Addressables label to query.</param>
        /// <param name="generation">Session generation guard to discard stale loads after restart.</param>
        private async UniTask LoadAfflictionsAsyncAddress(string label, int generation)
        {
            AsyncOperationHandle<IList<IResourceLocation>> locationsHandle =
                Addressables.LoadResourceLocationsAsync(label, typeof(UpgradeAfflictionData));
            AsyncOperationHandle<IList<UpgradeAfflictionData>> handle = default;

            try
            {
                IList<IResourceLocation> locations =
                    await locationsHandle.ToUniTask(cancellationToken: this.GetCancellationTokenOnDestroy());

                if (generation != _loadGeneration)
                {
                    return;
                }

                if (locationsHandle.Status != AsyncOperationStatus.Succeeded || locations == null || locations.Count == 0)
                {
                    return;
                }

                handle = Addressables.LoadAssetsAsync<UpgradeAfflictionData>(locations, null);
                IList<UpgradeAfflictionData> results =
                    await handle.ToUniTask(cancellationToken: this.GetCancellationTokenOnDestroy());

                if (generation != _loadGeneration)
                {
                    if (handle.IsValid())
                    {
                        Addressables.Release(handle);
                    }
                    return;
                }

                if (handle.Status == AsyncOperationStatus.Succeeded && results != null)
                {
                    _loadedHandlesList.Add(handle);

                    for (int resultIndex = 0; resultIndex < results.Count; resultIndex++)
                    {
                        UpgradeAfflictionData data = results[resultIndex];
                        if (data != null && !_afflictionList.Contains(data))
                        {
                            _afflictionList.Add(data);
                        }
                    }
                }
                else
                {
                    _loadedLabels.Remove(label);
                    if (handle.IsValid())
                    {
                        Addressables.Release(handle);
                    }
                    Debug.LogError($"Failed to load UpgradeAfflictionData assets with label '{label}'.", this);
                }
            }
            catch (OperationCanceledException)
            {
                _loadedLabels.Remove(label);
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
            }
            catch (Exception exception)
            {
                _loadedLabels.Remove(label);
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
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
        /// Releases all cached Addressables handles and clears loaded affliction entries.
        /// </summary>
        private void ReleaseLoadedAfflictionsAddress()
        {
            _loadGeneration++;

            for (int i = 0; i < _loadedHandlesList.Count; i++)
            {
                AsyncOperationHandle<IList<UpgradeAfflictionData>> handle = _loadedHandlesList[i];
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
            }

            _loadedHandlesList.Clear();
            _loadedLabels.Clear();
            _afflictionList.Clear();
        }

        /// <summary>
        /// Resets affliction panel state and releases cached assets when restarting or exiting a run.
        /// </summary>
        private void OnGameRestarted()
        {
            _canChoose = true;
            CancelTransition();
            ReleaseLoadedAfflictionsAddress();
            TurnOffCanvasGroup();
        }

        /// <summary>
        /// Destroys all currently spawned affliction card buttons.
        /// </summary>
        private void ClearUpgrades()
        {
            if (_transform == null)
            {
                return;
            }

            foreach (Transform child in _transform)
            {
                Destroy(child.gameObject);
            }
        }

        /// <summary>
        /// Returns the first equipped weapon that does not yet have an affliction attached.
        /// </summary>
        private WeaponConfig GetTargetWeaponConfig()
        {
            if (_upgradesManager == null)
            {
                return null;
            }

            WeaponConfig firstWeapon = _upgradesManager.FirstWeaponConfig;
            if (firstWeapon != null && (firstWeapon.Afflictions == null || firstWeapon.Afflictions.Count == 0))
            {
                return firstWeapon;
            }

            WeaponConfig secondWeapon = _upgradesManager.SecondWeaponConfig;
            if (secondWeapon != null && (secondWeapon.Afflictions == null || secondWeapon.Afflictions.Count == 0))
            {
                return secondWeapon;
            }

            return null;
        }

        /// <summary>
        /// Instantiates up to _maxButtons affliction choice cards matching the next unafflicted weapon.
        /// </summary>
        /// <param name="transitionGeneration">Generation token matching the active panel-open transition.</param>
        /// <param name="token">Cancellation token tied to the current transition.</param>
        private async UniTask SpawnAfflictionsAsync(int transitionGeneration, CancellationToken token)
        {
            if (_afflictionList == null || _afflictionList.Count == 0 || _transform == null)
            {
                return;
            }

            WeaponConfig targetWeapon = GetTargetWeaponConfig();
            if (targetWeapon == null)
            {
                return;
            }

            ClearUpgrades();

            List<UpgradeAfflictionData> availableAfflictionsList = new List<UpgradeAfflictionData>();
            for (int afflictionIndex = 0; afflictionIndex < _afflictionList.Count; afflictionIndex++)
            {
                UpgradeAfflictionData affliction = _afflictionList[afflictionIndex];
                if (affliction != null && affliction.WeaponClass == targetWeapon.WeaponClass && affliction.ButtonPrefab != null)
                {
                    availableAfflictionsList.Add(affliction);
                }
            }

            int buttonsToSpawn = Mathf.Min(_maxButtons, availableAfflictionsList.Count);
            for (int buttonIndex = 0; buttonIndex < buttonsToSpawn; buttonIndex++)
            {
                if (token.IsCancellationRequested || transitionGeneration != _transitionGeneration || this == null)
                {
                    return;
                }

                int randomIndex = Random.Range(0, availableAfflictionsList.Count);
                UpgradeAfflictionData affliction = availableAfflictionsList[randomIndex];
                availableAfflictionsList.RemoveAt(randomIndex);

                if (affliction == null || affliction.ButtonPrefab == null)
                {
                    continue;
                }

                Button button = Instantiate(affliction.ButtonPrefab, _transform);
                button.onClick.AddListener(() => BuyAffliction(affliction, targetWeapon));

                await UniTask.Delay(TimeSpan.FromSeconds(0.5f), DelayType.UnscaledDeltaTime, cancellationToken: token);
            }
        }

        /// <summary>
        /// Applies the selected affliction to the target weapon and hides the panel.
        /// </summary>
        /// <param name="data">Chosen affliction upgrade data.</param>
        /// <param name="weapon">Target weapon configuration receiving the affliction.</param>
        private void BuyAffliction(UpgradeAfflictionData data, WeaponConfig weapon)
        {
            if (!_canChoose || data == null || weapon == null)
            {
                return;
            }

            bool handledByShowcase = Events_Upgrades.TryPlayWeaponTransformShowcase(weapon, data);
            if (!handledByShowcase)
            {
                weapon.AddAffliction(data.AfflictionKey).Forget();
            }

            _canChoose = false;
            TurnOffCanvasGroup();
        }

        /// <summary>
        /// Checks whether at least one loaded affliction upgrade card matches the target weapon.
        /// </summary>
        /// <param name="targetWeapon">Weapon configuration to check.</param>
        private bool HasAvailableAfflictionsFor(WeaponConfig targetWeapon)
        {
            if (targetWeapon == null || _afflictionList == null || _afflictionList.Count == 0)
            {
                return false;
            }

            for (int afflictionIndex = 0; afflictionIndex < _afflictionList.Count; afflictionIndex++)
            {
                UpgradeAfflictionData affliction = _afflictionList[afflictionIndex];
                if (affliction != null && affliction.WeaponClass == targetWeapon.WeaponClass && affliction.ButtonPrefab != null)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Executes the unscaled fade-in and sequential card spawn guarded by a transition cancellation token.
        /// </summary>
        /// <param name="transitionGeneration">Generation token for this transition.</param>
        /// <param name="token">Cancellation token tied to this transition.</param>
        private async UniTaskVoid TurnOnCanvasGroupAsync(int transitionGeneration, CancellationToken token)
        {
            try
            {
                _canChoose = true;
                _canvasGroup.interactable = true;
                _canvasGroup.blocksRaycasts = true;
                _activeFadeTween = Tween.Alpha(_canvasGroup, 1f, _animationDuration, useUnscaledTime: true);
                await _activeFadeTween.ToYieldInstruction().ToUniTask(cancellationToken: token);

                if (token.IsCancellationRequested || transitionGeneration != _transitionGeneration)
                {
                    return;
                }

                await SpawnAfflictionsAsync(transitionGeneration, token);
            }
            catch (OperationCanceledException)
            {
            }
        }

        /// <summary>
        /// Executes the unscaled fade-out and destroys spawned cards guarded by a transition cancellation token.
        /// </summary>
        /// <param name="transitionGeneration">Generation token for this transition.</param>
        /// <param name="token">Cancellation token tied to this transition.</param>
        private async UniTaskVoid TurnOffCanvasGroupAsync(int transitionGeneration, CancellationToken token)
        {
            try
            {
                _activeFadeTween = Tween.Alpha(_canvasGroup, 0f, _animationDuration, useUnscaledTime: true);
                await _activeFadeTween.ToYieldInstruction().ToUniTask(cancellationToken: token);

                if (token.IsCancellationRequested || transitionGeneration != _transitionGeneration || _canvasGroup == null)
                {
                    return;
                }

                ClearUpgrades();
            }
            catch (OperationCanceledException)
            {
            }
        }

        /// <summary>
        /// Fades the affliction selection panel in and spawns available cards, or falls back if none exist.
        /// </summary>
        public void TurnOnCanvasGroup()
        {
            if (_canvasGroup == null)
            {
                return;
            }

            WeaponConfig targetWeapon = GetTargetWeaponConfig();
            if (!HasAvailableAfflictionsFor(targetWeapon))
            {
                if (_upgradesManager != null && !_upgradesManager.AreAllLevelsMaxed())
                {
                    Events_Upgrades.OnActivateUpgradePanel?.Invoke();
                }
                return;
            }

            CancelTransition();
            _transitionCts = new CancellationTokenSource();
            TurnOnCanvasGroupAsync(_transitionGeneration, _transitionCts.Token).Forget();
        }

        /// <summary>
        /// Immediately disables interaction, fades the affliction panel out, and clears spawned cards.
        /// </summary>
        public void TurnOffCanvasGroup()
        {
            if (_canvasGroup == null)
            {
                return;
            }

            _canChoose = false;
            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = false;

            CancelTransition();
            _transitionCts = new CancellationTokenSource();
            TurnOffCanvasGroupAsync(_transitionGeneration, _transitionCts.Token).Forget();
        }
    }
}
