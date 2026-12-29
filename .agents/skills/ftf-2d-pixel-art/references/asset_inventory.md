# Fruited To Fight — Complete 2D Asset Inventory

Generated from [asset_audit.json](./palettes/asset_audit.json) (source of truth: `Assets/FTF/Art/`). Refresh with:
```bash
python .agents/skills/ftf-2d-pixel-art/scripts/extract_2d_assets.py
```

## Summary

- **Total images scanned:** 350
- **Canonical assets:** 74 (52 active, 22 unused)
- **Total canonical slices exported:** 279 (empty: 0)
- **Flagged packs / placeholders:** 276 (41 active)
- **Source PSD files noted:** `Assets/FTF/Art/2D Models/Fire/PSD/Explosions.psd`, `Assets/FTF/Art/2D Models/Fire/PSD/Fire.psd`
- **Canonical PPU distribution:** `{'100.0': 20, '32.0': 50, '104.0': 4}`
- **Canonical FilterMode distribution:** `{'Bilinear': 5, 'Point': 69}`
- **Canonical DefaultPlatform Compression:** `{'Normal': 21, 'Uncompressed': 53}`

## Canonical Characters & Hands (15 assets)

| Status | Path (under `Assets/FTF/Art/`) | Tex W×H | Slice W×H | Slices | PPU | Filter / Comp | 9-Slice (L,B,R,T) | Refs | Notes |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| `UNUSED` | `2D Models/Characters/Character_Hands/Hand_Attack_Spear_Left.png` | 256×32 | 64×32 | 4 | 32 | Point / Normal | none | 0 |  |
| `UNUSED` | `2D Models/Characters/Character_Hands/Hand_Attack_Spear_Right.png` | 256×32 | 64×32 | 4 | 32 | Point / Normal | none | 0 |  |
| `ACTIVE` | `2D Models/Characters/Character_Hands/Hand_Idle.png` | 128×32 | 64×32 | 2 | 32 | Point / Normal | none | 1 |  |
| `ACTIVE` | `2D Models/Characters/Corndalf/Corndalf.png` | 768×96 | 64×96 | 12 | 32 | Point / Uncomp | none | 2 | **STYLE ANCHOR** |
| `UNUSED` | `2D Models/Characters/EurangoTheMango/EurangoIdle-Sheet.png` | 128×48 | 32×48 | 4 | 32 | Point / Uncomp | none | 0 | Legacy/draft |
| `UNUSED` | `2D Models/Characters/EurangoTheMango/EurangoRunning-Sheet.png` | 128×48 | 32×48 | 4 | 32 | Point / Uncomp | none | 0 | Legacy/draft |
| `UNUSED` | `2D Models/Characters/EurangoTheMango/EurangoTheMango_idle.png` | 448×80 | 64×80 | 7 | 32 | Point / Uncomp | none | 0 | **STYLE ANCHOR** |
| `UNUSED` | `2D Models/Characters/EurangoTheMango/EurangoTheMango_running.png` | 512×80 | 64×80 | 8 | 32 | Point / Uncomp | none | 0 | **STYLE ANCHOR** |
| `ACTIVE` | `2D Models/Characters/EurangoTheMango/Idle-Sheet 1.png` | 416×104 | 104×104 | 4 | 104 | Point / Uncomp | none | 3 | Legacy/draft |
| `UNUSED` | `2D Models/Characters/EurangoTheMango/Idle-Sheet.png` | 416×104 | 104×104 | 4 | 104 | Point / Uncomp | none | 0 | Legacy/draft |
| `ACTIVE` | `2D Models/Characters/EurangoTheMango/Running-Sheet 1.png` | 416×104 | 104×104 | 4 | 104 | Point / Uncomp | none | 1 | Legacy/draft |
| `UNUSED` | `2D Models/Characters/EurangoTheMango/Running-Sheet.png` | 416×104 | 104×104 | 4 | 104 | Point / Uncomp | none | 0 | Legacy/draft |
| `ACTIVE` | `2D Models/Characters/Orange/Character_Orange-Sheet.png` | 160×64 | 21×29–31 | 5 | 32 | Point / Normal | none | 2 | Legacy prototype |
| `ACTIVE` | `2D Models/Characters/Orange/Character_Orange_Run_Left-Sheet.png` | 64×64 | 21×29–30 | 2 | 32 | Point / Normal | none | 1 | Legacy prototype |
| `ACTIVE` | `2D Models/Characters/Orange/Character_Orange_Run_Right-Sheet.png` | 64×64 | 21×29–30 | 2 | 32 | Point / Normal | none | 1 | Legacy prototype |

