# Fruited To Fight — 2D Weapon Art Style Canon

Authoritative style specification for all **Fruited To Fight** weapons, elemental evolutions, and future weapon redesigns (`Spear`, `Staff`, `Sword`, `Tomahawk`, plus future `Death` / `Thunder` variants). Every rule here is derived directly from the user's explicit sign-offs on **`Tomahawk v3`** (base anchor) and **`Fire Hawk v1`** (fire elemental anchor) and the rejected `v2` / `Snap40` drafts.

> **Pairs with:** [`../SKILL.md`](../SKILL.md) · [`./art_style_bible.md`](./art_style_bible.md) · [`../../Gemini 2D artist workflow v1/references/carbon_review_rubrics.md`](../../Gemini%202D%20artist%20workflow%20v1/references/carbon_review_rubrics.md)

---

## 1. World Lore & 4-Part Primitive Orchard Craft Grammar

In *Fruited To Fight*, the warriors are **living fruits** crafting weapons in the "old times" — never sleek, machined medieval metalwork. Every base weapon follows the **4-part primitive orchard grammar**:

1. **Chipped / Knapped Stone Head:** Angular flint or river-stone blades, tips, and spikes shaded in **3 clean flat cel tones** (`#C0CBDC` cutting bevel, `#8B9BB4` flat stone body, `#5C6780` underside shadow). Zero scattered crack dots or surface noise.
2. **Organic Wooden Branch Handle:** Slightly tapered/rustic tree branch with minimal intentional landmarks (e.g., 1 subtle twig bump, rounded root-knot pommel, short raw top stub) shaded in **3 clean vertical wood bands** (`#C28759` lit edge, `#8F563B` core bark, `#663931` cast/right shadow). Zero mottled bark polka-dots.
3. **Living Vine Lashing:** Crisp, tight **rich true-green vine straps** physically pulling the stone head and wooden stick together (`#6ABE30`, `#54A524`, `#37946E`, `#265C42` — **`0px` yellow-lime `#99E550`**!) with 1–2 small dark-outlined sprouting leaf buds.
4. **Central Dynamic Elemental Core Gem:** Seated dead-center inside the vine binding in a crisp `1px` `#181425` bezel. This gem **holds the whole weapon together** and dynamically transforms to reflect the weapon's embedded element.

---

## 2. Locked Visual Anchors (`./weapons_canon/`)

| Anchor Role | Native PNG (`1×`) | Preview PNG (`8×`) | Canvas (Trimmed) | Body Pixels | RGB | Outline |
| :--- | :--- | :--- | :---: | :---: | :---: | :--- |
| **Base Weapon Anchor** | [`Tomahawk_v3_Idle_42x56.png`](./weapons_canon/Tomahawk_v3_Idle_42x56.png) | [`Tomahawk_v3_Idle_8x.png`](./weapons_canon/Tomahawk_v3_Idle_8x.png) | `42×56` (`38×52`) | `767 px` | `15` | `100%` `1px` `#181425` |
| **Fire Elemental Anchor** | [`FireHawk_v1_Idle_46x60.png`](./weapons_canon/FireHawk_v1_Idle_46x60.png) | [`FireHawk_v1_Idle_8x.png`](./weapons_canon/FireHawk_v1_Idle_8x.png) | `46×60` (`39×53` + sparks) | `767 px` *(exact `(+2,+2)` parity)* | `15` | Split: `#181425` wood/cool + `#82211D` hot edges/sparks |
| **Base Attack Animation Anchor (`Concept 1 × 3`)** | [`Tomahawk_v3_Attack_Sheet_64x64.png`](./weapons_canon/Tomahawk_v3_Attack_Sheet_64x64.png) | [`tomahawk_v3_attack_contact_sheet.png`](./weapons_canon/tomahawk_v3_attack_contact_sheet.png) | `512×64` (`8 × 64×64`, `0.56s`) | `156–1085 px` (`F0 = 767 px`) | `15` | `100%` `1px` `#181425` seal across body, crescent & shards |
| **Key Attack Pose Anchors (`F3*` / `F5`)** | [`Tomahawk_v3_Attack_F3_Launch_8x.png`](./weapons_canon/Tomahawk_v3_Attack_F3_Launch_8x.png) | [`Tomahawk_v3_Attack_F5_GemHeart_8x.png`](./weapons_canon/Tomahawk_v3_Attack_F5_GemHeart_8x.png) | `64×64` (`8×` clean transparent) | `F3*: 1085 px` · `F5: 384 px` | `15` / `9` | Reference for snap-throw crescent launch & vine-coiled gem reform |
| **Base Spinning Projectile Anchor (`45° CCW`)** | [`Tomahawk_v3_Projectile_Sheet_64x64.png`](./weapons_canon/Tomahawk_v3_Projectile_Sheet_64x64.png) | [`tomahawk_v3_projectile_contact_sheet.png`](./weapons_canon/tomahawk_v3_projectile_contact_sheet.png) | `512×64` (`8 × 64×64`, `0.32s`) | `854 px` (cardinals) · `917 px` (diags) | `15` | Purple Amethyst Kinetic Arc + `13px` diamond spark; `F1 (45° CCW)` enters directly from `Attack F3*` |
| **Visual DO vs. DON'T Sheet** | [`weapon_canon_do_dont_sheet.png`](./weapons_canon/weapon_canon_do_dont_sheet.png) | — | `4×` on `#1F2430` slate & `Map_Test.png` grass | — | — | Compares `v3` & `Fire Hawk v1` vs. rejected `v2` & `Snap40` |

