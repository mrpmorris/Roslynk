# FindWrites

## Overview

`find_writes` is a read-only MCP tool that finds the writes to a field, property or parameter — assignment, compound assignment, increment, `ref`, `out` and object-initializer targets. It is a thin delegate over the shared access query, filtered to write accesses; its body follows the `find_references` outline with one location per leaf.

## Interface

- `find_writes` tool: `FindWrites(solutionId, symbolName, startItem = 1, maxSize = 0, countOnly = false)` (FindWritesTool.cs - FindWrites) — annotated `ReadOnly`/`Idempotent`; `SupportsPaging=Y` per its published description.
- Name constant `FindWritesName = "find_writes"` (FindWritesTool.cs - FindWritesName).
- Internal pinned-model core `FindWritesCoreAsync(SolutionModel, RoslynInstance, ...)` (FindWritesTool.cs - FindWritesCoreAsync) — a pure delegate to the access query; the entry `multi_query` binds.
- Siblings: [FindReads](../FindReads/README.md), [FindReferences](../FindReferences/README.md), [RenameSymbol](../RenameSymbol/README.md) · Parent: [References](../README.md).

## Invariants

1. **FRW-1** — Entry and snapshot capture follow the shared read-only contract [SP-1](../../../../../../docs/specs/points.md); the core delegates the whole query to `AccessQuery.RunAsync(..., AccessKindText.IsWrite, ...)` with the model, instance, resolver and projection service, so resolution, projection coverage, placement and paging are [ACC-1](../../../Infrastructure/Accesses/README.md)–[ACC-9](../../../Infrastructure/Accesses/README.md) (FindWritesTool.cs - FindWrites, FindWritesCoreAsync).
2. **FRW-2** — The `symbolName` parameter carries the shared access contract description (`OutlineDescriptions.AccessSymbolName`); which usages count as writes is [ACC-3](../../../Infrastructure/Accesses/README.md) (FindWritesTool.cs - FindWrites).
3. **FRW-3** — Body layout per [ACC-8](../../../Infrastructure/Accesses/README.md) and the published `[Description]` (FindWritesTool.cs - FindWrites).

## Side Effects

4. **FRW-4** — Read-only per the shared side-effect contract [SP-2](../../../../../../docs/specs/points.md) (FindWritesTool.cs - FindWrites).

## Verification

- See [R-1](../../../../../../docs/specs/README.md).
- Regression tests: `Source/App/Morris.Roslynk.Tests/Features/References/AccessTests` (`FindReadsAndWritesTests.cs`).