---
name: ftf-rot-enemy-art
description: >-
  Fruited To Fight's official Cute-Grumpy "Rot" Zombie Enemy & Boss pixel-art canon.
  Encodes the Concept C Rotified Zombie Apple Boss anchor (Carbon Gate 1A APPROVED):
  mindless shambling zombie behavior (asymmetric vacant olive-lime eyes, slack drooling
  mouth with separated cream teeth, forward-reaching bark claw arm, staggered feet),
  cute chubby silhouette with middle intimidation, 15-color DB32/apple palette, single-rim
  burrow worm rules, and species-swap templates for future Rot enemies and bosses.
  Use whenever designing, generating, redesigning, reviewing, or animating any Rot enemy
  or boss in Fruited To Fight.
---

# Fruited To Fight — Cute-Grumpy "Rot" Zombie Enemy & Boss Art Canon

Authoritative design & pixel-art canon for **"The Rot"** — **Fruited To Fight's** zombie-fruit enemy faction. Pairs directly with [`ftf-2d-pixel-art`](../ftf-2d-pixel-art/SKILL.md) (universal `PPU 32` grid & Unity integration) and [`Gemini 2D artist workflow v1`](../Gemini%202D%20artist%20workflow%20v1/SKILL.md) (generation, snapping, Dual-Anchor chaining, Carbon Gate 1A/2B, HyperFrames review, and `Assets/` quarantine).

> **Lore Core:** Enemies in Fruited To Fight are **"The Rot"** — **mindless, shambling, rotted fruit zombies** (NOT smart/sentient villains, NOT gory horror monsters, and NOT harmless cute babies). Aim squarely for **Cute-Grumpy Appeal + Middle Intimidation + Unmistakable Zombie Behavior**.

---

## 1. Official Locked Visual Anchor (Carbon Gate 1A `APPROVE`)

