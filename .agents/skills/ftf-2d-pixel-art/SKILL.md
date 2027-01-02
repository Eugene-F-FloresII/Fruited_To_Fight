---
name: ftf-2d-pixel-art
description: >-
  Use whenever designing, generating, slicing, post-processing, reviewing, or integrating
  2D pixel-art sprites, characters, enemies, weapons, projectiles, VFX, map tiles, or UI
  elements for Fruited To Fight. Encodes the official Detailed Fruit-Hero style canon
  (Corndalf + Mango Eurango), PPU 32 pixel grid, DB32-rooted color palettes, and Unity
  2D prefab/Animator/ScriptableObject integration patterns.
---

# Fruited To Fight — 2D Pixel Art & Unity Integration Skill

Authoritative style guide and Unity 2D integration runbook for **Fruited To Fight** (`Assets/FTF/Art/`). Every rule is derived directly from inspecting the project's actual sprites, `.meta` importers, Prefabs, Animators, and C# scripts.

## 1. Official Style Canon (Locked In)

- **Hero / Character Style Anchors (Two Co-Canonical Archetypes — both `PPU 32`, DB32, `#181425` ink):**
  1. **Cute Chibi Humanoid-Fruit Hero (Primary Playable Hero Canon — Approved in Unity):**
     - `Eurango_Idle_Sheet_64x64.png` (`384×64`, `6f`, `0.92s` review / `0.433s` live Unity clip, `PPU 32`, `21` DB32 colors) & `Eurango_Run_Sheet_64x64.png` (`512×64`, `8f`, `0.64s` review / `0.60s` live Unity clip, `PPU 32`, `19` used / `21` locked DB32 colors) — `36–46 × 55–58px` trimmed body, grounded boots `y=59` / airborne `y=57`, `2×2` dark sparkling eyes with `1px` `#FFFFFF` top-left catchlight, rosy `#E88B84` cheeks, crisp `#181425` chin-to-collar notch, compact `3×3`–`4×4` empty weapon-agnostic rounded peach chibi fists (compatible with `_rightHandSpawner`/`_leftHandSpawner`), leafy green cowl, dual-tone gold/crimson cape, fruit sprout.
  2. **Detailed Fruit-Mage Hero (Tall Wizard / Robed Archetype):**
     - [`Corndalf.png`](./references/sliced/characters/2D%20Models_Characters_Corndalf__Corndalf/00_Corndalf_0.png) (`64×96`, PPU `32`, active) — corn-cob wizard, rich multi-tone kernels, blue wizard hat, green robe, glowing eyes, floating diamond hand, ruby staff.
  - *Superseded Predecessor Reference:* Legacy [`EurangoTheMango_idle.png`](./references/sliced/characters/2D%20Models_Characters_EurangoTheMango__EurangoTheMango_idle/00_EurangoTheMango_idle_0.png) & `EurangoTheMango_running.png` (`64×80`, floating orb hands & floating feet) are historical DB32 references only; new humanoid-fruit heroes follow the approved `64×64` **Eurango v4.2** canon.
