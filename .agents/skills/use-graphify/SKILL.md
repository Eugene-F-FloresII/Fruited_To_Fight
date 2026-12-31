---
name: use-graphify
description: Mandatory guidelines on using the local Graphify knowledge graph and reports before implementing anything in a project that has a graphify-out/ directory, to navigate, plan, connect, and verify coding tasks.
---

# Use Graphify for Smarter Implementations

> **Mandatory in Fruited To Fight:** Whenever implementing any feature, fix, prefab wiring, animation hook, or refactor in `Fruited_To_Fight`, agents **MUST ALWAYS** query Graphify first to map class, event (`Events_*`), ScriptableObject (`*Config`), and prefab connections before writing code, and run `python -m graphify update .` afterward. Pair this skill with [`ftf-unity-cli-workflow`](../ftf-unity-cli-workflow/SKILL.md) for live Unity Editor operations via **Unity CLI** (`unity command`).

This skill guides the AI to utilize Graphify's locally generated database and report (`graphify-out/`) for understanding architecture, dependencies, and connections within the project.

## Invocation

Graphify may be installed as a Python module without a console script on PATH. If a bare
`graphify` command fails with "command not found", use `python -m graphify` instead —
every command below works identically either way.

All commands resolve `graphify-out/` **relative to the current directory**, so run them
from the project root. Running from inside `graphify-out/` fails with
`graph file not found: .../graphify-out/graphify-out/graph.json`.

## Core Directives

1. **Query the Graph Before Planning**:
   Before creating or executing any implementation plan, interrogate the graph. Prefer the
   scoped commands over reading the full report — they return a focused subgraph instead of
   tens of thousands of tokens:

   - `python -m graphify query "<question>"` — BFS traversal answering a question
   - `python -m graphify explain "<node>"` — one node, its connections, and its community
   - `python -m graphify path "<A>" "<B>"` — shortest dependency path between two nodes

   Use these to learn what components exist, which modules the code you are modifying
   belongs to, and which classes are hub nodes that a change might ripple through.

   `query` accepts `--budget N` to cap output tokens (default 2000) and `--dfs` for
   depth-first traversal.

2. **Read the Full Report Only When Needed**:
   Fall back to `graphify-out/GRAPH_REPORT.md` for broad architecture review, or when
   `query`/`explain`/`path` do not surface enough context. If `graphify-out/wiki/index.md`
   exists, use it for general navigation instead of browsing raw source. Neither is a
   substitute for the scoped queries when you have a specific question.

3. **Leverage the Knowledge Map**:
   Use the community segments in the report to find existing patterns before writing new
   code — locate a component that already does something similar and follow how it connects
   to its collaborators.

   Treat community *labels* with some skepticism. They are LLM-generated and can group
   unrelated code under a misleading name. The nodes and edges are extracted from the AST
   and are reliable; the `community=` field is a hint, not ground truth. Regenerate labels
   with `python -m graphify label .` if they look wrong.

4. **Keep the Graph Fresh**:
   - After writing or refactoring code, run `python -m graphify update .` for a quick
     incremental rebuild (AST-only, no LLM cost). Note the argument order: the path is a
     positional argument *after* the subcommand.
   - If a refactor deleted code, the rebuild may be rejected for having fewer nodes than
     before. Re-run with `--force` to overwrite.
   - For an ongoing session, suggest the user keep `python -m graphify watch .` running in
     a terminal to rebuild automatically on change.

5. **Verify Implementation Against the Graph**:
   After major modifications, update the graph and re-query the affected area to check for
   new import cycles or unintended dependencies.
