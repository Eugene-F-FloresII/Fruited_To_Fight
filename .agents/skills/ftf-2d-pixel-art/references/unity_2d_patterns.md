# Fruited To Fight — Unity 2D Integration Patterns

Technical reference extracted from `.meta` importers, Prefabs, Animator Controllers, Animation Clips, `TagManager.asset`, and C# scripts under `Assets/FTF/`.

---

## 1. Texture Importer (`.meta`) Specification

Unity stores PPU under `spritePixelsToUnits` in `.meta` YAML (not `spritePixelsPerUnit`).

| Setting | `.meta` Key | Canonical Target | Observed Project Audit (`74` canonical) |
| :--- | :--- | :---: | :--- |
| Texture Type | `textureType` | `8` (Sprite 2D and UI) | `8` on sprites |
| Sprite Mode | `spriteMode` | `1` (Single) or `2` (Multiple) | Sheets & some single-slice UI use `2` |
| Pixels Per Unit | `spritePixelsToUnits` | **`32`** | `32`: `50` · `100`: `20` (titles, CompleteLevel, Slash) · `104`: `4` (legacy Eurango) |
| Filter Mode | `filterMode` | **`0` (Point / no filter)** | `Point`: `69` · `Bilinear`: `5` (root splash/title PNGs only) |
| Compression (Default) | `platformSettings[Default].textureCompression` | **`0` (Uncompressed)** | `Uncompressed`: `53` · `Normal`: `21` (fix Normal → Uncompressed for crisp pixel art!) |
| Alpha Is Transparency | `alphaIsTransparency` | `1` | `1` |
| Mipmaps | `enableMipMap` | `0` | `0` |
| Default Pivot | `spritePivot` | `{x: 0.5, y: 0.5}` | `{x: 0.5, y: 0.5}` |
| Max Texture Size | `maxTextureSize` | `2048` | `2048` |

> **Important slicing coordinate note:** Unity `.meta` `spriteSheet.sprites[].rect.y` is measured from the **bottom-left** corner of the image. When slicing via Pillow/Python, convert to top-left origin with `top = img_height - (rect_y + rect_height)`, `bottom = img_height - rect_y`.

### 1.1 Automated Unity 6 Slicing Recipe (Unity CLI `unity command` + `SpriteDataProviderFactories`)

When **Unity CLI (`com.unity.pipeline`)** is connected to Unity 6 (`6000.3.8f1`), prefer the verified script-file pipeline after a single-task `flash` copy verifies exact byte-size & SHA-256 parity (fallback to `unityMCP` only if Pipeline is unavailable):

1. Write a `.cs` script **outside `Assets/`** (e.g., `<scratch>/slice_sprite.cs`) that calls `AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate)` and uses `UnityEditor.U2D.Sprites.SpriteDataProviderFactories` (example for a horizontal strip of `frameCount` × `frameW` × `frameH`):
   ```csharp
   var path = "Assets/FTF/Art/2D Models/Characters/EurangoTheMango/Eurango_Run_Sheet_64x64.png";
   var imp = (TextureImporter)AssetImporter.GetAtPath(path);
   imp.textureType = TextureImporterType.Sprite;
   imp.spriteImportMode = SpriteImportMode.Multiple;
   imp.spritePixelsPerUnit = 32;
   imp.filterMode = FilterMode.Point;
   imp.mipmapEnabled = false;
   imp.alphaIsTransparency = true;
   imp.textureCompression = TextureImporterCompression.Uncompressed;
   foreach (var plat in new[] { "DefaultTexturePlatform", "Android" }) {
       var ps = imp.GetPlatformTextureSettings(plat);
       ps.overridden = plat != "DefaultTexturePlatform";
       ps.textureCompression = TextureImporterCompression.Uncompressed;
       imp.SetPlatformTextureSettings(ps);
   }
   imp.SaveAndReimport();

   var factory = new UnityEditor.U2D.Sprites.SpriteDataProviderFactories();
   factory.Init();
   var dp = factory.GetSpriteEditorDataProviderFromObject(imp);
   dp.InitSpriteEditorDataProvider();
   var rects = new SpriteRect[frameCount];
   for (int i = 0; i < frameCount; i++) {
       rects[i] = new SpriteRect {
           name = $"{sheetName}_{i}",
           rect = new Rect(i * frameW, 0, frameW, frameH),
           alignment = SpriteAlignment.Center,
           pivot = new Vector2(0.5f, 0.5f),
           spriteID = GUID.Generate()
       };
   }
   dp.SetSpriteRects(rects);
   dp.Apply();
   imp.SaveAndReimport();
   ```