- **Weapon Style Anchors (Locked In — Primitive Orchard Craft & Elemental Gem Canon, `PPU 32`):**
  - **Base Weapon Anchor:** [`Tomahawk_v3_Idle_42x56.png`](./references/weapons_canon/Tomahawk_v3_Idle_42x56.png) (`42×56`, `38×52` trimmed, `767px`, `15` RGB, `100%` `#181425` outline) — simplified handcrafted flat cel planes (zero AI speckles/bark dots), chipped 3-tone stone head, clean 3-band wooden branch, **rich true-green vine lashing** (`#6ABE30/#54A524/#37946E/#265C42`, `0px` yellow-lime), and a **purple amethyst central core gem** (`#C78BFF/#8844B8/#4B216E` + `1px` `#FFFFFF` glint).
  - **Fire Elemental Anchor:** [`FireHawk_v1_Idle_46x60.png`](./references/weapons_canon/FireHawk_v1_Idle_46x60.png) (`46×60`, exact `767px` Base `(+2,+2)` parity + `2` `#82211D`-outlined floating diamond ember sparks, `15` RGB) — dark volcanic basalt (`#5C4352/#3F2832`), molten cutting edge (`#FFFDDF → #FFE949 → #FFBC4E → #F99B4E → #E43B44`), solar-ruby fire gem, scorched ember vines, and **split outline** (`#181425` handle/cool edges + `#82211D/#B63C35` hot edges/sparks). Full rules: [weapon_style_canon.md](./references/weapon_style_canon.md).
  - **Fire Elemental Active Idle & Blazing Attack Sheets (`Fire Hawk v1` — Locked):** [`FireHawk_v1_Idle_Sheet_64x64.png`](./references/weapons_canon/FireHawk_v1_Idle_Sheet_64x64.png) (`512×64`, `8f`, `0.64s` @ `80ms`, `767/767` locked body + flickering flames/sparks/F3–F5 vine glow) & [`FireHawk_v1_Attack_Sheet_64x64.png`](./references/weapons_canon/FireHawk_v1_Attack_Sheet_64x64.png) (`512×64`, `8f`, `0.56s`, `F3*` @ `0.25s`, **`2.54×` bright-fire escalation**, `3px` air gap, exact `0px` `Idle F0 == Attack F0` parity, split outline `#181425` / `#82211D`; contact sheet: [`firehawk_v1_contact_sheet.png`](./references/weapons_canon/firehawk_v1_contact_sheet.png)). Staged in `Assets/FTF/Art/2D Models/Weapons/Tomahawk/` (wiring pending).
  - **Thunder Elemental Anchor, Active Idle, Lightning Attack, Spinning Projectile, Special Ability & Transformation Sheets (`Thunder Hawk v1` — Locked):** [`ThunderHawk_v1_Idle_46x60.png`](./references/weapons_canon/ThunderHawk_v1_Idle_46x60.png) (`46×60`, exact `767px` Base `(+2,+2)` parity + `2` `#22407A`-outlined diamond sparks, `15` RGB), [`ThunderHawk_v1_Idle_Sheet_64x64.png`](./references/weapons_canon/ThunderHawk_v1_Idle_Sheet_64x64.png) (`512×64`, `8f`, `0.64s` @ `80ms`), [`ThunderHawk_v1_Attack_Sheet_64x64.png`](./references/weapons_canon/ThunderHawk_v1_Attack_Sheet_64x64.png) (`512×64`, `8f`, `0.56s`, `F3*` @ `0.25s`, `2.77×` / `2.84×` escalation), [`ThunderHawk_v1_Projectile_Sheet_64x64.png`](./references/weapons_canon/ThunderHawk_v1_Projectile_Sheet_64x64.png) (`512×64`, `8f`, `45° CCW`, `0.32s` @ `25 FPS`, unique live lightning per frame), [`ThunderHawkSpecial_v1_Base_64x64.png`](./references/weapons_canon/ThunderHawkSpecial_v1_Base_64x64.png) (`64×64`, bright `#3B7DD8` cobalt stone, `941/941` parity), 4 `96×96` Special sheets (`Summon 4f`, `SawVortex 6f`, `ApexPulse 4f`, `Dismiss 4f` — `18f` total), and the **Transformation & Bolt VFX Suite** ([`Tomahawk_Transform_Thunder_Sheet_96x96.png`](./references/weapons_canon/Tomahawk_Transform_Thunder_Sheet_96x96.png) `1920×96` `20f` `1.89s` + [`Thunder_LightningBolt_Sheet_64x96.png`](./references/weapons_canon/Thunder_LightningBolt_Sheet_64x96.png) `512×96` `8f` `0.36s` + [`Thunder_ShockwaveRing_Sheet_96x96.png`](./references/weapons_canon/Thunder_ShockwaveRing_Sheet_96x96.png) `576×96` `6f` `0.38s`; contact sheets: [`thunderhawk_v1_contact_sheet.png`](./references/weapons_canon/thunderhawk_v1_contact_sheet.png), [`thunderhawk_v1_projectile_contact_sheet.png`](./references/weapons_canon/thunderhawk_v1_projectile_contact_sheet.png), [`thunderhawkspecial_v1_contact_sheet.png`](./references/weapons_canon/thunderhawkspecial_v1_contact_sheet.png), [`tomahawk_transform_thunder_contact_sheet.png`](./references/weapons_canon/tomahawk_transform_thunder_contact_sheet.png), [`thunder_wave1_bolt_ring_sheet.png`](./references/weapons_canon/thunder_wave1_bolt_ring_sheet.png)). Imported & sliced in `Assets/FTF/Art/2D Models/Weapons/Tomahawk/`, `.../Special/`, & `.../Transform/` (Figma Boards `07`, `08`, `12`, `13` in Section `04`).
  - **Floating Weapon Attack Anchor (`Concept 1 × 3` Fusion — Active in Unity):** [`Tomahawk_v3_Attack_Sheet_64x64.png`](./references/weapons_canon/Tomahawk_v3_Attack_Sheet_64x64.png) (`512×64`, `8 × 64×64`, `0.567s`, `F3*` launch @ `0.25s`, `15` locked RGB, `100%` `#181425` seal) — Smart Speed Scaling via `TomahawkSpawner.cs` + `TomahawkSpawner.controller` (`AttackSpeed` parameter).
  - **Spinning Projectile Anchor (`45° CCW` — Active in Unity):** [`Tomahawk_v3_Projectile_Sheet_64x64.png`](./references/weapons_canon/Tomahawk_v3_Projectile_Sheet_64x64.png) (`512×64`, `8 × 64×64`, `0.32s` @ `25 FPS`, `15` locked RGB, `100%` `#181425` seal) — Purple Amethyst Kinetic Arc extending `Attack F3*` shockwave into `1:1` flight (`F1` entry pose).
  - **Elemental Weapon Transformation Showcase Anchor (Legacy `96×96` Fire/Thunder Base — Imported & Sliced in Unity):** [`Tomahawk_Transform_Fire_Sheet_96x96.png`](./references/weapons_canon/Tomahawk_Transform_Fire_Sheet_96x96.png) (`1920×96`, `20f`, `1.89s`, `F0–F4` reusable Base fracture/float, `F5–F8` 4-point star-wisps + hitstop, `F10*–F11*` universal 2-color `{#181425, #FFFFFF}` impact frames, `F15*` @ `1.30s` clean blast, `F14–F19` `767px` recoil lock `bot_y = 74,73,71,71,72,73`) & decoupled [`Fire_ShockwaveRing_Sheet_96x96.png`](./references/weapons_canon/Fire_ShockwaveRing_Sheet_96x96.png) (`576×96`, `6f`, `0.38s`; contact sheet: [`tomahawk_transform_fire_contact_sheet.png`](./references/weapons_canon/tomahawk_transform_fire_contact_sheet.png)).
  - **Full-Screen `1920×1080` Modular Weapon Transformation Canon (All New Transformations Going Forward):** Do **not** restrict weapon transformation scenes to a single `96×96` box. Pair the `96×96` center transform (`F00 == Base` / `F19 == Variant Idle` `IoU 1.0`) with **bespoke full-screen `1920×1080` modular pixel-art layers** at locked integer scale (`4×`/`6×`/`8×` `PPU 32`: swarming spirits, autonomous summons/weapons, full-viewport cleave slashes, flying shards, decoupled rings, custom reveal banners), keeping focal action & title text inside the centered `9:16` Portrait safe zone (`x = 657..1263` on `1920×1080`). Canonical benchmark: **`DeathHawk_v3`** 5-act *Soul Wraith Infection → Executioner Scythe Cleave → Scythe Shatter & Void Absorption → Outward Dark Ash Shockwave*. See [weapon_style_canon.md § 9](./references/weapon_style_canon.md) and [unity_2d_patterns.md § 6.1](./references/unity_2d_patterns.md).
