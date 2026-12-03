# FindDefinition

## Overview

`find_definition` is a read-only MCP tool that resolves the symbol bound at a source position and reports where it is declared: `fullName` (including method/indexer parameter types), `kind`, and either project/path/loc for a source declaration or the owning assembly for metadata. Positions resolve across every conditional compilation projection, and reported spans are display positions (Razor-mapped where applicable).

## Interface

- `find_definition` tool: `FindDefinition(solutionId, filePath, line, column)` (FindDefinitionTool.cs - FindDefinition) — annotated `ReadOnly`/`Idempotent`; no paging parameters (the result is a fixed header block; the server-wide response budget backstop applies, see [OUT-1](../../../Infrastructure/Outlines/README.md)).
- Name constant `FindDefinitionName = "find_definition"` (FindDefinitionTool.cs - FindDefinitionName).
- Internal pinned-model core `FindDefinitionCoreAsync(SolutionModel, RoslynInstance, ...)` (FindDefinitionTool.cs - FindDefinitionCoreAsync).
- Siblings: [FindImplementations](../FindImplementations/README.md), [GetExpressionInfo](../GetExpressionInfo/README.md), [GetMembers](../GetMembers/README.md), [GetSymbol](../GetSymbol/README.md), [GetSymbolBody](../GetSymbolBody/README.md), [GetTypeHierarchy](../GetTypeHierarchy/README.md), [SearchSymbols](../SearchSymbols/README.md) · Parent: [Symbols](../README.md).

## Invariants

1. **FDF-1** — Entry and snapshot capture follow the shared read-only contract [SP-1](../../../../../../docs/specs/points.md) (FindDefinitionTool.cs - FindDefinition, FindDefinitionCoreAsync).
2. **FDF-2** — `filePath` resolves through `DocumentPathResolution.Of`; a fallback match adds a `resolvedPath` header and a path error fails the request. Path resolution rules are [WSP-8](../../../Infrastructure/Workspaces/README.md) (FindDefinitionTool.cs - FindDefinitionCoreAsync).
3. **FDF-3** — The position is resolved in every projection via `SymbolResolver.ResolveAtPositionAsync`; the answer is chosen per [RES-6](../../../Infrastructure/Resolution/README.md), so a position in a branch inactive in the loaded configuration can still resolve; no binding anywhere returns `error=NotFound` (FindDefinitionTool.cs - FindDefinitionCoreAsync).
4. **FDF-4** — Headers: `fullName` (`SymbolResolver.SignatureName`), `kind` (`SymbolKindText.Of`), optional `project`, solution-relative `path` and `loc` from the display span (`GetDisplaySpan`), plus `GeneratedSource.AppendHeaders` for generated trees; a symbol with no source location reports `assembly` instead (FindDefinitionTool.cs - FindDefinitionCoreAsync).

## Side Effects

5. **FDF-5** — Read-only per the shared side-effect contract [SP-2](../../../../../../docs/specs/points.md) (FindDefinitionTool.cs - FindDefinition).

## Verification

- See [R-1](../../../../../../docs/specs/README.md).
- Regression tests: `Source/App/Morris.Roslynk.Tests/Features/Symbols/FindDefinitionTests`.