2. Run it via Unity CLI:
   ```powershell
   unity command --project-path "D:\UnityProjects\Fruited_To_Fight" script eval --file "<scratch>/slice_sprite.cs"
   ```
3. `unity command --project-path "D:\UnityProjects\Fruited_To_Fight" console status` — verify `consoleErrors: 0` and `compilationFailed: false`. *(Note: the snippet above initializes centered `(0.5f, 0.5f)` pivots; live `Eurango_Idle_Sheet_64x64.png.meta` / `Eurango_Run_Sheet_64x64.png.meta` were subsequently tuned to custom bottom-aligned pivots `alignment: 9`, `y ≈ 0.04–0.05` — preserve existing `.meta` pivots if re-slicing in place. Fallback to `unityMCP` `refresh_unity` → `execute_code` → `read_console` only if Pipeline is unavailable.)*
- **Offline Unity Editor Fallback:** When Unity Editor is closed (`Library/Pipeline/.unity-pipeline-port` absent), author Unity `6000.3.8f1`-valid `.meta` files mirroring a verified sliced sibling `.meta` (unique GUIDs, `spriteMode: 2`, `spritePixelsToUnits: 32`, `filterMode: 0`, `textureCompression: 0` on both `DefaultTexturePlatform` and `Android`, bottom-left origin rects, pivot `(0.5, 0.5)`) and keep a fallback `SpriteDataProviderFactories` `.cs` script inside `<scratch>/` in case re-slicing inside Unity is later requested.

### Verified 9-Slice UI Borders (`L, B, R, T`)
| Asset | Canvas W×H | Border `(x, y, z, w)` | Stored Where |
| :--- | :---: | :---: | :--- |
| `UniversalButton.png` | `64×64` (two `64×32` slices: normal & hover) | `14, 5, 14, 5` | Per-slice |
| `KillsPanel.png` | `97×35` | `35, 7, 5, 10` | Per-slice |
| `SeedPanel.png` | `97×35` | `35, 7, 5, 10` | Per-slice |
| `RoundsPanel.png` | `78×20` | `5, 4, 5, 4` | Per-slice |
| `PaperPanel.png` | `96×96` | `32, 32, 32, 32` | Per-slice |
| `WoodenPanel.png` | `96×96` | `32, 32, 32, 32` | Per-slice |
| `WoodenPanel_2.png` | `96×96` | `32, 32, 32, 32` | Per-slice |

*(Because those UI PNGs use `spriteMode: 2` with a single slice entry, their 9-slice border lives inside `spriteSheet.sprites[0].border`, not top-level `spriteBorder`.)*

---

## 2. Sorting Layers, Physics Layers & `m_SortingOrder`

`ProjectSettings/TagManager.asset` defines **only one sorting layer**: `Default` (`uniqueID: 0`). All depth ordering is handled via `SpriteRenderer.m_SortingOrder`.

### Physics Layers (`TagManager.asset`)
| Layer Index | Name |
| :---: | :--- |
| `0` | `Default` |
| `5` | `UI` |
| `6` | `Enemy` |
| `7` | `Player` |
| `8` | `Weapon` |
| `9` | `Seeds` |
| `10` | `Procedural` |
| `11` | `PowerUp` |

### `m_SortingOrder` Conventions
All inspected `SpriteRenderer` components use `m_SortingLayerID: 0`, `m_SpriteSortPoint: 0` (Center), `m_MaskInteraction: 0` (None), and built-in `Sprites-Default` (except `Animation_Lightning`, which uses a custom material GUID `54c99c933c39436439788ece4c0ef17c`).

| `m_SortingOrder` | Used For | Verified Prefab / Object |
| :---: | :--- | :--- |
| `-1` | Ground/behind-enemy affliction VFX | `Enemy_RottedOrange/BurnAfflictionEnemy/Animation_Fire` |
| `0` | Enemies | `Enemy_RottedApple`, `Enemy_RottedCherry`, `Enemy_RottedOrange` (roots) |
| `1` | Projectiles, ranged/thrown weapons, lightning affliction | `Weapon_Spear`, `Tomahawk/Weapon_Tomahawk`, `Animation_Lightning` |
| `20` | Playable Hero Sprites | `Player/Character_Eurango`, `Player/Character_Orange` |
| `30` | Equipped Melee Weapons (in front of hero) | `Player/WeaponLoader/RightHand_Weapon/Sword` |
| `31` | Melee Slash VFX | `SwordSlash` |