## Canonical Enemies (6 assets)

| Status | Path (under `Assets/FTF/Art/`) | Tex W×H | Slice W×H | Slices | PPU | Filter / Comp | 9-Slice (L,B,R,T) | Refs | Notes |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| `UNUSED` | `2D Models/Enemies/Enemy_RotApple/Enemy_RotApple_Running-Left.png` | 64×32 | 32×32 | 2 | 32 | Point / Uncomp | none | 0 |  |
| `ACTIVE` | `2D Models/Enemies/Enemy_RotApple/Enemy_RotApple_Running-Right.png` | 64×32 | 32×32 | 2 | 32 | Point / Uncomp | none | 3 |  |
| `ACTIVE` | `2D Models/Enemies/Enemy_RotCherry/Enemy_RotCherry_Running-Left.png` | 288×48 | 48×48 | 6 | 32 | Point / Uncomp | none | 3 |  |
| `UNUSED` | `2D Models/Enemies/Enemy_RotCherry/Enemy_RotCherry_Running-Right.png` | 288×48 | 48×48 | 6 | 32 | Point / Uncomp | none | 0 |  |
| `ACTIVE` | `2D Models/Enemies/Enemy_RotOrange_Running-Left.png` | 64×32 | 32×32 | 2 | 32 | Point / Uncomp | none | 1 |  |
| `ACTIVE` | `2D Models/Enemies/Enemy_RotOrange_Running-Right.png` | 64×32 | 32×32 | 2 | 32 | Point / Uncomp | none | 3 |  |

## Canonical Weapons, Projectiles & Slash (25 assets)

