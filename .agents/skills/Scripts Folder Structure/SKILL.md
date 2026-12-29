---
name: Scripts-folder-structure
description: Rules and guidelines for organizing C# scripts within the Assets/Scripts folder of the Any Unity project. Use this when creating new scripts or refactoring existing scripts.
---

# Scripts Folder Structure Guidelines

This document guides the placement and organization of C# scripts in the `Assets/Scripts` directory. Strict adherence to this structure keeps the codebase clean, modular, and easy to navigate.

---

## 1. Directory Structure and Responsibilities

When creating or moving scripts, place them in the correct folder based on their primary function. Do not place new scripts directly in the root `Assets/Scripts/` directory.

| Folder | Responsibility / Purpose | Examples |
| :--- | :--- | :--- |
| **Collection** | State machines, state patterns (e.g., player movement states, afflictions), service locators, and design pattern helpers. | `PlayerStateMachine`, `BurnState`, `ServiceLocator` |
| **Controllers** | Scripts orchestrating specific game entities or local logic flow. They manage interaction between components/UI but are not global systems. | `PlayerController`, `EnemyController`, `BossController`, `DevConsoleController` |
| **Data** | All ScriptableObject config files, static data structures, and serialization containers. Class names should end with the `Config` suffix. | `WeaponConfig`, `EnemyConfig`, `CharacterConfig` |
| **Gameplay** | Core physical gameplay entities, local systems (e.g., health/stats, damage numbers, camera screenshake). Includes gameplay subfolders. | `DamageNumber`, `HealthBar`, `PlayerHealth`, `ScreenShaker` |
| **Managers** | Global, persistent singletons overseeing game-wide systems and scene/state flows. | `GameManager`, `EnemySpawnManager`, `SFXManager`, `UpgradesManager` |
| **Shared** | Project-wide types and communications: <br>• **Enums**: All global enums. <br>• **Events**: Global static Actions/Events. | `WeaponType` (Enum), `Events_Boss` (Event) |
| **UI** | General canvas elements, HUD panels, menu managers, and screens not directly tied to physical game entity actions. | `MainMenuManager`, `PlayerSelect`, `PauseMenuPanel` |
| **Utilities** | Reusable, context-free helpers, mathematical functions, extension methods, and logging utilities. | `MathHelpers`, `ListExtensions`, `Logger` |

---

## 2. Nested Folders within Gameplay

Under `Assets/Scripts/Gameplay/`, group subcomponents or feature-specific scripts into logical nested folders. examples are as follows:
- `Enemies`: Specific enemy behaviors/subcomponents.
- `Powerups`: Action and logic scripts for temporary pickups.
- `Seed`: Scripts related to collectible seeds.
- `Upgrades`: Passive/active upgrade implementations.
- `Weapons`: Weapon attack and fire logic scripts.
- `Wisps`: Companion and wisp follower behaviors.
**Before Implementing this, please ask the user first**

---

## 3. Script Placement Rules

1. **Pick the Most Specific Folder**: If a script represents a global manager (e.g., UI manager singleton), it goes in `Managers`. If it's a specific, localized HUD script (e.g., PlayerHealthBar UI), it goes in `Gameplay` or `UI`.
2. **Follow Coding Standards**: Ensure all new files follow the conventions in `Eugene-coding-standards` (e.g. PascalCase naming, namespaces, explicit access modifiers, XML summaries on methods).
3. **No Direct Root Placement**: Do not create C# scripts directly under `Assets/Scripts/` unless they are entry-point bootstrapping scripts approved by the project architecture.
