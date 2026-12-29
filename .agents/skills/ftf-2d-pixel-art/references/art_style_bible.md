# Fruited To Fight — Pixel Art Style Bible

Official visual specification derived from inspecting `Assets/FTF/Art/` and locked in around **two co-canonical hero archetypes** — **Cute Chibi Humanoid-Fruit Heroes (`Eurango v4.2`, `64×64`, active in Unity)** and **Detailed Fruit-Mage Heroes (`Corndalf`, `64×96`)** — paired with **Crisp PPU `32` Wood & Parchment UI**.

---

## 1. Style Anchors

### Primary Hero Anchors
| Asset | Sheet W×H | Frame W×H | Trimmed Body | Frames | PPU | Unique RGB | Outline Ink | Status / Role |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| **`Eurango_Idle_Sheet_64x64.png`** | `384×64` | `64×64` | `40–41×56–58` | `6` (idle, `0.92s`) | `32` | `21` | `#181425` | **PRIMARY CANON (active in Unity, `used_by=2`):** Cute chibi humanoid-fruit hero, `2×2` sparkling eyes w/ `#FFFFFF` catchlight, rosy cheeks, empty rounded chibi fists, grounded boots `y=59`, crisp chin-to-collar notch. |
| **`Eurango_Run_Sheet_64x64.png`** | `512×64` | `64×64` | `36–46×55–56` | `8` (run, `0.64s` review / `0.60s` Unity) | `32` | `19` *(subset of `21`)* | `#181425` | **PRIMARY CANON (active in Unity, `used_by=1`):** Symmetric 2-beat bounce (`top_y=[4,5,4,3,4,5,4,3]`, `bot_y=59` / air `57`), single-arm contrapposto occlusion (`F2–F5`), full-height far-leg shadow. |
| [`Corndalf.png`](./sliced/characters/2D%20Models_Characters_Corndalf__Corndalf/00_Corndalf_0.png) | `768×96` | `64×96` | `59×83` | `12` (idle) | `32` | `48` | `#000000` / `#2B0D08` | **Co-canonical mage archetype:** Layered hat, multi-tone kernels, glowing cyan eyes, floating diamond hand, ruby staff, smooth robe shading. |
| *[`EurangoTheMango_idle.png`](./sliced/characters/2D%20Models_Characters_EurangoTheMango__EurangoTheMango_idle/00_EurangoTheMango_idle_0.png)* | `448×80` | `64×80` | `41×61` | `7` (idle) | `32` | `23` | `#181425` | *Superseded predecessor draft* (floating orb hands & feet — historical DB32 palette reference only). |
| *`EurangoTheMango_running.png`* | `512×80` | `64×80` | `43×58` | `8` (run) | `32` | `26` | `#181425` | *Superseded predecessor draft* matching the legacy `64×80` mango hero. |

> **Reference rule:** When generating a new playable humanoid-fruit hero, pass **`Eurango_Idle_Sheet_64x64`** (frame `F0`) and/or **`Eurango_Run_Sheet_64x64`** as the primary visual anchor. For tall wizard/robed mage archetypes, pair with `Corndalf_0.png`.

### Primary Weapon Anchors (Primitive Orchard Craft & Elemental Gem Canon)
Full spec & anti-AI-noise DO/DON'T rules: [weapon_style_canon.md](./weapon_style_canon.md) · visual sheet: [weapon_canon_do_dont_sheet.png](./weapons_canon/weapon_canon_do_dont_sheet.png).