| Status | Path (under `Assets/FTF/Art/`) | Tex W×H | Slice W×H | Slices | PPU | Filter / Comp | 9-Slice (L,B,R,T) | Refs | Notes |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| `ACTIVE` | `2D Models/Weapons/seed.png` | 12×18 | 12×18 | 1 | 32 | Point / Uncomp | none | 1 |  |
| `ACTIVE` | `2D Models/Weapons/Spear/Spear_inGame.png` | 39×53 | 13×53 | 3 | 32 | Point / Uncomp | none | 2 |  |
| `ACTIVE` | `2D Models/Weapons/Spear/Spear_UI.png` | 35×35 | 35×35 | 1 | 32 | Point / Uncomp | none | 1 |  |
| `ACTIVE` | `2D Models/Weapons/Spear_Idle.png` | 96×64 | 32×64 | 3 | 32 | Point / Normal | none | 2 |  |
| `ACTIVE` | `2D Models/Weapons/Staff/Staff_inGame.png` | 12×53 | 12×53 | 1 | 32 | Point / Uncomp | none | 1 | Original folder (active ref) |
| `UNUSED` | `2D Models/Weapons/Staff/Staff_projectile.png` | 9×20 | 9×20 | 1 | 32 | Point / Uncomp | none | 0 | Original folder (unused) |
| `ACTIVE` | `2D Models/Weapons/Staff/Staff_UI.png` | 36×39 | 36×39 | 1 | 32 | Point / Uncomp | none | 1 | Original folder (active ref) |
| `ACTIVE` | `2D Models/Weapons/Sword/Slash/1.png` | 496×496 | 496×496 | 1 | 100 | Point / Normal | none | 1 | Style mismatch (496px arcs; pixelate later) |
| `ACTIVE` | `2D Models/Weapons/Sword/Slash/2.png` | 496×496 | 496×496 | 1 | 100 | Point / Normal | none | 1 | Style mismatch (496px arcs; pixelate later) |
| `ACTIVE` | `2D Models/Weapons/Sword/Slash/3.png` | 496×496 | 496×496 | 1 | 100 | Point / Normal | none | 1 | Style mismatch (496px arcs; pixelate later) |
| `ACTIVE` | `2D Models/Weapons/Sword/Slash/4.png` | 496×496 | 496×496 | 1 | 100 | Point / Normal | none | 1 | Style mismatch (496px arcs; pixelate later) |
| `ACTIVE` | `2D Models/Weapons/Sword/Slash/5.png` | 496×496 | 496×496 | 1 | 100 | Point / Normal | none | 1 | Style mismatch (496px arcs; pixelate later) |
| `ACTIVE` | `2D Models/Weapons/Sword/Slash/6.png` | 496×496 | 496×496 | 1 | 100 | Point / Normal | none | 1 | Style mismatch (496px arcs; pixelate later) |
| `ACTIVE` | `2D Models/Weapons/Sword/Slash/7.png` | 496×496 | 496×496 | 1 | 100 | Point / Normal | none | 1 | Style mismatch (496px arcs; pixelate later) |
| `ACTIVE` | `2D Models/Weapons/Sword/Slash/8.png` | 496×496 | 496×496 | 1 | 100 | Point / Normal | none | 1 | Style mismatch (496px arcs; pixelate later) |
| `UNUSED` | `2D Models/Weapons/Sword/Staff/Staff_inGame.png` | 12×53 | 12×53 | 1 | 32 | Point / Uncomp | none | 0 | Duplicate folder (unused) |
| `ACTIVE` | `2D Models/Weapons/Sword/Staff/Staff_projectile.png` | 9×20 | 9×20 | 1 | 32 | Point / Uncomp | none | 1 | Duplicate folder (active ref) |
| `ACTIVE` | `2D Models/Weapons/Sword/Staff/Staff_UI.png` | 36×39 | 36×39 | 1 | 32 | Point / Uncomp | none | 1 | Duplicate folder (active ref) |
| `ACTIVE` | `2D Models/Weapons/Sword/Sword_inGame.png` | 15×50 | 15×50 | 1 | 32 | Point / Uncomp | none | 1 |  |
| `UNUSED` | `2D Models/Weapons/Sword/Sword_UI.png` | 33×33 | 33×33 | 1 | 32 | Point / Uncomp | none | 0 |  |
| `ACTIVE` | `2D Models/Weapons/Tomahawk/FireTomahawk_inGame.png` | 384×40 | 32×40 | 12 | 32 | Point / Uncomp | none | 2 |  |
| `ACTIVE` | `2D Models/Weapons/Tomahawk/FireTomahawk_projectileAnim.png` | 192×32 | 32×32 | 6 | 32 | Point / Uncomp | none | 1 |  |
| `ACTIVE` | `2D Models/Weapons/Tomahawk/Tomahawk_inGame.png` | 32×32 | 32×32 | 1 | 32 | Point / Uncomp | none | 1 |  |
| `ACTIVE` | `2D Models/Weapons/Tomahawk/Tomahawk_projectileAnim.png` | 192×32 | 32×32 | 6 | 32 | Point / Uncomp | none | 2 |  |
| `ACTIVE` | `2D Models/Weapons/Tomahawk/Tomahawk_UI.png` | 32×32 | 32×32 | 1 | 32 | Point / Uncomp | none | 5 |  |

## Canonical UI (Excludes BossHealth/PlaceHolder) (21 assets)

