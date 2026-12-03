# FindReads

## Overview

`find_reads` is a read-only MCP tool that finds the reads of a field, property or parameter, including compound assignments, increments and `ref` usage. It is a thin delegate over the shared access query, filtered to read accesses; its body follows the `find_references` outline with one location per leaf.

## Interface

- `find_reads` tool: `FindReads(solutionId, symbolName, startItem = 1, maxSize = 0, countOnly = false)` (FindReadsTool.cs - FindReads) — annotated `ReadOnly`/`Idempotent`; `SupportsPaging=Y` per its published description.
- Name constant `FindReadsName = "find_reads"` (FindReadsTool.cs - FindReadsName).
- Internal pinned-model core `FindReadsCoreAsync(SolutionModel, RoslynInstance, ...)` (FindReadsTool.cs - FindReadsCoreAsync) — a pure delegate to the access query; the entry `multi_query` binds.
- Siblings: [FindReferences](../FindReferences/README.md), [FindWrites](../FindWrites/README.md), [RenameSymbol](../RenameSymbol/README.md) · Parent: [References](../README.md).

## Invariants

1. **FRD-1** — Entry and snapshot capture follow the shared read-only contract [SP-1](../../../../../../docs/specs/points.md); the core delegates the whole query to `AccessQuery.RunAsync(..., AccessKindText.IsRead, ...)` with the model, instance, resolver and projection service, so resolution, projection coverage, placement and paging are [ACC-1](../../../Infrastructure/Accesses/README.md)–[ACC-9](../../../Infrastructure/Accesses/README.md) (FindReadsTool.cs - FindReads, FindReadsCoreAsync).
2. **FRD-2** — The `symbolName` parameter carries the shared access contract description (`OutlineDescriptions.AccessSymbolName`); which usages count as reads is [ACC-3](../../../Infrastructure/Accesses/README.md) (FindReadsTool.cs - FindReads).
3. **FRD-3** — Body layout per [ACC-8](../../../Infrastructure/Accesses/README.md) and the published `[Description]` (FindReadsTool.cs - FindReads).

## Side Effects

4. **FRD-4** — Read-only per the shared side-effect contract [SP-2](../../../../../../docs/specs/points.md) (FindReadsTool.cs - FindReads).

## Verification

- See [R-1](../../../../../../docs/specs/README.md).
- Regression tests: `Source/App/Morris.Roslynk.Tests/Features/References/AccessTests` (`FindReadsAndWritesTests.cs`).