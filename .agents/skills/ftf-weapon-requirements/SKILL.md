---
name: ftf-weapon-requirements
description: >-
  Complete Fruited To Fight weapon & weapon-variant asset checklist from Base
  static sprite through Idle, Attack, Spinning Projectile, Special Ability
  (4-phase 96x96), and Full-Screen 1920x1080 Modular Transformation Showcase.
  Use whenever planning, auditing, generating, reviewing, or importing ANY
  weapon or weapon evolution/variant in Fruited To Fight so no required sheet
  (such as the spinning projectile, special phases, or transform VFX) is ever
  missed.
---

# Fruited To Fight — Weapon Art & Animation Requirements (`ftf-weapon-requirements`)

Canonical end-to-end deliverable checklist for every **weapon** and **weapon evolution/variant** in *Fruited To Fight* (`PPU 32`, `FilterMode: Point`, `Compression: Uncompressed` on **Default + Android**, `mipmapEnabled: false`, `alphaIsTransparency: true`, `pivot: (0.5, 0.5)`).

> **Pair With:**
> - [`ftf-2d-pixel-art`](../ftf-2d-pixel-art/SKILL.md) — pixel grid, palettes, `weapon_style_canon.md`, and Unity 2D import rules.
> - [`Gemini 2D artist workflow v1`](../Gemini%202D%20artist%20workflow%20v1/SKILL.md) — mandatory Nano Banana → Pixel Snapper → Carbon Gate 1A/2B → HyperFrames live review → User Gate 1B/2.4 → Unity import loop.
> - [`ftf-development-workflow`](../ftf-development-workflow/SKILL.md) — Addressables-first loading, modular child FX prefabs, native Animator, SOAP vs. C# Events.
> - [`ftf-unity-cli-workflow`](../ftf-unity-cli-workflow/SKILL.md) — Graphify-first lookups & Unity CLI (`SpriteDataProviderFactories`) slicing.

---

## 1. Mandatory Full Weapon Suite (Every Variant Must Account For ALL 7 Tiers)

Before starting any new weapon or evolution/variant, audit and check off **every tier below**. Do **not** declare a weapon art suite "complete" if a tier is missing (unless explicitly marked N/A by the user — e.g., Base weapon does not need a Transform *into* itself).