- **UI & Map Style Anchor:** **Crisp PPU `32` Wood & Parchment Pixel Art** (`WoodenPanel`, `WoodenPanel_2`, `PaperPanel`, `KillsPanel`, `RoundsPanel`, `SeedPanel`, `UniversalButton`, `HealthBar_Whole`, `HealthContainer`, `bowIcon`/`daggerIcon`/`swordIcon`, `Map_Test`, `WoodenFortification`).
- **Universal Grid & Density:** **`PPU = 32`** (`FilterMode: Point`, `Compression: Uncompressed`). Never mix `PPU 100`/`104` or painted/anti-aliased art into gameplay sprites or HUD.
- **Core Palette Root:** **DawnBringer 32 (DB32)** hues with `#181425` dark-plum-black outlines on characters/weapons, `#000000` on legacy/current enemies & Corndalf outer silhouette, and `#30190C` espresso ink on wood/parchment UI panels.
- **Hero vs. Enemy Contrast:** Heroes use **fresh, high-value, saturated fruit hues**; enemies use **desaturated, bruised, olive/burgundy rotted tones** with missing bites and hollowed eyes.
- **Weapon Asset Pairing:** Always deliver a set for equippable weapons:
  - `*_inGame.png`: **upright vertical** orientation, crisp `1px` `#181425` outline (redesigned canon: `42×56` Base / `46×60` Elemental; legacy: `12–32 × 32–53` px).
  - `*_UI.png`: **diagonal `45°`** orientation on a square-ish canvas (`32×32`–`36×39` px).
  - `*_Idle_Sheet_64x64.png` (active elemental weapons): horizontal `8`-frame strip (`512×64`, `0.64s` @ `80ms`, `y = 57` locked `767px` body with continuous elemental crest/spark loop & exact `0px` parity to `Attack F0`).
  - `*_Attack_Sheet_64x64.png` (floating ranged weapons): horizontal `8`-frame strip (`512×64`, `0.56s`, `Concept 1 × 3` Gem-Charge Throw & Relic Reform canon, spawning projectile at `F3*` `0.25s`; elemental variants escalate VFX `>= 2×` over Idle).
  - `*_projectileAnim.png` / `*_Projectile_Sheet_64x64.png` (if thrown/animated): horizontal strip of `64×64` spinning frames (`8f`, `45° CCW`, `0.32s` @ `25 FPS`; legacy strips used `6 × 32×32`).