---

## 3. Prefab Child Hierarchies

### `Assets/FTF/Prefabs/Player/Player.prefab`
```text
Player (Layer 7: Player_Character, PlayerController, PlayerHealth, Rigidbody2D [gravity=0, freezeRotZ])
├── Player_Collider (BoxCollider2D 1×1)
├── Character_Orange [inactive] (SpriteRenderer order=20, Animator: Character_Orange.controller)
├── Character_Eurango [active] (SpriteRenderer order=20, Animator: Character_Eurango.controller)
├── WeaponLoader (WeaponLoader script)
│   ├── RightHand_Weapon (pos: 1.116, 0, 0 | rot: 0, 180, 0)
│   │   ├── Sword [inactive] (SpriteRenderer order=30, scale=1.6)
│   │   └── Spear [inactive] (Spear, Rigidbody2D Kinematic)
│   │       ├── Weapon_Spear (Layer 8: SpriteRenderer order=1, CapsuleCollider2D)
│   │       ├── Weapon_Spear_Homing (Layer 8: CircleCollider2D trigger, WeaponTriggerHoming)
│   │       ├── Weapon_Trail (Layer 8: TrailRenderer)
│   │       └── Weapon_PooledTransform
│   └── LeftHand_Weapon (pos: -1.14, 0, 0 | empty socket)
├── CompanionLoader (WispLoader)
│   ├── SpawnPoint1
│   └── SpawnPoint2
├── SpecialAbilityLoader (WeaponSpecialAbilityController) → SA_Spawnpoint
├── CinemachineCamera
├── SeedCollector / PowerUpCollector / SeedSeeker
```
*(No `Character_Hands` child exists inside `Player.prefab` or any character prefab; `Hands_Spear_Idle.anim` is orphaned/legacy.)*

### Enemy Prefabs (`Enemy_RottedApple`, `Enemy_RottedCherry`, `Enemy_RottedOrange`)
- Root object (Layer `6`): `SpriteRenderer` (`order: 0`), `Animator`, `EnemyController`, `Rigidbody2D`, `BoxCollider2D` (trigger), `EnemyHealth`, `EnemyStats`, `EnemyMovement`, `EnemyVisuals`, `EnemyAfflictionHandler`.
- Optional affliction children (nested prefab instances on `Enemy_RottedOrange`):
  - `BurnAfflictionEnemy` [inactive] → `PS_Fire` (`ParticleSystem`) + `Animation_Fire` (`SpriteRenderer` order `-1`, `IconAnimator` @ `12` FPS).
  - `LightningAfflictionEnemy` [inactive] → `Animation_Lightning` (`SpriteRenderer` order `1`, `scale 1.2`, custom mat, `IconAnimator` @ `12` FPS) + `PS_Lightning`.

### Weapon & Slash Prefabs
- `Weapon_Spear.prefab` (root, Layer `8`): `SpriteRenderer` (`order: 1`), `Weapon_Spear`, `CapsuleCollider2D`, `Rigidbody2D` (Dynamic, Mass `100`, Gravity `0`, Continuous) → `Weapon_Spear_Homing`, `Weapon_Trail`.
- `Tomahawk.prefab` (root, Layer `0`): `Tomahawk`, `WeaponAffliction`, `Rigidbody2D`, `Animator` (`Tomahawk.controller`) → `Weapon_Tomahawk_Homing`, `Weapon_Tomahawk` (`SpriteRenderer` order `1`), `Weapon_Trail`, `NoAffliction`, `FireAffliction` [inactive].
- `Assets/FTF/Prefabs/Slash/SwordSlash.prefab` (root, Layer `0`): `SpriteRenderer` (`order: 31`), `SlashAnimator` (script-driven frame swap over `8` sprites, `_useWeaponAttackSpeed: 1`, `_fixedFps: 12`).

---

## 4. Transform Scale & World-Unit Math

$$\text{World Size (units)} = \frac{\text{Sprite Pixels}}{\text{PPU}} \times \text{localScale}$$