| Asset | Canvas W×H | Trimmed Body | PPU | Unique RGB | Outline Ink | Status / Role |
| :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| **[`Tomahawk_v3_Idle_42x56.png`](./weapons_canon/Tomahawk_v3_Idle_42x56.png)** | `42×56` | `38×52` (`767px`) | `32` | `15` | `100%` `#181425` | **BASE WEAPON ANCHOR (Locked):** Flat 3-tone chipped stone & wood bands (zero speckles), rich true-green vines (`0px` yellow-lime), purple amethyst central core gem. |
| **[`FireHawk_v1_Idle_46x60.png`](./weapons_canon/FireHawk_v1_Idle_46x60.png)** | `46×60` | `39×53` + `2` sparks (`767px` body) | `32` | `15` | Split `#181425` / `#82211D` | **FIRE EVOLUTION ANCHOR (Locked):** Exact `(+2,+2)` Base silhouette parity, charred volcanic basalt, molten edge ramp, solar-ruby core gem, scorched ember vines, `2` outlined diamond sparks. |
| **[`Tomahawk_v3_Attack_Sheet_64x64.png`](./weapons_canon/Tomahawk_v3_Attack_Sheet_64x64.png)** | `512×64` (`8×64×64`) | `156–1085px` (`F0 = 767px`) | `32` | `15` | `100%` `#181425` | **ATTACK ANIMATION ANCHOR (Active in Unity):** `Concept 1 × 3` fusion (`0.567s`, `F3*` launch @ `0.25s`, Smart Speed Scaling via `TomahawkSpawner.cs`). |
| **[`Tomahawk_v3_Projectile_Sheet_64x64.png`](./weapons_canon/Tomahawk_v3_Projectile_Sheet_64x64.png)** | `512×64` (`8×64×64`) | `854 / 917px` | `32` | `15` | `100%` `#181425` | **SPINNING PROJECTILE ANCHOR (Active in Unity):** `45° CCW` spin (`0.32s` @ `25 FPS`), Purple Amethyst Kinetic Arc + `13px` diamond spark. |

---

## 2. Canvas Size & Texel Density Tiers (`PPU = 32`)

