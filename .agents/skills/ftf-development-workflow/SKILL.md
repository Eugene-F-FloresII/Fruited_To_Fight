---
name: ftf-development-workflow
description: >-
  Enforces Fruited To Fight's core Unity development workflow across four pillars:
  Addressables-first spawning and ScriptableObject loading, modular child-GameObject
  prefab composition, Unity native Animator sprite animation, and the SOAP vs. C#
  Events state-vs-signals split. Use whenever building, refactoring, wiring, spawning,
  or reviewing gameplay features, prefabs, ScriptableObjects, Addressables, sprite
  animations, SOAP variables, or C# events in Fruited To Fight.
---

# Fruited To Fight — Development Workflow

Authoritative project workflow for **Fruited To Fight** (`d:\UnityProjects\Fruited_To_Fight`). Follow all four pillars below for every new feature, prefab, ScriptableObject, animation, and refactor.

---

## Companion Skills

| Skill | Covers |
| :--- | :--- |
| [`ftf-unity-cli-workflow`](../ftf-unity-cli-workflow/SKILL.md) | Graphify-first planning, live Unity CLI (`unity command`), compile/console verification |
| [`use-graphify`](../use-graphify/SKILL.md) | Querying and updating the local `graphify-out/` knowledge graph |
| [`Eugene-coding-standards`](../Eugene-coding-standards/SKILL.md) | Naming conventions, suffixes (`Async`, `OP`, `Address`), script ordering, UniTask, Object Pooling |
| [`Scripts Folder Structure`](../Scripts%20Folder%20Structure/SKILL.md) | Placing C# scripts under `Assets/FTF/Scripts/` |
| [`ftf-2d-pixel-art`](../ftf-2d-pixel-art/SKILL.md) | Sprite art canon, PPU 32 pixel grid, palettes, and import settings |

---

## Pillar 1 — Addressables-First Spawning & Config Loading

1. **Every runtime-spawned entity is a Prefab** stored in `Assets/FTF/Prefabs/<Category>/` and assigned to its dedicated **PascalCase domain Addressable Group** — never add new assets to `Default Local Group`.
2. **Every Config / Data ScriptableObject** (`*Config`, `*Upgrade*`, `*Data` under `Assets/FTF/Prefabs/Data_<Category>/`) **must also live in its respective domain Addressable Group** and be loaded via Addressables in scripts.
3. **Explicit exception — SOAP runtime variables stay direct Inspector references.** Assets under `Assets/FTF/Prefabs/SOAP/` (`IntVariable`, `FloatVariable`, `BoolVariable`, `Vector2Variable`) are **not** put into Addressable groups so Obvious SOAP Inspector bindings (`BindText`, `BindFillingImage`, live playmode inspection) continue to work cleanly.

### Domain Addressable Groups
- **Existing groups:** `Affliction`, `Boss`, `Leaderboard`, `PowerUps`, `Special Abilities`, `Stars`, `VFX`, `Wisps`.
- **Create dedicated PascalCase groups for new domains** (instead of `Default Local Group`): `Weapons`, `Enemies`, `Characters`, `Seeds`, `Upgrades`.

### Script Loading Rules
- **Single known asset:** Use a typed `AssetReferenceGameObject` or `AssetReferenceT<T>` field and load with `.LoadAssetAsync<T>().ToUniTask()` (use UniTask, never Coroutines).
- **Multi-system shared bundle (e.g., weapon/wisp keys like `"TomahawkConfig"`):** Apply an Addressable **Label** to all assets belonging to that entity, store the label string in a `Constants` script (no raw magic strings), and load each required type with `Addressables.LoadAssetAsync<T>(label)`.
- **Multi-spawn prefabs:** Combine Addressables template loading with **Object Pooling** (`UnityEngine.Pool.ObjectPool<GameObject>` or `Queue<T>`, following the `VFXManager` pattern). Never call raw `Instantiate()` repeatedly for projectiles, enemies, VFX, seeds, or damage numbers.
- **Handle cleanup:** Cache `AsyncOperationHandle` instances and release them with `Addressables.Release(handle)` in `OnDestroy()`. For one-off `Addressables.InstantiateAsync(...)` calls, release via `Addressables.ReleaseInstance(...)`.
- **Naming:** Suffix Addressables methods with `Address`, pooled methods with `OP`, and UniTask methods with `Async` (e.g., `SpawnVFXAsyncOPAddress`).

