---
name: Gemini 2D artist workflow v1
description: >-
  Fruited To Fight's official 2D pixel-art & animation workflow: Nano Banana
  (image-generator) generation -> local spritefusion-pixel-snapper snapping ->
  dual validation (Gemini Carbon pixel audit + user design sign-off) ->
  HyperFrames Studio live playback review with Senior 2D Artist Carbon approval
  loop -> final user sign-off -> Unity Assets/FTF/Art/ import. Use whenever
  creating, redesigning, animating, reviewing, or importing 2D sprites for
  Fruited To Fight.
---

# Gemini 2D Artist Workflow v1 — Fruited To Fight (Local Unity Binding)

Project-specific workspace override of the global `Gemini 2D artist workflow v1` skill, pre-bound to **Fruited To Fight's** canonical art rules, terrain tiles, optional Figma showcase file, and Unity `Assets/FTF/Art/` import pipeline.

> **Style & Integration Canon:** Always pair this workflow with [`ftf-2d-pixel-art`](../ftf-2d-pixel-art/SKILL.md) for the co-canonical hero archetypes (**Cute Chibi Humanoid-Fruit Hero `Eurango v4.2`** `64×64` + **Detailed Fruit-Mage Hero `Corndalf`** `64×96`), `PPU 32` grid, DB32 / original-apple palettes, `#181425` ink outlines, sorting orders (`-1 / 0 / 1 / 20 / 30 / 31`), `m_FlipX = 1` enemy mirroring, and `CharacterConfig.IsFacingLeftByDefault` XOR rules.

---

## 0. Non-Negotiable Rules & Pre-Flight

