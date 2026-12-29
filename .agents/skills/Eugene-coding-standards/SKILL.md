---
name: Eugene-coding-standards
description: Eugene's Unity/C# coding standards for game development. Use when writing, reviewing, or refactoring C# scripts in a Unity project — covers naming conventions, script/method ordering, variable ordering, Unity hierarchy & GameObject rules, UI/Canvas hierarchy, project folder structure, and performance best practices (no GameObject.Find, Lists over Arrays, Object Pooling, UniTask).
---

# Game Development Coding Standards

## 1. Naming Conventions
**Rule:** Strict adherence to casing and formatting is required for all source code.

| Category | Format Style | Format Description | Example |
| :--- | :--- | :--- | :--- |
| **Namespaces** | PascalCase | Capitalize the first letter of each word. | `namespace ProjectName {}` |
| **Classes, Methods, Structs** | PascalCase | Capitalize the first letter of each word. | `public class Player {}` |
| **Interfaces** | IPascalCase | PascalCase prefixed with a capital 'I'. | `public interface IPlayer {}` |
| **Events / Actions** | PascalCase | Proper prefix/suffix required. | `public Action OnActionHappenedEvent { get; set; }` |
| **Private Fields** | _camelCase | Underscore prefix + lowercase first word. | `private int _value;` |
| **Public Fields** | PascalCase | Capitalize the first letter of each word. | `public int Speed;` |
| **Other Fields (Protected)** | PascalCase | Capitalize the first letter of each word. | `protected int Value;` |
| **Properties** | PascalCase | Capitalize the first letter of each word. | `public int Value { get; set; }` |
| **Constants** | PascalCase | Capitalize the first letter of each word. | `public const float SupremeNumber = 3.14f;` |
| **IEnumerators** | IE Prefix | Prefix with 'IE'. Never use public. | `private IEnumerator IECheckCombo()` |
| **UniTask** | Async Suffix | Suffix with 'Async'. Never use public. | `private UniTask CheckComboAsync()` |
| **Object Pooling** | OP Suffix | Anything that relates to ObjectPooling will have a Suffix with 'OP' in the end.| `public void CreatePoolsOP()` |
| **Addressables** | Address Suffix | If method has anything related to Addressables. add "Address" Suffix on the end | `private UniTask CheckComboAsyncAddress()` |


---

## 2. General Dos and Don'ts (Etiquette)

### Asset & Project Management
* **Folders:** Assets folders must have proper names indicating their contents.
* **Project Naming:** Use **kebab-case** (lowercase with dashes) for project names.
* **Git Branches:** Use **kebab-case** for branch names (e.g., `car-movement`).
* **Git Commits:** Use standard capitalization for commit messages.
* **Scene Management:** Do **not** use build indices to load scenes; use a `Constants` script to store scene names.
* **Addressables:** In adding assets to Addressables Groups, it must be categorized based on Assets and on PascalCase (e.g., 'Stars' Addressable Asset Group will only take assets that relate to stars. 'Stars.prefab', 'StarsConfig' and etc.)

### Unity Hierarchy & GameObjects
* **Naming:**
    * Use **PascalCase** for GameObjects (e.g., `MainCamera`, `GameHandler`).
    * **NO spaces** between words.
    * **Suffixes:** Include the type as a suffix (e.g., `PlayerNameText`, `PlayerImage`, `LoginNameField`).
    * **Prefabs:** Add "Prefab" suffix (e.g., `_playerPrefab`).
    * **Lists:** Add "List" suffix (e.g., `_spawnPointsList`).
* **Structure:**
    * **UI:** Always place UI elements under a parent object named `UIManager`. The main UI script goes on this parent.
    * **Modularity:** GameObjects must be modular/independent. Use Prefabs.
    * **Parenting:** Do not reference objects outside the family (parent/children) to ensure prefabs work in isolation.
    * **Invokes:** Instantiated objects must not contain Invokes; handle invocations in parent objects.