---

## Pillar 2 — Modular Child-GameObject Prefab Composition

Do **not** overcrowd a single root GameObject with unrelated scripts, renderers, trails, particles, and behaviors. Split responsibilities into focused child GameObjects and reusable nested prefabs.

### Canonical Blueprint (`Tomahawk`)

```text
Tomahawk                        # Root: lightweight coordinator, core physics/pooled lifecycle, pos (0,0,0)
├── Weapon_Tomahawk_Homing      # Modular behavior sub-object
├── Weapon_Tomahawk             # Primary SpriteRenderer + Animator
├── Weapon_Trail                # Base TrailRenderer
├── NoAffliction                # Default state visual container
└── FireAffliction              # Nested prefab — reusable elemental VFX module
    ├── PS_Fire                 # ParticleSystem
    └── Trail_Fire              # Affliction TrailRenderer
```

### Prefab Rules
- **Inspector wiring only:** Assign child component references via `[SerializeField] private` Inspector fields. Never use `GameObject.Find` and avoid runtime `GetComponent` / `GetComponentInChildren` lookups.
- **Self-contained prefabs:** Never reference scene objects outside the prefab's own hierarchy.
- **Reusable nested prefabs:** Extract shared sub-modules (`FireAffliction`, `LightningAffliction`, `HealthBar`, status VFX) as nested prefabs so changes propagate consistently.
- **Clean roots:** Reset prefab root position to `(0, 0, 0)` and keep root scripts focused on coordination and pooled lifecycle (`OnEnable` / `OnDisable` resets).

---

## Pillar 3 — Unity Native Animation for Sprites

1. **Always use Unity's `AnimationClip` + `AnimatorController` + `Animator`** for sprite-frame animations — including characters, enemies, weapons, projectiles, melee slashes, afflictions, wisps, VFX flipbooks, and animated UI icons.
2. **Asset location:** Save clips and controllers under `Assets/FTF/Animations/<Category>/` (`Characters`, `Enemy`, `Weapons`, `Afflictions`, `Wisps`, `UI`).
3. **Code interaction:**
   - Drive transitions via cached `Animator.StringToHash(...)` parameters and triggers.
   - Use **Animator Layers** (`SetLayerWeight`) for state/affliction visual overlays (e.g., `"Fire Affliction"` layer).
   - Use **Animation Events** for frame-synced gameplay actions (explosion spawn, hit frame, pool return) instead of manual frame counters in `Update()`.
4. **Allowed code-driven exceptions (only when necessary):**
   - **PrimeTween** for UI/panel transitions, scale punches, and transform motion (pass `useUnscaledTime: true` when `timeScale == 0`).
   - Material/shader flash pulses (e.g., short hit-flash tint).
   - Purely procedural runtime visuals that cannot be authored as an `AnimationClip`.

---

## Pillar 4 — SOAP vs. C# Events ("State vs. Signals" Split)

Keep one unambiguous responsibility per mechanism so reactive state and event buses never tangle:

| Mechanism | Location | Purpose | Examples |
| :--- | :--- | :--- | :--- |
| **SOAP `ScriptableVariable`** | `Assets/FTF/Prefabs/SOAP/` | **Shared reactive state** read/observed by multiple systems or UI | `Float_PlayerHealth`, `Int_ActiveEnemyCount`, `Int_CurrentRounds`, `Int_OverallScore`, `Int_*Level`, `Vector2_MoveDirection` |
| **Static C# Event Bus** | `Assets/FTF/Scripts/Shared/Events/Events_*.cs` | **Global stateless one-shot signals**, commands with payloads, and async request/response | `Events_Weapons.OnChosenWeapon`, `Events_Sound.PlaySound`, `Events_VFX`, `Events_Round`, `Events_Game`, `Events_Leaderboard` |
| **Instance C# `event`** | On the owning MonoBehaviour | **Prefab-internal wiring** between sibling/parent/child components inside one prefab | `EnemyHealth.OnDeathEvent` → `EnemyVisuals` |