| Status | Path (under `Assets/FTF/Art/`) | Tex W×H | Slice W×H | Slices | PPU | Filter / Comp | 9-Slice (L,B,R,T) | Refs | Notes |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| `ACTIVE` | `UI/Buttons/UnivsersalButton/UniversalButton.png` | 64×64 | 64×32 | 2 | 32 | Point / Uncomp | 14,5,14,5 | 6 |  |
| `ACTIVE` | `UI/CompleteLevel/LevelComplete_Star_1.png` | 252×241 | 252×241 | 1 | 100 | Point / Uncomp | none | 1 | Style mismatch (painted; pixelate later) |
| `UNUSED` | `UI/CompleteLevel/LevelComplete_Star_2.png` | 292×279 | 292×279 | 1 | 100 | Point / Uncomp | none | 0 | Style mismatch (painted; pixelate later) |
| `ACTIVE` | `UI/CompleteLevel/LevelComplete_Stars_Background.png` | 604×273 | 604×273 | 1 | 100 | Point / Uncomp | none | 1 | Style mismatch (painted; pixelate later) |
| `UNUSED` | `UI/CompleteLevel/LevelComplete_Stats_Background.png` | 552×122 | 552×122 | 1 | 100 | Point / Uncomp | none | 0 | Style mismatch (painted; pixelate later) |
| `ACTIVE` | `UI/CompleteLevel/LevelComplete_Stats_Star.png` | 58×56 | 58×56 | 1 | 100 | Point / Uncomp | none | 1 | Style mismatch (painted; pixelate later) |
| `UNUSED` | `UI/CompleteLevel/LevelComplete_Stats_Swords.png` | 52×50 | 52×50 | 1 | 100 | Point / Uncomp | none | 0 | Style mismatch (painted; pixelate later) |
| `UNUSED` | `UI/CompleteLevel/LevelComplete_Stats_Timer.png` | 58×58 | 58×58 | 1 | 100 | Point / Uncomp | none | 0 | Style mismatch (painted; pixelate later) |
| `UNUSED` | `UI/HealthBar/Separate/HealthBar_anim.png` | 960×128 | 192×32 | 19 | 32 | Point / Uncomp | none | 0 |  |
| `ACTIVE` | `UI/HealthBar/Separate/HealthContainer.png` | 192×32 | 192×32 | 1 | 32 | Point / Uncomp | none | 1 |  |
| `ACTIVE` | `UI/HealthBar/Whole/HealthBar_Whole.png` | 960×128 | 192×32 | 19 | 32 | Point / Uncomp | none | 2 |  |
| `ACTIVE` | `UI/Icons/bowIcon.png` | 25×20 | 25×20 | 1 | 32 | Point / Uncomp | none | 1 |  |
| `ACTIVE` | `UI/Icons/daggerIcon.png` | 25×13 | 25×13 | 1 | 32 | Point / Uncomp | none | 1 |  |
| `ACTIVE` | `UI/Icons/swordIcon.png` | 17×17 | 17×17 | 1 | 32 | Point / Uncomp | none | 1 |  |
| `ACTIVE` | `UI/Panels/KillsPanel.png` | 97×35 | 97×35 | 1 | 32 | Point / Uncomp | 35,7,5,10 | 1 |  |
| `ACTIVE` | `UI/Panels/PaperPanel.png` | 96×96 | 96×96 | 1 | 32 | Point / Uncomp | 32,32,32,32 | 9 |  |
| `ACTIVE` | `UI/Panels/RoundsPanel.png` | 78×20 | 78×20 | 1 | 32 | Point / Uncomp | 5,4,5,4 | 9 |  |
| `UNUSED` | `UI/Panels/ScrollPanel_anim.png` | 1280×1024 | 320×256 | 14 | 32 | Point / Uncomp | none | 0 |  |
| `ACTIVE` | `UI/Panels/SeedPanel.png` | 97×35 | 97×35 | 1 | 32 | Point / Uncomp | 35,7,5,10 | 1 |  |
| `ACTIVE` | `UI/Panels/WoodenPanel.png` | 96×96 | 96×96 | 1 | 32 | Point / Uncomp | 32,32,32,32 | 2 |  |
| `ACTIVE` | `UI/Panels/WoodenPanel_2.png` | 96×96 | 96×96 | 1 | 32 | Point / Uncomp | 32,32,32,32 | 5 |  |

## Map Tiles & Root Title/Loading Screens (7 assets)