> **Rejected Anti-Examples (DO NOT COPY):** [`Tomahawk_v2_Rejected_AINoise_8x.png`](./weapons_canon/Tomahawk_v2_Rejected_AINoise_8x.png) (over-sized `44×58`, noisy bark/stone speckles, yellow-lime vines, neutral white gem).

---

## 3. Dynamic Elemental Gem & Evolution System

Every elemental variant transforms the weapon's materials, core gem, and binding **strictly inside the approved Base weapon's exact `1:1` pixel silhouette** (padded `+2px` per side when floating sparks/VFX require headroom).

| Element Tier | Status | Core Gem | Head / Blade Material | Vines / Binding | Outline Rule | Elemental VFX |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **Base (Default)** | **LOCKED (`Tomahawk v3`)** | **Purple Amethyst** (`#FFFFFF` 1px glint, `#C78BFF`, `#8844B8`, `#4B216E`) | Cool 3-tone stone (`#C0CBDC / #8B9BB4 / #5C6780`) | Rich true-green X-vines + sprout (`#6ABE30 / #54A524 / #37946E / #265C42`) | `100%` `1px` `#181425` | None (clean neutral) |
| **Fire Evolution** | **LOCKED (`Fire Hawk v1`)** | **Solar-Ruby Fire Crystal** (`#FFFFFF` 1px glint, `#FFE949`, `#F99B4E`, `#E43B44`, `#B63C35`) | **Charred Volcanic Basalt** (`#5C4352 / #3F2832`) + white-hot-to-red molten bevel (`#FFFDDF → #FFE949 → #FFBC4E → #F99B4E → #E43B44`) | Scorched dark vines (`#45241C / #663931`) threaded with glowing ember seams (`#E43B44 / #FFBC4E`) + ember sprout | **Split:** `#181425` handle/cool undersides + `#82211D` / `#B63C35` molten edges, sprout & sparks | `2` `#82211D`-outlined floating diamond ember sparks (`5–8px`) |
| **Death Evolution** | *Planned (Pending Concept)* | Necrotic spectral gem | Weathered bone / bruised obsidian stone | Decayed dark moss / withered root wraps | `#181425` + necrotic accent | Floating soul wisps (pending lock) |
| **Thunder Evolution** | *Planned (Pending Concept)* | Charged storm gem | Conductive dark slate stone | Storm-singed emerald/slate vines | `#181425` + electric accent | Crisp pixel spark arcs (pending lock) |

---

## 4. Locked Weapon Palette Tables (Exact `15`-Color Sets)

