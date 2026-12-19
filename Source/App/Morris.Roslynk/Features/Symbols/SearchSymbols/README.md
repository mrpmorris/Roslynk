# SearchSymbols

## Overview

`search_symbols` is a read-only MCP tool that searches source symbol names by a filter, including source-generated declarations and local functions nested under their declaring member. Results nest project > folder > file > namespace > type > member, and an optional `kinds` filter selects the outline kinds to keep.

## Interface

- `search_symbols` tool: `SearchSymbols(solutionId, symbolNameFilter, kinds = null, startItem = 1, maxSize = 0, countOnly = false)` (SearchSymbolsTool.cs - SearchSymbols) — annotated `ReadOnly`/`Idempotent`; `SupportsPaging=Y` per its published description.
- Name constant `SearchSymbolsName = "search_symbols"` (SearchSymbolsTool.cs - SearchSymbolsName).
- Internal pinned-model core `SearchSymbolsCoreAsync(SolutionModel, RoslynInstance, ...)` (SearchSymbolsTool.cs - SearchSymbolsCoreAsync) — the entry `multi_query` binds instead of the public method; its `ResponseBudget?` is binder-supplied.
- Siblings: [FindDefinition](../FindDefinition/README.md), [FindImplementations](../FindImplementations/README.md), [GetExpressionInfo](../GetExpressionInfo/README.md), [GetMembers](../GetMembers/README.md), [GetSymbol](../GetSymbol/README.md), [GetSymbolBody](../GetSymbolBody/README.md), [GetTypeHierarchy](../GetTypeHierarchy/README.md) · Parent: [Symbols](../README.md).

## Invariants

1. **SS-1** — The `kinds` filter is validated through `SymbolKinds.Parse` before any other work — even before the `Indexing` check — so an unknown kind name is `error=Invalid` naming the caller's mistake rather than an empty result: `SymbolKinds.Parse` throws `FormatException`, which the shared exception mapping in `RoslynkTool.ToError` (used by the tool wrapper and by `multi_query`'s slot catch) turns into `Invalid` (SymbolKinds.cs - Parse; RoslynkTool.cs - ToError).
2. **SS-2** — Filter semantics: a bare name is a case-insensitive substring of the symbol's own name; a dotted name is container-qualified — the last segment matches the symbol name and the preceding segments must be a whole-segment suffix of its containing type/namespace chain (`SymbolSignature` parsing and `ContainerQualifiedMatches`) (SearchSymbolsTool.cs - SearchSymbolsCoreAsync).
3. **SS-3** — Per projection, matches come from three sources: `SymbolFinder.FindSourceDeclarationsAsync`, `SourceGeneratedDeclarations.FindAsync` (generated declarations are asked for directly because Roslyn's declaration search covers them only alongside a matching hand-written declaration), and `LocalFunctions.FindAllAsync` (a syntax walk, since local functions are not in the declaration index) (SearchSymbolsTool.cs - SearchSymbolsCoreAsync). See [RES-2](../../../Infrastructure/Resolution/README.md).
4. **SS-4** — Matches are deduplicated across projections per the shared union contract [SP-4](../../../../../../docs/specs/points.md), so a degraded rendering never wins; the `kinds` filter then applies to the deduplicated set (SearchSymbolsTool.cs - SearchSymbolsCoreAsync).
5. **SS-5** — The result set is every match of the requested kinds; rendering follows the shared paging contract [SP-5](../../../../../../docs/specs/points.md), `count=` naming the filtered set's size (SearchSymbolsTool.cs - SearchSymbolsCoreAsync).

## Side Effects

6. **SS-6** — Read-only per the shared side-effect contract [SP-2](../../../../../../docs/specs/points.md) (SearchSymbolsTool.cs - SearchSymbols).

## Verification

- See [R-1](../../../../../../docs/specs/README.md).
- Regression tests: `Source/App/Morris.Roslynk.Tests/Features/Symbols/SearchSymbolsTests`.