| Status | Path (under `Assets/FTF/Art/`) | Tex W×H | Slice W×H | Slices | PPU | Filter / Comp | 9-Slice (L,B,R,T) | Refs | Notes |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| `UNUSED` | `2D Models/fruited_to_Fite.png` | 1920×1080 | 1920×1080 | 1 | 100 | Bilinear / Normal | none | 0 | Menu/Splash art (non-pixel) |
| `ACTIVE` | `2D Models/fruited_to_fite_main_menu_v2.png` | 1920×1080 | 1920×1080 | 1 | 100 | Bilinear / Normal | none | 1 | Menu/Splash art (non-pixel) |
| `UNUSED` | `2D Models/FTF.png` | 1945×1094 | 1945×1094 | 1 | 100 | Bilinear / Normal | none | 0 | Menu/Splash art (non-pixel) |
| `ACTIVE` | `2D Models/FTF_title.png` | 1471×360 | 1471×360 | 1 | 100 | Bilinear / Normal | none | 1 | Menu/Splash art (non-pixel) |
| `ACTIVE` | `2D Models/Loading_BG.png` | 1920×1080 | 1920×1080 | 1 | 100 | Bilinear / Normal | none | 1 | Menu/Splash art (non-pixel) |
| `ACTIVE` | `2D Models/Map/Test/Map_Test.png` | 64×64 | 32×32 | 4 | 32 | Point / Normal | none | 7 | Pixel map tile |
| `UNUSED` | `2D Models/Map/Wooden Fortification/WoodenFortification.png` | 416×256 | 32×32 | 59 | 32 | Point / Uncomp | none | 0 | Pixel map tile |

## Flagged External Packs, VFX & Placeholders

Not treated as primary style canon; replace with custom art or harmonize to PPU `32` and the canonical palette over time.

| Bucket | Total PNGs | Active | Unused | Sample Folder / Action |
| :--- | :---: | :---: | :---: | :--- |
| `icons_pack` | 130 | 1 | 129 | `2D Models/Icons blue/` — 18×18 blue pack icons; replace with custom FTF icons |
| `powerup_placeholders` | 48 | 1 | 47 | `2D Models/Powerup/Placeholders/` — 32×32 placeholder pack; replace with custom fruit/potion icons |
| `ui_placeholder` | 3 | 1 | 2 | `UI/BossHealth/PlaceHolder/` — 3 files (`Bars.png` active); replace with wood/parchment boss bar |
| `vfx_packs / Death` | 1 | 1 | 0 | `2D Models/Death/` — `death_03.png` (active, 3456×146 strip); harmonize or replace |
| `vfx_packs / Fire` | 30 | 5 | 25 | `2D Models/Fire/` — fire/explosion/flamethrower pack + 2 PSDs; harmonize palette/pixel size |
| `vfx_packs / Lightning` | 14 | 10 | 4 | `2D Models/Lightning/` — lightning aura/bolt/explosion pack; harmonize pixel size |
| `vfx_packs / Meteor` | 19 | 19 | 0 | `2D Models/Meteor/fire/` — 19-frame 909×2398 oversized fire meteor frames; optimize & pixelate |
| `vfx_packs / Wisps` | 31 | 3 | 28 | `2D Models/Wisps/` — Fire & Lightning wisp companion sheets; harmonize with heroes |

### Active Flagged Assets (Currently Referenced by Unity)

