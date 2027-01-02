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
| **Fire Elemental Active Idle (`8f`)** | [`FireHawk_v1_Idle_Sheet_64x64.png`](./weapons_canon/FireHawk_v1_Idle_Sheet_64x64.png) | [`firehawk_v1_contact_sheet.png`](./weapons_canon/firehawk_v1_contact_sheet.png) | `512×64` (`8 × 64×64`, `0.64s`) | `788–824 px` (`767/767` locked body) | `15` | Split `#181425` / `#82211D`; flickering crest + beak plume + F3–F5 vine glow + F6 lull |
| **Fire Elemental Blazing Attack (`8f`)** | [`FireHawk_v1_Attack_Sheet_64x64.png`](./weapons_canon/FireHawk_v1_Attack_Sheet_64x64.png) | [`firehawk_v1_contact_sheet.png`](./weapons_canon/firehawk_v1_contact_sheet.png) | `512×64` (`8 × 64×64`, `0.56s`) | `235–1137 px` (`F3*: 379 px` bright fire = `2.54×` Idle) | `15` | Split `#181425` / `#82211D`; `F3*` `3px` air gap; `0px` `F0` parity with Idle |
| **Thunder Elemental Anchor** | [`ThunderHawk_v1_Idle_46x60.png`](./weapons_canon/ThunderHawk_v1_Idle_46x60.png) | [`ThunderHawk_v1_Idle_8x.png`](./weapons_canon/ThunderHawk_v1_Idle_8x.png) | `46×60` (`39×53` + sparks) | `767 px` *(exact `(+2,+2)` parity)* | `15` | Split: `#181425` wood/cool + `#22407A` / `#3B7DD8` electric edges & sparks |
| **Thunder Elemental Active Idle (`8f`)** | [`ThunderHawk_v1_Idle_Sheet_64x64.png`](./weapons_canon/ThunderHawk_v1_Idle_Sheet_64x64.png) | [`thunderhawk_v1_contact_sheet.png`](./weapons_canon/thunderhawk_v1_contact_sheet.png) | `512×64` (`8 × 64×64`, `0.64s`) | `780–817 px` (`767/767` locked body) | `15` | Split `#181425` / `#22407A`; coursing electricity wave (`F1→F5`), `F3` upper-grip micro-arc, `F6` lull |
| **Thunder Elemental Lightning Attack (`8f`)** | [`ThunderHawk_v1_Attack_Sheet_64x64.png`](./weapons_canon/ThunderHawk_v1_Attack_Sheet_64x64.png) | [`thunderhawk_v1_contact_sheet.png`](./weapons_canon/thunderhawk_v1_contact_sheet.png) | `512×64` (`8 × 64×64`, `0.56s`) | `235–1137 px` (`F3*: 347 px` bright = `2.77×` Idle; `2.84×` w/ cobalt) | `15` | Split `#181425` / `#22407A`; `F3*` `3px` air gap; `0px` `F0` parity with Idle |
| **Thunder Elemental Spinning Projectile (`8f`, `45° CCW`)** | [`ThunderHawk_v1_Projectile_Sheet_64x64.png`](./weapons_canon/ThunderHawk_v1_Projectile_Sheet_64x64.png) | [`thunderhawk_v1_projectile_contact_sheet.png`](./weapons_canon/thunderhawk_v1_projectile_contact_sheet.png) | `512×64` (`8 × 64×64`, `0.32s` @ `25 FPS`) | Non-rigid unique lightning per frame (`213–421px` diffs) | `15` | Split `#181425` / `#22407A`; jagged Storm Gold/White arcs; `>=2px` air gap; `1px` `#FFFFFF` gem glint |
| **Thunder Elemental Special Base (`64×64`)** | [`ThunderHawkSpecial_v1_Base_64x64.png`](./weapons_canon/ThunderHawkSpecial_v1_Base_64x64.png) | [`ThunderHawkSpecial_v1_Base_8x.png`](./weapons_canon/ThunderHawkSpecial_v1_Base_8x.png) | `64×64` Static | `964 px` (`941/941` Base parity, `95px` `#3B7DD8` cobalt) | `15` | Bright electric cobalt stone variant (Special only); split `#181425` / `#22407A`; `1px` `#FFFFFF` glint |
| **Thunder Elemental Special 4-Phase Sheets (`18f`, `96×96`)** | [`ThunderHawkSpecial_v1_Summon_Sheet_96x96.png`](./weapons_canon/ThunderHawkSpecial_v1_Summon_Sheet_96x96.png) · [`SawVortex`](./weapons_canon/ThunderHawkSpecial_v1_SawVortex_Sheet_96x96.png) · [`ApexPulse`](./weapons_canon/ThunderHawkSpecial_v1_ApexPulse_Sheet_96x96.png) · [`Dismiss`](./weapons_canon/ThunderHawkSpecial_v1_Dismiss_Sheet_96x96.png) | [`thunderhawkspecial_v1_contact_sheet.png`](./weapons_canon/thunderhawkspecial_v1_contact_sheet.png) | `384×96` / `576×96` (`4f / 6f / 4f / 4f`) | `Summon 495–2018` · `SawVortex 1920–1977` · `ApexPulse 1227–2036` · `Dismiss 203–1235` | `15` | Non-rigid `SawVortex` (`374/448/427px` `180°` diffs), open jagged forks (`0` bubble loops), `4.00–4.12px` gap, `ApexPulse F1*` `IoU 0.9936` / `F2` `IoU 1.0000` |
| **Base Attack Animation Anchor (`Concept 1 × 3`)** | [`Tomahawk_v3_Attack_Sheet_64x64.png`](./weapons_canon/Tomahawk_v3_Attack_Sheet_64x64.png) | [`tomahawk_v3_attack_contact_sheet.png`](./weapons_canon/tomahawk_v3_attack_contact_sheet.png) | `512×64` (`8 × 64×64`, `0.56s`) | `156–1085 px` (`F0 = 767 px`) | `15` | `100%` `1px` `#181425` seal across body, crescent & shards |
| **Key Attack Pose Anchors (`F3*` / `F5`)** | [`Tomahawk_v3_Attack_F3_Launch_8x.png`](./weapons_canon/Tomahawk_v3_Attack_F3_Launch_8x.png) | [`Tomahawk_v3_Attack_F5_GemHeart_8x.png`](./weapons_canon/Tomahawk_v3_Attack_F5_GemHeart_8x.png) | `64×64` (`8×` clean transparent) | `F3*: 1085 px` · `F5: 384 px` | `15` / `9` | Reference for snap-throw crescent launch & vine-coiled gem reform |
| **Base Spinning Projectile Anchor (`45° CCW`)** | [`Tomahawk_v3_Projectile_Sheet_64x64.png`](./weapons_canon/Tomahawk_v3_Projectile_Sheet_64x64.png) | [`tomahawk_v3_projectile_contact_sheet.png`](./weapons_canon/tomahawk_v3_projectile_contact_sheet.png) | `512×64` (`8 × 64×64`, `0.32s`) | `854 px` (cardinals) · `917 px` (diags) | `15` | Purple Amethyst Kinetic Arc + `13px` diamond spark; `F1 (45° CCW)` enters directly from `Attack F3*` |
| **Base → Fire Transformation (`20f`)** | [`Tomahawk_Transform_Fire_Sheet_96x96.png`](./weapons_canon/Tomahawk_Transform_Fire_Sheet_96x96.png) | [`tomahawk_transform_fire_contact_sheet.png`](./weapons_canon/tomahawk_transform_fire_contact_sheet.png) | `1920×96` (`20 × 96×96`, `1.89s`) | `F0/F19 = 767 px` body parity (`F14–F19: bot_y = 74,73,71,71,72,73`) | `25` union (`Base 15 / Union 25 / BW 2 / Fire 15`) | 5-act showcase; `F0–F4` Base & `F10*–F11*` 2-color impacts 100% reusable |
| **Reusable Elemental Shockwave Ring (`6f`)** | [`Fire_ShockwaveRing_Sheet_96x96.png`](./weapons_canon/Fire_ShockwaveRing_Sheet_96x96.png) | [`tomahawk_transform_fire_contact_sheet.png`](./weapons_canon/tomahawk_transform_fire_contact_sheet.png) | `576×96` (`6 × 96×96`, `0.38s`) | Decoupled hollow ring (`S0–S5`) | `8` (`shock_fire8`) | Triggered at `F15*` (`1.30s`), scaled `1.05× → 2.45×`; 100% reusable via 1:1 DB32 palette remap / URP LUT |
| **Base → Thunder Transformation (`20f`)** | [`Tomahawk_Transform_Thunder_Sheet_96x96.png`](./weapons_canon/Tomahawk_Transform_Thunder_Sheet_96x96.png) | [`tomahawk_transform_thunder_contact_sheet.png`](./weapons_canon/tomahawk_transform_thunder_contact_sheet.png) | `1920×96` (`20 × 96×96`, `1.89s`) | `F0 = 767px` / `F19 = 780px` (`IoU 1.0`, `F14–F19: bot_y = 74,73,71,71,72,73`) | `24` union (`union_thunder24 / thunder8 / bw2 / thunder15`) | Escalating static (`F0–F3`) → shatter (`F4`) → 5 lightning star-wisps (`F5–F8`) → unique `bw2` thunder impacts (`F10*–F11*`) → semantic re-forge (`F12–F14`) → ring-free blast (`F15*`) |
| **Standalone Lightning Bolt VFX (`8f`)** | [`Thunder_LightningBolt_Sheet_64x96.png`](./weapons_canon/Thunder_LightningBolt_Sheet_64x96.png) | [`thunder_wave1_bolt_ring_sheet.png`](./weapons_canon/thunder_wave1_bolt_ring_sheet.png) | `512×96` (`8 × 64×96`, `0.36s`) | `15–1474 px` (flush `y=90` ground splash) | `8` (`thunder8`) | Reusable sky-to-ground bolt (`[35,35,45,50,50,50,45,50] ms`); 5-strike intro offsets `-48, +52, -72, +68, 0px*` |
| **Electric Shockwave Ring (`6f`)** | [`Thunder_ShockwaveRing_Sheet_96x96.png`](./weapons_canon/Thunder_ShockwaveRing_Sheet_96x96.png) | [`thunder_wave1_bolt_ring_sheet.png`](./weapons_canon/thunder_wave1_bolt_ring_sheet.png) | `576×96` (`6 × 96×96`, `0.38s`) | Decoupled hollow jagged forks (`r_min: 15.18 → 41.50`) | `8` (`shock_thunder8`) | Triggered at `F15*` (`1.30s`), scaled `1.05× → 2.45×`; monotonic hollow expansion, `0` `2×2` ink blobs |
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
| **Thunder Evolution** | **LOCKED (`Thunder Hawk v1`)** | **Storm Gold-Yellow Crystal** (`#FFFFFF` 1px glint, `#FFFDE0`, `#FBF236`, `#E8C33D`, `#B88628`) | **Dark Storm-Slate** (`#434D6E / #2A2F4A`) + cobalt-rimmed yellow-white bevel (`#3B7DD8 → #E8C33D → #FBF236 → #FFFDE0`) | Deep storm-teal vines (`#265C42 / #1B3B3C`, `0px` `#99E550`) threaded with glowing yellow electric seams + charged sprout | **Split:** `#181425` handle/cool undersides/gem bezel/outer vine border + `#22407A` / `#3B7DD8` electric edges, arcs & sparks | `2` `#22407A`-outlined diamond sparks (`8px`, `5px`) + coursing wave + upper-grip micro-arc |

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