| Prefab / Visual | Native Trim | PPU | Prefab `localScale` | Rendered World Size | Notes |
| :--- | :---: | :---: | :---: | :---: | :--- |
| `Character_Eurango` *(superseded legacy `Idle-Sheet 1`, `used_by=0`)* | `44×71` | `104` | `(5, 5, 5)` *(base prefab: `2`)* | `2.12 × 3.41` | Superseded / unused legacy override (`pos y: -1.09`). |
| `Character_Orange` *(legacy)* | `21×29` | `32` | `(2, 2, 2)` | `1.31 × 1.81` | Crisp `1px = 0.0625` world units. |
| `Enemy_RottedOrange` | `18×20` | `32` | `(2, 2, 2)` | `1.13 × 1.25` | Matches `Character_Orange` texel density. |
| `Enemy_RottedApple` | `21×28` | `32` | `(2, 2, 2)` | `1.31 × 1.75` | Matches `Character_Orange` texel density. |
| `Enemy_RottedCherry` | `40×32` | `32` | `(2, 2, 2)` | `2.50 × 2.00` | Twin cherries; matches texel density. |
| **`Eurango_Idle_Sheet_64x64` / `Eurango_Run_Sheet_64x64` *(approved in Unity)*** | `36–46 × 55–58` (`64×64` cell) | **`32`** | **`(1, 1, 1)`** *(or `1.25` to match `2×` enemies)* | `1.13–1.44 × 1.72–1.81` | Live & sliced in `Assets/FTF/Art/2D Models/Characters/EurangoTheMango/`; `Point`, `Uncompressed` (Default + Android), `6` / `8` sprites `_0.._N`. |
| **`Corndalf` *(canon mage target)*** | `59 × 83` (`64×96` cell) | **`32`** | **`(1, 1, 1)`** | `1.84 × 2.59` | Standardize on `PPU = 32` + uniform `scale` across the scene to prevent mixels. |
| `RightHand_Weapon/Sword` | `13×48` | `32` | `(1.6, 1.6, 1.6)` | `0.65 × 2.40` | Scaled up slightly to read well in combat. |
| `Weapon_Spear` / `Weapon_Tomahawk` | `9×51` / `20×30` | `32` | `(1, 1, 1)` | `0.28×1.59` / `0.63×0.94` | Base scale `1`. |

> **Golden Rule for Texel Consistency:** Avoid mixing `scale (2,2,2)` and `scale (1,1,1)` on PPU `32` sprites in the same scene — `2×` sprites appear to have pixels twice as large ("mixels"). When upgrading to `64×80`/`64×96` heroes, keep a consistent `scale` across heroes, enemies, weapons, and tiles (all `(1,1,1)` or all `(2,2,2)`).

---

## 5. Animator Controllers & Clips

All `16` inspected animated `.anim` clips use **`m_SampleRate: 60`** and **`m_LoopTime: 1`** *(excluding the 2 empty `NoAfflictionIdle`/`IdleNoAffliction` clips)*.

| Controller | Parameters | States / Layers | Notes |
| :--- | :--- | :--- | :--- |
| `Corndalf.controller` | *(none)* | `Corndalf_Idle` (default) | `12` frames, `0.9s` loop (`~0.075s`/frame). |
| `Character_Eurango.controller` | `VelocityX` (Float), `VelocityY` (Float), `IsMoving` (Bool) | `Idle` ↔ `Movement` (2D Freeform Directional BlendTree, `HasExitTime: 0`, `Duration: 0.25`) | `Idle.anim`: `6` keys (`m_StopTime: 0.43333334`, `Eurango_Idle_Sheet_64x64.png`, guid `cf2647a7...`); `Running.anim`: `8` keys (`m_StopTime: 0.59999996`, `Eurango_Run_Sheet_64x64.png`, guid `017d2fbd...`). |
| `Character_Orange.controller` | `VelocityX` (Float), `VelocityY` (Float), `IsMoving` (Bool), `IsIdle` (Bool, unused) | `Idle` ↔ `Movement` (2D BlendTree: `Run_Left` / `Run_Right`) | `Idle`: 4+1 keys (`0.68s`); `Run_Left/Right`: 2+1 keys (`0.35s`). |
| `Enemy_RottedApple.controller` | `VelocityX` (Float), `VelocityY` (Float) | `Movement` (default 2D BlendTree: `Run_Right` / `Run_Left`) | `Run_Left.anim` animates **`m_FlipX = 1`** using the `Right` sheet! |
| `Enemy_RottedCherry.controller` | `VelocityX` (Float), `VelocityY` (Float) | **`RottedCherry_RunLeft` (default — BUG!)**, unconnected `Blend Tree` | `RunRight.anim` animates **`m_FlipX = 1`** using the `Left` sheet! |
| `Enemy_RottedOrange.controller` | `VelocityX` (Float), `VelocityY` (Float) | `Movement` (default 2D BlendTree: `Enemy_Run_Left` / `Enemy_Run_Right`) | Uses two separate Left/Right PNG sheets. |
| `Tomahawk.controller` | `Index` (Int, default `0`) | Layer 0 `No Affliction` (`Spinning`, `0.05s`/frame); Layer 1 `Fire Affliction` weight `0` (`FireWeaponSpinning`, `0.033s`/frame) | Targets child `Weapon_Tomahawk`. |
| `Img_HealthBar.controller` | *(none)* | `IdleHealth` (`19` keys, `0.05s`/frame, `0.97s` loop) | Animates UI **`Image.m_Sprite`** (`classID: 114`). |

