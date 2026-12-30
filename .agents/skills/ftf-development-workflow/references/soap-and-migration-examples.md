# SOAP vs. C# Events Examples & Legacy Migration Checklist

Reference companion to [`SKILL.md`](../SKILL.md).

---

## 1. Concrete SOAP vs. C# Events Before/After Patterns

### A. `EnemyHealth` + `EnemiesDefeatedController` — Remove Mirror Fields & Redundant Bridges

- **Before (current overlap):**
  - `Assets/FTF/Scripts/Gameplay/Enemies/EnemyHealth.cs` fires `Events_Enemy.OnEnemyDeath`, `Events_Seed.OnEnemyDeath`, and instance `OnDeathEvent`.
  - `Assets/FTF/Scripts/Controllers/EnemiesDefeatedController.cs` listens to `Events_Enemy.OnEnemyDeath`, `Events_Game.OnGameRestarted`, and `Events_Game.OnGameExited` just to update and reset **both** a private `int _enemiesDefeated` mirror field **and** the SOAP `IntVariable _enemiesDefeatedSO` (`Assets/FTF/Prefabs/SOAP/Int_EnemiesDefeated.asset`).
- **After (target pattern):**
  - `EnemiesDefeatedController` is the **single writer (owner)** of `Int_EnemiesDefeated` — drop the redundant local `int _enemiesDefeated` field and read/mutate `_enemiesDefeatedSO.Value` directly.
  - UI displays observe `_enemiesDefeatedSO.OnValueChanged` only (no C# event subscription needed for counter UI).
  - `EnemyHealth.OnDeathEvent` remains an **instance C# `event`** for prefab-internal reactions (`EnemyVisuals`, local death cleanup).
  - `Events_Seed.OnEnemyDeath` remains a **static C# event** because seed spawning is a stateless command carrying a `Transform` payload.

```csharp
// Owner mutates SOAP directly — no duplicate int mirror
private void HandleEnemyDeath()
{
    _enemiesDefeatedSO.Value++;
}

private void HandleGameReset()
{
    _enemiesDefeatedSO.Value = 0;
}
```

### B. `PlayerHealth` + `HealthBar` — Break Presentation-to-Gameplay Feedback Loops

- **Before (current overlap):**
  - `Assets/FTF/Scripts/Gameplay/PlayerHealth.cs` owns `_characterHealth` (`Float_PlayerHealth.asset`), listens to `Events_PowerUps.Healing`, and fires instance events `OnDamageTaken` / `OnDeath`.
  - `Assets/FTF/Scripts/Gameplay/HealthBar.cs` subscribes to SOAP `_characterHealth.OnValueChanged` and, inside `OnHealthValueChanged`, invokes `Events_Sound.PlaySound?.Invoke(_audioClip)`.
- **After (target pattern):**
  - `PlayerHealth` owns both health mutation **and** emitting damage/heal SFX via `Events_Sound.PlaySound`.
  - `HealthBar` is a **pure observer**: `OnHealthValueChanged` only updates fill/text/PrimeTween bar motion — it never triggers gameplay SFX or global events.
  - `DefendingController` (for `Float_CorndalfHealth.asset`) follows the same rule: the owner resets its own SOAP variable on `Events_Game.OnGameRestarted` / `OnGameExited` and emits `Events_Game.OnGameExited` on death, while UI only observes the SOAP variable.

### C. `RoundManager` + `RoundsController` — Clean State vs. Lifecycle Signals

- **Before (already close, formalize the boundary):**
  - `Assets/FTF/Scripts/Managers/RoundManager.cs` observes SOAP `Int_ActiveEnemyCount.OnValueChanged` to detect round clear and increments SOAP `Int_CurrentRounds`, while broadcasting lifecycle transitions on `Events_Round` and `Events_Upgrades`.
  - `Assets/FTF/Scripts/Controllers/RoundsController.cs` only observes SOAP `Int_CurrentRounds.OnValueChanged` and reads `_maxRounds`.
- **After (target rule):**
  - **SOAP Variables** hold the live numeric state: `Int_ActiveEnemyCount` (owned by enemy spawn/active lifecycle), `Int_CurrentRounds` (owned by `RoundManager`), `Int_MaxRounds` (config/read-only at runtime).
  - **Static `Events_*.cs`** broadcast one-shot transitions & commands: `Events_Round.OnRoundStarted`, `Events_Round.OnRoundEnded`, `Events_Upgrades.OnActivateUpgradePanel`, `Events_Upgrades.OnActivateUpgradeAfflictionPanel`, `Events_Game.OnShowResultPanel`.
  - Never create SOAP `ScriptableEvent` assets for these transitions.

---

## 2. Legacy Migration Checklist

Apply these opportunistically when modifying the affected systems (do not block unrelated features):

### Addressables Cleanup
- [ ] **Empty `Default Local Group` (22 mixed assets):** Move existing assets (`Seed`, `Character_Orange`, `RottedOrange`/`Apple`/`Cherry`, `Tomahawk`/`Spear`/`FireBall`, spawners, `LightningWisp`, upgrades, weapon configs, `Fire_Tomahawk`) into dedicated PascalCase domain groups (`Weapons`, `Enemies`, `Characters`, `Seeds`, `Upgrades`).
- [ ] **Fix mismatched label/key:** Update `Fire_Staff.AfflictionKey` from `"BurnConfig"` to match the actual Addressable label `"BurnAffliction"`.
- [ ] **Release leaked handles:** Audit scripts that call `Addressables.LoadAssetAsync` (`WeaponLoader`, `UpgradesManager`, `UpgradesController`, `UpgradeAfflictionController`, `SpecialAbilityUIController`, `WeaponSpecialAbilityController`, `WispLoader`, etc.) and ensure cached `AsyncOperationHandle`s are released in `OnDestroy()`.
- [ ] **Centralize label strings:** Move raw Addressable label strings (e.g., `"TomahawkConfig"`, `"LightningWisp"`) into a shared `Constants` class.

### Manual Sprite Animators → Unity Animator
- [ ] Migrate `SlashAnimator` from code-driven sprite swapping to `AnimationClip` + `AnimatorController` with an Animation Event to deactivate/return to pool.
- [ ] Migrate `Meteor` from atlas-frame C# playback to `AnimationClip` + `AnimatorController`, replacing the frame-4 code check with an Animation Event that spawns `MeteorExplosion`.
- [ ] Migrate `IconAnimator` to a UI `Animator` (or keep PrimeTween strictly for scale/fade motion).
- [ ] Migrate `WeaponAfflictionSprite` to `Animator` clips/layers synced with `WeaponAffliction.ToggleVisual`.

### SOAP & Event Bus Cleanup
- [ ] Move `Assets/FTF/Prefabs/Data_Currency/Int_SkeletalLeafCurrency.asset` into `Assets/FTF/Prefabs/SOAP/Currency/` inside Unity Editor (so GUID references remain intact).
- [ ] Remove duplicate local mirror field `_enemiesDefeated` in `EnemiesDefeatedController`.
- [ ] Move `Events_Sound.PlaySound` call out of `HealthBar.OnHealthValueChanged` into `PlayerHealth`.
- [ ] Harden `Assets/FTF/Scripts/Shared/Events/Events_*.cs` delegates from plain `public static Action` to `public static event Action` + `Raise...()` helpers so external scripts cannot overwrite delegates with `=`.

### Monolithic Prefabs
- [ ] When refactoring older prefabs (e.g., `EnemyController` stacking 5 `[RequireComponent]` scripts on the root), split visuals, hit/affliction VFX, and optional behaviors into focused child GameObjects and nested prefabs following the `Tomahawk` blueprint in [`SKILL.md`](../SKILL.md).
