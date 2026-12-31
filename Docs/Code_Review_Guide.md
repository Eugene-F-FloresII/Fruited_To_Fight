# Fruited To Fight — Code Review & Re-Onboarding Guide

> Written 2026-12-29 so you can get back up to speed on the project. It's built from a full read of all ~150 game scripts under `Assets/FTF/Scripts`, a live inspection of the open Unity Editor through MCP (scenes, ScriptableObject values, Addressables groups), and the git history.
>
> **Snapshot of where you left off**
> - Last commit: `1ff5ce6 chore: Refactor Upgrade Scripts & Update Dev Console` (2026-09-15). An earlier commit (`0adab62`) says *"Game Postponed as of now."*
> - Uncommitted work-in-progress: a **Eurango (mango) character art refresh**. That covers new 64×64 idle/run sheets, `Character_Eurango.prefab`, `Eurango.asset`, `Player.prefab`, `CharacterConfig.cs`, `PlayerCharacter.cs`, plus `Vertical_Slice_Roadmap.md` and the roadmap presentation files.
> - Unity **6000.3.8f1**. When this was written the Editor was **in Play Mode** with the `Gameplay` scene marked dirty, so save or discard deliberately.

---

## Table of Contents
1. [The game in one minute](#1-the-game-in-one-minute)
2. [Tech stack](#2-tech-stack)
3. [Project layout](#3-project-layout)
4. [Scenes & boot flow](#4-scenes--boot-flow)
5. [The architecture pillars (read this first)](#5-the-architecture-pillars-read-this-first)
6. [A full run, step by step](#6-a-full-run-step-by-step)
7. [System deep-dives](#7-system-deep-dives)
8. [Event catalogue](#8-event-catalogue)
9. [Tuning cheat-sheet (live values)](#9-tuning-cheat-sheet-live-values)
10. ["How do I…" recipes](#10-how-do-i-recipes)
11. [Known bugs & tech debt](#11-known-bugs--tech-debt)
12. [Self-quiz](#12-self-quiz)
13. [Other docs in this repo](#13-other-docs-in-this-repo)

---

## 1. The game in one minute

**Fruited To Fight** is a **mobile-first 2D pixel-art survivor-like / roguelite** (portrait, 9:16). You play a fruit hero (currently **Eurango the Mango**, with an older **Orange** and the **Corndalf** defend-target character configured).

Core loop:
1. At run start you **pick a weapon** (Spear / Staff / Tomahawk). The game is paused while you choose.
2. **Rounds** of rotted-fruit enemies (Rotted Orange → Apple → Cherry) spawn around you. Enemy count and stats grow every round. A **boss (Oradian)** arrives every 5th round.
3. Weapons **auto-attack**. Enemies drop **Seeds** (the in-run currency) and sometimes **power-ups** (Healing Potion).
4. Between rounds an **upgrade panel** lets you spend seeds on Damage / Range / Speed / weapon upgrades / **Wisps** (companions). On even rounds you may get an **Affliction** upgrade instead (for example, giving your weapon Burn).
5. Each weapon has a **special ability** button (Tomahawk orbit, Staff meteor shower).
6. Survive 15 rounds or die. A **Results panel** scores you (3 stars) and lets you **submit to a Supabase leaderboard**.
7. Meta progression: in the **Main Menu** you can buy **permanent upgrades** with **Skeletal Leaf** currency.

---

## 2. Tech stack

| Area | What you used | Where it shows up |
|---|---|---|
| Engine | Unity 6 (6000.3.8f1), 2D feature set, URP 2D | everything |
| Async | **UniTask** (`Cysharp.Threading.Tasks`) everywhere instead of coroutines | weapon loops, spawning, tweens, loading |
| Tweens | **PrimeTween** (often `useUnscaledTime: true` so UI animates while paused) | all panels, HUD punches, BGM fades |
| Asset loading | **Addressables 2.8** (configs, prefabs, VFX are loaded by key/label) | managers, loaders, upgrades |
| Shared state | **Obvious.Soap** ScriptableObject variables (`IntVariable`, `FloatVariable`, `Vector2Variable`) | seeds, rounds, health, levels |
| Inspector tooling | **NaughtyAttributes** (`[Button]`, `[ShowIf]`) | test buttons on configs/abilities |
| Input | **New Input System** + a custom on-screen `FloatingJoystick` | `PlayerController`, `PauseController` |
| Camera | **Cinemachine 3** (follow, confiner, impulse shake) | `Player/CinemachineCamera`, `ScreenShaker` |
| Backend | **Supabase REST** via `UnityWebRequest` + Newtonsoft.Json | `SupabaseLeaderboardManager` |
| Narrative (not used yet) | Ink | `Assets/Ink` |
| AI/dev tooling | Unity MCP (`com.coplaydev.unity-mcp`), Graphify knowledge graph (`graphify-out/`) | dev workflow |

---

## 3. Project layout

```
Assets/
├─ FTF/                      ← all of your game content
│  ├─ Scenes/                MainMenu, Gameplay, UI
│  ├─ Scripts/
│  │  ├─ Collection/         ServiceLocator, StateMachine, enemy/player states, affliction states, WeaponAbilityState
│  │  ├─ Controllers/        MonoBehaviours that "drive" a thing (Player, Enemy, panels, dev console)
│  │  ├─ Data/               ScriptableObject configs + structs (+ Data/Upgrades)
│  │  ├─ Gameplay/           runtime components (Enemies, Weapons, Wisps, Seed, Powerups, UI, Upgrades)
│  │  ├─ Managers/           scene-level singletons-ish (Round, Spawn, Upgrades, SFX, VFX, BGM, Loading…)
│  │  ├─ Shared/             Enums + Events (the static event bus)
│  │  └─ UI/                 FloatingJoystick
│  ├─ Prefabs/               prefabs AND data assets (Data_* folders hold the SO configs, SOAP/ holds variables)
│  ├─ Animations/ Art/ Sound/
├─ Editor/FTFSceneMenu.cs    "FTF > Open … Scene" menu
├─ Resources/DevConsoleCanvas (auto-spawned dev console)
├─ AddressableAssetsData/    Addressables groups
Docs/                        your written guides (see §13)
graphify-out/                code knowledge graph (python -m graphify query "…")
"Fruited to Fight/"          raw .aseprite source art
```

**Namespaces match folders:** `Collection`, `Controllers`, `Data`, `Data.Upgrades`, `Gameplay`, `Gameplay.Enemies`, `Gameplay.Weapons`, `Gameplay.Wisps`, `Gameplay.UI`, `Gameplay.Upgrades`, `Managers`, `Shared.Enums`, `Shared.Events`, `UI`.

Your coding conventions live in [Eugene-coding-standards](file:///d:/UnityProjects/Fruited_To_Fight/.agents/skills/Eugene-coding-standards/SKILL.md). Main ones: `_camelCase` private fields, a `…Async` suffix for UniTask methods, `…OP` for pooling methods, `…Address` for Addressables methods, UniTask over coroutines, pooling over Instantiate, and no `GameObject.Find`. Method names like `PreWarmPoolsAsyncAddress`, `ReleasePoolsOP` and `SpawnVFXAsyncOPAddress` come from these rules.

---

## 4. Scenes & boot flow

Build order: `0 MainMenu` → `1 Gameplay` → `2 UI` (the UI scene is loaded **additively** on top of Gameplay).

```mermaid
flowchart LR
    MM["MainMenu scene<br/>MainMenuManager, PermaUpgradePanel, Leaderboard"] -- "PlayGame() raises Events_Game.OnSceneChange('Gameplay')" --> LS["LoadingScreenManager<br/>(DontDestroyOnLoad)"]
    LS -- "LoadSceneAsync + 3s tip screen" --> GP["Gameplay scene"]
    GP -- "GameSceneManager.Start()<br/>LoadScene('UI', Additive)" --> UI["UI scene<br/>(HUD + all panels)"]
    UI -- "Results 'Back' / Pause 'Exit'<br/>OnSceneChange('MainMenu')" --> LS
```

Persistent objects (`DontDestroyOnLoad`): `LoadingScreenManager`, `SupabaseLeaderboardManager`, and `DevConsoleController`. The dev console is auto-instantiated from `Resources/DevConsoleCanvas` by `[RuntimeInitializeOnLoadMethod]`.

### Gameplay scene hierarchy (from the live Editor)
```
Main Camera (CinemachineBrain)
Environment / Environment_Grid (Tilemap) + Colliders (Up/Down/Left/Right walls)
Player  [PlayerCharacter, PlayerController, PlayerHealth, Rigidbody2D]
 ├─ Character_Orange (inactive) / Character_Eurango   ← PlayerCharacter enables one by CharacterId
 ├─ WeaponLoader → RightHand_Weapon (Sword, Spear inactive) / LeftHand_Weapon (spawned weapon goes here)
 ├─ CompanionLoader [WispLoader] → SpawnPoint1, SpawnPoint2   ← max 2 wisps
 ├─ SpecialAbilityLoader [WeaponSpecialAbilityController] → SA_Spawnpoint, spawned ability prefabs
 ├─ CinemachineCamera (PositionComposer, ImpulseListener, Confiner2D)
 ├─ SeedCollector, PowerUpCollector, SeedSeeker   ← trigger colliders
GameSceneManager, PowerUpManager (50 pooled), ScreenShaker, SeedsManager (100 pooled)
EnemySpawnManager → Pool_RottedOrange/Apple/Cherry (50 each), Pool_Afflictions
RoundManager, DamageNumbers/DamageNumberCanvas [DamageNumbersPool]
UpgradeManager [UpgradesManager], BGM, SFXManager (SFX_Pool), EnemyBossSpawnManager, VFXManager
```

### UI scene hierarchy
```
Game Systems [GameUIManager]
 └─ UICanvas
    ├─ FloatingJoystickZone [FloatingJoystick]
    ├─ HeaderCanvas: SeedsCollectionPanel, EnemiesKilledPanel, RoundsTrackerPanel, BossHealthPanel
    ├─ BodyCanvas:   UpgradesPanel, AfflictionUpgradePanel, PickWeaponPanel [WeaponPicker],
    │                PausePanel, SpecialAbilityPanel, ResultSystemPanel, SubmitScoreConfirmationPanel
    └─ FooterCanvas: HealthBarPanel
```

> [!NOTE]
> `DamageNumberCanvas` in Gameplay also has a `FloatingJoystickZone` plus a `FloatingJoystickUI` object with a **missing script**. It's probably a leftover from before the joystick moved to the UI scene.

---

## 5. The architecture pillars (read this first)

If you understand these six patterns, the rest of the code is easy to follow.

### 5.1 Static event bus — `Shared/Events/Events_*.cs`
Systems talk to each other through **static C# delegates** grouped by domain: `Events_Game`, `Events_Round`, `Events_Enemy`, `Events_Seed`, `Events_Weapons`, `Events_Wisps`, `Events_Upgrades`, `Events_Boss`, `Events_Character`, `Events_PowerUps`, `Events_Sound`, `Events_VFX`, `Events_Leaderboard`.

```csharp
// raise
Events_Game.OnShowResultPanel?.Invoke(true);
// listen (always pair OnEnable / OnDisable)
private void OnEnable()  => Events_Game.OnShowResultPanel += ShowResults;
private void OnDisable() => Events_Game.OnShowResultPanel -= ShowResults;
```

Things to know:
- These are not SOAP ScriptableEvents. They're plain `static Action` fields/properties, so anything can overwrite them with `=`.
- `Events_Character.OnShakeRequested` is the only real `event`, and it is raised through `RequestShake(force)`.
- `Events_Leaderboard` is different: it uses `Func<…, UniTask<…>>`, an **async request/response** delegate. `SupabaseLeaderboardManager` *assigns* (`=`) the handler, and UI code `await`s it.
- `DamageSourceInfo` (struct) is the payload that says *what* caused a hit (`FromWeapon`, `FromAffliction`, `FromWisp`). It drives damage-number colours.
- Full table in [§8](#8-event-catalogue).

### 5.2 SOAP variables — shared reactive state
`Assets/FTF/Prefabs/SOAP/*.asset` (Obvious.Soap). Scripts reference the same asset and either read `.Value` or subscribe to `.OnValueChanged`.

| Variable | Written by | Read by |
|---|---|---|
| `Int_SeedsCollected` | `SeedCollector`, `UpgradesController`, DevConsole | `SeedCollectionController` (HUD), results |
| `Int_EnemiesDefeated` | `EnemiesDefeatedController` | results |
| `Int_CurrentRounds` / `Int_MaxRounds` (=15) | `RoundManager` | `RoundsController`, results, submit |
| `Int_ActiveEnemyCount` | `EnemyController.OnEnable/OnDisable` (++/--) | `RoundManager` (round-end detection) |
| `Float_PlayerHealth` / `Float_PlayerMaxHealth` | `PlayerHealth` | `HealthBar`, results (full-HP star) |
| `Float_CorndalfHealth` | `DefendingController` | — |
| `Vector2_MoveDirection` | `PlayerController` | `CompanionController` (wisp animation) |
| `Int_OverallScore` | `ResultSystemPanel` | `SubmitScoreConfirmationController` |
| `Int_*Level` (Tomahawk, Staff, Wisps, Overall*) | upgrade purchases | spawners (projectile count), UI |
| `Int_Perma*`, `Int_SkeletalLeafCurrency` | perma-upgrade shop | shop UI |

> [!WARNING]
> Every SOAP variable has `saved = false` and `resetOn = Scene Loaded`. **Nothing is written to disk**, so Skeletal Leaf and perma-upgrade levels are in-memory only. Perma stat gains persist only because the shop mutates the `WeaponConfig` assets directly (see §7.11).

### 5.3 ServiceLocator — `Collection/ServiceLocator.cs`
A static `Dictionary<Type, object>` with `Register<T>`, `Get<T>`, `TryGet<T>`, `Unregister<T>` and `Clear`. Objects register in `Awake` and unregister in `OnDestroy`.

**Registered:** `PlayerController`, `RoundManager`, `EnemySpawnManager`, `EnemyBossSpawnManager`, `UpgradesManager`, `GameUIManager`, `BossHealthUIManager` (empty stub), `LoadingScreenManager`, `WispLoader`, `StaffAbilityState`, `TomahawkAbilityState`.
**Typical lookups:** weapons/power-ups/seeds → `PlayerController`; `RoundManager` → spawn managers + `UpgradesManager`; panels → `UpgradesManager`; DevConsole → several.

### 5.4 ScriptableObject configs + Addressables "weapon keys"
All tunables live in SO configs (`Data/*.cs`, with assets under `Prefabs/Data_*`). Most are **loaded via Addressables** instead of being dragged into the Inspector.

**This is the key trick.** A weapon's *key* (for example `"TomahawkConfig"`) is an Addressables **label** shared by every asset belonging to that weapon. When `Events_Weapons.OnChosenWeapon("TomahawkConfig")` fires, each listener loads *its own type* with the same key:

| Listener | Loads `<T>` with the key | Gets |
|---|---|---|
| `WeaponLoader` | `WeaponConfig` | `Tomahawk.asset` → then its `WeaponSpawner` prefab |
| `UpgradesManager` | `WeaponConfig` | same config (to apply/snapshot stats) |
| `UpgradesController` | `UpgradeData` | `TomahawkUpgrade.asset` |
| `UpgradeAfflictionController` | `UpgradeAfflictionData` | `Fire_Tomahawk.asset` |
| `SpecialAbilityUIController` / `WeaponSpecialAbilityController` | `WeaponConfig` | for icon + ability prefab |

Wisps work the same way with the keys `"LightningWisp"` / `"FireWisp"` (config) and `"LightningWispUpgrade"` / `"FireWispUpgrade"` (upgrade).

Addressable groups: `Default Local Group` (weapons, upgrades, enemies, seed, characters), `Special Abilities`, `Wisps`, `Affliction`, `Boss`, `PowerUps`, `VFX`, `Stars`, `Leaderboard`.

### 5.5 Object pooling everywhere
| Pool | Implementation |
|---|---|
| Enemies | `EnemySpawnManager`: `Queue<EnemyController>` per `EnemyID`, prewarmed `EnemyAmountToPool` (50) |
| Affliction visuals on enemies | `EnemyAfflictionHandler`: **static** `ObjectPool<GameObject>` per `AfflictionType` |
| Projectiles | `ProjectileSpawner`: expanding `Queue<GameObject>` |
| Melee slashes | `MeleeWeapon`: fixed `Queue<GameObject>` (`SlashAnimator` deactivates itself) |
| Seeds / Power-ups | `SeedsManager` / `PowerUpManager`: `UnityEngine.Pool.ObjectPool` + release callback |
| VFX | `VFXManager`: `ObjectPool<GameObject>` per Addressable key, released after `duration` |
| SFX | `SFXManager`: `Queue<AudioSource>` |
| Damage numbers | `DamageNumbersPool`: `Queue<DamageNumber>` + `HashSet` |
| Wisp projectiles / beams | `FireWisp`, `LightningWisp`: `ObjectPool<GameObject>` |

Pooled objects **reset themselves in `OnEnable`/`OnDisable`**. For example, `EnemyController.OnEnable` increments the active count, resets stats, refills HP and enters Chase.

### 5.6 State machines
`Collection/StateMachine`: `IState { Enter, Execute, Exit }` plus a tiny `StateMachine.ChangeState()`.
- **Enemy:** `EnemyChaseState` ↔ `EnemyKnockbackState` / `EnemyFrozenState`. The timed states return to Chase by themselves. States are created once per enemy and parameterised through `SetParameters(...)` to avoid allocations.
- **Player:** `IdleState` / `RunningState`. These only toggle animator params; `PlayerController.TransitionHandler` picks one based on velocity.
- **Afflictions** use the same idea but as their own classes (`AfflictionState` → Burn/Ice/Lightning/Weakness).
- **Special abilities**: `WeaponAbilityState` (abstract MonoBehaviour) → `StaffAbilityState`, `TomahawkAbilityState`.

```mermaid
flowchart TB
    subgraph Pillars
      EV["Static Events_* bus<br/>(fire-and-forget + async Func)"]
      SO["SOAP variables<br/>(shared reactive state)"]
      SL["ServiceLocator<br/>(direct manager access)"]
      CFG["SO Configs via Addressables<br/>(shared weapon-key labels)"]
      POOL["Object pools"]
      FSM["State machines"]
    end
    Managers --> EV & SL & CFG & POOL
    Controllers --> EV & SO & SL & FSM
    Gameplay --> EV & SO & POOL
    UIPanels["UI panels"] --> EV & SO
```

---

## 6. A full run, step by step

```mermaid
sequenceDiagram
    participant PC as PlayerController
    participant WP as WeaponPicker (UI)
    participant WL as WeaponLoader
    participant RM as RoundManager
    participant ESM as EnemySpawnManager
    participant E as Enemy
    participant SM as Seeds/PowerUp Mgr
    participant UC as UpgradesController
    participant UM as UpgradesManager
    participant RS as ResultSystemPanel

    PC->>PC: Start(): Events_Game.OnGameStarted(this)
    Note over ESM: spawn managers cache player, load configs, prewarm pools
    WP->>WP: Start(): timeScale = 0, show 3 buttons
    WP->>WL: Events_Weapons.OnChosenWeapon("StaffConfig")
    WL->>WL: load WeaponConfig + spawner prefab, attach to hand
    Note over UM,UC: UM snapshots stats, UC loads StaffUpgrade, abilities prepared
    RM->>RM: wait until spawn managers IsInitialized
    loop every round
        RM->>RM: currentRound++, OnRoundStarted
        RM->>ESM: SpawnBoss (round % 5 == 0) + SpawnSingleEnemy every delay
        E-->>PC: contact damage + knockback
        Note over E: weapons hit, HP <= 0, EnemyHealth.KillEnemy()
        E->>SM: Events_Seed.OnEnemyDeath(transform)
        E->>RM: ActiveEnemyCount-- (SOAP)
        RM->>RM: none left to spawn and count == 0, EndCurrentRound
        RM->>UC: OnActivateUpgradePanel (or Affliction panel on even rounds)
        UC->>UM: UpgradeX(seeds), returns remaining seeds
        RM->>RM: wait 10s, StartNextRound
    end
    RM->>RS: OnShowResultPanel(true) after round 15
    PC->>RS: OnShowResultPanel(false) on death
```

---

## 7. System deep-dives

Paths below are relative to [`Assets/FTF/Scripts/`](file:///d:/UnityProjects/Fruited_To_Fight/Assets/FTF/Scripts).

### 7.1 Player
**Files:** [PlayerController.cs](file:///d:/UnityProjects/Fruited_To_Fight/Assets/FTF/Scripts/Controllers/PlayerController.cs), [PlayerCharacter.cs](file:///d:/UnityProjects/Fruited_To_Fight/Assets/FTF/Scripts/Gameplay/PlayerCharacter.cs), [PlayerHealth.cs](file:///d:/UnityProjects/Fruited_To_Fight/Assets/FTF/Scripts/Gameplay/PlayerHealth.cs), [FloatingJoystick.cs](file:///d:/UnityProjects/Fruited_To_Fight/Assets/FTF/Scripts/UI/FloatingJoystick.cs), [CharacterConfig.cs](file:///d:/UnityProjects/Fruited_To_Fight/Assets/FTF/Scripts/Data/CharacterConfig.cs)

- **Movement:** `FixedUpdate → PlayerMovement()` reads `MovementInput` (an `InputActionReference`) and sets `rb.linearVelocity = input.normalized * CharacterConfig.CharacterSpeed`. It also writes the direction into `Vector2_MoveDirection`, updates `FacingDirection` (used by melee weapons), flips the sprite and sets the Animator `VelocityX/Y`.
- **Mobile input:** `FloatingJoystick` extends the Input System's `OnScreenControl`. The joystick appears wherever you touch, clamps the knob to `_movementRange` (150) and calls `SendValueToControl(knob / range)`. The player code doesn't know whether input came from the joystick or a keyboard.
- **Getting hit:** `OnTriggerStay2D` with an `EnemyController` → `PlayerHealth.TakeDamage(enemy.GotHitByEnemy())` (enemy damage rounded) → `PlayerKnockBack(...)`: an async impulse, `RequestShake(1)`, and a stun window computed by `CalculateKnockbackResistance`. The next hit is ignored while `_isKnockedBack`.
- **Health:** `PlayerHealth` stores HP in SOAP floats, has `IsInvincible` (God Mode), listens to `Events_PowerUps.Healing` (clamped to max) and raises `OnDeath`.
- **Death:** `GameOver()` → spawn death VFX → restore `CharacterConfig` values → `Events_Game.OnShowResultPanel(false)`.
- **Character select:** `PlayerCharacter` enables `_characters[CharacterId]` (0 Orange, 1 Eurango, 2 Corndalf) and caches its Animator. `FlipCharacter` uses `isMovingLeft ^ IsFacingLeftByDefault`. `Events_Character.OnCharacterChosen` can swap characters at runtime.
- **Defend mode (prototype):** `DefendingController` is a "protect Corndalf" objective. Enemies that touch it deal damage and die; when its HP hits 0 it loads MainMenu directly.

### 7.2 Enemies
**Files:** [EnemyController.cs](file:///d:/UnityProjects/Fruited_To_Fight/Assets/FTF/Scripts/Controllers/EnemyController.cs) plus `Gameplay/Enemies/` (`EnemyHealth`, `EnemyStats`, `EnemyMovement`, `EnemyVisuals`, `EnemyAfflictionHandler`, `LightningStrikeVFX`), [BossController.cs](file:///d:/UnityProjects/Fruited_To_Fight/Assets/FTF/Scripts/Controllers/BossController.cs) (empty subclass).

You split the old monolithic enemy into a **facade with components** (commit `1df9ee6`):

```mermaid
flowchart LR
    EC["EnemyController<br/>(facade + StateMachine)"] --> EH["EnemyHealth<br/>HP, hit/death events"]
    EC --> ES["EnemyStats<br/>loads EnemyConfig, runtime-scaled stats"]
    EC --> EM["EnemyMovement<br/>MoveTowards player, impulses"]
    EC --> EV["EnemyVisuals<br/>150ms hit flash, hit SFX, anim params"]
    EC --> EA["EnemyAfflictionHandler<br/>ticks AfflictionStates, pooled visuals"]
```

- `[RequireComponent]` for all five. `EditorSetupComponents()` wires them in the Editor.
- **Lifecycle:** `Awake` builds the states and fires `EnemyStats.LoadEnemyConfigAsyncAddress()`. `OnEnable` (every pool reuse) does `ActiveEnemyCount++`, resets stats, refills HP and enters Chase. `OnDisable` does `ActiveEnemyCount--`. `FixedUpdate` runs `_stateMachine.Execute()`.
- **TakeDamage overloads:**
  - `(dmg, ProjectileWeapon)` → knockback along the projectile's `transform.right`, using `WeaponClass` and the first affliction for attribution.
  - `(dmg, sourcePos, force[, info])` → knockback away from the source.
  - `(dmg[, info])` → damage only.
  - Knockback enters `KnockbackState` for **0.3 s**.
- **Freeze:** `Freeze(duration)` → `FrozenState` (animator speed 0, velocity 0) → back to Chase.
- **Death** (`EnemyHealth.KillEnemy`): death SFX → death VFX (`Events_VFX`) → `Events_Seed.OnEnemyDeath(transform)` (seeds + power-ups) → `Events_Enemy.OnEnemyDeath()` (kill counter) → `OnDeathEvent` (clears afflictions) → `SetActive(false)` (back to the pool).
- **Stats:** `EnemyStats` takes values from `EnemyConfig` unless `ApplyRuntimeStats(EnemyRuntimeStats)` was called (`_hasRuntimeStats` guard). That flag stops the async config load from overwriting wave scaling.

**Spawning** ([EnemySpawnManager.cs](file:///d:/UnityProjects/Fruited_To_Fight/Assets/FTF/Scripts/Managers/EnemySpawnManager.cs)):
- `_enemyVariants`: each has `ConfigReference`, `UnlockRound`, `BaseWeight`, `WeightGrowthPerRound`.
- Weighted pick formula:

$$w = \max\big(0,\ \text{BaseWeight} + (\text{round} - \text{UnlockRound}) \times \text{WeightGrowthPerRound}\big)$$

- Live config: Orange (unlock 1, w 100, −5/round), Apple (unlock 5, w 50, +2), Cherry (unlock 9, w 20, +10). So oranges fade out and cherries take over later.
- Spawn position: `AroundTarget`, 25–30 units from the player (live), or `CameraEdge` (2 units outside a random camera edge).

**Boss** ([EnemyBossSpawnManager.cs](file:///d:/UnityProjects/Fruited_To_Fight/Assets/FTF/Scripts/Managers/EnemyBossSpawnManager.cs)): `_bossVariants` = `Boss_RottedOrange` ("Oradian", 500 HP) with `SpawnRound 5`, `SpawnOnDivisibleRound = true`, so it spawns on rounds 5, 10 and 15. Bosses are **instantiated, not pooled**. It raises `Events_Boss.OnBossSpawned` → `BossUIController` instantiates the Addressable `"BossHealth"` bar → `BossHealth` polls boss HP each frame, shakes on hit, then fades out and calls back to be released.

### 7.3 Rounds & difficulty — [RoundManager.cs](file:///d:/UnityProjects/Fruited_To_Fight/Assets/FTF/Scripts/Managers/RoundManager.cs)
- **Startup:** `InitializeRoundFlow` resets the round to 0 and waits (yielding every frame) until `EnemySpawnManager.IsInitialized` (and the boss manager, if present) → `StartNextRound()`.
- **Per round:**

$$\text{spawnCount} = \text{round}\Big(15 + 4.2e + 0.2e^2\Big),\quad e = \text{round} - 1$$

$$\text{statMult} = g^{\,(\text{round}-1)}\quad (g_{HP}=1.10,\ g_{DMG}=1.02,\ g_{Move}=1.02,\ g_{AtkSpd}=1.04,\ g_{KB}=1.05)$$

- Spawn interval: `max(0.1, 1.0 − round × 0.02)` seconds between enemies. The boss is requested at the start of each round.
- **Round end:** fires when `_enemiesRemainingToSpawn <= 0` **and** `Int_ActiveEnemyCount` reaches 0. Then `OnRoundEnded` → **even round and `CanUpgradeAfflictions()`** → affliction panel; **otherwise** → normal upgrade panel (unless everything is maxed). Next round starts after `_nextRoundDelaySeconds` (**10 s** live).
- **Win:** after the round where `currentRound >= maxRounds` (15) → `Events_Game.OnShowResultPanel(true)`.
- `SkipRound()` (DevConsole) cancels spawning and kills every active enemy.

> [!NOTE]
> `_firstRoundSpawnCount` / `_spawnIncrementPerRound` appear in the Inspector but are **ignored**. The formula above is hard-coded in `BuildSpawnCount`.

### 7.4 Weapons — `Gameplay/Weapons/`
There are two families, both driven by a `WeaponConfig`:

```mermaid
flowchart TB
    WC["WeaponConfig (SO)"] --> MW["MeleeWeapon (abstract)<br/>async loop every AtkSpeed in FacingDirection"]
    WC --> PS["ProjectileSpawner<br/>CircleCollider2D range trigger, nearest-enemy sort"]
    MW --> Sword["Sword: OverlapBoxAll width = range x 0.75"]
    MW --> SpearM["Spear: OverlapBoxAll width = range x 0.35"]
    MW -. pooled slash .-> SA["SlashAnimator (sprite frames, self-deactivate)"]
    PS --> SpS["SpearSpawner: single shot + SFX"]
    PS --> StS["StaffSpawner: burst, round-robin targets"]
    PS --> ToS["TomahawkSpawner: fan spread at nearest"]
    PS -. pooled .-> PW["ProjectileWeapon (Staff / Tomahawk)<br/>damage, pierce, post-pierce homing, 3.5s despawn"]
    PW --> PWH["ProjectileWeaponHoming (trigger list of nearby enemies)"]
```

- **Picking:** [WeaponPicker.cs](file:///d:/UnityProjects/Fruited_To_Fight/Assets/FTF/Scripts/Gameplay/Weapons/WeaponPicker.cs) sets `timeScale = 0` and shows Spear/Staff/Tomahawk buttons. The `OnPicked*` handlers raise `OnChosenWeapon("SpearConfig" | "StaffConfig" | "TomahawkConfig")`, and `Update()` closes the panel and resumes time.
- **Loading:** [WeaponLoader.cs](file:///d:/UnityProjects/Fruited_To_Fight/Assets/FTF/Scripts/Gameplay/Weapons/WeaponLoader.cs) loads the config, then `config.WeaponSpawner` (an AssetReference), and instantiates it under the left hand first, then the right (max 2 weapons).
- **ProjectileSpawner loop:** it only runs while an enemy is inside the range trigger (`OnTriggerEnter2D` starts it, and it stops when the list empties). Each tick it gets the nearest enemy, takes a pooled projectile, rotates it (−90° sprite offset), sets velocity, then waits `max(0.1, WeaponAtkSpeed)`. **`WeaponAtkSpeed` is seconds between attacks, so lower is faster.**
- **Level scaling (`WeaponConfig.WeaponLevel` IntVariable):**
  - Staff burst count: L0→1, L1→2, L2→3, L3→5, L4+→6. Shots are 0.2 s apart and cycle through enemies (`enemies[i % count]`).
  - Tomahawk fan count: `L == 0 ? 1 : 1 + (L+1)/2`, with offsets 0, +15°, −15°, +30°, −30°…
- **ProjectileWeapon hit:** apply **all** `Afflictions` → `enemy.TakeDamage(CurrentDamage, this)` → `CurrentPierce--`. At 0 the projectile deactivates. **Homing only starts after the first pierce** (`CurrentPierce < WeaponPierce`): it re-targets from `ProjectileWeaponHoming.Enemies` every 0.08 s and turns at 540°/s using `MoveTowardsAngle`. Your math notes are in [WeaponSpear_Homing_Calculations.md](file:///d:/UnityProjects/Fruited_To_Fight/Docs/WeaponSpear_Homing_Calculations.md).
- **Affliction visuals on weapons:** `ProjectileSpawner` subscribes to `WeaponConfig.OnAfflictionsChanged` → `WeaponAfflictionSprite.UpdateSprite(type)` (animated sprite) + `WeaponAffliction.ToggleVisual(type)` (child VFX/trail and an Animator layer such as "Fire Affliction").

### 7.5 Afflictions (status effects)
**Files:** `Collection/AfflictionState.cs`, `BurnState`, `IceState`, `LightningState`, `WeaknessState`, [EnemyAfflictionHandler.cs](file:///d:/UnityProjects/Fruited_To_Fight/Assets/FTF/Scripts/Gameplay/Enemies/EnemyAfflictionHandler.cs), [AfflictionConfig.cs](file:///d:/UnityProjects/Fruited_To_Fight/Assets/FTF/Scripts/Data/AfflictionConfig.cs). Your design write-up is in [Projectile_Weapon_Affliction_Guide.md](file:///d:/UnityProjects/Fruited_To_Fight/Docs/Projectile_Weapon_Affliction_Guide.md).

- **Apply:** `enemy.ApplyAffliction(config)` → handler. If that type is already active, `Refresh` (resets duration, `stacks = min(stacks+1, MaxStacks)`, `OnStackAdded()`). Otherwise it creates the state (`Burn→BurnState`, …), `Initialize`s it and attaches a pooled enemy visual.
- **Tick:** `EnemyAfflictionHandler.Update` ticks every state. Expired states are disposed and their visual is returned to the static pool.

| Type | Behaviour | Live config |
|---|---|---|
| **Burn** | `Power` damage every 1 s for `Duration` | Power 3, Duration 3 s, MaxStacks 5 (stacks currently do nothing) |
| **Lightning** | at `MaxStacks`: lightning VFX → wait `LightningStrikeDelay` → AoE `Power × 4` within `ExplosionRadius`, then stacks reset | Power 10 (→40 AoE), Duration 4, MaxStacks 2, radius 5, delay 0.12 s |
| **Ice** | at `MaxStacks`: `enemy.Freeze(Power seconds)` | (no asset yet) |
| **Weakness** | instant hit for 10% of **current** HP on first application | (no asset yet) |

- **Pools:** `EnemySpawnManager` calls the static `EnemyAfflictionHandler.PreWarmPoolsAsyncAddress(_afflictionConfigs)` (5 visuals per type under `Pool_Afflictions`), and `ReleasePoolsOP()` on destroy.
- **How a weapon gains an affliction:** the affliction panel → `weapon.AddAffliction(key)` → Addressables-loads the `AfflictionConfig` → adds it to `WeaponConfig.Afflictions` → `OnAfflictionsChanged`. Wisps come pre-wired: FireWisp → Burn, LightningWisp → Lightning.

### 7.6 Wisps (companions) — `Gameplay/Wisps/`
- **Unlock:** buy a wisp upgrade at level 0 → `UpgradesManager.UpgradeWisp` raises `Events_Wisps.OnChosenWisp("FireWisp")` → [WispLoader](file:///d:/UnityProjects/Fruited_To_Fight/Assets/FTF/Scripts/Gameplay/Wisps/WispLoader.cs) loads the `WispConfig` and instantiates its prefab at a random free spawn point (2 slots). `IsAllWispSpawnersOccupied()` hides unowned wisps from the upgrade panel once both slots are used. All wisps are destroyed on restart, exit or player death.
- **Base:** `WispProjectile.Update` fires when `Time.time > last + AtkSpeed` (again **seconds between shots**) at the closest active enemy in its `CircleCollider2D` (radius = `Range`). It plays `AttackSfx`, then calls `FireProjectile(target)`.
- **FireWisp:** lobs `max(1, WispLevel)` pooled mortar shots at different nearby enemies along a sine arc. On landing: explosion VFX → `OverlapCircleNonAlloc` with radius `Range × 0.2` → apply Burn + `Damage` (`FromWisp(Fire)`).
- **LightningWisp:** `max(1, WispLevel)` chains. Each chain hits its target, then recursively jumps to the closest un-hit enemy within `_jumpRadius`, up to `_maxJumps`. Pooled beam sprites are stretched between targets and released after `_jumpDelay`.
- `CompanionController` mirrors the player's `Vector2_MoveDirection` into the wisp Animator.

### 7.7 Special abilities
```mermaid
flowchart LR
    Pick["OnChosenWeapon(key)"] --> SAUI["SpecialAbilityUIController<br/>adds SpecialAbilityInteractable to HUD button + icon"]
    Pick --> WSAC["WeaponSpecialAbilityController<br/>WeaponClass to ability prefab, InstantiateAsync, Initialize(player)"]
    SAUI -- click --> SAI["SpecialAbilityInteractable<br/>OnUsedSpecialAbility(WeaponClass), cooldown countdown"]
    SAI --> WSAC2["WeaponSpecialAbilityController.OnUsedSpecialAbility"] --> AS["abilityState.UseWeaponAbility()"]
```
- Mapping (live): Tomahawk(2) → `TomahawkSpecialAbility`, Staff(3) → `StaffSpecialAbility`.
- **TomahawkAbilityState:** instantiates `AbilitySpawnCount` (7) scaled tomahawks with their `ProjectileWeapon` **disabled** and a `TomahawkAbilityDamageHandler` attached. They orbit the player at `AbilityRadius` (6) and `AbilitySpeed` (300°/s) for `AbilityDuration` (6 s), then are destroyed. Damage is `WeaponDamage × _percentageIncrease`.
- **StaffAbilityState:** Addressable-loads `FireMeteor`. For `AbilityDuration` (5 s) it spawns `AbilitySpawnCount` meteors every `1/AbilitySpeed` seconds at random points within `AbilityRadius`. `Meteor` plays atlas frames, and on frame 4 it spawns a `MeteorExplosion` (0.25 s trigger, `HashSet` de-dupe, damage `WeaponDamage × _percentageIncrease`).
- Both have a NaughtyAttributes **"Test Weapon Ability"** button, so you can trigger them from the Inspector during Play Mode.

### 7.8 Damage pipeline & damage numbers
```mermaid
flowchart LR
    Src["Weapon / Wisp / Affliction"] -->|"TakeDamage(dmg, DamageSourceInfo)"| EC["EnemyController"]
    EC -->|"knockback state"| FSM["StateMachine"]
    EC --> EH["EnemyHealth.ApplyDamage"]
    EH -->|"Events_Enemy.OnEnemyHit(pos, round(dmg), info)"| DNP["DamageNumbersPool"]
    EH -->|"OnHitEvent"| EV["EnemyVisuals: flash + hit SFX"]
    EH -->|"HP <= 0"| Kill["KillEnemy(): SFX, VFX, OnEnemyDeath x2, SetActive(false)"]
    DNP --> DN["DamageNumber: PrimeTween pop + float, 0.8s"]
```
Colour priority in `DamageNumbersPool.GetDamageColor`: **affliction tick** colour → weapon hit *with* an affliction → affliction colour → plain weapon colour → wisp colour → white. Commits `ab26e2a`/`67a3e92`/`97dfa43` were the colour-coding pass.

### 7.9 Seeds & power-ups
- **Seeds:** on `Events_Seed.OnEnemyDeath`, `SeedsManager` takes a seed from its pool and places it at the enemy. `Seed.FixedUpdate` moves it toward `SeedSeeker.GetPlayerLocation()` once within `SeedSeekerRadius` (3) at `SeedSpeed` (10). Touching `SeedCollector` → `Int_SeedsCollected++` + SFX + `Seed.Collect()` (back to the pool via callback).
- **Power-ups:** `PowerUpManager` loads `PowerUpManagerConfig` (`GlobalDropChance` **15%**, then a weighted pick from `PowerUpSpawnList`). A `PowerUp` despawns after `DespawnDuration` (10 s) unless magnetised (`AttractionRadius` 5), and `PowerUpCollector` → `Collect()` → `UsePowerUp()`. `HealingPotion` raises `Events_PowerUps.Healing(25)`.

### 7.10 In-run upgrades
**Data:** [UpgradeData.cs](file:///d:/UnityProjects/Fruited_To_Fight/Assets/FTF/Scripts/Data/Upgrades/UpgradeData.cs) (abstract) → `Upgrades` (single stat), `UpgradeWeapon` (damage + speed + range of one weapon class), `UpgradeWisp`. Each has a `Category`, an `UpgradeLevel` IntVariable, `MaxLevel` (5), `PriceUpgrade`, `PercentageIncreasePerLevel`, and a `ButtonPrefab`.

$$\text{price} = \text{level} \times \text{PriceUpgrade}\ \ (\text{or } \lfloor\text{PriceUpgrade}/2\rfloor \text{ at level 0})$$

$$\text{multiplier}(L) = 1 + L \times \text{PercentageIncreasePerLevel}\quad(\text{Pierce/Knockback: flat } +1)$$

`Buy*` returns the **delta** to add (and the remaining seeds) on success, or the unchanged inputs on failure. Callers detect success by checking whether seeds changed.

**Panel** ([UpgradesController.cs](file:///d:/UnityProjects/Fruited_To_Fight/Assets/FTF/Scripts/Controllers/UpgradesController.cs)):
1. At start it loads `DamageUpgrade`, `RangeUpgrade`, `SpeedUpgrade` and the wisp upgrade keys (`LightningWispUpgrade`, `FireWispUpgrade`). It loads the chosen weapon's `UpgradeData` when a weapon is picked.
2. When the panel opens, it drops maxed upgrades and splits the rest into **regular** (weapon upgrades + owned wisps, plus at most **one** random unowned wisp if a slot is free) and **fillable** (Damage/Range/Speed). It picks `_maxButtons` (3), taking from regular first, then fillable.
3. Buttons spawn 0.5 s apart and are disabled if you can't afford them. A click → `UpgradesManager.Upgrade*(seeds)` → if seeds changed, commit the new value and close the panel.

**Applying** ([UpgradesManager.cs](file:///d:/UnityProjects/Fruited_To_Fight/Assets/FTF/Scripts/Managers/UpgradesManager.cs)):
- Global upgrades (Damage/Range/Speed) add the delta to **every active weapon**. Class upgrades (Tomahawk/Staff) add damage, speed and range to weapons of that class.
- Weapons equipped *later* get `ApplyAllUpgrades`: `damage = base × dmgMult × classMult`, `range = base × rangeMult × classMult`, `atkSpeed = base / classMult`, and so on.
- **Memento pattern:** when a config is first loaded it snapshots `WeaponStatsSnapshot` / `WispStatsSnapshot`, and `ResetAllUpgrades()` (on restart/exit) restores them so the SO assets aren't permanently changed. `UpgradeData.SetInitialDataValues/ResetAllDataValues` does the same for upgrade levels.
- `CanUpgradeAfflictions()` = some active weapon has fewer than 1 affliction.

**Affliction panel** ([UpgradeAfflictionController.cs](file:///d:/UnityProjects/Fruited_To_Fight/Assets/FTF/Scripts/Controllers/UpgradeAfflictionController.cs)): filters `UpgradeAfflictionData` by the target weapon's `WeaponClass` → buttons → `weapon.AddAffliction(AfflictionKey)`.

**Hover card:** `UpgradesInteractable` shows `(multiplier(L+1) − 1) × 100 %`, the level and the price. `UpgradeDescription` (typewriter text) is **unfinished** (see §11).

### 7.11 Meta progression (Main Menu)
- [PermaUpgradeController.cs](file:///d:/UnityProjects/Fruited_To_Fight/Assets/FTF/Scripts/Controllers/PermaUpgradeController.cs): panel open/close tweens and Skeletal Leaf balance text.
- [UpgradeItemController.cs](file:///d:/UnityProjects/Fruited_To_Fight/Assets/FTF/Scripts/Controllers/UpgradeItemController.cs) (abstract, template method): level stored in an IntVariable, stars instantiated via Addressables (`Img_PermaUpgradeStar`), **cost grows 50% per level** (`cost + round(cost × 0.5)`), max level = `_maxStars + 1`, and an `OnBoughtUpgradeItem()` hook.
  - `UpgradeItemWeapon`: +50% per level to damage/range/speed/knockback, pierce `+max(1, round(p × 0.5))`, attack interval × 0.5 (floor 0.1). It **writes directly to `WeaponConfig`** and can *reverse-engineer* base stats from the current level (`InitializeBaseStats`, `ReversePierce`).
  - `UpgradeItemSpecialAbility`: ±10% to ability cooldown/duration/radius/speed, and spawn count `+1 every 2 levels`.

### 7.12 UI / HUD
| Script | Job |
|---|---|
| `SeedCollectionController`, `EnemiesDefeatedController`, `RoundsController` | header counters (SOAP / events) with PrimeTween punch |
| `HealthBar` | shake + SFX when `Float_PlayerHealth` drops (the fill itself is bound elsewhere) |
| `PauseController` | input action toggles `timeScale` 0/1; Restart → `OnGameRestarted` + reload Gameplay; Exit → MainMenu |
| `ResultSystemPanel` | on `OnShowResultPanel(didWin)`: freeze time, 3 stars (**full HP**, **reached max rounds**, **won**), animated score stamps, leaderboard refresh, Back → MainMenu |
| `OpenSubmitScoreConfirmation` / `SubmitScoreConfirmationController` / `…Animation` | name input (default `JohnFruited`) → `await Events_Leaderboard.OnSubmitScore(...)` → status shown for at least 5 s |
| `LeaderboardController` / `LeaderboardUI` | panel tween + fetch top N → Addressable `Content_PlayerRank` rows, filled by matching child names |
| `LoadingScreenManager` | random tip from `LoadingScreenTextConfig` during scene loads |
| `GameUIManager` | hides the HUD CanvasGroup on restart/exit |
| `DynamicCanvasScaler` | match width when wider than 9:16, otherwise match height |
| `ScaleUpDown`, `LoopingScaleUpDown`, `IconAnimator` | hover/idle juice and sprite-flipbook icons |

**Score formula:** `enemies × 0.5 + seeds × 2.5 + rounds × 5` (rounded into `Int_OverallScore`).

### 7.13 Audio, VFX, camera shake
- **SFX:** anything calls `Events_Sound.PlaySound(clip)` / `PlaySoundWithVolume(clip, vol)`. `SFXManager` plays it on a pooled 2D AudioSource with random pitch (0.9–1.1) and volume (0.8–1.0).
- **BGM:** `BGM_Manager` shuffles its playlist (Fisher–Yates, no immediate repeats) with unscaled PrimeTween fades.
- **VFX:** `Events_VFX.SpawnVFXEvent(assetRef, pos, rot, scale, duration)`. `VFXManager` loads each Addressable once, pools it by key and auto-releases it after `duration`. Used for death VFX, the lightning strike, fire explosions and on-hit effects.
- **Shake:** `Events_Character.RequestShake(force)` → `ScreenShaker` → `CinemachineImpulseSource.GenerateImpulse`. `LightningStrikeVFX` stretches the bolt to the top of the screen and shakes after 0.15 s.

### 7.14 Leaderboard (Supabase)
[SupabaseLeaderboardManager.cs](file:///d:/UnityProjects/Fruited_To_Fight/Assets/FTF/Scripts/Managers/SupabaseLeaderboardManager.cs) (persistent). Full write-up: [Supabase_Leaderboard_Guide.md](file:///d:/UnityProjects/Fruited_To_Fight/Docs/Supabase_Leaderboard_Guide.md).
- Player identity: a GUID stored in `PlayerPrefs["PlayerID"]`.
- **Submit:** GET the existing row for `player_id` + `map_id`. If the old score is ≥ the new one, skip. Otherwise PATCH the row, or POST if there's none. Columns: `player_name, score, rounds_survived, map_id, player_id`.
- **Fetch:** GET top N ordered by `score.desc`, filtered by map (`MapType.Grasslands` also matches a null `map_id`).
- The Inspector has a `[Button("Submit Test Score")]`.

### 7.15 Dev tools
- **Dev Console** (press the **backtick ` key** in any scene): +100/+1000 seeds, God Mode, Kill All, Skip Round, Heal, Reset Gameplay Upgrades, Skeletal Leaf 9999, Reset Perma Upgrades, Show Results (5k/100/20), Spawn Lightning Wisp. To add a command: register a `DevConsoleCommand` in `RegisterAllCommands()`.
- **FTF menu:** `FTF > Open Gameplay / UI / Main Menu Scene`.
- **Inspector buttons:** `WeaponConfig`/`WispConfig` "Test Add/Remove Affliction", abilities "Test Weapon Ability", Supabase "Submit Test Score".
- **Graphify:** `python -m graphify query "how does X work"`, `explain "RoundManager"`, `path "A" "B"`. Run `python -m graphify update .` after code changes. The graph was built from commit `1ff5ce6` and is still current.

---

## 8. Event catalogue

| Event | Signature | Raised by | Listened by |
|---|---|---|---|
| `Events_Game.OnSceneChange` | `string` | MainMenuManager, PauseController, ResultSystemPanel | LoadingScreenManager |
| `Events_Game.OnGameStarted` | `PlayerController` | PlayerController.Start | EnemySpawnManager, EnemyBossSpawnManager |
| `Events_Game.OnGamePaused/Resumed` | — | PauseController | — |
| `Events_Game.OnGameRestarted` | — | PauseController | UpgradesManager, UpgradesController, UpgradeAfflictionController, WispLoader, GameUIManager, EnemiesDefeatedController, DefendingController |
| `Events_Game.OnGameExited` | — | PauseController, ResultSystemPanel, DefendingController | same set as Restarted |
| `Events_Game.OnShowResultPanel` | `bool didWin` | RoundManager (win), PlayerController (death), DevConsole | ResultSystemPanel |
| `Events_Round.OnRoundStarted/Ended` | `int` | RoundManager | — |
| `Events_Upgrades.OnRoundStarted` | — | RoundManager | UpgradesController, UpgradeAfflictionController (close panels) |
| `Events_Upgrades.OnActivateUpgradePanel` | — | RoundManager | UpgradesController |
| `Events_Upgrades.OnActivateUpgradeAfflictionPanel` | — | RoundManager | UpgradeAfflictionController |
| `Events_Upgrades.OnHoveredUpgrade` / `OnChosenWeapon` / `OnActiveUpgradeWeaponSlotChanged` | various | (UI) | UpgradeDescription |
| `Events_Weapons.OnChosenWeapon` | `string key` | WeaponPicker | WeaponLoader, UpgradesManager, UpgradesController, UpgradeAfflictionController, SpecialAbilityUIController, WeaponSpecialAbilityController |
| `Events_Weapons.OnSpawnedWeapon` | `GameObject` | WeaponLoader | PlayerCharacter |
| `Events_Weapons.OnUsedSpecialAbility` | `WeaponClass` | SpecialAbilityInteractable | WeaponSpecialAbilityController |
| `Events_Wisps.OnChosenWisp` | `string key` | UpgradesManager, DevConsole | WispLoader |
| `Events_Wisps.OnSpawnedWisp` | `GameObject` | WispLoader | — |
| `Events_Enemy.OnEnemyHit` | `Vector2, int, DamageSourceInfo` | EnemyHealth | DamageNumbersPool |
| `Events_Enemy.OnEnemyDeath` | — | EnemyHealth | EnemiesDefeatedController |
| `Events_Seed.OnEnemyDeath` | `Transform` | EnemyHealth | SeedsManager, PowerUpManager |
| `Events_Boss.OnBossSpawned` | `EnemyController, EnemyBossConfig` | EnemyBossSpawnManager | BossUIController |
| `Events_Character.OnCharacterChosen` | `CharacterConfig` | (not raised yet) | PlayerController, PlayerCharacter |
| `Events_Character.OnPlayerDeath` | — | (not raised) | WispLoader |
| `Events_Character.RequestShake` | `float` | PlayerController, LightningStrikeVFX | ScreenShaker |
| `Events_PowerUps.Healing` | `float` | HealingPotion | PlayerHealth |
| `Events_Sound.PlaySound[WithVolume]` | `AudioClip[, float]` | many | SFXManager |
| `Events_VFX.SpawnVFXEvent` | `AssetRef, pos, rot, scale, duration` | EnemyHealth, LightningState, FireWisp, LightningWisp, PlayerController | VFXManager |
| `Events_Leaderboard.OnSubmitScore` | `Func<string,int,int,UniTask<bool>>` | assigned by Supabase mgr | awaited by SubmitScoreConfirmationController |
| `Events_Leaderboard.OnFetchLeaderboard` | `Func<int,UniTask<List<LeaderboardEntry>>>` | assigned by Supabase mgr | awaited by LeaderboardUI |

---

## 9. Tuning cheat-sheet (live values)

**Enums:** `WeaponClass` None0 Spear1 Tomahawk2 Staff3 Sword4 · `AfflictionType` None0 Burn1 Ice2 Weakness3 Lightning4 · `WispType` Fire0 Ice1 Poison2 Lightning3 Weakness4 · `UpgradesCategoryType` Damage0 Pierce1 Range2 Knockback3 Speed4 AttackSpeed5 Tomahawk6 LightningWisp7 FireWisp8 Staff9.

| Weapon | Type/Class | Dmg | Range | Pierce | Proj. speed | Atk interval | KB | Ability (CD/Dur/Radius/Count/Speed) |
|---|---|---|---|---|---|---|---|---|
| Spear | Melee / **None** | 100 | 5 | 6 | 10 | 1.5 | 4 | — |
| Staff | Projectile / Staff | 35 | 6 | 1 | 15 | 1.0 | 5 | 2 / 5 / 4 / 1 / 2 + Burn |
| Tomahawk | Projectile / Tomahawk | 40 | 6 | 3 | 10 | 2.0 | 10 | 10 / 6 / 6 / 7 / 300 |
| Sword | Melee / Sword | 45 | 10 | 10 | 0.6 | 0.8 | 15 | (not in picker) |

| Enemy | HP | Dmg | Move | KB | Pool |
|---|---|---|---|---|---|
| Rotted Orange | 100 | 10 | 2 | 12 | 50 |
| Rotted Apple | 150 | 15 | 3 | 12 | 50 |
| Rotted Cherry | 300 | 20 | 3 | 15 | 50 |
| Boss "Oradian" | 500 | 40 | 5 | 20 | rounds 5/10/15 |

| Wisp | Dmg | Range | Atk interval | Proj. speed | Affliction |
|---|---|---|---|---|---|
| FireWisp | 20 | 6 | 1.2 | 20 | Burn |
| LightningWisp | 10 | 6 | 1.2 | 20 | Lightning |

| Upgrade | Category | % / level | Max | Base price |
|---|---|---|---|---|
| Damage | Damage | 5% | 5 | 10 |
| Range | Range | 5% | 5 | 7 |
| Speed | Speed | 5% | 5 | 6 |
| TomahawkUpgrade | Tomahawk | 10% | 5 | 10 |
| StaffUpgrade | **FireWisp (8)** ⚠ | 10% | 5 | 15 |
| FireWispUpgrade | FireWisp | 10% | 5 | 6 |
| LightningWispUpgrade | LightningWisp | 10% | 5 | 6 |

Characters: Eurango speed 8, HP 100, KB resist 10 · Orange speed 10 · Corndalf HP 100 (defend target).
Rounds: max 15, next-round delay 10 s. Player spawn ring for enemies: 25–30 units.

---

## 10. "How do I…" recipes

**Add a new projectile weapon:** follow [Weapon_Creation_And_Upgrade_Guide.md](file:///d:/UnityProjects/Fruited_To_Fight/Docs/Weapon_Creation_And_Upgrade_Guide.md). Short version:
1. Add the `WeaponClass` enum value (and an `UpgradesCategoryType` value if it gets an in-run upgrade).
2. Create a `ProjectileWeapon` subclass (projectile) and a `ProjectileSpawner` subclass (fire pattern).
3. Build the prefabs and a `WeaponConfig` (set `WeaponSpawner`, `WeaponPrefab`, `WeaponLevel` IntVariable).
4. Mark them Addressable and give **all of them the same label** (`XxxConfig`).
5. Add an `UpgradeWeapon` asset with the same label and a button prefab, then add a branch for the category in `UpgradesController` / `UpgradesManager`.
6. Add a button in `WeaponPicker`, map the icon in `SpecialAbilityUIController`, and map the ability prefab in `WeaponSpecialAbilityController`.

**Add an enemy:**
1. Prefab with `EnemyController` (auto-requires the 5 components) and an `EnemyStats._enemyConfigReference`.
2. Create an `EnemyConfig` asset with a unique `EnemyID`, make it Addressable, and add it to `EnemySpawnManager._enemyVariants` with unlock round and weights.

**Add a boss:** create an `EnemyBossConfig` and add it to `EnemyBossSpawnManager._bossVariants` (`SpawnRound`, divisible or exact).

**Add an affliction type:**
1. Add the enum value.
2. Create an `XxxState : AfflictionState` and add a case to `EnemyAfflictionHandler.CreateAfflictionState`.
3. Create an `AfflictionConfig` (with enemy visual / VFX references) and make it Addressable with a label.
4. Add it to `EnemySpawnManager._afflictionConfigs` (for pool prewarm).
5. Create an `UpgradeAfflictionData` whose `AfflictionKey` is that label and whose own label is the weapon key.
6. Add a weapon animator layer name in `WeaponAffliction.SetLayerWeight`.

**Add a wisp:**
1. Create a `WispProjectile` subclass and prefab, a `WispConfig` (Addressable, label `XxxWisp`) and an `UpgradeWisp` (`IsWisp`, `WispAddressableKey = "XxxWisp"`, label `XxxWispUpgrade`).
2. Add `"XxxWispUpgrade"` to `UpgradesController._wispUpgradeKeys`.
3. Add the category to `UpgradesManager`'s lists.

**Add a power-up:** create a `PowerUp` subclass overriding `UsePowerUp()`, a `PowerUpConfig` asset, and an entry in `PowerUpManagerConfig.PowerUpSpawnList`.

**Add a dev command:** add an entry in `DevConsoleController.RegisterAllCommands()`.

---

## 11. Known bugs & tech debt

Found during the read-through and grouped by severity. These were not fixed; this is a review only.

### 🔴 Will break a device build
1. **Unguarded `UnityEditor` usings** in runtime scripts: `UpgradesManager.cs` (`using UnityEditor.PackageManager;`), `HealingPotion.cs` (same), `SpecialAbilityUIController.cs` (`UnityEditor.PackageManager` + `NaughtyAttributes.Editor`). These compile in the Editor but fail in player builds. Delete them (they look like stray IDE auto-imports).
2. **`UpgradeDescription.ResolveDescription`** has an empty `switch` expression (`//dsd`). It compiles with a warning, but it **throws `SwitchExpressionException` at runtime** the moment someone hovers an upgrade.

### 🟠 Gameplay bugs
3. **StaffUpgrade's `Category` is `FireWisp` (8)** instead of `Staff` (9), and `UpgradesManager._upgradesCategoryList` has no Staff entry. Staff upgrades likely route wrong or do nothing. Check this in the Inspector.
4. **`Fire_Staff.AfflictionKey = "BurnConfig"`**, but the Burn config's Addressables label is `"BurnAffliction"` (which `Fire_Tomahawk` uses correctly), so the Staff fire affliction will fail to load.
5. **`UpgradesManager.ResetAllUpgrades`** restores stats but never clears `_activeWeapons` / `_activeWisps` / snapshot lists. After a restart that reuses the manager, the 2-weapon / 3-wisp caps can block equipping.
6. **`EnemySpawnManager` pool expansion**: when every pooled enemy is active, `CreatePooledEnemy` returns an *inactive* enemy that is never activated, so overflow spawns are invisible and don't count toward the round. Rounds with more than 50 of one type alive at once are affected.
7. **`WeaponLoader`** discards the `Instantiate` result and raises `OnSpawnedWeapon` with the **prefab**, not the instance.
8. **`SpecialAbilityUIController.PrepareSpecialAbility`** checks `_firstButton == null` (the Button field) instead of "is this slot free", so it always uses the alternating-overwrite branch.
9. **`UpgradeAfflictionController`**: `Debug.Log(targetWeapon.WeaponClass)` runs before the null check (NRE when no weapon). It always targets `FirstWeaponConfig`, and it loads only one `UpgradeAfflictionData` per weapon even though it shows up to 3 buttons.
10. **`FireWisp` / `LightningWisp`** cancel `_cts` on every volley, so shots still in the air from the previous volley are cancelled (no explosion) if `AtkSpeed` is shorter than the flight time.
11. **`EnemyHealth.ApplyDamage`** has no "already dead" guard, so death events and seed drops can fire twice when two hits land in the same frame.
12. **`PlayerHealth.InitializeHealth`** only refills HP when it is exactly 0. A negative leftover from overkill isn't reset.
13. **`UpgradesController.OnGameRestarted`** clears `_upgradesList` (including base Damage/Range/Speed) without reloading it.
14. **`PlayerController.OnTriggerStay2D`** passes the enemy knockback force as both *force* and *duration*, and `GameOver` can fire twice (from the `OnDeath` event and the explicit HP check).
15. **`WeaponPicker`**: two clicks in one frame leave `_countIndex == 2`, and the panel stays open with `timeScale = 0`.
16. **`SFXManager`** returns sources after `clip.length` without dividing by pitch, so low-pitch sounds get cut short.
17. **`EnemyMovement.MoveTowardsPlayer`** feeds the player's **world position** into the animator velocity params instead of a direction.

### 🟡 Design gaps / cleanup
- No save system: SOAP variables aren't saved, so Skeletal Leaf and perma levels reset on app restart. Also, nothing awards Skeletal Leaf yet (the results screen doesn't grant any).
- Perma and in-run upgrades both mutate `WeaponConfig` SO assets directly. In the Editor these changes can leak into the assets on disk.
- Burn stacks are counted but unused. `Ice`/`Weakness` have no assets and no weapon visual layers. `Spear.asset` has `WeaponClass = None`.
- `DevConsoleController` ships in release builds (no `#if DEVELOPMENT_BUILD`).
- Supabase URL and anon key are serialized in the scene/prefab (the anon key is meant to be public, but RLS must be on).
- `RoundManager` has unused Inspector fields. `SkeletalLeafManager` and `BossHealthUIManager` are empty stubs. Many `async void` methods have no cancellation. Several Addressables handles are never released.
- Some `transform.Find("…")` / `FindObjectsByType` calls go against your own standards (DevConsole, Leaderboard, Results, `RoundManager.SkipRound`).
- `PlayerStateMachine` lives in the namespace `Collection.StateMachine`, and the enum file `UpgradesPanel.cs` declares `UpgradesCategoryType`.
- There is a missing-script component on `DamageNumbers/DamageNumberCanvas/FloatingJoystickUI` in the Gameplay scene.

---

## 12. Self-quiz

<details><summary>1. How does a chosen weapon reach six different systems without them referencing each other?</summary>
<code>WeaponPicker</code> raises <code>Events_Weapons.OnChosenWeapon("StaffConfig")</code>. Each listener Addressables-loads its own asset type with that shared label (WeaponConfig, UpgradeData, UpgradeAfflictionData…).
</details>

<details><summary>2. How does RoundManager know a round is over?</summary>
<code>EnemyController.OnEnable/OnDisable</code> increments and decrements the SOAP <code>Int_ActiveEnemyCount</code>. RoundManager subscribes to <code>OnValueChanged</code> and ends the round when the count is 0 and nothing is left to spawn.
</details>

<details><summary>3. Is <code>WeaponAtkSpeed</code> attacks per second?</summary>
No. It's <b>seconds between attacks</b> (the same goes for wisp <code>AtkSpeed</code>). Upgrades divide it to make you faster.
</details>

<details><summary>4. When does a projectile start homing?</summary>
Only after its first pierce (<code>CurrentPierce &lt; WeaponPierce</code>). Single-pierce projectiles never home.
</details>

<details><summary>5. Why don't upgrades permanently change the ScriptableObject assets?</summary>
<code>UpgradesManager</code> snapshots each config's stats on first load (<code>WeaponStatsSnapshot</code>/<code>WispStatsSnapshot</code>) and restores them on <code>OnGameRestarted</code>/<code>OnGameExited</code>. <code>UpgradeData</code> keeps <code>Initial*</code> fields too.
</details>

<details><summary>6. What decides a damage number's colour?</summary>
The <code>DamageSourceInfo</code> passed into <code>TakeDamage</code>. <code>DamageNumbersPool.GetDamageColor</code> checks affliction → weapon+affliction → weapon → wisp → white.
</details>

<details><summary>7. What happens when an enemy dies?</summary>
<code>EnemyHealth.KillEnemy</code>: death SFX and VFX → <code>Events_Seed.OnEnemyDeath(transform)</code> (seed + 15% power-up roll) → <code>Events_Enemy.OnEnemyDeath</code> (kill counter) → clear afflictions → <code>SetActive(false)</code> (pool, active count −1).
</details>

<details><summary>8. How does Lightning differ from Burn?</summary>
Burn deals <code>Power</code> every second. Lightning builds to <code>MaxStacks</code> (2), shows a strike VFX, then after 0.12 s deals <code>Power×4</code> to every enemy within 5 units.
</details>

<details><summary>9. How is the leaderboard decoupled from the UI?</summary>
<code>Events_Leaderboard</code> holds <code>Func&lt;…, UniTask&lt;…&gt;&gt;</code> delegates that <code>SupabaseLeaderboardManager</code> assigns in <code>OnEnable</code>. The UI simply <code>await</code>s them.
</details>

<details><summary>10. Why does the UI live in its own scene?</summary>
<code>GameSceneManager</code> loads <code>UI</code> additively, so HUD and panels can be edited in isolation. They talk to gameplay only through events and SOAP variables.
</details>

---

## 13. Other docs in this repo
| Doc | Covers |
|---|---|
| [Weapon_Creation_And_Upgrade_Guide.md](file:///d:/UnityProjects/Fruited_To_Fight/Docs/Weapon_Creation_And_Upgrade_Guide.md) | step-by-step new weapon + upgrades |
| [Projectile_Weapon_Affliction_Guide.md](file:///d:/UnityProjects/Fruited_To_Fight/Docs/Projectile_Weapon_Affliction_Guide.md) | affliction architecture and setup |
| [WeaponSpear_Homing_Calculations.md](file:///d:/UnityProjects/Fruited_To_Fight/Docs/WeaponSpear_Homing_Calculations.md) | homing math |
| [Supabase_Leaderboard_Guide.md](file:///d:/UnityProjects/Fruited_To_Fight/Docs/Supabase_Leaderboard_Guide.md) | DB schema, scripts, setup checklist |
| [Unity_Async_Awaitable_Guide.md](file:///d:/UnityProjects/Fruited_To_Fight/Docs/Unity_Async_Awaitable_Guide.md) | async/UniTask primer |
| [Vertical_Slice_Roadmap.md](file:///d:/UnityProjects/Fruited_To_Fight/Vertical_Slice_Roadmap.md) | P1/P2/P3 roadmap (uncommitted) |
| [graphify-out/GRAPH_REPORT.md](file:///d:/UnityProjects/Fruited_To_Fight/graphify-out/GRAPH_REPORT.md) | auto-generated code graph |