- **Do NOT Mimic These Legacy / Mismatched Assets:**
  - `EurangoTheMango/Idle-Sheet 1.png` & `Running-Sheet 1.png` (`104×104`, PPU `104`, blonde human boy placeholder — now **unused, `used_by=0`**, superseded by `Eurango_Idle_Sheet_64x64.png` / `Eurango_Run_Sheet_64x64.png`).
  - `Character_Orange/*` (`32×32` chunky unshaded prototype).
  - `UI/CompleteLevel/*` (painted/beveled PPU `100` assets — slated to be pixelated).
  - `Weapons/Sword/Slash/1–8.png` (`496×496`, PPU `100` smooth arcs — slated to be pixelated).
  - Flagged packs/placeholders: `Icons blue/` (130), `Powerup/Placeholders/` (48), `UI/BossHealth/PlaceHolder/` (3), and elemental VFX packs (`Fire/`, `Lightning/`, `Meteor/`, `Wisps/`, `Death/`).

## 2. Mandatory Workflow for Creating New 2D Pixel Art

Always follow [`Gemini 2D artist workflow v1`](../Gemini%202D%20artist%20workflow%20v1/SKILL.md) for the full 2-phase + import approval gate (Sequential Dual-Anchor Frame-Chaining, HyperFrames Studio live review, and mandatory Gemini Carbon Gate 1A/2B `APPROVE` loops):