Every gameplay sprite and pixel-art UI element uses **`PPU = 32`** so pixels stay crisp and uniform on screen. Keep `Transform.localScale` uniform (see [unity_2d_patterns.md](./unity_2d_patterns.md#4-transform-scale--world-unit-math)).

| Category | Standard Native Frame | Typical Trimmed Body | Notes |
| :--- | :---: | :---: | :--- |
| **Cute Humanoid-Fruit Heroes** | **`64×64`** | `36–46 × 55–58` | Primary playable canon (`Eurango v4.2`); grounded boots `y=59`, airborne `y=57`, `>= 2px` edge pad. |
| **Tall Fruit-Mage Heroes** | `64×80` to `64×96` | `40–59 × 58–86` | Tall silhouette for wizard hats/robes/staves (`Corndalf`). |
| **Standard Grunt Enemies** | `32×32` to `48×48` | `18–40 × 20–33` | Existing canon: `RotOrange` `32×32`, `RotApple` `32×32`, `RotCherry` `48×48` (pair). Aim to upgrade shading detail toward `Eurango`/`Corndalf` while keeping compact readability. |
| **Elites / Mini-Bosses** | `64×64` to `64×96` | `48–60 × 48–88` | Match hero detail tier so bosses read as formidable equals. |
| **Weapons (`inGame` — Redesigned Canon)** | **`42×56`** (base) / **`46×60`** (elemental) | `38–40 × 50–53` | Upright vertical; flat cel planes, `>= 2px` edge margin, `+2px` headroom for elemental sparks (`Tomahawk v3` `42×56`, `Fire Hawk v1` `46×60`). Legacy sizes: `Spear` `13×53`, `Staff` `12×53`, `Sword` `15×50`, `Tomahawk` `32×32` / Fire `32×40`. |
| **Floating Weapon Attack Sheets** | **`64×64`** per frame (`512×64` 8f strip) | `F0: 38×52` · `F3*: 50×49` | `Concept 1 × 3` Gem-Charge Throw & Relic Reform (`Tomahawk v3`: `y=57` pommel baseline, `F7` `-2y` elastic overshoot, extra headroom for shockwave crescent & sparks). |
| **Weapons (`UI` Icons)** | `32×32` to `36×39` | `28–34 × 23–37` | Diagonal `45°` orientation for compact square icon frames. |
| **Weapon Projectiles** | **`64×64`** (`512×64` 8f canon) / `9–32 × 20–32` (legacy) | `43–55 × 49–56` | Redesigned canon uses `8 × 64×64` (`45° CCW`, `0.32s` @ `25 FPS`, `Tomahawk_v3_Projectile_Sheet_64x64.png`) matching `Attack F3*` `1:1`; legacy strips used `6 × 32×32`. |
| **Pickups (`seed.png`)** | `12×18` to `24×24` | `10×16` | High-contrast `#30190C` outline so pickups pop against `#6ABE30` grass. |
| **HUD / Small UI Icons** | `16×16` to `32×32` | `15–25 × 13–20` | Single-hue espresso/bronze pixel icons (`bowIcon` `25×20`, `daggerIcon` `25×13`, `swordIcon` `17×17`). |
| **UI 9-Slice Panels** | `96×96` (or `78–97 × 20–35`) | `94×94` | `1px` outer padding, crisp `1px` `#30190C` border, inner bevel highlight (`#EEC39A`), wood plank seams (`#8F563B`/`#663931`). |
| **Health Bar** | `192×32` per frame | `173×18` | `19`-frame animation sheet (`960×128`), pixel coin/emblem cap on the left. |
| **Map Tiles & Props** | `32×32` | `32×32` (floor) / `12–32 × 18–32` | Seamless `32×32` grass tiles (`Map_Test.png`) with subtle tufts/pebbles; `WoodenFortification.png` uses `32×32` modular palisade slices. |

---

## 3. Silhouette, Anatomy & Design Grammar

### Cute Chibi Humanoid-Fruit Heroes (Primary Playable Canon — `Eurango v4.2`)
- **Proportions:** Compact `64×64` chibi humanoid silhouette (`55–57px` body height, large expressive head with fruit sprout/hair silhouette, compact vest torso, grounded leather boots planted on `y=59` / airborne `y=57`).
- **Facial Landmarks:** `2×2` dark `#181425` sparkling eyes with `1px` `#FFFFFF` top-left catchlight, rosy `#E88B84` cheeks, expressive tiny mouth, and a **crisp `1px` `#181425` chin-to-collar border notch** separating jaw skin from the cowl/scarf.
- **Hands & Weapon-Agnostic Readiness:** Compact `3×3`–`4×4` **empty rounded peach chibi fists** (`#FAD0B2` / `#E8AA84`) — zero baked-in weapons so Unity's `_rightHandSpawner`/`_leftHandSpawner` sockets can swap Swords, Spears, Staves, or Tomahawks freely. Never draw splayed fingers or stray `#FFA65C` hair highlights inside fists.
- **Botanical Garments & Layering:** Leafy green cowl/skirt (`#265C42`→`#99E550`), warm leather vest/boots (`#45241C`→`#8F563B`), dual-tone flowing outer-gold/inner-crimson cape (`#FEAE34`/`#FCC938` outer, `#E43B44`/`#831320` inner), and top fruit-leaf sprout.
- **3/4 Side-View Run Mechanics:**
  - **Single-Arm Contrapposto Occlusion:** On frames where the far leg drives/plants forward (`F2–F5` of an 8f run), **hide/occlude the far arm behind the sealed `1px` `#181425` torso/vest contour** so only the single near leading arm swings forward (eliminates *"double T-rex paws"*). Re-open both arms on `F6 → F7 → F0 → F1`.
  - **Full-Height Far-Leg Depth Seam:** Shade the far leg darker (`#45241C`/`#663931`) than the near leg (`#8F563B`/`#663931`) **full-height along the anatomical trouser seam (`hip → boot`)** matching whichever leg is anatomically far on that frame (never horizontal mid-thigh cuts).

### Fruit-Mage Heroes (Tall Archetype — `Corndalf`)
- **Fruit-as-torso / Tall Robes:** Cylindrical fruit/cob torso wrapped in layered robes and pointed wizard headgear.
- **Floating detached limbs:** Uses **floating elemental diamond hands** (`Corndalf`) or **floating rounded orb hands** (legacy `64×80` `EurangoTheMango` draft) rather than attached chibi fists.
- **Expressive faces:** Glowing cyan magic eyes (`#68C0F7` on `Corndalf`).

### Rotted Enemies (Contrast Grammar)
- **Corrupted silhouettes:** Missing chunks/bites (`RotApple`), peeling/bruised rind (`RotOrange`), oozing/cracked twins (`RotCherry`).
- **Hollowed menacing eyes:** Dark olive or black cavernous eye sockets — no cheerful specular hero eyes.
- **Attached stubby feet/legs:** Grounds enemies visually differently from floating-footed heroes, or low bouncing movement.

### Weapon Orientation Convention
Confirmed directly from [weapons.png](./contact_sheets/weapons.png):
- **`*_inGame.png`:** Always drawn **straight upright (vertical)**, tip pointing up.
- **`*_UI.png`:** Always drawn **diagonally (`45°`)** spanning bottom-left to top-right inside a square-ish canvas so it fills UI slots comfortably.
- **`*_projectileAnim.png`:** Drawn centered in `32×32` frames rotating smoothly across `6` frames (with flame wisps trailing on elemental variants like `FireTomahawk_projectileAnim`).

---

## 4. Outline, Shading & Lighting Rules

- **Outer Outline Weight:** Strictly **`1px` solid** outer silhouette. No `2px` blobby borders, no double-thickness corners ("doubles"), no soft outer glow on standard sprites.
- **Outline Ink Colors:**
  - **Standard sprites (heroes, weapons, projectiles):** `#181425` (DB32 deep navy-plum black — matches `EurangoTheMango`, `Spear`, `Staff`, `Sword`, `Tomahawk`).
  - **Pure black `#000000`:** Found on `Corndalf` outer edges and current enemies (`RotApple`, `RotCherry`, `RotOrange`). Acceptable, though `#181425` harmonizes softer against grass.
  - **Wood / Parchment UI & Pickups:** `#30190C` (warm espresso brown — matches `WoodenPanel`, `WoodenPanel_2`, `PaperPanel`, `KillsPanel`, `RoundsPanel`, `SeedPanel`, `HealthBar_Whole`, `seed.png`).
- **Interior Lines:** Slightly lighter tinted shadow lines rather than pure black everywhere (e.g., `#2B0D08` / `#743F39` / `#663931` on wood and robes).
- **Lighting Direction:** Consistent **top-left** key light.
  - Highlight specular pixels on top-left curves (e.g., `#FFF` or pale yellow dots on `Eurango`'s curved mango belly, `#C0CBDC` / `#CBDBFC` on steel blades and pauldrons).
  - Shadow tone wraps bottom-right and under hat brims/capes.
- **Shading Ramp Depth:**
  - Heroes / Bosses: **3–4 value steps** per material (`19–48` total unique RGB colors per sprite; `21` locked / `19` used in Run on Eurango v4.2).
  - Weapons / UI Panels: **2–4 value steps** per material (`3–7` colors on flat weapons/panels; up to `16` on fire-enchanted variants).
- **Alpha Discipline:** **Zero anti-aliasing and zero semi-transparent edge pixels (`alpha` must be `0` or `255`).** Exceptions are strictly reserved for dedicated additive glow/VFX (note: `Corndalf.png` has `1,164` semi-transparent pixels from a pale peach `#FAC4B7` glow halo around the staff orb; `EurangoTheMango_running.png` has `8` and `Enemy_RotCherry_Running-Left.png` has `24` stray semi-transparent pixels that should be snapped hard in future revisions).

---

## 5. Canonical Color Palette System (DB32-Rooted)

See visual swatch strip: [master_palette.png](./palettes/master_palette.png).

### Ink & Outlines
| Role | Hex | Used In |
| :--- | :---: | :--- |
| DB32 Sprite Ink | `#181425` | `EurangoTheMango`, `Spear`, `Staff`, `Sword`, `Tomahawk`, `FireTomahawk` |
| Pure Black Ink | `#000000` | `Corndalf`, `RotApple`, `RotCherry`, `RotOrange` |
| UI / Wood Espresso Ink | `#30190C` | `WoodenPanel`, `WoodenPanel_2`, `PaperPanel`, `KillsPanel`, `RoundsPanel`, `SeedPanel`, `HealthBar_Whole`, `seed.png` |
| Warm Dark Shadow Ink | `#2B0D08` / `#743F39` | `Corndalf` shadows, `Eurango` hat shadow, `Sword` grip |

### Eurango v4.2 Locked 21-Color DB32 Palette (Cute Humanoid-Fruit Canon)
All chained frames lock strictly to the `Base` sprite's exact `21` RGB hexes (`0` extra off-master colors — never add `#3E241C` or stray intermediates):

| Material Role | Hex Swatches |
| :--- | :--- |
| **Ink & Eye Catchlight** | `#181425` (DB32 outline/pupils/chin notch) · `#FFFFFF` (`1px` eye catchlight) |
| **Hair (Mango Orange)** | `#FFA65C` (hi) · `#F07B3C` (mid) · `#C45129` (shade) |
| **Skin, Blush & Fists** | `#FAD0B2` (skin/fist lit) · `#E8AA84` (skin/fist shade) · `#E88B84` (rosy cheeks) |
| **Botanical Cowl & Sprout** | `#99E550` (leaf hi) · `#83BA2D` (leaf bright) · `#6EAE27` (leaf mid) · `#54A524` (leaf shade) · `#265C42` (leaf deep) |
| **Cape (Gold Outer / Crimson Inner)** | `#FCC938` (gold hi) · `#FEAE34` (gold mid) · `#E38626` (gold shade) · `#E43B44` (crimson lit) · `#831320` (crimson shade) |
| **Leather Vest, Trousers & Boots** | `#8F563B` (warm lit) · `#663931` (mid/far-leg) · `#45241C` (boot/far-leg shadow) |

*(Run v4.2 uses `19` of these `21` locked Base RGBs, omitting `#E38626` and `#FCC938`; Idle and Attack use all `21`. Attack v4 is approved by Carbon but **not yet imported** into Unity `Assets/`.)*

### Hero Fresh Fruit & Garment Palette (Legacy / Mage Archetypes)
| Material | Highlight | Mid | Shadow |
| :--- | :---: | :---: | :---: |
| **Mango / Golden Yellow** (`Eurango`) | `#FCC938` | `#FEAE34` | `#E38626` |
| **Corn / Magic Gold** (`Corndalf`) | `#FBF236` | `#F7D538` | `#8F563B` *(staff wood)* |
| **Hero Wizard Blue** (`Corndalf`) | `#68C0F7` | `#639BFF` | `#5757A9` |
| **Hero Leaf / Robe Green** (`Corndalf`) | `#83BA2D` | `#6EAE27` | `#54A524` |
| **Hero Cape Red** (`Eurango`) | `#E43B44` | `#E43B44` | `#831320` |
| **Staff / Ruby Red Accents** (`Staff` / `Spear`) | `#D95763` | `#AC3232` | `#902828` / `#4E1818` |
| **Leather / Hat Brown** (`Eurango`) | `#D29566` | `#B86F50` | `#A45B46` / `#743F39` |
| **Steel Pauldrons / Hat Trim** (`Eurango`) | `#8B9BB4` | `#686464` | `#3F2832` |

### Enemy Rotted / Bruised Palette
| Enemy | Highlight / Flesh | Body Mid | Bruise / Rot | Foliage / Hollow Eyes |
| :--- | :---: | :---: | :---: | :---: |
| **RotApple** | `#D9A066` / `#B47E51` (bite flesh) | `#863224` / `#892923` | `#8D2023` / `#6D1A1E` / `#3F0912` | `#564E1D` / `#0C0D04` |
| **RotCherry** | `#B28872` / `#9BADB7` (rot/mold) | `#762D37` / `#632C38` / `#512730` | `#351D2E` / `#120A10` | `#4B692F` / `#394E20` |
| **RotOrange** | `#E89156` | `#BB6429` | `#9F521E` / `#895430` | `#4B692F` / `#425B2A` / `#45602C` |

### Weapons & Metal Palette
| Material | Highlight | Mid | Shadow |
| :--- | :---: | :---: | :---: |
| **Steel / Blade / Chipped Stone** (`Sword`, `Tomahawk v3`, `Spear`) | `#CBDBFC` / `#C0CBDC` | `#8B9BB4` | `#5C6780` / `#5A6988` / `#222034` |
| **Wood Haft / Branch / Staff** (`Staff`, `Tomahawk v3`, `Fire Hawk v1`) | `#C28759` | `#8F563B` | `#663931` / `#45241C` *(scorched vines)* |
| **Base Purple Core Gem** (`Tomahawk v3`) | `#FFFFFF` (`1px`) / `#C78BFF` | `#8844B8` | `#4B216E` *(inside `#181425` bezel)* |
| **Weapon Rich True-Green Vines** (`Tomahawk v3`) | `#6ABE30` | `#54A524` | `#37946E` / `#265C42` *(`0px` yellow-lime)* |
| **Molten Volcanic Basalt** (`Fire Hawk v1`) | `#5C4352` | `#5C4352` | `#3F2832` |
| **Fire Enchantment & Solar-Ruby Gem** (`Fire Hawk v1`) | `#FFFFFF` (`1px`) / `#FFFDDF` / `#FFE949` | `#FFBC4E` / `#F99B4E` | `#E43B44` / `#B63C35` |
| **Fire Split Outline** (`Fire Hawk v1`) | `#B63C35` | `#82211D` *(molten edges, sparks)* | `#181425` *(wood handle & cool undersides)* |
| **Spear Jade Shaft** (`Spear`, legacy) | `#99E550` | `#37946E` | `#181425` |

### UI Wood, Parchment, Gold & Map Grass
| Element | Highlight | Mid | Shadow / Border |
| :--- | :---: | :---: | :---: |
| **Wooden Panels & Bars** | `#EEC39A` | `#D9A066` / `#C28759` | `#8F563B` / `#663931` / `#30190C` |
| **Paper / Parchment** | `#E8E4D8` | `#E8E3D6` / `#E7E1D0` | `#DCCFB7` / `#ABA59B` / `#30190C` |
| **Health Fill / Gold** | `#FBF236` | `#E8C33D` | `#DEAB3A` |
| **Universal Button (Neutral)** | `#E6E5E5` | `#9F9F9F` | `#7C7B7B` / `#212121` |
| **Map Grass (`Map_Test`)** | `#8F974A` (pebble/tuft) | `#6ABE30` | `#5D9B22` / `#4B692F` |
| **Wooden Fortification** | `#EEC39A` | `#D9A066` / `#D5945D` | `#CB8952` / `#86603D` / `#6F4237` |

---

## 6. Animation Grammar

- **Cute Humanoid-Fruit Hero Idle (`Eurango v4.2`, `6f`):** Review cadence `[180, 140, 180, 120, 160, 140]` ms (`0.92s` loop) *(live Unity `Idle.anim`: `6` uniform keys, `m_StopTime: 0.43333334`)*, `Base == Idle F0` pixel parity, subtle breathing bob, cute blink on `F3`, feet locked solidly on `y=59`.
- **Cute Humanoid-Fruit Hero Run (`Eurango v4.2`, `8f`):** Review cadence `[80] * 8` ms (`0.64s` loop) *(live Unity `Running.anim`: `8` uniform keys, `m_StopTime: 0.59999996`)*, symmetric 2-beat bounce (`top_y=[4, 5, 4, 3, 4, 5, 4, 3]`, `bot_y=59` grounded / `y=57` airborne on `F3, F7`, `height = 55–56px`), single-arm contrapposto occlusion on `F2–F5`, full-height far-leg shadow seam, `min_shifted_alpha_diff >= 15px`.
- **Cute Humanoid-Fruit Hero Attack (`Eurango v4.2`, `6f` — pending user import approval, NOT yet in Unity `Assets/`):** `[100, 100, 90, 130, 110, 110]` ms (`0.64s` loop), `Base == Attack F0` pixel parity, unified viewer-right weapon-fist anticipation/coil (`F1–F2`) → `F3 Strike! (HIT)` lunge → recovery (`F4–F5`), feet grounded `y=59`.
- **Tall Fruit-Mage Idle (`Corndalf`):** `12` frames (`~0.075s`/frame, `0.9s` loop) — subtle hover/robe/staff glow sway.
- **Enemy Run:** `2–6` frames (`RotApple`/`RotOrange` `2` frames @ `0.167s–0.25s`, `RotCherry` `6` frames @ `0.167s`). New detailed enemies should target `4–6` frames for smoother motion.
- **Spinning Projectiles:** `8` frames @ `0.04s` (`0.32s` loop, `25 FPS`, `45° CCW`, **`Tomahawk_v3_Projectile_Sheet_64x64.png`** active in Unity); legacy `FireTomahawk` uses `6` frames @ `0.033s`.
- **Floating Thrown-Weapon Attack (`Tomahawk v3`, `8f` — Active in Unity):** `[80, 80, 90, 60, 60, 70, 60, 60]` ms review / `34` ticks @ `60Hz` (`0.567s`) Unity clip (`512×64`, `64×64` cells, `F0 == Base v3 (+11, +4)` parity, `y=57` pommel baseline, Smart Speed Scaling when `WeaponAtkSpeed < 0.567s`): `F0` Rest → `F1` Gem Charge/Pull-Back → `F2` Coil & Star Flare → `F3*` Snap-Throw & Shockwave (**projectile spawn hook @ `0.25s`**) → `F4` Dissolve → `F5` Gem-Core Heart & Vines → `F6` Vine-Weave Reform → `F7` `+2px` (`-2y`) Overshoot Settle. Full spec: [weapon_style_canon.md § 7](./weapon_style_canon.md).
- **Animated UI Bars:** `HealthBar_Whole` uses `19` frames @ `0.05s` for shimmering energy/fill animation.
- **Horizontal Strip Layout:** Every animated sheet is a **single horizontal row** (with rare multi-row packing only on `HealthBar_Whole` `960×128` and `Character_Orange-Sheet` `160×64`). Prefer clean single-row strips for new assets.

---

## 7. Legacy Prototypes & Style Mismatches (Do NOT Copy)

| Asset(s) | Reason Flagged | Action |
| :--- | :--- | :--- |
| `EurangoTheMango/Idle-Sheet 1.png`, `Running-Sheet 1.png` (`Idle-Sheet`, `Running-Sheet`, `EurangoIdle-Sheet`, `EurangoRunning-Sheet`) | Unshaded flat-color blonde human boy (`104×104`, PPU `104`) or early ginger-hair draft (`32×48`). | **Superseded (`used_by=0`):** `Character_Eurango` now uses `Eurango_Idle_Sheet_64x64.png` & `Eurango_Run_Sheet_64x64.png` (`64×64` v4.2). |
| `Character_Orange/*` | Early chunky `32×32` minimal-shading orange prototype. | Redraw at `64×80` Detailed Fruit-Hero tier if kept playable. |
| `UI/CompleteLevel/*` | Painted/3D beveled stars & icons (`PPU 100`, up to `9,926` colors on `LevelComplete_Star_2.png`; `Stars_Background`: `147`, `Stats_Background`: `1`, `Stats_Star`: `207`, `Stats_Swords`: `428`, `Stats_Timer`: `400`). | Repaint as crisp `PPU 32` wood/parchment/gold pixel art. |
| `Weapons/Sword/Slash/1–8.png` | `496×496` (`PPU 100`) smooth cyan arcs — 10× too dense compared to `32×32` weapons. | Re-author as crisp `48×48` or `64×64` (`PPU 32`) pixel-art slash frames. |
| Root `Loading_BG.png`, `fruited_to_fite_main_menu_v2.png`, `FTF_title.png` | Standalone `1920×1080` painted menu/splash screens (`Bilinear`, PPU `100`). | Keep separate from in-game pixel art; do not mix onto gameplay canvases. |
| `Icons blue/`, `Powerup/Placeholders/`, `UI/BossHealth/PlaceHolder/`, `Fire/`, `Lightning/`, `Meteor/`, `Wisps/`, `Death/` | Third-party/placeholder packs (see [flagged_packs_sample.png](./contact_sheets/flagged_packs_sample.png)). | Replace or recolor/pixel-snap to `PPU 32` DB32 canon over time. |
