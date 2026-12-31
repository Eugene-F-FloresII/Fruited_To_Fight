---
title: FTF Needs Game Feel
project: Fruited to Fight
deadline: 2027-01-30
status: Backlog
priority: 2
tags:
  - fruited-to-fight
  - game-feel
  - polish
  - january-2027
---

# Fruited to Fight — Needs More Game Feel

Back to [[Fruited to Fight Priorities]] · See also [[January 2027 Milestones]]

> [!info] Purpose
> Running polish backlog tracking features that are **functionally wired** in Unity but need a dedicated **game feel / juice pass** later (SFX, particles, hitstop, screen punch, easing, visual weight).

## Transformation Showcase

### Base Tomahawk → Fire Hawk Transformation Showcase
- **Status:** Functional — **needs more game feel**
- **Assets / Scripts:**
  - `Assets/FTF/Scripts/Controllers/WeaponTransformShowcaseController.cs`
  - `Assets/FTF/Prefabs/Data_Transform/Tomahawk_FireTransformConfig.asset`
  - `Assets/FTF/Prefabs/Ui/BodyCanvas/WeaponTransformShowcasePanel.prefab`
  - `Assets/FTF/Animations/UI/Tomahawk_Transform_Fire.anim`
  - `Assets/FTF/Animations/UI/Fire_ShockwaveRing.anim`
- **Current state:** Fullscreen `UICanvas` overlay, `~5.26s` 5-act sequence (`F0–F19` + seamless `FireHawk_v1_UI_Idle` loop on final frame + `1.0s` hold + `0.45s` zoom-in fade-out), Dev Console preview (`~` → `Play Fire Hawk Showcase`), basic PrimeTween shakes and placeholder SFX.
- **Polish items to revisit later:**
  - [ ] Replace placeholder audio (`EnemyHit.wav`, `Fireball.mp3`, `LightningExplosion.wav`) with custom **shatter crack**, **rising arcane/fire charge**, **crisp anime impact snap**, **heavy molten blast**, and **reveal fanfare** SFX
  - [ ] Add UI/overlay particle bursts (rising embers, flying basalt shards, convergent spark trails, radial speed lines) synced to shatter, wisp arrival, and `F15*` blast
  - [ ] Upgrade `F10*–F11*` monochrome impact frames and `F15*` blast with stronger anticipation/hitstop feel, subtle camera zoom/fov punch, and vignette/glow accent
  - [ ] Polish `"FIRE HAWK!"` reveal banner entrance (shine sweep, ember drop-off, crisp landing thump)