1. **Pick a Visual Anchor Reference:** Open the matching contact sheet or sliced PNG in `./references/` and pass it directly as a visual reference when generating art:
   - Cute Humanoid-Fruit Heroes → [characters.png](./references/contact_sheets/characters.png) + `Eurango_Idle_Sheet_64x64` / `Eurango_Run_Sheet_64x64`
   - Fruit-Mage Heroes → [characters.png](./references/contact_sheets/characters.png) + `Corndalf_0`
   - Enemies (Cute-Grumpy "Rot" Zombie Canon — `RotAppleBoss_Zombie_v4_64x64`) → [`ftf-rot-enemy-art`](../ftf-rot-enemy-art/SKILL.md) *(legacy grunt sheet: [enemies.png](./references/contact_sheets/enemies.png))*
   - Weapons (Primitive Craft, Elemental Gem & Floating Attack Canon) → [weapon_style_canon.md](./references/weapon_style_canon.md) + `Tomahawk_v3_Idle_8x.png` / `FireHawk_v1_Idle_8x.png` / `Tomahawk_v3_Attack_F3_Launch_8x.png` / `Tomahawk_v3_Attack_F5_GemHeart_8x.png` *(legacy sheet: [weapons.png](./references/contact_sheets/weapons.png))*
   - UI Panels/HUD/Icons → [ui.png](./references/contact_sheets/ui.png)
   - Map Tiles → [map_and_titles.png](./references/contact_sheets/map_and_titles.png)
   - Color Swatches → [master_palette.png](./references/palettes/master_palette.png)
2. **Generate With Explicit Constraints (Nano Banana / `image-generator`, with Local ComfyUI Fallback):** Specify fruit species, silhouette, `1px` crisp dark outline (`#181425`), 2–3 tone top-left cel shading, **compact empty rounded chibi fists + grounded boots** for humanoid-fruit heroes *(or floating diamond/orb hands for mage archetypes)*, a **flat solid high-contrast chroma background** (`#FF00FF` magenta default), and **zero gradients, zero soft shadows, zero mixels**. For multi-frame animations, use **Sequential Dual-Anchor Chaining (`F(n-1)` `8×` + `Base` `8×`)** with **Anti-Clone Progression** and **Single-Arm Contrapposto Occlusion** on `F2–F5` of 3/4 side-view runs. **If Nano Banana quota is depleted (`HTTP 429`), automatically fall back to local ComfyUI** (`D:\ComfyUI\ComfyUI_windows_portable`, `127.0.0.1:8188`, `DreamShaper_8_pruned` + `PixelArtRedmond15V` + `IPAdapterAdvanced` + `ControlNet`, 0 external tokens) piped through the exact same `spritefusion-pixel-snapper` + Carbon Gate 1A/2B loop.
3. **Snap, Clean & Validate via Bundled Scripts (`./scripts/`):**
   - Base sprite: `snap_pixel_art.py` (`--canvas 64x64` for cute heroes, `48x48` for grunts, `80x80`–`96x96` for bosses, `--anchor bottom --margin 4 --post-remove-bg`).
   - Chained animation link (strict `Base` palette lock + safe hygiene + transparent `8×` anchor export):
     ```bash
     python .agents/skills/ftf-2d-pixel-art/scripts/snap_chain_link.py <generated.jpg> <out_prefix> --base-palette <Base.png> --canvas 64x64 --margin 4 --ground-y 59
     ```
   - Multi-component transformation / VFX frame (`96×96` shatter shards, star-wisps, 2-color impact frames, hollow shockwave rings — border-seeded magenta removal safe for purple/amethyst gems; pass `--hollow-magenta` **only** for closed hollow rings with zero purple hues):
     ```bash
     python .agents/skills/ftf-2d-pixel-art/scripts/snap_transform_frame.py <generated.jpg> <out_name> --out-dir <scratch_frames> --palette union_fire25 --seal split --canvas 96
     ```
   - Pre-Carbon horizontal strip validator (parity, `Base` palette subset, bounce, color-flash guards, translation-invariant clone check):
     ```bash
     python .agents/skills/ftf-2d-pixel-art/scripts/validate_anim_strip.py <sheet.png> --frames 8 --base <Base.png> --ground-y 59 --air-frames 3,7 --air-y 57 --expected-top-y 4,5,4,3,4,5,4,3 --min-height 55 --max-height 56 --clone-y-max 41 --min-clone-diff 15
     ```
   - Target `7–28` RGB colors per hero/weapon sprite (`21` DB32 on Eurango v4.2; `48` max for Corndalf-tier).
   - Pack animations into a **horizontal single-row strip** with uniform cell width/height (e.g., `384×64` for 6f Idle/Attack, `512×64` for 8f Run).