### Hard Rules
1. **Zero SOAP `ScriptableEvent` assets** in `Assets/FTF/`. All global signals go through `Assets/FTF/Scripts/Shared/Events/Events_*.cs`.
2. **Single Writer (Owner), Many Observers:** Exactly **one** authoritative script writes and resets each SOAP `ScriptableVariable`. UI and other systems only read `.Value` or subscribe to `.OnValueChanged`.
3. **No local mirror fields:** Never duplicate a SOAP variable's value in a parallel private `int`/`float` field on the same controller.
4. **No redundant Event-to-SOAP bridges:** Do not fire a static C# event solely to increment a SOAP variable when the owner can update it directly (or have the single counter owner react cleanly without mirroring state).
5. **No presentation-to-gameplay feedback loops:** UI/visual listeners attached to `SOAP.OnValueChanged` only update visuals/UI. Gameplay owners emit SFX, VFX, and game-state signals.
6. **Strict lifecycle pairing:** Every `+=` in `OnEnable()` **must** have a matching `-=` in `OnDisable()`. For new `Events_*.cs` entries, prefer `public static event Action<...>` with a `Raise...(...)` helper so external code cannot overwrite delegates with `=`.
7. **SOAP asset hygiene:** Keep all SOAP variables inside `Assets/FTF/Prefabs/SOAP/` (organized into domain subfolders such as `Upgrades/`, `PermaUpgrade/`, `Wisps/`, `Afflictions/`, `Currency/`) and prefix by type: `Int_`, `Float_`, `Bool_`, `Vector2_`.

For concrete before/after refactoring examples grounded in this codebase and the **Legacy Migration Checklist**, see [`references/soap-and-migration-examples.md`](./references/soap-and-migration-examples.md).

---

## End-to-End Feature Checklist (Definition of Done)

1. **Query Graphify** (`python -m graphify query` / `explain` / `path`) to map impacted classes, `Events_*`, `*Config` SOs, and prefabs.
2. **Author Prefab + Config SO:**
   - Split prefab into modular child GameObjects / nested prefabs (root at `(0,0,0)`).
   - Place prefab in `Assets/FTF/Prefabs/<Category>/` and Config SO in `Assets/FTF/Prefabs/Data_<Category>/`.
   - Assign both to their PascalCase domain Addressable Group (not `Default Local Group`).
3. **Animate via Unity Animator:** Create `AnimationClip` + `AnimatorController` under `Assets/FTF/Animations/<Category>/`; wire frame-synced actions via Animation Events.
4. **Wire State & Signals:**
   - Shared state → SOAP `ScriptableVariable` in `Assets/FTF/Prefabs/SOAP/` (single owner, direct Inspector ref, no mirror field).
   - Global signals → `Events_*.cs` (paired `OnEnable`/`OnDisable`, `event` + `Raise...` helper).
   - Prefab-internal signals → instance C# `event`.
5. **Load & Pool Safely:** Use typed `AssetReferenceT<T>` or `Constants`-backed label, `ToUniTask()`, Object Pooling for multi-spawn prefabs, and release cached handles in `OnDestroy()`.
6. **Verify via Unity CLI & Refresh Graph:**
   - `unity command --project-path "D:\UnityProjects\Fruited_To_Fight" script recompile` + `script recompile_status`
   - `unity command --project-path "D:\UnityProjects\Fruited_To_Fight" console status` (`consoleErrors: 0`, `compilationFailed: false`)
   - `python -m graphify update .`
