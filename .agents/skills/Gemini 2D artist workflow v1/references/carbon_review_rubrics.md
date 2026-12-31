# Gemini Carbon Review Rubrics — Fruited To Fight (`Gemini 2D artist workflow v1`)

Local **Fruited To Fight** pass/fail rubrics for both mandatory **Gemini Carbon (`Gemini Carbon (High)` / `pro`)** validation gates, aligned with [`ftf-2d-pixel-art`](../../ftf-2d-pixel-art/SKILL.md). Every reviewer subagent MUST have a single task, inspect PNGs at high resolution (`MediaResolution: "high"`), return strictly **`APPROVE`** or **`CHANGES REQUIRED`**, and categorize findings as **Critical**, **Warning**, or **Minor** with exact pixel/frame coordinates and fix routes.

---

## 1. Gate 1A — Static 2D Pixel Art Reviewer Rubric (FTF Defaults)

**Inputs Required:**
- Snapped sprite's `6×` checkerboard preview (`<preview.png>`) produced by `snap_pixel_art.py`.
- Relevant FTF visual anchor (`Corndalf_0`, `EurangoTheMango_idle_0`, original `Enemy_RotApple`, or contact sheet under `../../ftf-2d-pixel-art/references/`).
- Target canvas (`WxH`, `PPU 32`), facing direction, and palette cap.

**Grading Pillars (ALL must pass for `APPROVE`):**

| Pillar | FTF Pass Criteria | Common Rejections |
| :--- | :--- | :--- |
| **1. Integer Pixel Grid & Outlines** | True `PPU 32` uniform pixel grid (`0` stretched `1px`/`2px` mixels), crisp unbroken `1px` **`#181425`** outline *(UI wood/parchment uses `#30190C`; legacy enemies & `Corndalf` outer silhouette use `#000000`)*, zero blurry/anti-aliased borders. | Blurry downscaled lines, doubled `2–3px` outer ink blobs, gaps in outline, mixels. |
| **2. Palette & Cel-Shading Discipline** | Flat 2–3 tone cel clusters rooted in **DB32 / original-apple** ramps. Heroes: fresh, high-value saturated hues (`7–28` RGB, `48` max for Corndalf-tier). Enemies: muted/bruised burgundy, olive, and oxidized tan (`<= 15–16` RGB target). | Glossy AI pink/white skin blotches outside intended pink accents (e.g., worm), neon laser eyes replacing muted dead-olive enemy eyes, smooth gradients, noisy dithers, stray `#FFFFFF` pixels. |
| **3. Binary Alpha & Hygiene** | Strict `{0, 255}` alpha (`0` semi-transparent fringes unless additive glow VFX); `0` floating `1–4px` orphan pixels or chroma halos. | Semi-transparent border fringes, leftover `#FF00FF`/cyan edge pixels, detached specks, internal pinholes. |
| **4. Silhouette, Proportions & Grounding** | Distinct readable silhouette vs. `Map_Test.png` grass; accurate default facing (`m_FlipX = 1` for enemy left-facing); feet planted flush on target baseline (`y = BASE_Y`, typically `4px` bottom margin). | Uneven/floating feet, cropped borders, lost FTF landmarks (floating hero orbs, enemy bites/moss). |

### FTF Weapon-Specific Gate 1A Checks (`weapon_style_canon.md`)
When reviewing **weapons or elemental weapon evolutions**, also verify ALL of the following:
- **Handcrafted flat cel simplicity ("anti-AI" gate):** Bold 2–3 tone flat stone/wood planes — **reject** scattered `1px` crack dots, isolated corner-only basalt specks, or mottled bark polka-dots (`Tomahawk v2` anti-example).
- **Rich true-green vines & purple base gem:** Base weapons use deeper orchard/emerald greens (`#6ABE30 / #54A524 / #37946E / #265C42`, **`0px` yellow-lime `#99E550`**) and a crisp **purple amethyst central binding gem** (`#C78BFF / #8844B8 / #4B216E` + `1px` `#FFFFFF` glint inside a `1px` `#181425` bezel).
- **100% outline seal (including split Fire outlines):** Base weapons seal `100%` of perimeter pixels in `#181425`. Fire evolutions use `#181425` on wood handle/cool undersides/binding border (`0` unsealed `#45241C` vine-shadow perimeter pixels) and `#82211D / #B63C35` on hot molten cutting edges, tips, ember sprouts, and floating sparks.
- **Intentional floating ember sparks & `1:1` silhouette parity:** Multi-pixel `#82211D`-outlined diamond ember sparks above Fire weapon blades are intentional (not stray orphans). Elemental variants MUST preserve exact `1:1` Base body pixel silhouette parity (`+2,+2` offset, no flared fishtail deformations).