### Base Weapon Palette (`Tomahawk v3` — `15` RGB)
| Material Role | Hex Swatches | Notes |
| :--- | :--- | :--- |
| **Outer Ink & Gem Bezel** | `#181425` | `100%` unbroken `1px` outer silhouette + `1px` bezel around core gem |
| **Stone Head (3 tones)** | `#C0CBDC` · `#8B9BB4` · `#5C6780` | Flat cel planes; `#C0CBDC` bevel, `#8B9BB4` body, `#5C6780` underside shadow |
| **Wooden Branch (3 tones)** | `#C28759` · `#8F563B` · `#663931` | Clean vertical wood bands; zero bark polka-dots |
| **Rich True-Green Vines (4 tones)** | `#6ABE30` · `#54A524` · `#37946E` · `#265C42` | Deeper orchard/emerald green; **`0px` yellow-lime `#99E550`** |
| **Purple Amethyst Gem (4 tones)** | `#FFFFFF` (`1px`) · `#C78BFF` · `#8844B8` · `#4B216E` | Dead-center inside vine knot; zero stray `#FFFFFF` elsewhere |

### Fire Evolution Palette (`Fire Hawk v1` — `15` RGB)
| Material Role | Hex Swatches | Notes |
| :--- | :--- | :--- |
| **Structural Ink** | `#181425` | Wooden handle, top stub, pommel, cool basalt undersides & binding outer seal |
| **Volcanic Basalt (2 tones)** | `#5C4352` · `#3F2832` | Clean dark charcoal-plum rock planes; zero isolated corner-only dots |
| **Wooden Branch & Scorched Vines** | `#C28759` · `#8F563B` · `#663931` · `#45241C` | Handle stays pixel-identical to Base (`#C28759/#8F563B/#663931`); `#45241C` only inside scorched vines |
| **Hot Ember-Red Outline (2 tones)** | `#82211D` · `#B63C35` | Seals molten cutting edge, hot back-spike tip, ember sprout & floating diamond sparks |
| **Molten Ramp & Solar-Ruby Gem** | `#FFFFFF` (`1px`) · `#FFFDDF` · `#FFE949` · `#FFBC4E` · `#F99B4E` · `#E43B44` | Unbroken basalt → `#E43B44` → `#F99B4E` → `#FFBC4E` → `#FFE949` → `#FFFDDF` ramp; `1px` `#FFFFFF` strictly inside gem |

---

## 5. Anti-"AI Pixel Art" DO vs. DON'T Checklist

Derived directly from explicit user feedback during the `Tomahawk v2 → v3 → Fire Hawk v1` design loop:

- **DO** use bold, simplified **2–3 tone flat cel planes** reminiscent of handcrafted 16-bit indie games (*Stardew Valley*, *Celeste*, *Enter the Gungeon*).
- **DO** keep weapon vines a **rich, true orchard/emerald green** (`#6ABE30 / #54A524 / #37946E / #265C42`).
- **DO** give base weapons an unmistakable **purple amethyst central binding gem** (`#C78BFF / #8844B8 / #4B216E` + `1px` `#FFFFFF` glint).
- **DO** lock elemental evolutions to **`100%` `1:1` pixel silhouette parity** with their approved Base weapon (padding `+2px` around canvas for sparks).
- **DO** seal **`100%` of exterior perimeter pixels** (`#181425` on base & structural edges; `#82211D / #B63C35` on hot molten/flame/spark edges) and verify `0` pinholes and binary `{0, 255}` alpha.
- **DON'T** scatter `1px` stone crack specks, grainy noise, or mottled bark polka-dots (rejected in `Tomahawk v2`).
- **DON'T** use yellow-lime `#99E550` checkerboard dithering on weapon vines (rejected in `Tomahawk v2`).
- **DON'T** use a pale/white neutral base gem on base weapons (superseded by Purple Amethyst).
- **DON'T** force-downsample crisp native pixel art to a smaller non-integer canvas (`Snap40` rejected — destroys `1px` outlines & squashes the diamond gem into a rectangle).
- **DON'T** deform or flare sharp base silhouettes on elemental variants (e.g., always preserve `Base v3`'s sleek downward-curving hawk-beak pick rather than thickening it into a fishtail).
- **DON'T** overwrite binding perimeter `#181425` pixels with `#45241C` vine-shadow brown.

