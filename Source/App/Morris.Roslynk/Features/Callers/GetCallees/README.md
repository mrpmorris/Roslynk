# GetCallees

## Overview

`get_callees` is a read-only MCP tool that lists the methods, constructors, property/event accessors and operators that one member of the loaded solution calls. It resolves the requested symbol in every conditional compilation projection, unions the callees by stable symbol identity, and renders them as a paged outline. Its counterpart in this area, `get_callers`, answers the inverse question and also covers compiler-inserted implicit calls.

## Interface

- `get_callees` tool: `GetCallees(solutionId, symbolName, excludeExternal = false, startItem = 1, maxSize = 0, countOnly = false)` (GetCalleesTool.cs - GetCallees) — annotated `ReadOnly`/`Idempotent`; `SupportsPaging=Y` per its published description.
- Name constant `GetCalleesName = "get_callees"` (GetCalleesTool.cs - GetCalleesName).
- Internal pinned-model core `GetCalleesCoreAsync(SolutionModel, RoslynInstance, ...)` (GetCalleesTool.cs - GetCalleesCoreAsync) — the entry `multi_query` binds instead of the public method; its `ResponseBudget?` is binder-supplied.
- Siblings: [GetCallers](../GetCallers/README.md) · Parent: [Callers](../README.md).

## Invariants

1. **GCA-1** — Entry and snapshot capture follow the shared read-only contract [SP-1](../../../../../../docs/specs/points.md); the `Indexing` error names `instance.LoadedProjects` (GetCalleesTool.cs - GetCallees, GetCalleesCoreAsync).
2. **GCA-2** — `symbolName` resolves across every projection per the shared resolution contract [SP-3](../../../../../../docs/specs/points.md) (GetCalleesTool.cs - GetCalleesCoreAsync).
3. **GCA-3** — Callees are unioned across all projections per the shared union contract [SP-4](../../../../../../docs/specs/points.md) (GetCalleesTool.cs - GetCalleesCoreAsync).
4. **GCA-4** — `excludeExternal = true` drops callees for which `CalleePlacement.IsExternal` holds, before placement (GetCalleesTool.cs - GetCalleesCoreAsync).
5. **GCA-5** — Paged rendering follows the shared paging contract [SP-5](../../../../../../docs/specs/points.md) under a `resolvedSymbol` header; body layout per the published `[Description]` (GetCalleesTool.cs - GetCalleesCoreAsync).
6. **GCA-6** — Which implicit calls are excluded, and when parameter types are emitted, follow the published `[Description]` (GetCalleesTool.cs - GetCallees).

## Side Effects

7. **GCA-7** — Read-only per the shared side-effect contract [SP-2](../../../../../../docs/specs/points.md) (GetCalleesTool.cs - GetCallees).

## Verification

- See [R-1](../../../../../../docs/specs/README.md).
- Regression tests: `Source/App/Morris.Roslynk.Tests/Features/Callers/GetCalleesTests`.