4. **Live Review & Carbon Sign-Off:** Preview in HyperFrames Studio, pass **Gemini Carbon Gate 2B (`APPROVE`)**, and obtain explicit user **`Approved`** sign-off BEFORE copying into `Assets/`.
5. **Place & Slice in Unity (`Assets/FTF/Art/`):** Save under `Assets/FTF/Art/2D Models/<Category>/<AssetName>/` or `Assets/FTF/Art/UI/<Category>/` and configure importer settings per Section 3 (prefer Unity CLI `unity command script eval --file` with `SpriteDataProviderFactories` per [`ftf-unity-cli-workflow`](../ftf-unity-cli-workflow/SKILL.md); fallback to `unityMCP` only if Pipeline is unavailable).

## 3. Unity 2D Import & Integration Checklist

Full details in [unity_2d_patterns.md](./references/unity_2d_patterns.md).

- [ ] **Texture Importer:** `TextureType = Sprite (2D and UI)`, `spritePixelsToUnits = 32`, `filterMode = 0 (Point)`, `textureCompression = 0 (Uncompressed on DefaultTexturePlatform AND Android)`, `alphaIsTransparency = 1`, `mipmaps = 0`.
- [ ] **Slicing:** Single sprites use `SpriteMode: Single`; sheets use `SpriteMode: Multiple` with bottom-left origin rects, pivot `(0.5, 0.5)`. In **Unity 6 with Unity CLI (`unity command`)**, automate slicing via `script eval --file` (`AssetDatabase.Refresh()` + `UnityEditor.U2D.Sprites.SpriteDataProviderFactories`) → `console status` (see [unity_2d_patterns.md § 1.1](./references/unity_2d_patterns.md); fallback to `unityMCP` only if Pipeline is unavailable).
- [ ] **9-Slice UI:** Set `border (L,B,R,T)` inside the sprite sheet entry (e.g., `32,32,32,32` for `96×96` panels; `14,5,14,5` for `UniversalButton`; `35,7,5,10` for `KillsPanel`/`SeedPanel`).
- [ ] **Sorting Orders (all on `Default` sorting layer — no custom layers defined in `TagManager.asset`):**
  - Fire/ground affliction behind enemy: `-1`
  - Enemies (`Enemy_Rotted*`): `0`
  - Projectiles, thrown weapons, lightning affliction: `1`
  - Player characters: `20`
  - Held melee weapons (`Sword`): `30`
  - Melee slash VFX (`SwordSlash`): `31`
- [ ] **Materials:** Standard `Sprites-Default` (`EnemyVisuals` swaps to `_hitMaterial` for `150ms` via UniTask on hit).
- [ ] **Animators:** `m_SampleRate: 60`, `m_LoopTime: 1`.
  - Characters: `VelocityX` (Float), `VelocityY` (Float), `IsMoving` (Bool), `Idle` ↔ `Movement` 2D Freeform Directional BlendTree.
  - Enemies: `VelocityX` (Float), `VelocityY` (Float), default state = `Movement` 2D BlendTree.
  - Facing: Set `CharacterConfig.IsFacingLeftByDefault` accurately — `PlayerCharacter.FlipCharacter` XORs `isMovingLeft ^ IsFacingLeftByDefault` on `SpriteRenderer.flipX`. Enemies flip via `m_FlipX = 1` in the opposite-direction clip.
- [ ] **Weapons:** Attach via `WeaponLoader` (`_leftHandSpawner` / `_rightHandSpawner`) and reference prefabs in `WeaponConfig` (`WeaponSpawner` Addressable + `WeaponPrefab`). UI icons for special abilities map via `SpecialAbilityUIController`.