### Hybrid Fix Routing Table (Gate 1A)

| Finding Type | Fix Route |
| :--- | :--- |
| `1–2px` hygiene defect: unsealed `#181425` pixel, stray semi-alpha pixel, pinhole, `1px` baseline misalignment, stray off-palette speck, removing a tiny chroma pixel. | **Surgical Python cleanup** — do NOT burn a full regeneration. |
| Pose, anatomy, silhouette, perspective, facial expression, missing landmark, AI glossy shading, or broken pixel grid. | **Targeted Nano Banana (`image-generator`) regeneration → `snap_pixel_art.py`** anchored to FTF reference sprite(s). |

---

## 2. Gate 2B — Senior 2D Animation Artist Reviewer Rubric (FTF Defaults)

**Inputs Required:**
- Exact **per-frame snapshots captured directly from HyperFrames Studio** (`hyperframes snapshot --at <exact_frame_timestamps> --no-end`).
- Horizontal **contact sheet** showing all frames on the shared gold baseline + locked palette strip.
- Approved **Base sprite** (`F0` reference).
- Stated loop timings (per-frame durations in seconds) and canvas/baseline (`y = BASE_Y`).

**Grading Pillars (ALL must pass for `APPROVE`):**

| Animation Type | FTF Pass Criteria | Common Rejections |
| :--- | :--- | :--- |
| **Run / Walk Cycles** | • **Consistent limb volume/thickness** across ALL frames (`F0` vs `F1..Fn` — zero leg-thickness pop!).<br>• **Full-height anatomical far-leg depth seam** (e.g., `#45241C`/`#663931` far leg vs `#8F563B`/`#663931` near leg on Eurango; `#3F0912` vs `#863224`/`#6D1A1E` on RotApple — hip-to-boot along the exact trouser seam matching whichever leg is anatomically far on that frame, never a horizontal mid-thigh cut).<br>• **Single-arm contrapposto occlusion** on 3/4 side-view runs (hide/occlude the far arm behind the sealed `1px` `#181425` torso contour on frames where the far leg drives/plants forward, e.g., `F2–F5` of an 8f run, so ONLY the single near leading arm swings forward).<br>• **True passing poses** (one planted support leg + one lifted/tucked swing foot — never parallel standing legs).<br>• **Symmetric 2-beat vertical bounce & body-height lock** (e.g., Eurango `64×64`: `Contact F0/F4: top_y=4, bot_y=59` → `Down F1/F5: 5, 59` → `Passing F2/F6: 4, 59` → `Airborne F3/F7: 3, 57`, `height = 55–56px`).<br>• **Reactive secondary motion** (stem/leaf/cape/hair delayed by 1 frame). | `F0` uses thinner curved legs than `F1–F5`; identical fill on both legs; horizontal mid-thigh shadow cut; **"double T-rex paws"** / ipsilateral parallel arms protruding forward on `F2–F5`; flat rail or asymmetric inverted bounce; wide-stride frames shrunk by `2–3px`; passing frames look like standing still. |
| **Idle Cycles** | • Subtle organic breathing, weight shift, blink, or accessory sway (e.g., worm wiggle).<br>• **`Base == Idle F0 == Attack F0`** exact pixel-for-pixel parity *(for character/enemy sprites with Idle and Attack loops)*.<br>• Feet locked solidly on `y = BASE_Y` (`0` foot slide/jitter).<br>• Smooth loop seam (`F_last → F0`). | Apple dome/crown shear from sloppy slicing; floating waist/hip gap; unsealed seam tears. |
| **Attack / Slam / Action Cycles** | • Clear arc: **anticipation → apex coil → distinct high-contrast impact (`F3`) → recoil → recovery**.<br>• Flush ground contact on slam impact (e.g., fists flush on `y = BASE_Y` with `>= 2px` gap from outer toes).<br>• Consistent textured material rendering on articulated limbs (bark grain/thorns matching `F0`).<br>• Crisp **`1px` `#181425`-outlined dust/impact VFX** strictly in empty space (`>= 2px` from canvas edges, zero outline overlap). | Rectangular shoulder guillotine scars; amputated red overhangs; hollow ghost-worm outlines when parts hide; occluded dust puffs or unoutlined squares; blunt shoulder caps stamped over maw/burrow; identical boxy slam fists. |
| **Floating Weapon Attack Cycles (`Concept 1 × 3` Canon)** | • **`F0 == Base`** exact pixel parity (`+11, +4` inside `64×64`, pommel locked to `y = 57` gold baseline).<br>• **`0px` material bleed** inside the `#181425`-bezeled core gem (e.g., no stone-grey `#C0CBDC` quantized inside purple amethyst on `F1`).<br>• **`F3*` snap-throw shockwave** has a clean `2px` air gap from the blade cutting edge + **unobstructed projectile launch clearance** on `Map_Test.png` grass context stage (projectile spawns ahead of crescent front, never occluding `F3*`/`F4`).<br>• **`F4` dissolve crescent** remains unpinched (`1px` colored core tapering inside unbroken `1px` `#181425` border).<br>• **`F5` gem heart & vines** use strict locked palette (`0px` `#99E550`), `F6` restores exact `F0` silhouette parity, and **`F7`** displays a readable `+2px` (`-2y`, `8px` at `4×`) elastic overshoot above the aligned gold baseline. | Grey/wood color bleed inside core gem bezel; projectile spawning on top of `F3*`/`F4` on the grass review stage; misaligned floating `.baseline-gold` CSS; rotation staircase warts/split top-stub ink; pinched `#181425` crescent tip choke. |
| **Elemental Floating Weapon Idle & Escalated Attack (`Fire Hawk v1` Canon)** | • **`46×60 → 64×64` alignment:** Static anchor placed at `(+9, +2)` so `767px` weapon body sits flush on `y = 57` with `Idle F0 == Attack F0` exact `0px` parity (zero-pop `Idle → Attack` combo handoff).<br>• **Active Idle (`8f`, `0.64s`):** Rock-steady `767/767` body mask (zero handle wobble), organic flickering crest/tip elemental tongues, rising outlined sparks, internal seam heat/energy pulse (`F3–F5`), calm low-energy inhale (`F6–F7`), zero duplicate adjacent frames.<br>• **Escalated Attack (`8f`, `0.56s`, `F3*` @ `0.25s`):** **`>= 2×` bright elemental VFX pixel count on `F3*` vs Idle avg** (`Fire Hawk v1`: `2.54×`), thick multi-layered crescent with trailing licks & **`>= 2px` clean air gap** from blade edge (`3px` ideal), unpinched `F4` crescent wisp + split-outlined debris, blazing `F5` crystal heart + coiled vines (`0px` `#99E550`), `F6` white-hot reform sheen, and `F7` `-2y` (`bot_y = 55`) overshoot lift.<br>• **Strict Split-Outline Discipline:** `100%` of exterior perimeter pixels strictly in `{#181425}` (structural wood/cool stone/gem bezel) or the element's hot-ink set (e.g., `{#82211D, #B63C35}` on Fire; `0px` `#45241C` outer leaks). | Weak attack fire escalation (`< 2×` over Idle); wobbling Idle wooden handle; `#181425` overwriting hot flame/molten edges (via missing `--no-seal` on `snap_chain_link.py`); `#45241C` vine-shadow leaks on exterior perimeter; fused crescent/blade (`< 2px` air gap); `Idle F0 != Attack F0` pop; off-palette JPEG edge fringes. |
| **Elemental Weapon Transformation & Decoupled Shockwave Showcase (`20 × 96×96` + `6 × 96×96`)** | • **Exact Endpoint & Body Parity:** `F0 == Base` (`42×56` at `(+27,+21)`) and `F19 == Elemental Idle` (`46×60` at `(+25,+19)`), exact `767px` body recoil lock (`F14–F19: bot_y = 74, 73, 71, 71, 72, 73`, pommel `y = 73`).<br>• **Decoupled Shockwave Separation:** **Zero** duplicate baked shockwave ring inside `F15*`/`F16`; separate `S0–S5` hollow ring expands monotonically (`1.05× → 2.45×` @ `F15* = 1.30s`) with crisp interior clearing.<br>• **Star-Wisp & Gem-Axis Craft:** `F5–F7` wisps read as crisp **4-point stars** (not chunky round fireballs) orbiting a centered cracked gem (`cx = 48`) after the `F4` zero-G hover beat.<br>• **Universal 2-Color Impact Frames (`F10*–F11*`):** Strictly `{#181425, #FFFFFF}` (`0` stray hues) with `100%` exterior `1px` `#181425` dilation seal; pops cleanly over `#181425 → #3D354F` flash backdrop.<br>• **Strict Per-Act Palette Ceilings:** `F0–F4 ≤ Base 15`, `F5–F8 ≤ Union 25`, `F10*–F11* ≤ BW 2`, `F9 & F12–F19 ≤ Element 15`, `S0–S5 ≤ Shock 8` (`0` semi-alpha, `0` pinholes, `0px` `#99E550`). | Baked ring colliding with decoupled `S0–S5` double-ring artifact; non-monotonic ring radius or opaque center; chunky fireball wisps; drifting gem center axis; unsealed white edge pixels on `F10*–F11*`; missing `F4` hover beat; palette leaks across acts. |
| **Frame-to-Frame Chain Continuity & Face/Hand Identity** | • **Anti-clone progression (translation-invariant check)** — every adjacent pair `F(n-1) → F(n)` (and `F_last → F0` wrap) shows real progressive upper-body motion (`min_shifted_alpha_diff >= 15px` across `dx, dy in -3..3` on Run/Attack cycles, zero frozen shifted cutouts).<br>• **Exact limb & arm ownership continuity** across every adjacent pair `F(n-1) → F(n)` (same weapon-arm winds up in `F1–F2` and strikes in `F3` matching Unity's `_rightHandSpawner`; run arms alternate smoothly with contrapposto).<br>• **Locked `Base` face, eye style & chin-to-collar notch** matching `Base`'s archetype (cute chibi heroes: `2×2` sparkling eyes with `1px` `#FFFFFF` catchlight, rosy `#E88B84` cheeks, and crisp `1px` `#181425` chin-to-collar notch; mage heroes: glowing eyes; rotted enemies: hollowed/dead-olive eyes — zero unprompted eye drift or missing pupils).<br>• **Locked `Base` hand/limb proportions** matching `Base` (compact rounded chibi fists, floating orb/diamond hands, or bark claws — zero splayed mutated fingers, amputated sleeve stumps, or stray `#FFA65C` hair-highlight pixels inside peach fists).<br>• **Smooth loop seam** (`F_last → F0`). | Rigid `(dx, dy)` shifted upper-body clones freezing arms/cape for `160–240ms`; winding up one arm on `F2` then suddenly striking with the opposite arm on `F3`; splayed fingers diverging from `Base`'s hand style; missing `1px` eye catchlights or lost chin-to-collar notch; stray `#FFA65C` inside fists; narrow slit eyes drifting from `Base`; jarring head/cape pop on `F_last → F0`. |
| **Technical Hygiene (All Cycles)** | • Binary `{0, 255}` alpha across all frames.<br>• **Strict `Base`-subset palette lock** (`0` off-master colors outside `Base`, e.g., `21` DB32 on Eurango — never introduce extra `#3E241C`) and **zero 1–2 frame hair/cape color flashes** (`hair#FFA65C >= 85px`, no `#FCC938` outer-cape flash).<br>• `0` unintended orphan islands, `0` pinholes, `100%` `#181425` outline seal.<br>• Crisp nearest-neighbor playback readable on **both** `#1F2430` dark slate AND `Map_Test.png` orchard grass (`2×` strip). | Extra off-master shadow hexes added during cleanup; 1–2 frame hair or outer-cape hue flashes; color drift, un-inked `y = BASE_Y` pixels, clipped edge pixels, poor contrast against green grass. |

### Hybrid Fix Routing Table (Gate 2B)

| Finding Type | Fix Route |
| :--- | :--- |
| `1–2px` hygiene defect: un-inked baseline pixel, tiny `1–2px` seam crack, `1px` orphan speck, `1–2px` dust offset, tiny outline gap. | **Surgical Python cleanup** on the specific frame → rebuild strip → update HyperFrames → re-snapshot & re-review with Carbon. |
| Broken pose, stiff/unclear run stride, arm-swap discontinuity, leg-thickness pop, mutated/splayed hands, eye/face drift, smooth/untextured articulated arm, weak attack impact silhouette, wrong anatomy, unreadable motion. | **Regenerate ONLY the specific flagged frame(s)** via **Nano Banana (`image-generator`)** using the **Dual-Anchor Chain Rule** (reference **`F(k-1)`** — plus **`F(k+1)`** for interior in-betweens, or **`F1` + `F_last`** when fixing a non-`Base` `F0` — as Primary Motion Anchor **AND** `Base` as Secondary Identity Guardrail on `#FF00FF` chroma BG; **never `Base` alone**) → **`snap_chain_link.py --base-palette <asset>_Base.png`** *(wrapping `snap_pixel_art.py`)* → rebuild strip → update HyperFrames → re-snapshot & re-review with Carbon. |

---

## 3. Required Carbon Verdict Format

```markdown
## <Asset Name> — <Gate 1A Static | Gate 2B Animation> Review

**Verdict:** `APPROVE` | `CHANGES REQUIRED`

### Pillar Scorecard
- <Pillar 1>: PASS / FAIL — concise note
- <Pillar 2>: PASS / FAIL — concise note
- ...

### Findings (omit if APPROVE with zero issues)
1. **[Critical | Warning | Minor]** `<Frame / Region (x, y)>` — Exact defect. **Fix route:** `[Nano Banana + Pixel Snapper | Surgical Python]` — Actionable instruction.
```
