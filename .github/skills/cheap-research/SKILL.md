---
name: cheap-research
description: Minimize token spend when exploring an unfamiliar codebase or feature area. Use for any task that starts with locating symbols, pipelines, or architecture.
---

# Cheap research

Goal: spend tokens on one narrow answer, not on reading whole files.

## Procedure

1. **Map first.** Read the project map (e.g. `.github/CODEBASE_MAP.md`) before source. If no map exists, build a compact one while working.
2. **Locate before reading.** Grep the symbol index (e.g. `.github/CODEBASE_INDEX.txt`) or use code intelligence/`grep -n` with a narrow pattern and path/glob. Get file + line numbers. Regenerate a missing/stale index with `python build_index.py <source_root> <output> .cs` (script ships with this skill; adjust the extension/regex for other languages).
3. **Read ranges, not files.** `view` only the matched range, ±20 lines. Whole-file reads only when >70% of the file is needed, and only for small core files.
4. **Read the base, not the instances.** For many subclasses/variants, read the base class + one representative subclass; grep exact names to confirm differences.
5. **Delegate mechanical search only.** File discovery, signature extraction, call-site lists can go to a search-only subagent requesting paths/ranges/snippets. Keep reasoning and debugging in the main agent.
6. **Record once.** Put durable findings (ownership, pipelines, pitfalls, ambiguous terms) into `.github/CODEBASE_MAP.md` or an instruction/skill; update the relevant lines instead of appending duplicates.
7. **Prune.** Delete stale/duplicated lines during updates. Keep the map to entry points and flows, not an inventory.

## Right vs wrong

Wrong: read `World.cs`, `Entity.cs`, `StructureMachine.cs`, `Particle.cs` end to end to add placement feedback.

Right: read the placement section of the map → grep `Terraform.Place` / `SetBlock` / `SwingIntoPlace` → view only those ranges → read `World.SetBlock` and `StructureMachine` sway block only.

## Budget heuristics

- First pass per task: ≤ 3 searches + 2 narrow range reads before editing.
- Stop searching once the mutation pipeline is known end-to-end.
- If you read >150 lines from a file, extract its key symbols/ranges into the map so the next session does not repeat it.