### Thunder Evolution Palette (`Thunder Hawk v1` — `15` RGB)
| Material Role | Hex Swatches | Notes |
| :--- | :--- | :--- |
| **Structural Ink & Gem Bezel** | `#181425` | Wooden handle, top stub, pommel, cool storm-slate undersides, gem bezel & outer vine binding seal |
| **Dark Storm-Slate Stone (2 tones)** | `#434D6E` · `#2A2F4A` | Clean magnetized blue-indigo rock planes; zero isolated corner-only dots |
| **Wooden Branch (3 tones)** | `#C28759` · `#8F563B` · `#663931` | Pixel-identical to Base `Tomahawk v3` handle |
| **Deep Storm-Teal Vines (2 tones)** | `#265C42` · `#1B3B3C` | Interior X-vine wraps only (`0px` `#99E550`, `0px` exterior perimeter leaks) |
| **Electric Split Outline & Corona (2 tones)** | `#22407A` · `#3B7DD8` | `#22407A` seals energized bevel, beak tip, sprout, arcs, crescent & sparks; `#3B7DD8` forms cobalt corona seam |
| **Storm Gold-Yellow Energy & Gem (5 tones)** | `#FFFFFF` (`1px` Base glint) · `#FFFDE0` · `#FBF236` · `#E8C33D` · `#B88628` | Unbroken stone → `#3B7DD8` → `#E8C33D` → `#FBF236` → `#FFFDE0` ramp; zero red/orange |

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
- **Strict Hygiene Pass:** `100%` binary `{0, 255}` alpha, strict `15`-color locked subset, `0` internal pinholes, `0` unsealed exterior pixels, `0px` `#45241C` outer-border leaks, and `0px` material bleed inside the gem bezel.

