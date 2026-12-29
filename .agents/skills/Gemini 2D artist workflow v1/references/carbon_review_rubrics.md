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