## 4. Known Project Quirks & Tech Debt to Watch

- `Eurango_Idle_Sheet_64x64.png` (`384×64`, `6` sprites, `used_by=2`) & `Eurango_Run_Sheet_64x64.png` (`512×64`, `8` sprites, `used_by=1`) are **imported, sliced & actively referenced** in `Assets/FTF/Art/2D Models/Characters/EurangoTheMango/` (`PPU 32`, `Point`, `Uncompressed`); legacy `Idle-Sheet 1.png` (`104×104` blonde boy, `PPU 104`) is now unused (`used_by=0`). Attack sheet remains pending user approval outside `Assets/`.
- `Enemy_RottedCherry.controller` has `m_DefaultState` pointing to `RottedCherry_RunLeft` instead of its `Blend Tree`.
- `Weapons/Sword/Staff/` is a duplicate of `Weapons/Staff/`: `Staff/Staff_UI.png` (`Game Systems.prefab`) and `Staff/Staff_inGame.png` (`StaffSpawner.prefab`) are active in the original folder, while `Sword/Staff/Staff_UI.png` (`PickWeaponPanel.prefab`) and `Sword/Staff/Staff_projectile.png` (`FireBall.prefab`) are active in the duplicate folder. `Staff/Staff_projectile.png` and `Sword/Staff/Staff_inGame.png` are unused.
- `Enemy_RotApple_Running-Left.png` and `Enemy_RotCherry_Running-Right.png` are unused because their controllers flip the opposite sheet via `m_FlipX = 1`.
- `TagManager.asset` has only one sorting layer (`Default`). All depth separation relies on `m_SortingOrder`.
- `Character_Hands` (`Hand_Idle.png`, `used_by=1`) is referenced outside `Player.prefab` (see `unity_2d_patterns.md` § 3); **Cute Chibi Humanoid-Fruit Heroes** (`Eurango v4.2`) include **built-in compact empty rounded chibi fists** (weapon-agnostic for `_rightHandSpawner`/`_leftHandSpawner`), while **Fruit-Mage Heroes** (`Corndalf`) include **floating diamond hands**.

## 5. Reference Files & Re-Audit Script

- [art_style_bible.md](./references/art_style_bible.md) — Visual rules, canvas sizes, DB32 palette hex tables, shading, anatomy, animation cadence.
- [weapon_style_canon.md](./references/weapon_style_canon.md) — Locked primitive stone/branch/vine/elemental-gem weapon canon, anti-AI-noise DO/DON'T rules, Fire split-outline spec, and exact-grid extraction playbook.
- [weapon_canon_do_dont_sheet.png](./references/weapons_canon/weapon_canon_do_dont_sheet.png) — Side-by-side DO (`Tomahawk v3`, `Fire Hawk v1`) vs. DON'T (`v2` AI speckles, `Snap40` mixels) visual sheet.
- [unity_2d_patterns.md](./references/unity_2d_patterns.md) — `.meta` importer specs, prefab hierarchies, scale math, Animator/clip tables, C# hooks.
- [asset_inventory.md](./references/asset_inventory.md) — Complete status table of all `74` canonical assets + flagged pack/placeholder files.
- [asset_audit.json](./references/palettes/asset_audit.json) — Machine-readable full audit dump.
- Contact Sheets: [characters.png](./references/contact_sheets/characters.png) · [enemies.png](./references/contact_sheets/enemies.png) · [weapons.png](./references/contact_sheets/weapons.png) · [ui.png](./references/contact_sheets/ui.png) · [map_and_titles.png](./references/contact_sheets/map_and_titles.png) · [flagged_packs_sample.png](./references/contact_sheets/flagged_packs_sample.png)
- Palette Swatches: [master_palette.png](./references/palettes/master_palette.png)
- Re-extract / re-audit after adding new art (read-only against `Assets/`):
  ```bash
  python .agents/skills/ftf-2d-pixel-art/scripts/extract_2d_assets.py
  ```