* **Transforms:**
    * **Position:** Always reset position to zero/default when finishing a prefab to prevent placement errors.
    * **Scale:** Avoid `float` transform values if possible (keep to 2 decimal points).
    * **RectTransform:** Do not change Scale on UI elements (unless WorldSpace). Change `Width` and `Height` instead.

### Scripting Best Practices
* **Formatting:** Use the IDE's built-in "Format Document" feature to ensure proper spacing.
* **Collections:** **DO NOT** use Arrays unless absolutely necessary. Use `List` instead for better functionality.
* **Performance:**
    * **DO NOT** use `GameObject.Find` (or similar). Use Singletons, Injection, or Actions instead.
    * **DO NOT** use `GetComponent` inside scripts if possible; drag components via the Inspector.
* **Code Cleanliness:**
    * **Unused Code:** Erase all unused lines, variables, and imports.
    * **Access Modifiers:** Always explicitly write `private` or `public`.
    * **Events:** If you use `OnEnable`, you **MUST** have an `OnDisable` to unsubscribe/erase instances.
    * **Namespaces:** Enclose classes in Namespaces to prevent conflicts. Namespaces should be plural (e.g., `ProjectName.Game`, `Collections`, `Managers`).
    * **DRY Principle:** Do Not Repeat Yourself. Avoid code duplication.
    * **Encapsulation:** Use properties for public variables (e.g., `public int Ammo { get; set; }`).
* **Shortcuts/Abbreviations:**
    * **DO NOT** use single letter variables or shortcuts like "go".
    * **Pascal Abbreviations:** Use `SFX`, `VFX`, `UI` (not Sfx, Vfx, Ui).
* **Comments:**
    * **Properties/Lines:** `// comment` (One space after slash, lowercase text).
    * **Methods:** Use XML summary style. Method descriptions are **required**.

---

## 3. Script Structure & Hierarchy

### Method Sequence
Scripts must order methods **from top to bottom** exactly as follows:
1.  `Awake()`
2.  `OnEnable()`
3.  `OnDisable()`
4.  `Start()`
5.  `Update()`
6.  `Private Methods`
7.  `Public Methods`

### Variable/Class Sequence
Variables inside a script must be ordered **from top to bottom** exactly as follows:
1.  `enum`
2.  `Expression Body`
3.  `Public Fields`
4.  `Serialized Private Fields` (`[SerializeField] private ...`)
    * *Note: References to Prefabs, ScriptableObjects, and Components often fall here.*
5.  `Private Fields`
    * *Note: References to Classes or Data Types often fall here.*
6.  `Actions / Events`

---

## 4. UI Hierarchy
The Hierarchy for Canvas elements should follow this logical nesting:
1.  **Canvas** (Root)
2.  **Panel**
3.  **Window**
4.  **Containers**
5.  **Items**

*Note: Do **NOT** put a `SpriteRenderer` component inside a Canvas.*

---

## 5. Project Folder Structure
Ensure the project adheres to this directory structure. (**Bold** indicates folders).

* **Assets**
    * **Art**
        * **3D Models**
        * **Materials**
        * **Textures**
        * **UI**
    * **Audio**
        * **BGM**
        * **SFX**
    * **Prefabs**
    * **Managers**
    * **ScriptableObjects**
    * **Scenes** (e.g., SampleScene, Test)
    * **Scripts**
        * **Collection**
        * **Controllers**
        * **Data**
        * **Gameplay** (e.g., `Player.cs`, `PlayerStats.cs`)
        * **Managers** (e.g., `GameManager.cs`, `UIManager.cs`)
        * **UI** (e.g., `PlayerSelect.cs`)
        * **Utilities**
    * **URP**
        * **UniversalRenderPipelineGlobalSettings**

---

## 6. Additional Notes
1. **Required:** When using static events there should always be a get and set in the end (e.g., `public static Action<GameObject> OnCollectedCoinEvent { get; set; }`). 
2. **Required:** If UniTask is present in the project. Replace Coroutine Logic and only use **Unitask** for performance optimization.
3. **Required:** if there are more than one instantiation of a single prefab. Instead of Instantiate(), Use **Object Pooling** for performance optimization.
