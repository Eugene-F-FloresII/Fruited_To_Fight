---
name: ftf-unity-cli-workflow
description: Mandatory Fruited To Fight implementation and Unity Editor workflow. Always query Graphify first to map class, event, prefab, and ScriptableObject connections before implementing anything in the project, and always use the official Unity CLI (unity command via com.unity.pipeline) instead of Unity MCP for live Unity Editor operations.
---

# Fruited To Fight — Unity CLI & Graphify-First Workflow

Authoritative workspace rule for all code, prefab, animation, shader, and Unity Editor work in **Fruited To Fight** (`d:\UnityProjects\Fruited_To_Fight`).

---

## 1. Mandatory Pre-Implementation Rule — Graphify First

Before planning or implementing **anything** in this project (features, bug fixes, refactors, prefab wiring, ScriptableObjects, animations, or UI hooks), **always query the local Graphify knowledge graph first** from the repo root (`d:\UnityProjects\Fruited_To_Fight`) to map existing connections cleanly:

```powershell
python -m graphify query "<question>"
python -m graphify explain "<node>"
python -m graphify path "<A>" "<B>"
```

- **Use Graphify to discover:** existing classes, event buses (`Events_*`), ScriptableObjects (`*Config`), spawners, prefabs, and hub nodes so new code plugs straight into established architecture instead of duplicating or breaking links.
- **Keep the graph fresh:** After editing or refactoring C# code, run:
  ```powershell
  python -m graphify update .
  ```
  (Pass `--force` if code was deleted.)
- Full reference: [`use-graphify`](../use-graphify/SKILL.md).

---

## 2. Mandatory Unity Editor Interface — Unity CLI First (`com.unity.pipeline`)

Always prefer the official **Unity CLI (`unity command`)** over `unityMCP` for all live Unity Editor operations:

- Inspecting open scenes, Prefab Mode, selection, and Editor state
- Evaluating C# live without domain reloads (`script eval` / `script run`)
- Recompiling and polling compile errors (`script recompile` / `script recompile_status`)
- Checking console status and logs (`console status` / `console get`)
- Running EditMode/PlayMode tests (`test list` / `test run`)
- Driving Play Mode (`editor.playmode start/pause/stop`)
- Authoring scenes, GameObjects, prefabs, assets, and sprite slicing
- Capturing Editor screenshots (`capture game_view` / `scene_view` / `editor_window`)

### Always Pass `--project-path`
Always pass `--project-path "D:\UnityProjects\Fruited_To_Fight"` (or run from the repo root) so Unity CLI reads `Library/Pipeline/.unity-pipeline-port` directly instead of scanning running processes on Unity 6:

```powershell
unity status --project-path "D:\UnityProjects\Fruited_To_Fight"
unity command --project-path "D:\UnityProjects\Fruited_To_Fight" editor status
unity command --project-path "D:\UnityProjects\Fruited_To_Fight" console status
```

### Windows PowerShell 5.1 Quoting Rule
- For short 1-liners, avoid inner double quotes inside `--code '...'`.
- For multi-line C# or bulk Editor authoring (sprite slicing, Animator/Prefab wiring, batch inspection), write the `.cs` script **outside `Assets/`** (e.g., conversation `scratch/` directory) so it triggers no asset import or domain reload, then run:
  ```powershell
  unity command --project-path "D:\UnityProjects\Fruited_To_Fight" script eval --file "<scratch>\script.cs"
  # or named static entry point:
  unity command --project-path "D:\UnityProjects\Fruited_To_Fight" script run --file "<scratch>\Builder.cs" --entry Builder.Run
  ```

### Unity `6000.3.8f1` Version Pin (`com.unity.pipeline`)
- Keep **`"com.unity.pipeline": "1.1.0"`** in `Packages/manifest.json` while the project is on **Unity `6000.3.8f1`**.
- Do **not** upgrade to `1.2.0` on `6000.3.8f1`: `1.2.0`'s `RuntimeHitTest.cs` fails to compile (`PanelSettings.renderMode` / `PanelRenderMode.WorldSpace` inaccessible in `6000.3.8f1`).

### Unity MCP Fallback Policy
- Only fall back to **`unityMCP`** when `com.unity.pipeline` is temporarily unavailable (e.g., Safe Mode compile error blocking Pipeline server startup) or for an MCP-only integration (e.g., Blender bridge).

---

## 3. Standard Implementation & Verification Loop

1. **Query Graphify** (`query` / `explain` / `path`) to map impacted classes, events, and prefabs.
2. **Verify Unity CLI connection:**
   ```powershell
   unity status --project-path "D:\UnityProjects\Fruited_To_Fight"
   ```
3. **Implement changes** (following [`Eugene-coding-standards`](../Eugene-coding-standards/SKILL.md) and [`Scripts Folder Structure`](../Scripts%20Folder%20Structure/SKILL.md)).
4. **Recompile (when C# changed):**
   ```powershell
   unity command --project-path "D:\UnityProjects\Fruited_To_Fight" script recompile
   unity command --project-path "D:\UnityProjects\Fruited_To_Fight" script recompile_status
   ```
5. **Zero-error gate:**
   ```powershell
   unity command --project-path "D:\UnityProjects\Fruited_To_Fight" console status
   ```
   Confirm `consoleErrors: 0` and `compilationFailed: false`.
6. **Refresh Graphify:**
   ```powershell
   python -m graphify update .
   ```