---

## 8. Elemental Weapon Animation Canon (Locked on `Fire Hawk v1`)

Authoritative playbook for **active elemental weapon Idles** and **escalated elemental Attacks** derived from the user-approved **`Fire Hawk v1`** strips (Figma Board `06` on `FTF Weapons`, Carbon Gate 2B **`APPROVE`**, Gate 2.4 locked in, staged in `Assets/FTF/Art/2D Models/Weapons/Tomahawk/`).

### 8.1 `46×60 → 64×64` Exact Alignment Math
- Place the approved `46×60` elemental static anchor at **`(+9, +2)`** inside `64×64`. Its `767px` weapon body lands at exact **`(+11, +4)` parity** with `Tomahawk_v3_Attack F0` (`bbox (13..50, 6..57)`, pommel flush on **`y = 57`**), preserving headroom for crest flames, arcs, and sparks without cropping.

### 8.2 Active Elemental Idle (`512×64`, `8f`, `0.64s` @ `80ms`/frame)
- **Rock-Steady Body Lock:** Keep the `767px` wood/stone/vine/gem body pixel-locked on `y = 57` across all 8 frames (`0` handle wobble, `0` shrinkage). Only open `#82211D` (or elemental hot-ink) crest/tip outline pixels strictly where an external flame/VFX tongue connects into the edge.
- **Breathing VFX Rhythm (Never Static or Ping-Pong):** Animate `2–5px` crisp outlined elemental tongues licking along the blade crest & back-spike tip, `2–3` rising outlined diamond sparks, a subtle **internal seam pulse on `F3–F5`** (swapping locked mid/highlight hues such as `#E43B44 ↔ #FFBC4E`), and a brief **low-energy inhale beat (`F6–F7`)** bridging smoothly back to `F0` (`0` duplicate frames).