- **Antigravity-Only / Zero Hidden Fees:** 100% of reasoning, prompting, snapping, scripting, HyperFrames authoring, and reviews stay inside Antigravity. Never use HyperFrames Studio's in-app AI chat, cloud/paid commands (`cloud render`, `lambda render`, `cloudrun render`, `publish`, `auth`, cloud `tts`/`transcribe`/`remove-background`, `feedback`/`--file-issue`), `--on-device`, paid third-party media APIs, or external LLM CLIs.
- **Strict Unity `Assets/` Quarantine:** Keep ALL WIP sprites, snapped previews, Python helpers, contact sheets, and HyperFrames review projects inside the conversation's **`scratch/`** directory (`<appDataDir>\brain\<conversation-id>\scratch\`). *(Overrides `ftf-2d-pixel-art` Step 5 during WIP.)* **Never write to `d:\UnityProjects\Fruited_To_Fight\Assets\`** until the user explicitly gives final **`Approved`** sign-off in Step 2.4.
- **Hybrid Fix Rule:** Use **Nano Banana (`image-generator`) + Pixel Snapper (`../ftf-2d-pixel-art/scripts/snap_pixel_art.py`)** for all base art, new assets, and major pose/keyframe regenerations. Surgical Python cleanup is permitted **strictly for `1–2px` hygiene fixes** (outline seals, stray semi-alpha pixels, pinholes, baseline locks, tiny orphan specks).
- **Sequential Dual-Anchor Frame-Chain Rule (`Base → F0 → F1 → F2 → ... → F_last`):** **NEVER** generate animation frames `F1..Fn` in parallel or anchored solely to `Base`. Generate every frame **strictly 1-at-a-time**, snap via `snap_pixel_art.py`, clean `1–2px` hygiene, export `<anim>_f{n}_clean_8x.png` *(an `8×` `Image.NEAREST` upscale on clean transparent or flat `#FF00FF` BG — **never** the `6×` checkerboard preview)*, and visually verify continuity against `F(n-1)` **before** generating `F(n+1)`. Every Dual-Anchor call (`n >= 2` for `Base`-anchored cycles like `Idle`/`Attack`, and `n >= 1` for cycles with a distinct `F0` pose like `Run`/`Walk`) MUST reference **two images**: (1) **Primary Motion Anchor** (`<anim>_f{n-1}_clean_8x.png`) governing limb trajectory, striking/swinging arm ownership, hand pose, foot stance, torso lean, cape momentum, and secondary lag; and (2) **Secondary Identity Guardrail** (`<asset>_Base_8x.png`) locking `Base`'s face/eye style, hand proportions, silhouette landmarks, and DB32 palette so zero drift accumulates. On loop closure (`F_last`), reference **`F(last-1)` (Primary)** + **`F0` (Loop Target & Identity)**.
- **Strict `Base`-Subset Palette Lock:** Always lock chained animation frames to the approved `Base` sprite's exact hex palette (`../ftf-2d-pixel-art/scripts/snap_chain_link.py --base-palette <asset>_Base.png`, e.g., Eurango v4.2's locked `21`-color DB32 set). Never introduce extra off-master shadow or highlight colors during animation cleanup.
- **Anti-Clone Prompting Rule:** **NEVER** prompt Nano Banana to *"keep the upper body 100% identical to `F(n-1)`"* — that produces rigid `(dx, dy)` shifted upper-body cutouts (`0px` alpha diff) that freeze limbs and capes across adjacent frames. Always describe progressive arm swing, torso lean, cape momentum, and secondary lag on every frame.
- **HTTP 503 Outage Rule:** If Nano Banana (`image-generator`) returns a transient `HTTP 503 UNAVAILABLE` capacity error, pause and inform the user by default (asking whether to retry later or permit a temporary fallback). When the user has authorized autonomous retries for a chain, use polite **`25–30s` `schedule`-tool cooldown timers** *(never shell `sleep`, solo 1-at-a-time calls only, cap `3–4` retries per frame)* and pivot to non-image work (strip packing, validator checks, HyperFrames/Figma prep) while capacity recovers.
- **HTTP 429 Quota Exhaustion → Local ComfyUI Fallback Rule:** If Nano Banana (`image-generator`) returns `HTTP 429 ResourceExhausted` (quota/credits depleted), **stop calling `image-generator` immediately** (never spam retries), report the reset timer plus completed vs. remaining frames, and **pivot automatically to the user's local ComfyUI installation** (`D:\ComfyUI\ComfyUI_windows_portable`, `http://127.0.0.1:8188`, **100% local GPU / zero external tokens / zero cloud fees**).
  - If port `8188` is down, start a local daemon replicating `run_nvidia_gpu_4gb.bat` env vars (`HF_HOME`, `TORCH_HOME`, `XDG_CACHE_HOME`, `PIP_CACHE_DIR`, `TEMP`, `TMP` under `D:\ComfyUI\cache\...`) with `.\python_embeded\python.exe -s ComfyUI\main.py --windows-standalone-build --lowvram --listen 127.0.0.1 --port 8188`.
  - Use the verified SD 1.5 pixel-art stack (`DreamShaper_8_pruned.safetensors` + `PixelArtRedmond15V-PixelArt-PIXARFK.safetensors` @ `0.75–0.80` + `ComfyUI_IPAdapter_plus` [`IPAdapterAdvanced` + `ip-adapter-plus_sd15.safetensors` + `CLIP-ViT-H-14-laion2B-s32B-b79K.safetensors`] + `ControlNetApplyAdvanced` [`control_v11p_sd15_scribble_fp16` / `lineart_fp16`], `512×512`, `dpmpp_2m` `karras`, `16–18` steps, `cfg 6.5`, flat `#FF00FF` magenta BG) piped through `spritefusion-pixel-snapper.exe` + strict palette lock.
  - Pair ComfyUI with deterministic Python/Pillow strictly for pixel-exact endpoint locks (`F00`/`F19` `IoU 1.0`), recoil baselines, cut-from-anchor shards, and `1–2px` hygiene — still gated by pre-Carbon validator + HyperFrames Studio + Carbon Gate 1A/2B `APPROVE` + User Gate 1B/2.4 sign-off.
- **Border-Seeded Magenta BG Rule:** Never use global RGB-distance `#FF00FF` removal on sprites with purple/amethyst gems or pink glows — it eats interior gem pixels. Always use border-seeded 4-connected flood-fill (`snap_transform_frame.py`); pass `--hollow-magenta` **strictly** for closed hollow rings/auras containing zero purple hues.
- **Single-Task Subagent Map:**
  - Generation: `image-generator` (Nano Banana) — 1 static sprite or 1 single animation frame per call (never multi-frame batches).
  - Gate 1A Static Review & Gate 2B Senior 2D Artist Review: `research` subagent on **`Gemini Carbon (High)`** (`pro` tier). Kill cleanly after reading each verdict.
  - File Transfer / Unity Import Copy: `self` subagent on **`flash`** (1 task: copy files + verify exact byte-size and SHA-256 parity).

---

## 1. Phase 1 — Static 2D Pixel Art Creation