| Tier | Asset / Naming Pattern | Unity Path (`Assets/FTF/Art/2D Models/Weapons/<Weapon>/`) | Mode & Size | Frames & Canonical Timing | Mandatory Checks |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **1. Base Static** | `<Name>_Idle_<W>x<H>.png` | Root `<Weapon>/` | `Single` (`42×56`–`48×60` → centered in `64×64`) | `1f` static anchor | Pommel flush on `y = 57`, shaft center `x = 32.0`. Gate 1A Carbon `APPROVE` + Gate 1B User sign-off **before** animating. |
| **2. Idle Loop** | `<Name>_Idle_Sheet_64x64.png` | Root `<Weapon>/` | `Multiple` (`512×64`, `8×64×64`) | `8f` · `0.64s` @ `80ms`/frame (`Loop`) | **`Base == Idle F0`** (`0px` diff). Steady body/handle mask (zero wobble); organic idle energy/breathing/wisps + calm inhale beat. |
| **3. Attack Action** | `<Name>_Attack_Sheet_64x64.png` | Root `<Weapon>/` | `Multiple` (`512×64`, `8×64×64`) | `8f` · `0.56s` · `[80, 80, 90, 60, 60, 70, 60, 60] ms` (`One-Shot`) | **`Base == Idle F0 == Attack F0`**. **`F3*` @ `0.25s`** launch frame (`>= 2×` VFX escalation over Idle avg, `>= 2px` blade-to-crescent air gap), `F4` unpinched dissolve, `F5` core heart/reassembly, `F7` `-2y` overshoot (`bot_y = 55`). |
| **4. Spinning Projectile** *(easy to forget!)* | `<Name>_Projectile_Sheet_64x64.png` | Root `<Weapon>/` | `Multiple` (`512×64`, `8×64×64`) | `8f` · `0.32s` @ `40ms`/frame (`25 FPS`, `Loop`) | **`45° CCW`** (`F0 0° → F7 315°`) around **center-of-mass pivot** (`centroid_spread <= 4.5px`, matching sibling mass `~590–640px`). **`F1* (45° CCW)`** entry matches `Attack F3*` launch seam & crescent wake (`F0 ~212°`, `F1* ~168–180°`). Unique non-rigid trailing VFX per frame (`>= 2px` blade gap, `0` pinholes, `0` unrequested diamond sparks or single-frame bone flashes). |
| **5. Special Ability** *(Base + 4 Phases = 5 PNGs)* | `<Name>Special_v<N>_Base_64x64.png`<br>`<Name>Special_v<N>_Summon_Sheet_96x96.png`<br>`<Name>Special_v<N>_<LoopName>_Sheet_96x96.png`<br>`<Name>Special_v<N>_ApexPulse_Sheet_96x96.png`<br>`<Name>Special_v<N>_Dismiss_Sheet_96x96.png` | `<Weapon>/Special/` | Base: `Single` (`64×64`)<br>Strips: `Multiple` (`96×96` cells) | • `Base`: `1f` static<br>• `Summon`: `4f` (`384×96`, `0.24–0.28s`, One-Shot)<br>• `Loop`: `6f` (`576×96`, `0.24–0.36s`, Loop)<br>• `ApexPulse`: `4f` (`384×96`, `0.22–0.32s`, Triggered)<br>• `Dismiss`: `4f` (`384×96`, `0.24–0.28s`, One-Shot) | Continuous **`Summon F3 → Loop F1`** angular seam (never `0°` hitch). Distinct apex beat on **`F1*`** (`>= 2px` blade-to-ring gap). For **non-elemental** variants, break silhouette & spin grammar intentionally (e.g., `DeathHawkSpecial_v1` *Hollow Reliquary*: locked upright cracked gem + `CW` orbit + inward Void Bell implosion). |
| **6. Transformation Showcase (`1920×1080` Full-Screen)** *(for evolutions/variants)* | `<Base>_Transform_<Variant>_Sheet_96x96.png`<br>`<Variant>_ShockwaveRing_Sheet_96x96.png`<br>**Plus unlimited bespoke full-screen modular layers** (e.g., `<Variant>_<Prop/Summon/Slash/Shards>_Sheet_<W>x<H>.png`) | `<Weapon>/Transform/` | `Multiple` (locked integer scale: `4×`/`6×`/`8×` at `1920×1080`; e.g., `96×96` center, `48×48` swarms, `64×64` @ `6×`/`8×` summons, `160×160` slashes, `32×32` shards) | • Center Transform: `20f` (`1920×96`, `~1.89–3.30s` + hold)<br>• Decoupled Ring: `6f` (`576×96`, `0.38–0.42s`)<br>• Custom full-screen layers: bespoke multi-act choreography | **NOT limited to `96×96`!** Author an unconstrained full-screen **`1920×1080`** modular pixel-art cutscene. Keep **`F00 == Base`** & **`F19 == Variant Idle`** (`IoU = 1.0`, `bot_y = 73`), recoil `F14–F19: bot_y = [74, 73, 71, 71, 72, 73]`, decoupled ring (zero double-ring artifact), and keep focal landmarks & reveal title legible inside the **`9:16` Portrait safe zone (`x = 657..1263`)**. |
| **7. UI Icon** *(optional / recommended)* | `<Name>_UI.png` | Root `<Weapon>/` | `Single` (`45°` or clean front read) | `1f` static | Clear silhouette at inventory/picker slot size; `PPU 32`, `Point`, `Uncompressed`. |

---

## 2. Elemental vs. Non-Elemental Variant Rules