### 8.3 Escalated Elemental Attack (`512×64`, `8f`, `0.56s`, `[80,80,90,60,60,70,60,60] ms`)
- **`F0` Rest (`80ms`):** **Exact `0px`-diff copy of `Idle F0`** (`y = 57`) — guarantees zero-pop `Idle → Attack` handoff.
- **`F1` Charge (`80ms`) & `F2` Peak Coil (`90ms`):** Match `Tomahawk v3`'s `~5°` CW / `~20°` CW tilts (`bot_y = 57`), super-heating the bevel, flaring taller crest flames, blazing vine seams, and popping a bold 4-point `#FFFFFF`/accent star flare on the core gem (`0px` material bleed inside the `#181425` bezel).
- **`F3*` Impact Launch (`60ms` @ `0.25s`, `bot_y = 56`):** Escalate elemental VFX to **`>= 2×` Idle's average bright elemental pixel count** (`Fire Hawk v1` proven: **`379 px` vs `149.5 px` Idle avg = `2.54×`**). Render a thick multi-layered elemental crescent with trailing licks & burst diamond sparks, keeping a **`>= 2–3px` clean transparent air gap** from the blade cutting edge and `>= 2–4px` margin inside `64×64`.
- **`F4` Dissolve (`60ms`):** Receding **unpinched** elemental crescent wisp (`1–2px` glowing core inside unbroken hot-ink outline) + split-outlined debris (`#181425` stone/wood crumbs, hot-ink embers/sparks) orbiting the persistent core gem near `(32, 16)`.
- **`F5` Elemental Crystal Heart (`70ms`):** Enlarged core crystal coiled in spiraling scorched/elemental vines (`0px` `#99E550`), crowned with crisp outlined wisps & flanking diamond stars.
- **`F6` Reform (`60ms`, `bot_y = 57`) & `F7` `+2px` Settle (`60ms`, `bot_y = 55`):** Restore exact `767px` body silhouette with a white-hot reform bevel sheen + flare-up sparks (`F6`), then shift `-2y` upward for readable elastic overshoot (`F7`, `8px` @ `4×`) closing seamlessly onto `F0`.