| Asset | File | Canvas / Trimmed | PPU | RGB | Baseline | Role |
| :--- | :--- | :---: | :---: | :---: | :---: | :--- |
| **Primary Rot Boss Anchor** | [`RotAppleBoss_Zombie_v4_64x64.png`](./references/RotAppleBoss_Zombie_v4_64x64.png) | `64×64` (`51×46` trimmed) | `32` | `13` *(of `15` locked)* | `bot_y = 59` | **LOCKED CANON:** Shambling Twig-Horn Rot-Apple Zombie Boss (Concept C Rotified). `100%` `#181425` exterior & seam seal, `[0, 255]` binary alpha, `0` orphans/pinholes. |
| **6× Inspection Preview** | [`RotAppleBoss_Zombie_v4_64x64_6x.png`](./references/RotAppleBoss_Zombie_v4_64x64_6x.png) | `384×384` | — | — | — | Pass to Nano Banana / Carbon alongside the `1×` base. |
| **Trio Scale & Grass Check** | [`RotAppleBoss_Zombie_v4_Lineup_Check.png`](./references/RotAppleBoss_Zombie_v4_Lineup_Check.png) | `960×580` | — | — | — | Side-by-side readability vs. `Eurango v4.2`, `Enemy_RotApple` grunt, and `Map_Test.png` orchard grass. |
| **Concept Exploration Sheet** | [`RotAppleBoss_Concepts_ABC_Sheet.png`](./references/RotAppleBoss_Concepts_ABC_Sheet.png) | `1480×960` | — | — | — | Historical A/B/C pick showing why Concept C won (before zombification). |
| **Legacy Anti-Anchor (DON'T)** | [`CoreWarden_v4_Legacy_DontMimic_96x96.png`](./references/CoreWarden_v4_Legacy_DontMimic_96x96.png) | `96×96` | `32` | `15` | `bot_y = 91` | *Too fierce / horror-skewed* — huge jagged belly-maw, sharp furious V-brows, gnarly spiky arms. Keep its palette only; do **not** mimic its horror vibe. |

---

## 2. Six Mandatory "Rotify / Zombify" Design Pillars

Every new Rot enemy, elite, or boss **must** satisfy all 6 pillars (replacing smart/sentient villain energy with unmistakable mindless zombie charm):

1. **Vacant Asymmetric Zombie Eyes (Anti-Sentient Rule)**
   - **DO:** One eye **droopy / half-lidded** and the other **wider / blank-staring**, glowing muted olive-lime (`#83BA2D` / `#99E550`) with tiny unfocused/drifted `#181425` pupil dots. Zero bright symmetrical glaring V-brows.
   - **DON'T:** Alert focused evil eyes, crisp hero `#FFFFFF` specular catchlights, glowing neon laser eyes, or symmetrical cartoon angry brows that make the enemy look "smart."
2. **Slack Crooked Zombie Mouth (Medium Intimidation)**
   - **DO:** Compact half-open rectangular/slack mouth framed in a **fully closed `1px` `#181425` border** with a dark interior (`#45241C` / `#3F0912`), **2 clearly separated stubby cream teeth** (`#EEC39A`, never pink, never fused), and an optional `1–2px` **highlighted olive-lime rot drool bead** (`#99E550` / `#83BA2D`) at the corner.
   - **DON'T:** Huge screaming jagged horror belly-maws (`CoreWarden v4`), sharp demonic fangs, or unsealed tooth/drool pixels touching raw fruit skin directly.
3. **Shambling Zombie Posture & Limb Ownership**
   - **DO:** Slight forward-right hunch/lean toward the player direction (**default Facing Right** so Unity flips left via `m_FlipX = 1`). **Front arm raised/reaching forward** in a stiff clawed zombie shamble; back arm hanging heavier/lower. **Staggered shuffling root-stump feet** planted flush on baseline (`bot_y = 59` for `64×64`; `bot_y = 91` for `96×96`).
   - **DON'T:** Heroic upright ready stances, symmetrical boxing fists, spiky demonic claws, or floating detached limbs (floating hands are reserved for Fruit-Mage heroes like `Corndalf`).
4. **Chubby Plump Silhouette + Softened Boss Landmarks**
   - **DO:** Rounded, plump, chubby fruit torso so silhouettes stay charming next to `Eurango v4.2`. Give bosses a readable crown/silhouette landmark without horror gore: e.g., **crooked split twig mini-horns** (one slightly bent for undead asymmetry) with tiny olive leaves, plus **asymmetric olive moss shoulder caps** (`#99E550` / `#83BA2D` / `#4B692F`).
   - **DON'T:** Tall sharp antlers, exposed ribcages, dripping blood, or hyper-complex bark cracks that collapse into noise at `2×` zoom.
5. **Authentic "Rot" Storytelling (Bite & Comedic Mascot)**
   - **DO:** One clean bruised/bitten side chunk showing oxidized flesh (`#EEC39A` / `#D9A066` — **never** `#F4A6A6` pink!). Optionally include **one comedic-contrast rot critter** (e.g., cute `#F4A6A6` pink worm with `2` clearly separated `#181425` dot eyes inside pink flesh) emerging from a **dark `#45241C` recessed burrow cavity** bordered by a **single** `#D9A066` oxidized-tan rim.
   - **DON'T:** Concentric double-tan bullseye stripes cutting across the worm, `2×2` ink blobs merging worm eyes into shoulder seams, or random scattered `1px` dithering specks on clean fruit belly planes.
6. **Strict FTF Technical Craft (`PPU 32`)**
   - **DO:** Crisp `1px` **`#181425`** exterior outline **AND** continuous `1px` `#181425` internal arm-to-torso shoulder seams (`0` unsealed exterior pixels, `0` gaps). Binary **`{0, 255}`** alpha, `0` orphans/pinholes, `<= 15–16` RGBs per enemy, flat 2–3 tone top-left cel shading.
   - **DON'T:** AI glossy pink/white forehead sheen, airbrushing, soft gradients, glow halos, mixels, or pure `#000000` shadows on new sprites.

---

## 3. Shared "Rot" Faction Palette System (DB32-Rooted, `<= 15–16` RGB)

### Shared Cross-Species Rot Materials (Keep Identical Across ALL Rot Enemies)
| Material Role | Hex Swatches | Strict Usage Rule |
| :--- | :--- | :--- |
| **Ink & Pupils / Seams** | `#181425` | `100%` exterior seal, internal arm seams, mouth box, worm outline & dot eyes. |
| **Zombie Eyes, Moss & Drool** | `#99E550` (hi) · `#83BA2D` (mid) · `#4B692F` (shade/moss rim) | Vacant eyes, shoulder moss caps, leaf highlights, `1–2px` drool highlight. |
| **Wood Bark Limbs & Stems** | `#8C5338` (lit) · `#663931` (mid/shadow) · `#45241C` (deep/mouth & burrow cavity) | Chunky arms/fists/root-stump feet, twig horns, dark recessed holes. |
| **Exposed Flesh, Teeth & Bite** | `#EEC39A` (teeth / bright bite) · `#D9A066` (oxidized rim) · `#B47E51` (deep bruise flesh) | **NEVER** substitute `#F4A6A6` pink for teeth or bite flesh! |
| **Optional Worm Mascot** | `#F4A6A6` | **Strictly** for the peekaboo worm body (zero bleeds onto skin/teeth/bites). |

### Species Fruit Body Ramp Swap (Replace Per Fruit Species)
| Species | Skin Highlight | Skin Mid | Bruise Shade | Deep Rot |
| :--- | :---: | :---: | :---: | :---: |
| **Rot Apple (Locked Canon)** | `#A83E2B` | `#863224` | `#6D1A1E` | `#3F0912` |
| **Rot Orange (Template)** | `#E89156` | `#BB6429` | `#9F521E` | `#663931` |
| **Rot Cherry (Template)** | `#762D37` | `#632C38` | `#512730` | `#351D2E` |

*(Note: `RotAppleBoss_Zombie_v4_64x64.png` uses `13` of the `15` locked Apple Rot colors: `#181425, #45241C, #4B692F, #663931, #6D1A1E, #83BA2D, #863224, #8C5338, #99E550, #A83E2B, #D9A066, #EEC39A, #F4A6A6`.)*

---

## 4. Canvas Tiers & Scale Hierarchy (`PPU 32`)

| Enemy Tier | Standard Canvas | Typical Trimmed Body | Notes |
| :--- | :---: | :---: | :--- |
| **Rot Grunt** | `32×32` to `48×48` | `20–34 × 24–33` | Smaller than heroes (`Enemy_RotApple` grunt reference); compact zombie wobble. |
| **Rot Brute / Chubby Boss** | **`64×64`** | `48–56 × 44–54` | Locked `RotAppleBoss_Zombie_v4` canon (`51×46`, `bot_y = 59`). Scale `1.25×–1.5×` in Unity only if extra screen presence is desired, or draw directly at `96×96` for giant bosses. |
| **Giant Rot Raid Boss** | `96×96` | `72–86 × 72–86` | True `1:1` giant `PPU 32` texels (`bot_y = 91`), towering `~1.5×` over `Eurango v4.2`. |

---

## 5. DO vs. DON'T Quick Checklist

| Element | DO (`RotAppleBoss_Zombie_v4`) | DON'T (Rejected Patterns) |
| :--- | :--- | :--- |
| **Sentience / Expression** | One droopy eye + one wide blank eye + slack open drooling mouth = mindless zombie! | Sharp symmetrical V-brows, smart smirk, glowing laser eyes, or hero sparkle catchlights. |
| **Intimidation Level** | **Middle** — chubby brute, goofy-tough, cute stubby twig horns, tiny worm contrast. | Gore horror, huge jagged belly-maw (`CoreWarden v4`), demonic spikes, OR harmless smiling baby. |
| **Mouth Hygiene** | Fully closed `1px` `#181425` mouth border; separated `#EEC39A` teeth over `#45241C` cavity. | Unsealed tooth/drool pixels touching red skin, fused tooth blobs, pink `#F4A6A6` teeth. |
| **Worm & Burrow** | Single `#D9A066` rim + dark `#45241C` cavity + unbroken `#181425`-outlined worm w/ `2` clear dot eyes. | Concentric `Tan → Ink → Tan` bullseye stripes cutting across the worm; `2×2` ink clumps. |
| **Outline & Alpha** | `100%` `#181425` exterior & shoulder seams; `{0, 255}` binary alpha; `0` orphans/pinholes. | Unsealed `#4B692F` leaf edges, broken shoulder seams, isolated `1px` belly checkerboard specks. |

---

## 6. Reusable Nano Banana Prompt Template (New Rot Enemy / Boss)

```text
Generate ONE standalone 2D pixel-art zombie-fruit <GRUNT | BOSS> sprite on a 100% flat solid bright magenta (#FF00FF) background.

VISUAL ANCHORS:
- Primary Rot Zombie Style Canon: d:\UnityProjects\Fruited_To_Fight\.agents\skills\ftf-rot-enemy-art\references\RotAppleBoss_Zombie_v4_64x64_6x.png
- Cute hero craft & cel-shading anchor: <Eurango_v42_6x.png>

SPECIES & DESIGN ("<Species> Rot <Role>"):
- Body: Chubby, plump, rounded bruised <fruit> silhouette (<species traits>). Asymmetric olive-moss patches (#99E550/#83BA2D/#4B692F) on upper shoulders, crooked bent stem/mini-horns with tiny olive leaves.
- Zombie Face (NO smart/sentient glare!): One droopy half-lidded eye + one wider blank staring olive-lime zombie eye (#83BA2D/#99E550) with tiny unfocused #181425 pupil dots. Compact slack half-open mouth sealed in 1px #181425 with dark #45241C interior, 2 clearly separated stubby #EEC39A cream teeth (NEVER pink), and a tiny #99E550/#83BA2D drool drip at the corner.
- Zombie Posture: Slight forward-right hunch, facing RIGHT (Unity mirrors via m_FlipX=1). Front chunky wooden bark arm (#8C5338/#663931/#45241C) reaching forward in a stiff claw/shamble, back arm hanging heavier/lower, staggered shuffling root-stump feet planted flat on an invisible baseline.
- Rot Storytelling: One clean side bite chunk showing oxidized flesh (#EEC39A/#D9A066, NEVER pink). Optional cute #F4A6A6 pink worm with 2 separated #181425 dot eyes emerging cleanly from a dark #45241C recessed burrow with a SINGLE #D9A066 rim (NO concentric rings, NO overlap with arm seam).

STRICT TECHNICAL RULES:
- Authentic low-resolution pixel art (<48x48 grunt | 64x64 brute/boss | 96x96 giant boss>, PPU 32, zero mixels, zero AA, zero blur, zero gradients, zero glossy pink/white highlights, zero glow halos).
- Crisp unbroken 1px #181425 outline sealing outer silhouette AND internal shoulder seams.
- Flat 2–3 tone top-left cel shading using ONLY the locked 15-color DB32/Rot palette (shared ink/bark/moss/flesh/worm + <species 4-color fruit ramp>).
- 100% flat solid #FF00FF magenta background (no shadow, no floor, no border, no text).
```

---

## 7. Universal Boss Animation Requirements (Every FTF Boss)

Every boss in Fruited To Fight must ship with **all 4 core boss behaviors** (plus `Run/Shamble` locomotion), quarantined in `scratch/` until explicit user **`Approved`** sign-off per [`Gemini 2D artist workflow v1`](../Gemini%202D%20artist%20workflow%20v1/SKILL.md):

1. **Locomotion (`Run / Shamble`, `8f` loop):** Heavy dragging/staggered zombie walk matching the boss's mass, full-height far-leg shadow (`#45241C` / `#663931`), reactive stem/leaf/worm bounce, `bot_y = BASE_Y` grounded (`min_shifted_alpha_diff >= 15px`).
2. **Normal Attack (`6f` one-shot, `F0 == Base`):** Clear wind-up (`F1–F2`) → distinct **`F3*` HIT** frame with `1px` `#181425`-outlined dust/impact VFX in empty space → recoil & recover (`F4–F5`).
3. **Half-Health Enrage (`50%` HP):**
   - **Enrage Transform (`6f` one-shot, `F0 == Base`):** Crouch/shudder → **`F3*` Peak** roar/steam burst (flared `#99E550` eyes, trembling landmarks) → enraged ready.
   - **Reusable Enrage Aura VFX (`6f` loop, `80×80` hollow center):** Shared `1px` `#181425`-outlined rising olive-lime rot-steam/ember overlay usable behind **every** boss below `50%` HP alongside runtime tint/speed boost.
4. **Near-Death Signature Attack (`6f` + Separate Hazard Sheets):** Unique boss-specific desperation telegraph (e.g., Rot-Apple Boss roots itself to `y = 59` with bark tendrils). When summoning exploding/spawned hazards, package hazard animations as **3 separate horizontal sheets** for flexible Unity timing control:
   - **`Sprout` (one-shot, `F_last == Pulse F0`)**
   - **`Pulse / Telegraph` (loopable, escalates speed in Unity)**
   - **`Explode` (one-shot, crisp `F1*` blast peak)**
5. **Death (`6f` non-looping, `F0 == Base`):** Hit stagger (mascot critter jumps startled!) → knees buckle & eyes dim to `#4B692F` → tipping slump → collapse & final resting flattened state flush on `y = BASE_Y`. *(Note: `EnemyHealth.KillEnemy()` currently deactivates immediately — Unity wiring phase must hold deactivation until the Death clip finishes.)*

- **Unity Import:** `PPU 32`, `FilterMode: Point`, `Compression: Uncompressed` on `DefaultTexturePlatform` & `Android`, `Sorting Order: 0` (boss) / `-1` (enrage aura), `m_FlipX = 1` for left-facing clip.