---

## 6. Authoring & Exact-Grid Extraction Playbook (Spear, Staff, Sword & Future Variants)

1. **Base Weapon Generation (Nano Banana / `image-generator`):**
   - Reference `Eurango_Idle_Sheet_64x64` `F0` (pixel weight & `#181425` ink) + `Tomahawk_v3_Idle_8x.png` (weapon craft grammar) — **do NOT pass noisy legacy sprites or `v2`**.
   - Prompt explicitly for: *simplified, chunky, handcrafted 16-bit indie RPG pixel art; upright vertical (`*_inGame`); chipped 3-tone flat stone; clean 3-band wooden branch with zero bark dots; rich true-green X-vines (`0px` yellow-lime) with 1–2 tiny outlined leaf buds; dead-center purple amethyst core gem in a `1px` `#181425` bezel; flat `#FF00FF` magenta background; zero gradients/glow/noise/text*.
2. **Elemental Variant Generation:**
   - Reference the approved **Base weapon `8×` PNG** as **Primary Structural Basis** (exact silhouette, handle, binding, gem position) + `FireHawk_v1_Idle_8x.png` (or target elemental anchor) as **Secondary Material Anchor**.
3. **True `1:1` Native Grid Extraction (Zero Mixels):**
   - Measure horizontal/vertical edge gradient periodicity (`gx / gy` median diff) on the raw Nano Banana image before snapping.
   - Sample exact cell centers onto the true native integer grid (e.g., `42×56` Base / `46×60` Elemental with `+2px` padding) and quantize to the locked `15`-color palette.
   - Never force-downsample when doing so breaks `1px` outlines or squashes the central gem.
4. **Hygiene & Gate 1A Verification:**
   - Verify binary `{0, 255}` alpha, `0` internal pinholes, `0` unsealed border pixels, `0` isolated single-pixel basalt/stone noise dots, and exact `1:1` Base body parity on elemental variants.
   - Pass **Gemini Carbon (High) Gate 1A (`APPROVE`)** using the updated rubric before presenting to the user for Gate 1B sign-off.
5. **Pairing Reminder:** After a base/elemental `*_inGame.png` is approved by the user, follow the same craft rules for its `45°` `*_UI.png` icon and animation strips.

---

## 7. Floating Weapon Attack Animation Canon (`Concept 1 × 3` Fusion)

Derived from the user-approved **Base Tomahawk v3 Attack Animation** ([`Tomahawk_v3_Attack_Sheet_64x64.png`](./weapons_canon/Tomahawk_v3_Attack_Sheet_64x64.png), Figma Board 4 `89:154` & Board 12 `99:2`, passed **Gemini Carbon Gate 2B `APPROVE`** & **Gate 2.4 user sign-off**). **Attack animations are visually distinct from spinning projectile animations** (`*_projectileAnim.png`): floating weapons telegraph, discharge their elemental core, dissolve, and reform inside `64×64` (`PPU 32`) while the projectile flies independently.

### Canonical 8-Frame Choreography (`512×64`, `0.56s` Total Cycle)
Timing array: **`[80, 80, 90, 60, 60, 70, 60, 60] ms`** (`0.56s`; Unity projectile launch hook fires precisely on **`F3*` at `0.25s`**).