---

## 6. C# Visual Hooks & ScriptableObject Patterns

- **`PlayerController.cs`:**
  - Tracks `FacingDirection` (default `Vector2.right`).
  - Sets Animator floats `"VelocityX"` and `"VelocityY"`.
  - Calls `_playerCharacter.FlipCharacter(true)` when `FacingDirection.x < 0`, `false` when `> 0`.
  - Spawns `CharacterConfig.DeathVFX` via `Events_VFX.SpawnVFXEvent` on death and triggers camera shake (`_cameraShakeForce = 1f`) on knockback.
- **`PlayerCharacter.cs`** *(class name `Player_Character`)*:
  - Activates `_characters[characterConfig.CharacterId]` and caches `CharacterAnimator = GetComponentInChildren<Animator>()`.
  - **Facing Flip Formula:** `sr.flipX = isMovingLeft ^ _characterConfig.IsFacingLeftByDefault;`
  - Whenever adding a new hero sprite, record whether the art faces **left** or **right** by default and set `CharacterConfig.IsFacingLeftByDefault` to match!
- **`EnemyVisuals.cs`:**
  - Drives Animator floats `"VelocityX"` and `"VelocityY"` and `_animator.speed`.
  - **Hit Flash:** Swaps `_spriteRenderer.material` to `_hitMaterial` (`guid: f6fc82d52acb33e4f93cf7004c6be449`) for **`150ms`** using **UniTask** (`CancellationTokenSource`), then restores `_defaultMaterial` (also restored in `OnDisable()`).
- **`WeaponLoader.cs`:**
  - Subscribes to `Events_Weapons.OnChosenWeapon`.
  - Loads Addressable `weaponConfig.WeaponSpawner` and parents weapon slot 1 to `_leftHandSpawner`, slot 2 to `_rightHandSpawner` (warns if both occupied).
  - Note: Does not calculate runtime aiming/rotation or `sortingOrder` changes.
- **ScriptableObjects (`Assets/FTF/Scripts/Data/`):**
  - `CharacterConfig`: `IsFacingLeftByDefault`, `DeathVFX` (`AssetReferenceGameObject`), `DeathVFXDuration`. *(No `Sprite` or `RuntimeAnimatorController` field — visuals live in `Player.prefab` child list.)*
  - `EnemyConfig`: `EnemyPrefab` (`EnemyController`), `DeathVFX`, `DeathVFXDuration`.
  - `WeaponConfig`: `WeaponSpawner` (`AssetReferenceT<GameObject>`), `WeaponPrefab` (`GameObject`).
- **`SpecialAbilityUIController.cs`:**
  - Pairs `[SerializeField] List<Sprite> _iconList` with `List<WeaponClass> _weaponClass` by index into a dictionary, assigning `Image.sprite` on the first/second ability buttons.

### 6.1 Paused UI Transformation Showcase Pattern (`Time.timeScale = 0f`)

Verified against `UpgradeAfflictionController.cs`, `RoundManager.cs`, `PauseController.cs`, `WeaponPicker.cs`, `ResultSystemPanel.cs`, `ScreenShaker.cs`, and `UICanvas.prefab`:

