# Features

## Overview

The `[McpServerToolType]` feature tool slices of the engine, one folder per tool group, each tool at `<Area>/<Operation>/<Operation>Tool.cs` (MultiQuery is a flatter slice) (composition: [Morris.Roslynk](../README.md)). Every tool renders through the shared outline protocol ([OUT-1](../Infrastructure/Outlines/README.md)); the cross-cutting tool contracts are the shared points [SP-1](../../../../docs/specs/points.md)–[SP-8](../../../../docs/specs/points.md).

## Subdirectories & Boundaries

- Callers: [Callers](Callers/README.md) - `get_callees` and `get_callers`: the call graph in both directions, implicit calls included on the callers side.
- CodeActions: [CodeActions](CodeActions/README.md) - `get_code_actions`, `apply_code_action`, `apply_code_fix`: opaque action ids minted once and re-resolved on apply.
- Conditionals: [Conditionals](Conditionals/README.md) - `find_dead_conditionals`: branches no checked configuration compiles.
- DeadCode: [DeadCode](DeadCode/README.md) - `find_dead_code`: a conservative unreferenced-declaration scan with confidence reasons.
- Diagnostics: [Diagnostics](Diagnostics/README.md) - `get_diagnostics`: queued compiler/analyzer diagnostics with response-only filters.
- MultiQuery: [MultiQuery](MultiQuery/README.md) - `multi_query`: batched read-only operations against one pinned snapshot, budget-selected and framed.
- Patching: [Patching](Patching/README.md) - `apply_patch`: content-anchored unified diffs against current disk text.
- Refactorings: [Refactorings](Refactorings/README.md) - `extract_method`: Roslyn-driven extraction persisted through the write pipeline.
- References: [References](References/README.md) - `find_references`, `find_reads`, `find_writes`, `rename_symbol`: reference finding and multi-projection renaming.
- Signatures: [Signatures](Signatures/README.md) - `change_signature`: adds an optional parameter to one ordinary method or local function; `rename_parameter`: renames a parameter across the declaration's override/interface/partial family.
- Solutions: [Solutions](Solutions/README.md) - `open_solution`, `reload_solution`, `get_solution_status`: the solution lifecycle tools.
- Symbols: [Symbols](Symbols/README.md) - the name- and position-based inspection tools (search, hierarchy, members, declarations, bodies, definitions, expression facts).
- Usings: [Usings](Usings/README.md) - `remove_unused_usings`: CS8019 and Razor `@using` cleanup.