### 8.4 Exact `16.00px` Native Grid Extraction & Split-Outline Hygiene
- When Nano Banana renders a `64×64` sprite onto `1024×1024`, sample exact native cell centers (**`cell = (16.00, 16.00)`, `offset = (-0.50, -0.50)`** — verify via horizontal/vertical gradient periodicity) quantized directly to the locked `15`-color elemental palette to eliminate JPEG fringe and mixels. When falling back to `snap_chain_link.py`, **always pass `--no-seal`** on split-outline elemental assets so `#181425` structural sealing never overwrites `#82211D` / elemental hot-ink borders.
- **Split-Outline Exterior Seal Check:** Every exterior perimeter pixel MUST belong strictly to `{#181425}` (handle, pommel, cool stone undersides, gem bezel, outer binding) or the element's hot-ink set (`{#82211D, #B63C35}` on Fire; `0px` `#45241C` outer leaks).
- **Transfer Checklist for Future Elements (`Death`, `Thunder`, `Ice`, `Weakness`):**
  1. Reuse the exact `1:1` Base weapon silhouette (`+9, +2` inside `64×64`, `y = 57`) and exact `8f` Idle / `8f` Attack timings.
  2. Define one locked `15`-color elemental palette separating structural `#181425` ink from the element's crisp outer VFX ink (e.g., necrotic plum/teal for `Death`, deep electric indigo/cobalt for `Thunder`, glacial slate-blue for `Ice`).
  3. Enforce `Idle F0 == Attack F0`, `>= 2×` bright VFX escalation on `F3*`, `>= 2px` crescent air gap, `0px` gem-bezel bleed, and dual-background verification on `#1F2430` dark slate + `2×` `Map_Test.png` grass before Gate 2B/2.4 lock-in.

### Spinning Projectile Canon (`Tomahawk_v3_Projectile_Sheet_64x64.png`, `512×64`, `0.32s`)
- **Active in Unity (`Assets/FTF/Art/2D Models/Weapons/Tomahawk/`):** Imported alongside `Tomahawk_v3_Idle_42x56.png` & `Tomahawk_v3_Attack_Sheet_64x64.png` (`PPU 32`, `Point`, `Uncompressed` Default + Android, pivot `(0.5, 0.5)`).
- **8-Frame `45° CCW` Spin (`25 FPS` / `40ms` per frame):** `F0 (0°)` upright → `F1 (45° CCW)` entry pose launching directly out of `Attack F3*` → `F2 (90° CCW)` → `F3 (135° CCW)` → `F4 (180°)` → `F5 (225° CCW)` → `F6 (270° CCW)` → `F7 (315° CCW)` → loops to `F0`.
- **Exact Lossless Quadrant Symmetry:** Derive `F2/F4/F6` via lossless `ROTATE_90/180/270` of `F0`, and `F3/F5/F7` via lossless `ROTATE_90/180/270` of `F1`, locking body centroid within `±1.0px` of `(31.5, 31.5)` with `>= 4px` margin on all borders.
- **Kinetic Smear:** `#181425`-outlined Purple Amethyst Kinetic Arc (`#FFFFFF → #C78BFF → #8844B8`) + `13px` diamond spark separated cleanly by a `2px` transparent gap from the stone blade.

---

## 9. Elemental Weapon Transformation Showcase Canon (`20 × 96×96` + Decoupled `6 × 96×96` Shockwave Ring)

Authoritative blueprint for mid-run elemental weapon evolution showcases (e.g., Base → Fire Hawk, Thunder Hawk, Ice, Weakness, Death), derived from the user-approved **`Tomahawk_Transform_Fire`** (`20f`, `1.89s`) and decoupled **`Fire_ShockwaveRing`** (`6f`, `0.38s`) sheets (Carbon Gate 2B **`APPROVE`**, User Gate 2.4 approved, imported & sliced in `Assets/FTF/Art/2D Models/Weapons/Tomahawk/Transform/`).

### 9.1 `96×96` Alignment Math & Recoil Arc
- Place the Base `42×56` anchor at **`(+27, +21)`** and Elemental `46×60` anchor at **`(+25, +19)`** inside `96×96`. Both land the exact `767px` weapon body at **`(+29, +23)`**, pommel baseline flush on **`y = 73`**.
- **Exact Recoil Lock (`F14–F19`):** `bot_y = 74, 73, 71, 71, 72, 73` — weld lock (`+1px` down on `F14`), blast settle (`F15*`), `-2px` recoil apex (`F16–F17`), `-1px` settle (`F18`), and exact `1:1` Elemental Idle reveal (`F19`, `y = 73`).