| Frame | Beat / Role | Duration | BBox (`x`, `y`) | Opaque px | RGB | Required Motion & Visual Rules |
| :--- | :--- | :---: | :---: | :---: | :---: | :--- |
| **`F0`** | Rest Anchor | `80ms` | `(13..50, 6..57)` | `767` | `15` | Exact `1:1` pixel parity with locked `Base` Idle (`+11, +4` offset inside `64×64`). Pommel baseline `y = 57`. |
| **`F1`** | Gem Charge & Pull-Back | `80ms` | `(14..51, 5..57)` | `774` | `15` | Subtle `~5°` clockwise anticipation tilt + brightened core gem (`0px` stone/wood color bleed inside gem bezel). |
| **`F2`** | Peak Coil & Star Flare | `90ms` | `(14..51, 5..57)` | `765` | `15` | `~20°` clockwise coil, bold 4-point `#FFFFFF`/accent star flare on gem + `2` outlined arcane motes; smooth branch stub & pommel. |
| **`F3*`** | **Snap-Throw & Launch** | `60ms` | `(7..56, 8..56)` | `1085` | `15` | Dramatic forward whip chop (`bot_y = 56`) + bold `#181425`-outlined shockwave crescent (`2px` clean air gap from blade edge). **Projectile spawns at leading crescent edge (`0.25s`).** |
| **`F4`** | Follow-Through Dissolve | `60ms` | `(8..39, 13..38)` | `156` | `12` | Negative-space dissolve: receding unpinched crescent wisp + sealed stone/wood/vine crumbs around persistent core gem anchored near `(32, 16)`. |
| **`F5`** | Gem-Core Heart & Vines | `70ms` | `(20..46, 7..44)` | `384` | `9` | Prominent elemental core crystal wrapped in spiraling living vine tendrils (`0px` `#99E550`) + `2` outlined star glints. |
| **`F6`** | Vine-Weave Reform | `60ms` | `(13..50, 6..57)` | `817` | `15` | Snaps back to exact `767px` `F0` body silhouette (`y = 57`) with brief bevel sheen along cutting edge + `2` outlined sparkles. |
| **`F7`** | `+2px` Overshoot Settle | `60ms` | `(13..50, 4..55)` | `780` | `15` | Exact `767px` body shifted **`-2y` (`+2px` upward elastic recoil)** + `1` fading sparkle mote, closing cleanly back onto `F0`. |

### Rules for Mirroring to Elemental Variants (Fire Hawk, Death, Thunder)
- **Lock Exact 8-Frame Cadence & Poses:** Keep `[80, 80, 90, 60, 60, 70, 60, 60] ms`, `64×64` canvas, `y = 57` pommel baseline, `F3*` launch timestamp (`0.25s`), and `F7` `-2y` elastic overshoot.
- **Swap Material & VFX Ramps Only:** For **Fire Hawk**, swap cool stone → charred volcanic basalt + molten edge crescent (`#FFFDDF → #FFE949 → #FFBC4E → #F99B4E → #E43B44`), purple gem → solar-ruby core, true-green vines → scorched ember-threaded vines, and `#181425` hot-edge outlines → `#82211D / #B63C35` split outline.
- **Strict Hygiene Pass:** `100%` binary `{0, 255}` alpha, strict `15`-color locked subset, `0` internal pinholes, `0` unsealed exterior pixels, and `0px` material bleed inside the gem bezel.

### Spinning Projectile Canon (`Tomahawk_v3_Projectile_Sheet_64x64.png`, `512×64`, `0.32s`)
- **Active in Unity (`Assets/FTF/Art/2D Models/Weapons/Tomahawk/`):** Imported alongside `Tomahawk_v3_Idle_42x56.png` & `Tomahawk_v3_Attack_Sheet_64x64.png` (`PPU 32`, `Point`, `Uncompressed` Default + Android, pivot `(0.5, 0.5)`).
- **8-Frame `45° CCW` Spin (`25 FPS` / `40ms` per frame):** `F0 (0°)` upright → `F1 (45° CCW)` entry pose launching directly out of `Attack F3*` → `F2 (90° CCW)` → `F3 (135° CCW)` → `F4 (180°)` → `F5 (225° CCW)` → `F6 (270° CCW)` → `F7 (315° CCW)` → loops to `F0`.
- **Exact Lossless Quadrant Symmetry:** Derive `F2/F4/F6` via lossless `ROTATE_90/180/270` of `F0`, and `F3/F5/F7` via lossless `ROTATE_90/180/270` of `F1`, locking body centroid within `±1.0px` of `(31.5, 31.5)` with `>= 4px` margin on all borders.
- **Kinetic Smear:** `#181425`-outlined Purple Amethyst Kinetic Arc (`#FFFFFF → #C78BFF → #8844B8`) + `13px` diamond spark separated cleanly by a `2px` transparent gap from the stone blade.