### Step 1.1 — Generate via Nano Banana (`image-generator`)
1. Pick the matching FTF anchor from [`characters.png`](../ftf-2d-pixel-art/references/contact_sheets/characters.png) (or user-provided concept / original `Enemy_RotApple`).
2. Invoke `image-generator` with explicit constraints:
   - Fruit species, silhouette, proportions, pose, and default facing (`Facing Right` for enemies mirroring via `m_FlipX = 1`; match `CharacterConfig` for heroes).
   - Crisp uniform `1px` **`#181425`** dark-plum-black outline *(note: wood/parchment UI panels use `#30190C` espresso ink; legacy enemies & `Corndalf` outer silhouette use `#000000`)*.
   - Flat 2–3 tone top-left cel shading matching DB32 / original-apple tones; **zero gradients, zero airbrushing, zero glossy pink/white skin highlights, zero mixels**.
   - **100% flat solid `#FF00FF` bright magenta background** (zero drop shadow, zero vignette, zero border, zero text/sparkles).

### Step 1.2 — Snap via Local Pixel Snapper (`<REPO_ROOT>\.agents\skills\ftf-2d-pixel-art\scripts\snap_pixel_art.py`)
```powershell
python "<REPO_ROOT>\.agents\skills\ftf-2d-pixel-art\scripts\snap_pixel_art.py" `
  "<generated_image>" `
  "<scratch>\<asset_name>_base.png" `
  --colors 16 `
  --canvas <WxH> `
  --anchor bottom `
  --margin 4 `
  --post-remove-bg `
  --preview "<scratch>\<asset_name>_preview_6x.png"
```

- Typical FTF canvases (`PPU 32`): Heroes `64×64` or `64×80`, Grunts `48×48`, Bosses `80×80`–`96×96`, Weapons `32×32`–`48×48`.
- Pass `--palette-preset ftf-db32` (`51`-color superset ramp) **or** a custom `--palette "<hex>"` list (mutually exclusive — passing both exits `2`; `--colors` is ignored when either is set); check `6×` preview to avoid uneven `1px`/`2px` mixels (prefer `--pixel-size <N>` over `--fit-scale` when needed).
- Apply **Hybrid surgical Python cleanup** strictly for `1–2px` hygiene (binary `{0, 255}` alpha, unbroken `1px` `#181425` outline, stray chroma/pink gloss removal, baseline row lock `y = BASE_Y`, `0` orphans).

### Step 1.3 — 2-Gate Validation Review
1. **Gate 1A — Gemini Carbon Static 2D Pixel Audit (`Gemini Carbon (High)`):**
   - Pass `<asset_name>_preview_6x.png` + FTF anchor(s) + canvas/palette specs to a single-task `research` subagent using [`references/carbon_review_rubrics.md`](./references/carbon_review_rubrics.md) § 1.
   - If **`CHANGES REQUIRED`**: route `1–2px` hygiene items to surgical Python and anatomy/silhouette/rendering defects to **targeted Nano Banana → Pixel Snapper regeneration** (cap: **4 automated loops** before escalating without bypassing Carbon `APPROVE`; pause on `HTTP 503`).
   - Do **NOT** proceed until Carbon returns **`APPROVE`**.
2. **Gate 1B — User Design Approval:**
   - Present the Carbon-approved static sprite preview to the user (optionally syncing a showcase card to Figma `zqXAo3yvHEchUQJOrz64Qh` via `figma-dev-mode-mcp-server`, page `0:1` `Characters` — never `figma_figma`) and **STOP for explicit user approval** before starting animations.

---

## 2. Phase 2 — 2D Pixel Animation & Live HyperFrames Studio Review