| Path (under `Assets/FTF/Art/`) | Tex W×H | PPU | Refs | Used By (Sample) |
| :--- | :---: | :---: | :---: | :--- |
| `2D Models/Death/death_03.png` | 3456×146 | 144 | 2 | `Assets/FTF/Animations/Characters/DeathAnim.anim`, `Assets/FTF/Prefabs/Death/DeathVFX.prefab` |
| `2D Models/Fire/3 Flame/1.png` | 192×32 | 32 | 1 | `Assets/FTF/Prefabs/Afflictions/BurnAfflictionEnemy.prefab` |
| `2D Models/Fire/4 Flamethrower/Start1.png` | 384×64 | 100 | 2 | `Assets/FTF/Art/2D Models/Fire/4 Flamethrower/New Material 1.mat`, `Assets/FTF/Art/2D Models/Fire/4 Flamethrower/New Material.mat` |
| `2D Models/Fire/Explosion/ExplosionSprite.png` | 768×96 | 96 | 2 | `Assets/FTF/Animations/Afflictions/Fire/FireExplosion.anim`, `Assets/FTF/Prefabs/AfflictionVFX/FireExplosionVFX.prefab` |
| `2D Models/Fire/Fire-ball.png` | 576×72 | 32 | 1 | `Assets/FTF/Prefabs/Weapon/FireWispProjectile.prefab` |
| `2D Models/Fire/fire_medium_02.png` | 240×24 | 24 | 2 | `Assets/FTF/Animations/Afflictions/Fire/FireOnHitEffect.anim`, `Assets/FTF/Prefabs/Afflictions/FireOnHitEffect.prefab` |
| `2D Models/Icons blue/Icon_28.png` | 18×18 | 100 | 1 | `Assets/FTF/Prefabs/Ui/BodyCanvas/SpecialAbilityPanel.prefab` |
| `2D Models/Lightning/Eletric Aura.png` | 480×192 | 100 | 1 | `Assets/FTF/Prefabs/Afflictions/LightningAfflictionEnemy.prefab` |
| `2D Models/Lightning/Explosion/Explosion_blue_oval10.png` | 256×256 | 100 | 1 | `Assets/FTF/Art/2D Models/Lightning/LightningStrike.anim` |
| `2D Models/Lightning/Explosion/Explosion_blue_oval5.png` | 256×256 | 100 | 2 | `Assets/FTF/Art/2D Models/Lightning/LightningStrike.anim`, `Assets/FTF/Prefabs/AfflictionVFX/LightningVFXPrefab.prefab` |
| `2D Models/Lightning/Explosion/Explosion_blue_oval6.png` | 256×256 | 100 | 1 | `Assets/FTF/Art/2D Models/Lightning/LightningStrike.anim` |
| `2D Models/Lightning/Explosion/Explosion_blue_oval7.png` | 256×256 | 100 | 1 | `Assets/FTF/Art/2D Models/Lightning/LightningStrike.anim` |
| `2D Models/Lightning/Explosion/Explosion_blue_oval8.png` | 256×256 | 100 | 1 | `Assets/FTF/Art/2D Models/Lightning/LightningStrike.anim` |
| `2D Models/Lightning/Explosion/Explosion_blue_oval9.png` | 256×256 | 100 | 1 | `Assets/FTF/Art/2D Models/Lightning/LightningStrike.anim` |
| `2D Models/Lightning/Lightning-bolt.png` | 720×72 | 32 | 3 | `Assets/FTF/Art/2D Models/Lightning/LightningStrike.anim`, `Assets/FTF/Prefabs/AfflictionVFX/LightningVFXPrefab.prefab` (+1) |
| `2D Models/Lightning/Lightning.png` | 720×72 | 32 | 3 | `Assets/FTF/Art/Material/Lightning.mat`, `Assets/FTF/Prefabs/Afflictions/Lightning.anim` (+1) |
| `2D Models/Lightning/thunder_01.png` | 2016×127 | 127 | 2 | `Assets/FTF/Prefabs/Afflictions/LightingOnHitEffect.prefab`, `Assets/FTF/Prefabs/Afflictions/LightningOnHitEffect.anim` |
| `2D Models/Meteor/fire/1_effect_fire_000.png` | 909×2398 | 100 | 1 | `Assets/FTF/Art/2D Models/Meteor/fire/Meteor.spriteatlasv2` |
| `2D Models/Meteor/fire/1_effect_fire_001.png` | 909×2398 | 100 | 1 | `Assets/FTF/Art/2D Models/Meteor/fire/Meteor.spriteatlasv2` |
| `2D Models/Meteor/fire/1_effect_fire_002.png` | 909×2398 | 100 | 1 | `Assets/FTF/Art/2D Models/Meteor/fire/Meteor.spriteatlasv2` |
| `2D Models/Meteor/fire/1_effect_fire_003.png` | 909×2398 | 100 | 1 | `Assets/FTF/Art/2D Models/Meteor/fire/Meteor.spriteatlasv2` |
| `2D Models/Meteor/fire/1_effect_fire_004.png` | 909×2398 | 100 | 2 | `Assets/FTF/Art/2D Models/Meteor/fire/Meteor.spriteatlasv2`, `Assets/FTF/Prefabs/Weapon/FireMeteor.prefab` |
| `2D Models/Meteor/fire/1_effect_fire_005.png` | 909×2398 | 100 | 1 | `Assets/FTF/Art/2D Models/Meteor/fire/Meteor.spriteatlasv2` |
| `2D Models/Meteor/fire/1_effect_fire_006.png` | 909×2398 | 100 | 1 | `Assets/FTF/Art/2D Models/Meteor/fire/Meteor.spriteatlasv2` |
| `2D Models/Meteor/fire/1_effect_fire_007.png` | 909×2398 | 100 | 1 | `Assets/FTF/Art/2D Models/Meteor/fire/Meteor.spriteatlasv2` |
| `2D Models/Meteor/fire/1_effect_fire_008.png` | 909×2398 | 100 | 1 | `Assets/FTF/Art/2D Models/Meteor/fire/Meteor.spriteatlasv2` |
| `2D Models/Meteor/fire/1_effect_fire_009.png` | 909×2398 | 100 | 1 | `Assets/FTF/Art/2D Models/Meteor/fire/Meteor.spriteatlasv2` |
| `2D Models/Meteor/fire/1_effect_fire_010.png` | 909×2398 | 100 | 1 | `Assets/FTF/Art/2D Models/Meteor/fire/Meteor.spriteatlasv2` |
| `2D Models/Meteor/fire/1_effect_fire_011.png` | 909×2398 | 100 | 1 | `Assets/FTF/Art/2D Models/Meteor/fire/Meteor.spriteatlasv2` |
| `2D Models/Meteor/fire/1_effect_fire_012.png` | 909×2398 | 100 | 1 | `Assets/FTF/Art/2D Models/Meteor/fire/Meteor.spriteatlasv2` |
| `2D Models/Meteor/fire/1_effect_fire_013.png` | 909×2398 | 100 | 1 | `Assets/FTF/Art/2D Models/Meteor/fire/Meteor.spriteatlasv2` |
| `2D Models/Meteor/fire/1_effect_fire_014.png` | 909×2398 | 100 | 1 | `Assets/FTF/Art/2D Models/Meteor/fire/Meteor.spriteatlasv2` |
| `2D Models/Meteor/fire/1_effect_fire_015.png` | 909×2398 | 100 | 1 | `Assets/FTF/Art/2D Models/Meteor/fire/Meteor.spriteatlasv2` |
| `2D Models/Meteor/fire/1_effect_fire_016.png` | 909×2398 | 100 | 1 | `Assets/FTF/Art/2D Models/Meteor/fire/Meteor.spriteatlasv2` |
| `2D Models/Meteor/fire/1_effect_fire_017.png` | 909×2398 | 100 | 1 | `Assets/FTF/Art/2D Models/Meteor/fire/Meteor.spriteatlasv2` |
| `2D Models/Meteor/fire/1_effect_fire_018.png` | 909×2398 | 100 | 1 | `Assets/FTF/Art/2D Models/Meteor/fire/Meteor.spriteatlasv2` |
| `2D Models/Powerup/Placeholders/Icon20.png` | 32×32 | 32 | 1 | `Assets/FTF/Prefabs/PowerUps/HealingPotion.prefab` |
| `2D Models/Wisps/Fire/Slime2_Idle_without_shadow.png` | 384×256 | 64 | 5 | `Assets/FTF/Animations/Wisps/FireWisp/Idle.anim`, `Assets/FTF/Animations/Wisps/FireWisp/RunLeft.anim` (+3) |
| `2D Models/Wisps/Lightning/With_shadow/Slime2_Idle_with_shadow.png` | 384×256 | 64 | 1 | `Assets/FTF/Prefabs/Ui/BodyCanvas/UpgradeButtons/LightningWispUpgrade.prefab` |
| `2D Models/Wisps/Lightning/Without_shadow/Slime2_Idle_without_shadow.png` | 384×256 | 32 | 4 | `Assets/FTF/Animations/Wisps/LightningWisp/Idle.anim`, `Assets/FTF/Animations/Wisps/LightningWisp/RunLeft.anim` (+2) |
| `UI/BossHealth/PlaceHolder/Bars.png` | 368×976 | 100 | 4 | `Assets/FTF/Prefabs/Ui/BossHealthPanel/BHP_BossHealth.prefab`, `Assets/FTF/Prefabs/Ui/MainMenu/Stars/Img_PermaUpgradeStar.prefab` (+2) |