- **Pause Ownership:** Neither `UpgradeAfflictionController.BuyAffliction()` nor `RoundManager.cs` pauses `Time.timeScale` automatically (`PauseController`, `WeaponPicker`, and `ResultSystemPanel` handle `0f / 1f`). Explicitly pause (`Time.timeScale = 0f`) before starting the showcase, suppress round auto-advance while playing, and restore `Time.timeScale = 1f` on completion.
- **Canvas Rendering Rule (No `SpriteRenderer` Inside Canvas):** `UICanvas` is `Screen Space - Overlay` (`1080×1920`, `ScaleWithScreenSize`, `MatchWidthOrHeight: 1`). Never place a `SpriteRenderer` inside a Canvas (`Eugene-coding-standards`). Drive **`UnityEngine.UI.Image.m_Sprite`** using native `AnimationClip` + `Animator` (matching `Img_HealthBar.controller`) set to **`AnimatorUpdateMode.UnscaledTime`** with Animation Events (`OnImpactFrame1`, `OnImpactFrame2`, `OnShockwaveBlast`, `OnTransformComplete`).
- **Unscaled Game-Feel Juice:** `ScreenShaker.cs` (`Events_Character.RequestShake`) uses **Cinemachine Impulse** (scaled time — frozen when `Time.timeScale == 0f`). Drive all paused showcase camera shakes, weapon scale punches, decoupled shockwave ring scaling, backdrop dimmers, and dark-slate impact flashes via **PrimeTween (`useUnscaledTime: true`)** (already used in `WeaponPicker.cs`, `ResultSystemPanel.cs`, `ScaleUpDown.cs`, `BGM_Manager.cs`) and **`UniTask` (`DelayType.UnscaledDeltaTime`)** — zero Coroutines.
- **Modular Prefab & Addressables:** Group children cleanly under `BodyCanvas/WeaponTransformShowcasePanel.prefab` (`Backdrop_Dimmer`, `ImpactFlash_Overlay`, `CameraShake_Container` → `Img_ShockwaveRing` + `Img_WeaponTransform`, `ScreenFlash_Overlay`, `Banner_RevealTitle`). Drive events via C# Events (`Events_Upgrades` / `Events_Sound`, zero SOAP `ScriptableEvent`) and load element configs (`WeaponTransformConfig` SO) via Addressables (`ToUniTask()`, released in `OnDestroy()`).

---

## 7. Known Tech Debt & Bugs Found During Audit

1. **Eurango v4.2 Idle & Run are now live & active in Unity:** `Eurango_Idle_Sheet_64x64.png` (`6` sprites, `used_by=2`) and `Eurango_Run_Sheet_64x64.png` (`8` sprites, `used_by=1`) are imported, sliced, and wired in `Assets/FTF/Art/2D Models/Characters/EurangoTheMango/`, leaving legacy `Idle-Sheet 1.png` (`104×104` blonde boy, `PPU 104`) unused (`used_by=0`). Attack sheet remains pending user approval outside `Assets/`.
2. **`Enemy_RottedCherry.controller` default state bug:** `m_DefaultState` is `RottedCherry_RunLeft` instead of `Blend Tree`, so directional switching won't run automatically unless fixed.
3. **Duplicate Staff folder:** `Weapons/Sword/Staff/` duplicates `Weapons/Staff/`. Currently `Staff/Staff_UI.png` (`Game Systems.prefab`) and `Staff/Staff_inGame.png` (`StaffSpawner.prefab`) are active in the original folder, while `Sword/Staff/Staff_UI.png` (`PickWeaponPanel.prefab`) and `Sword/Staff/Staff_projectile.png` (`FireBall.prefab`) are active in the duplicate folder (`Staff/Staff_projectile.png` and `Sword/Staff/Staff_inGame.png` are unused). Consolidate back to `Weapons/Staff/` when safe.
4. **Unused opposite-direction enemy sheets:** `Enemy_RotApple_Running-Left.png` and `Enemy_RotCherry_Running-Right.png` are unreferenced because `m_FlipX = 1` handles the opposite direction from a single sheet. For new enemies, author **one** facing sheet and flip via `m_FlipX` (unless the silhouette is strongly asymmetric).
5. **Inconsistent compression on `21` canonical sprites:** `Character_Orange`, `Character_Hands`, `Sword/Slash`, and root titles use `Normal` compression instead of `Uncompressed` on `DefaultTexturePlatform`. Switch pixel-art sprites to `Uncompressed` (`0`).
6. **Non-pixel assets mixed in canonical folders:** `UI/CompleteLevel/*` (`PPU 100`) and `Weapons/Sword/Slash/1–8.png` (`496×496`, `PPU 100`) should be re-authored at `PPU 32`.