### Step 2.1 — Build Animation Frames (Sequential Dual-Anchor Chain) & Stage in HyperFrames Studio
1. **Build frames (`Base → F0 → F1 → F2 → ... → F_last`, strictly 1-at-a-time):**
   - **Cycles starting from `Base` (`Idle`, `Attack`):** Lock `F0` to `<asset>_Base_8x.png`; generate `F1` anchored to `<asset>_Base_8x.png`, then Dual-Anchor every frame `F(n)` for `n >= 2`.
   - **Cycles with a distinct `F0` pose (`Run / Walk`, etc.):** Generate `F0` from `<asset>_Base_8x.png` first (`Base → F0`, export `<anim>_f0_clean_8x.png`), then Dual-Anchor every frame `F(n)` for **`n >= 1`**.
   - **Dual-Anchor Inputs** *(always `8×` `Image.NEAREST` clean transparent/flat-BG PNGs, never checkerboard previews)*: (1) **Primary Motion Anchor:** `<anim>_f{n-1}_clean_8x.png` + (2) **Secondary Identity Guardrail:** `<asset>_Base_8x.png` (or **`F(last-1)` + `F0`** on loop closure). **Never** generate animation frames in parallel or from `Base` alone.
   - Snap each frame via **`../ftf-2d-pixel-art/scripts/snap_chain_link.py --base-palette <asset>_Base.png --canvas <WxH> --ground-y <BASE_Y>`** *(runs `snap_pixel_art.py`, applies safe `1–2px` hygiene: binary `{0,255}` alpha, orphan removal, pinhole fill, `1px` `#181425` exterior ink seal, ground lock, and exports clean transparent `<anim>_f{n}_clean_8x.png`)*.
   - **Per-Link Quantization Restoration Gate *(mandatory BEFORE chaining `F(n+1)`)*:** Inspect every snapped link pixel-by-pixel and restore `1px` details quantized away by snapping:
     - Restore `1px` `#FFFFFF` eye catchlights, rosy `#E88B84` cheeks, and mouth corners if quantized into skin/hair (`#FAD0B2`/`#E8AA84`/`#FFA65C`).
     - Strip stray `#FFA65C` hair-highlight pixels bleeding into fists (`→ #E8AA84`), chin/collar seams, or cape edges.
     - Lock outer-cape gold ramps (zero single-frame `#FCC938` flash on `#FEAE34` edges) and confirm primary hair/body fill counts stay consistent (e.g., `hair#FFA65C >= 85px` on Eurango).
     - Preserve a crisp `1px` `#181425` chin-to-collar border notch separating jaw from cowl/scarf.
     - Check body height (`max_y - min_y + 1`) immediately: if `--margin 4` shrank a wide-stride frame (e.g., `56px → 53px`), re-snap with `--margin 3` (or apply a clean `1px` belt-seam lift/squash).
   - **3/4 Side-View Run Anatomy Rules:**
     - **Single-Arm Contrapposto Occlusion:** On frames where the far leg drives/plants forward (`F2–F5` of an 8-frame run), explicitly prompt Nano Banana to **hide/occlude the far arm behind the sealed `1px` `#181425` torso/vest contour** so ONLY the single near leading arm swings forward across the chest (eliminates *"double T-rex paws"* / ipsilateral pacing). Re-open both arms cleanly on `F6 → F7 → F0 → F1`.
     - **Symmetric 2-Beat Vertical Bounce:** Enforce symmetric `top_y` / eye-level arcs on both halves (Eurango `64×64`: `Contact F0/F4: top_y=4, bot_y=59` → `Down/Push F1/F5: top_y=5, bot_y=59` → `Passing F2/F6: top_y=4, bot_y=59` → `Airborne Drive F3/F7: top_y=3, bot_y=57`, `height = 55–56px`).
     - **Full-Height Anatomical Far-Leg Shadow:** Shade the far leg darker (`#45241C`/`#663931`) than the near leg (`#8F563B`/`#663931`) **full-height along the exact trouser seam (`y=42..59`)** matching whichever leg is anatomically far on that frame — never cut horizontally across mid-thigh.
   - **Mandatory Pre-Carbon Quantitative QA Gate (`validate_anim_strip.py`):** Pack uniform horizontal strips (`SpriteMode: Multiple`) and run `../ftf-2d-pixel-art/scripts/validate_anim_strip.py` **before** HyperFrames staging or Carbon review (`exit 0` required):
     - `Base == Idle F0 == Attack F0` exact pixel parity (`--check-f0-parity` for `Base`-anchored cycles).
     - Strict `Base`-subset palette lock (`--base`), binary `{0, 255}` alpha, `0` orphans/pinholes, `100%` `#181425` outline seal, symmetric bounce/height checks, color-flash guards (`--watch-color`, `--forbid-color-region`).
     - **Translation-invariant upper-body clone check** (`--min-clone-diff 15` across `dx, dy in -3..3` on Run/Attack cycles).