### A. Elemental Evolutions (e.g., `FireHawk_v1`, `ThunderHawk_v1`, future `Ice`, `Weakness`)
- **Strict `1:1` Base body silhouette parity** (`(+9, +2)` inside `64×64` for `46×60` weapons; `767/767` body mask match).
- **Split-outline discipline:** `#181425` on wood handle, cool stone undersides & gem bezel; element hot-ink on molten/electric edges, tips, crescents, and diamond sparks (e.g., Fire `{#82211D, #B63C35}`, Lightning `{#22407A, #3B7DD8}`). `0px` `#99E550`.
- **Standard Spin Grammar:** `45° CCW` on Projectile; `CCW` pinwheel `SawVortex` on Special; **outward** blast on `ApexPulse`.
- **State Routing:** Uses `AfflictionType` (`Burn`, `Ice`, `Weakness`, `Lightning`) in `WeaponAffliction.cs` (confirm index & Animator layer exist!).

### B. Non-Elemental Variants (e.g., `DeathHawk_v3` — Death is NOT an element!)
- **Do NOT reuse elemental tropes:** zero glowing crystal gems, zero `#FFFFFF` glints, zero bright split outlines, zero diamond sparks, zero additive fire/lightning glow.
- **Unique silhouette, material DNA & motion grammar:** distinct non-elemental materials (obsidian, weathered bone, charcoal cloth, ash-mist `#DEDAE6 / #B8B4C4 / #868296` sealed in `#4D4A5E`), and distinct Special spin/apex behavior (e.g., `CW` orbit around locked upright dead gem, inward Void Bell implosion, inward mist unravel, *Reaper's Breath* oscillating spiral).
- **State Routing:** Never conflate a non-elemental variant with elemental `AfflictionType` slots — use a dedicated variant flag / `WeaponConfig` / meta-progression unlock (e.g., `SkeletalLeaf`).

### C. Full-Screen `1920×1080` Weapon Transformation Standard (Unconstrained Creative Choreography)
- **Never box transformations inside a single `96×96` frame.** Every new weapon transformation showcase is designed as a bespoke multi-act **`1920×1080` (`60 FPS`) modular pixel-art cutscene** with full creative freedom (do NOT force future variants to copy Fire or Thunder's exact beats).
- **Canonical Benchmark:** **`DeathHawk_v3`** 5-act showcase (*6 Soul Wraiths Infect & Wither → Autonomous `6×` Executioner Scythe Cleave → Full-Screen Cleave Slash + `F07*` Impact → Scythe Shatter into 6 Shards Spiraling into Broken Hollow Void Socket → Outward Dark Ash Shockwave & Reveal*).
- **Technical Rules:**
  - Keep every sprite layer on a **locked integer pixel scale** (`4×` / `6×` / `8×` `PPU 32` — zero fractional blur on hero sprites).
  - Frame focal landmarks, wind-ups, shard bursts, and reveal title text cleanly inside the centered **`9:16` Portrait safe zone (`x = 657..1263` on `1920×1080`)** so the showcase adapts cleanly to runtime Portrait `1080×1920` `UICanvas`.
  - Compose in Unity as inactive-by-default modular child layers inside `WeaponTransformShowcasePanel` driven by native `Animator` (`UnscaledTime`) + `PrimeTween` (`useUnscaledTime: true`) — zero VRAM bloat from pre-rendered video.
- **Image Generation Fallback:** Use Nano Banana (`image-generator`) by default; if quota hits `HTTP 429`, automatically switch to local **ComfyUI** (`D:\ComfyUI\ComfyUI_windows_portable`, `127.0.0.1:8188`) per [`Gemini 2D artist workflow v1`](../Gemini%202D%20artist%20workflow%20v1/SKILL.md).

---

## 3. Non-Negotiable Technical & QA Checklist (Every Strip)

- [ ] **Exact locked palette** (e.g., `15`-color DB32/custom ramp per variant; `0px` off-palette leaks; `0px` `#99E550`).
- [ ] **Strict binary `{0, 255}` alpha**, `0` semi-transparent fringes, `0` enclosed `1px` pinholes, `0` stray orphan specks (`<= 2px`).
- [ ] **`100%` exterior outline seal** (`#181425` solid parts; `#4D4A5E` or element hot-ink on detached VFX/wisps).
- [ ] **Border margins:** `>= 4px` on static `Base`, `>= 2px` on all animation frames.
- [ ] **Air-gap discipline:** `>= 2.00px` clear transparent gap between weapon blade edge and detached crescents / rings / wisps.
- [ ] **HyperFrames Studio live review** (`integer 2× / 3×` viewports, **both** `#1F2430` dark slate **and** `2×` `Map_Test.png` grass, exact frame timings, active card/pill synced 1:1 to demo stage, live launch-seam or spiral arena, `hyperframes check` `0` errors + WCAG AA pass).
- [ ] **Dual Approval Gates:** Carbon Gate 1A (`Base`) + User Gate 1B → Carbon Gate 2B (`All Strips`) + User Gate 2.4 → **ONLY THEN** copy/slice into `Assets/`.
- [ ] **Post-Approval Unity Import:** Single-task `flash` copy with byte-size & SHA-256 verification; Unity `6000.3.8f1` `.meta` (or Unity CLI `SpriteDataProviderFactories`) with `PPU 32`, `Point`, `Uncompressed` Default + Android, pivot `(0.5, 0.5)`, **zero GUID collisions** across `Assets/FTF/Art/2D Models/Weapons/<Weapon>/`.
- [ ] **Figma Showcase (`zqXAo3yvHEchUQJOrz64Qh`, page `73:2` `FTF Weapons`):** Dedicated Section per variant, `1600px`-wide dark (`#181425`) boards, `160px` horizontal gap, clear `fills = []` on all `figma.createAutoLayout()` wrapper frames, high-res uploaded sheets (`scaleMode: "FIT"`), visually verified via screenshot.
- [ ] **Obsidian Tracker:** Update `D:\Milestones\January Milestones\Fruited to Fight Priorities.md` with `.meta` GUIDs, SHA-256 hashes, Figma board URLs, and Unity integration todos.

---

## 4. Unity Post-Art Integration Checklist *(Only After Art Approved)*

- [ ] Query **Graphify** first (`<Weapon>Spawner`, `WeaponAffliction`, `UpgradeAfflictionController`, `Events_Upgrades`).
- [ ] Create `AnimationClips` & wire `AnimatorController` (`<Weapon>Spawner.controller`, `<Weapon>.controller`, `SpecialProjectile.controller`, `UnscaledTime` `Transform` controller) preserving `AttackSpeed` Smart Speed Scaling & `F3*` launch event (`0.25s`).
- [ ] Build modular nested FX child prefabs (`<Variant>FX`: `PS_*` + `Trail_*`) and `<Variant>SpecialProjectile.prefab` in the domain **Addressables** group (`<Weapon>` / `Weapons`, never `Default Local Group`).
- [ ] Add `<Weapon>_<Variant>TransformConfig.asset` (`WeaponTransformConfig` SO) if Transform showcase exists.
- [ ] Verify `consoleErrors: 0`, `compilationFailed: false`, run **Gemini Carbon (`Gemini Carbon (High)`)** Code Review on all C# edits, and run `python -m graphify update .`.

---

## 5. Current Master Status Matrix — `Tomahawk` Family

| Variant | Base | Idle (`8f`) | Attack (`8f`) | **Projectile (`8f`)** | Special (`5` PNGs) | Transform (`20f` + Ring) | UI Icon |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **`Tomahawk_v3`** *(Base)* | Done | Done *(legacy)* | Done | Done | Done | N/A *(source)* | Done |
| **`FireHawk_v1`** *(Fire)* | Done | Done | Done | Done | Done | Done *(`1920×1080`, wired in Unity + DevConsole)* | Legacy |
| **`ThunderHawk_v1`** *(Lightning)* | Done | Done | Done | Done | Done | Done *(`1920×1080`, wired in Unity + DevConsole)* | Pending |
| **`DeathHawk_v3`** *(Non-Elemental)* | Done | Done | Done | Done | Done *(Hollow Reliquary)* | Done *(`1920×1080`, wired in Unity + DevConsole)* | Pending |

*(Always update this table when completing any tier or adding a new weapon family such as Spear, Staff, or Sword!)*