### 9.2 5-Act `20`-Frame Structure & Timings (`1.89s` + `~0.7s` Auto-Hold = `~2.65s`)
Timing array: **`[120, 90, 90, 80, 120, 110, 100, 90, 110, 70, 45, 45, 80, 80, 70, 80, 80, 90, 100, 240] ms`**.

| Act / Frames | Duration (Cumulative) | Palette Lock | Reuse Status | Choreography & Quality Rules |
| :--- | :---: | :--- | :---: | :--- |
| **Act 1–2: `F0–F4`** (Fracture → Shatter → Zero-G Float) | `500 ms` (`0.00–0.50s`) | `Base 15` | **`100%` Reusable** (per weapon) | `F0` exact Base anchor → `F1` gem pulse & cracks → `F2` critical fracture → `F3` radial shatter → `F4` zero-G floating shards hover beat *before* wisps arrive. Copy directly for future elements of the same weapon. |
| **Act 3: `F5–F8`** (Star Wisps → Vortex → Hitstop) | `410 ms` (`0.50–0.91s`) | `Union 25` | Element-specific wisps | Drifting shards + **5 crisp 4-point star-shaped elemental wisps** *(never chunky round fireballs!)* glide inward (`F5–F6`) and spiral-absorb (`F7`) into the centered cracked gem (`cx = 48`), ending in a `110ms` vacuum hitstop (`F8`). |
| **Act 4a: `F9`** (Ignition) | `70 ms` (`0.91–0.98s`) | `Element 15` | Element-specific | White-hot solar/elemental core ignition. |
| **Universal Impact: `F10*–F11*`** (Ink Burst & White Flash) | `[45, 45] ms` (`0.98–1.07s`) | **`BW 2` (`{#181425, #FFFFFF}`)** | **`100%` Element-Agnostic** | High-contrast monochrome anime impact frames sealed `100%` on the exterior with `1px` `#181425` dilation. Pair in Unity/HyperFrames with a dark-slate full-screen pulse (`#181425 → #3D354F` @ `0.94` alpha + `±7px` jolt) so `#FFFFFF` rays pop cleanly. |
| **Act 4b–5: `F12–F19`** (Re-Forge → Blast → Reveal) | `820 ms` (`1.07–1.89s`) | `Element 15` | Element-specific | Gem-Heart & diagonal X-vines (`F12`) → implosion (`F13`) → weld lock (`F14`, `bot_y = 74`) → **`F15*` (`1.30s`) IMPACT BLAST** *(clean of embedded ring!)* → recoil apex (`F16–F17`, `bot_y = 71`) → settle (`F18`, `bot_y = 72`) → exact `1:1` Elemental Idle reveal (`F19`, `bot_y = 73`). |

### 9.3 Decoupled Reusable Shockwave Ring (`S0–S5`, `576×96`, `0.38s`)
- Timing array: **`[50, 60, 60, 70, 70, 70] ms`** (`0.38s`), triggered on **`F15*` (`1.30s`)** and scaled **`1.05× → 2.45×`** (`Ease.OutQuad`).
- **No Double-Ring Rule:** **NEVER** bake a shockwave ring directly into `F15*`/`F16` when a decoupled ring layer exists — doing so causes colliding double-ring artifacts.
- **Monotonic Hollow Geometry:** Keep `S0–S5` strictly hollow inside and monotonically expanding in radius until fragmenting into crisp wisp arcs (`S4–S5`).
- **Cross-Element Reuse:** Remap the `8`-color ramp `1:1` in DB32 (e.g., `shock_fire8` → `shock_thunder8` via `snap_transform_frame.py` or a URP palette-LUT shader) instead of regenerating shockwave sprites per element.

### 9.4 Border-Seeded Magenta Flood-Fill Rule
- Always use [`../scripts/snap_transform_frame.py`](../scripts/snap_transform_frame.py) (border-seeded 4-connected `#FF00FF` flood-fill) on sprites with purple/amethyst gems or pink glows — global RGB-distance magenta removal eats interior gem pixels.
- Enable `--hollow-magenta` **strictly** for closed hollow rings/auras (`shock_*8`) containing zero purple hues.