2. **Build & launch the live HyperFrames Studio review project (`scratch/<slug>-anim-review/`):**
   - `1920×1080`, `60 FPS`, thin root `index.html` + `<template>` sub-compositions (`data-track-kind="graphics"`).
   - Stage sprites at **`4×` nearest-neighbor (`image-rendering: pixelated`)** on `#1F2430` dark slate with shared **gold `1:1` baseline** (pixel-exact `margin-bottom` compensating for each sheet's `pad_bottom`), deterministic GSAP `tl.set(img, { x: -idx * fw * scale })` using exact Unity frame durations, stacked live `F0..Fn` pills, and gold border highlight on the designated impact frame (e.g., `F3` on a 6-frame attack).
   - **Default FTF Terrain Contrast Strip (`2×`):** Read-only copy of `Assets/FTF/Art/2D Models/Map/Test/Map_Test.png` cropped to the top-row clean dotted grass tile (`64×32` tiled at `128×64`).
   - **Full-Screen `1920×1080` Weapon Transformation Stage (Canonical Standard):** From now on, **all weapon transformation showcases are authored as unconstrained full-screen `1920×1080` (`60 FPS`) modular multi-layer pixel-art cutscenes** (never boxed inside a single `96×96` frame!). Freely combine the center transform sprite (`96×96` @ `4×`) with bespoke swarming entities, off-screen summons/weapons, full-viewport cleave/impact overlays, flying shards, decoupled shockwaves, and custom reveal banners at locked integer pixel scale (`4×` / `6×` / `8×`), while verifying focal landmarks and reveal title fit cleanly inside the centered `9:16` Portrait safe zone (`x = 657..1263`) for mobile `1080×1920` `UICanvas` readability.
   - **Dual-Panel Game-Feel Simulation Stage (for compact VFX / non-transform clips):** Split `1920×1080` into **Left Panel** (`4×` Frame Audit + gold baseline + `2×` `Map_Test.png` grass strip + live frame pills) and **Right Panel** (live unscaled game-feel simulation: backdrop dim, micro-tremor, vacuum squeeze, dark-slate `#181425 → #3D354F` impact flash + `±7px` jolt, blast shake/punch, decoupled shockwave ring scaling, and reveal banner).
   - Bracket edits with `node $hf history begin/end --who antigravity` (run `catch-up` and `history --since mine --who antigravity` first if revisiting an existing Studio project) and pass **`node $hf check "<project_dir>"`** (`0` errors, `0` failed requests, WCAG AA contrast pass).
   - **Open BOTH immediately so the user can watch while Carbon reviews:**
     - `node $hf open "<project_dir>"` (desktop app). *(To make the project appear directly inside the HyperFrames desktop app's **All projects** list, copy `<project_dir>` to `C:\Users\MY PC\.hyperframes-studio\<slug>\` with `meta.json` (`id`, `name`, `createdAt`) and `package.json` before calling `node $hf open "C:\Users\MY PC\.hyperframes-studio\<slug>"`.)*
     - Check `node $hf preview --list` for port collisions (use `--force-new` or another port if `3002` is occupied), then `node $hf preview --foreground --no-open --port 3002 "<project_dir>"` (`IsDaemon: true`, verify **`HTTP 200`** with **`curl.exe`** — in PowerShell 5.1, bare `curl` aliases `Invoke-WebRequest`), sharing the live `http://127.0.0.1:3002/...` URL.
     - *(Do NOT render `.mp4` unless requested; check `doctor --json` RAM first.)*

### Step 2.2 — Senior 2D Artist Review — Gemini Carbon (`Gemini Carbon (High)`)
1. Capture exact **per-frame snapshots directly from HyperFrames** (`node $hf snapshot --at <exact_frame_timestamps> --no-end --out "<project_dir>\.hyperframes\qc_snaps" "<project_dir>"` — **`--no-end`** prevents appending an extra end-of-timeline PNG) plus a horizontal contact sheet.
2. Invoke a single-task `research` subagent (`Model`: `"Gemini Carbon (High)"` / `pro` tier, `Role: "Senior 2D Animation Artist"`) using [`references/carbon_review_rubrics.md`](./references/carbon_review_rubrics.md) § 2 to audit running, idle, attacking, and VFX frames.

### Step 2.3 — Mandatory Carbon Approval Loop
- If Carbon returns **`CHANGES REQUIRED`**:
  1. Fix each flagged item per the Hybrid Fix Routing Table (regenerate flagged pose/stride/silhouette/arm-swap/face-drift frame(s) via **Nano Banana → `snap_chain_link.py --base-palette <asset>_Base.png`** *(wrapping `snap_pixel_art.py`)* using the **Dual-Anchor Chain Rule** — always referencing **`F(k-1)`** [plus **`F(k+1)`** for interior in-betweens; or **`F1` + `F_last`** when fixing a non-`Base` `F0`] as Primary Motion Anchor **AND** `<asset>_Base_8x.png` as Secondary Identity Guardrail, never `Base` alone; surgical Python strictly for `1–2px` hygiene).
  2. Rebuild the horizontal strip, copy into `scratch/<slug>-anim-review/assets/`, re-run `node $hf check "<project_dir>"`, and capture fresh `node $hf snapshot --at ... --no-end` frames.
  3. Re-invoke **Senior 2D Artist Carbon** until Carbon says **`APPROVE`** (hard cap: **5 automated cycles** before escalating without bypassing Carbon `APPROVE`; pause immediately on `HTTP 503`).
- Kill each reviewer subagent cleanly after reading its verdict.

### Step 2.4 — Final User Review Gate
- Present Carbon's **`APPROVE`** summary, updated contact sheet, live **HyperFrames Studio** link/app, and optional Figma board update (`zqXAo3yvHEchUQJOrz64Qh`, page `0:1`) to the user.
- Wait for explicit **`Approved`** or **`Not Approved`** sign-off. If not approved, loop back to Step 2.3 with the user's notes.

---

## 3. Phase 3 — Post-Approval Unity Import Gate (`Assets/FTF/Art/`)

Triggered **ONLY** after explicit user **`Approved`** sign-off in Step 2.4:

1. Copy finalized PNG sprite sheets into `Assets/FTF/Art/2D Models/<Category>/<AssetName>/` (or `Assets/FTF/Art/UI/<Category>/`) using a **single-task `flash` subagent**, verifying exact byte-size **and SHA-256** parity.
2. **Preferred Automated Unity 6 Import & Slicing (Unity CLI `unity command` via `com.unity.pipeline`):**
   - Write a `.cs` script **outside `Assets/`** (e.g., `<scratch>\slice_sprite.cs`) that calls `AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate)` and uses **`UnityEditor.U2D.Sprites.SpriteDataProviderFactories`** (Unity 6 canonical API) to set `TextureImporterType.Sprite`, `SpriteImportMode.Multiple`, `spritePixelsPerUnit = 32`, `FilterMode.Point`, `TextureImporterCompression.Uncompressed` on **BOTH** `"DefaultTexturePlatform"` **and** `"Android"`, `mipmapEnabled = false`, `alphaIsTransparency = true`, uniform `WxH` rects (`y = 0`, `x = i * W`, `pivot = (0.5f, 0.5f)`, `spriteID = GUID.Generate()`, `<sheetName>_<i>`), `dataProvider.Apply()`, and `importer.SaveAndReimport()`.
   - Run `unity command --project-path "D:\UnityProjects\Fruited_To_Fight" script eval --file "<scratch>\slice_sprite.cs"`.
   - Run `unity command --project-path "D:\UnityProjects\Fruited_To_Fight" console status` verifying `consoleErrors: 0` and `compilationFailed: false`.
3. **`unityMCP` / Offline `.meta` Fallback (when Unity CLI / Pipeline is unavailable)** per [`ftf-2d-pixel-art` § 3](../ftf-2d-pixel-art/SKILL.md):
   - `TextureType = Sprite (2D and UI)`, `SpriteMode = Multiple` (uniform cell slicing, bottom-left origin rects, pivot `(0.5, 0.5)`), `spritePixelsToUnits = 32`, `filterMode = 0 (Point)`, `textureCompression = 0 (Uncompressed on DefaultTexturePlatform & Android)`, `alphaIsTransparency = 1`, `mipmaps = 0`.
   - When Unity Editor is closed (`Library/Pipeline/.unity-pipeline-port` absent), author Unity `6000.3.8f1`-valid `.meta` files mirroring a verified sliced sibling `.meta` (unique GUIDs, matching rects/pivots/platform overrides) and leave a fallback `SpriteDataProviderFactories` `.cs` script in `<scratch>`.
4. Confirm explicitly with the user before modifying Unity **Animator Controllers**, **Prefabs**, **AnimationClips**, **ScriptableObjects**, or **C# scripts**. *(Note: `Eurango_Idle_Sheet_64x64.png` and `Eurango_Run_Sheet_64x64.png` are already active in Unity; Attack sheet remains outside `Assets/` until approved.)*

---

## 4. Local Tooling Reference (Windows PowerShell)

- **Local ComfyUI Fallback (`HTTP 429` when Nano Banana credits are depleted):**
  - Install Root: `D:\ComfyUI\ComfyUI_windows_portable` (4GB VRAM launcher: `run_nvidia_gpu_4gb.bat`, API: `http://127.0.0.1:8188`)
  - Checkpoint: `DreamShaper_8_pruned.safetensors`
  - LoRAs: `PixelArtRedmond15V-PixelArt-PIXARFK.safetensors`, `lcm-lora-sdv1-5.safetensors`
  - Style Lock (`ComfyUI_IPAdapter_plus`): `ip-adapter-plus_sd15.safetensors` + `CLIP-ViT-H-14-laion2B-s32B-b79K.safetensors`
  - ControlNets: `control_v11p_sd15_scribble_fp16.safetensors`, `control_v11p_sd15_lineart_fp16.safetensors`
  - Cache env vars: `HF_HOME=D:\ComfyUI\cache\hf`, `TORCH_HOME=D:\ComfyUI\cache\torch`, `XDG_CACHE_HOME=D:\ComfyUI\cache`, `PIP_CACHE_DIR=D:\ComfyUI\cache\pip`, `TEMP`/`TMP=D:\ComfyUI\cache\tmp`
- **Pixel Snapper Binary:** `C:\Users\MY PC\.cargo\bin\spritefusion-pixel-snapper.exe`
- **Project Pipeline Scripts (`<REPO_ROOT>\.agents\skills\ftf-2d-pixel-art\scripts\`):**
  - `snap_pixel_art.py` — base pixel-snapper bridge
  - `snap_chain_link.py` — per-link Dual-Anchor snap + safe hygiene + transparent `8×` anchor export
  - `snap_transform_frame.py` — multi-component `96×96` transformation/VFX snap (border-seeded magenta removal, `--hollow-magenta` for hollow rings, safe per-preset split/shock hot-ink sealing, presets: `base15`, `fire15`, `thunder15`, `union_fire25`, `union_thunder24`, `shock_fire8`, `shock_thunder8`, `bw2`, `--palette-csv`)
  - `validate_anim_strip.py` — pre-Carbon horizontal strip validator (palette lock, parity, bounce, color-flash guards, translation-invariant clone detector)
  ```powershell
  # Eurango v4.2 Run validation example
  python "<REPO_ROOT>\.agents\skills\ftf-2d-pixel-art\scripts\validate_anim_strip.py" `
    "<scratch>\Eurango_Run_Sheet_64x64.png" --frames 8 --base "<scratch>\Eurango_Base_64x64.png" `
    --ground-y 59 --air-frames 3,7 --air-y 57 --expected-top-y 4,5,4,3,4,5,4,3 `
    --min-height 55 --max-height 56 --clone-y-max 41 --min-clone-diff 15 `
    --watch-color "#FFA65C:85:8:27" --forbid-color-region "#FCC938:0:31:27:64"
  ```
- **HyperFrames Studio Desktop App:** `C:\Users\MY PC\AppData\Local\Programs\HyperFrames\HyperFrames.exe`
- **HyperFrames CLI (`0.10.60`):**
  ```powershell
  $env:PATH = "C:\Users\MY PC\AppData\Local\Programs\HyperFrames\resources\app.asar.unpacked\vendor\ffmpeg\win32-x64;" + $env:PATH
  $hf = "C:\Users\MY PC\AppData\Local\Programs\HyperFrames\resources\app.asar.unpacked\node_modules\hyperframes\bin\hyperframes.mjs"
  node $hf history begin --who antigravity --label "<summary>"
  node $hf history end
  node $hf catch-up "<project_dir>"
  node $hf check "<project_dir>"
  node $hf snapshot --at <t1,t2,...> --no-end --out "<project_dir>\.hyperframes\qc_snaps" "<project_dir>"
  node $hf open "<project_dir>"
  node $hf preview --list
  node $hf preview --foreground --no-open --port 3002 "<project_dir>"
  ```
- **Optional Figma Showcase File:** `zqXAo3yvHEchUQJOrz64Qh` (`figma-dev-mode-mcp-server`, page `0:1` `Characters`, page `1:2` `FTF Design Guide`).
- **Review Rubrics:** [references/carbon_review_rubrics.md](./references/carbon_review_rubrics.md)
