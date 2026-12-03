# FindReferences

## Overview

`find_references` is a read-only MCP tool that finds the semantic references to a symbol, including partial classes and code-behind. References are collected in every conditional compilation projection, deduplicated by file and span, and nested project > folder > file > namespace > type > member with enclosing-declaration segments.

## Interface

- `find_references` tool: `FindReferences(solutionId, symbolName, startItem = 1, maxSize = 0, countOnly = false)` (FindReferencesTool.cs - FindReferences) — annotated `ReadOnly`/`Idempotent`; `SupportsPaging=Y` per its published description.
- Name constant `FindReferencesName = "find_references"` (FindReferencesTool.cs - FindReferencesName).
- Internal pinned-model core `FindReferencesCoreAsync(SolutionModel, RoslynInstance, ...)` (FindReferencesTool.cs - FindReferencesCoreAsync) — the entry `multi_query` binds instead of the public method; its `ResponseBudget?` is binder-supplied.
- Siblings: [FindReads](../FindReads/README.md), [FindWrites](../FindWrites/README.md), [RenameSymbol](../RenameSymbol/README.md) · Parent: [References](../README.md).

## Invariants

1. **FRF-1** — Entry and snapshot capture follow the shared read-only contract [SP-1](../../../../../../docs/specs/points.md) (FindReferencesTool.cs - FindReferences, FindReferencesCoreAsync).
2. **FRF-2** — `symbolName` resolves across every projection per the shared resolution contract [SP-3](../../../../../../docs/specs/points.md) (FindReferencesTool.cs - FindReferencesCoreAsync).
3. **FRF-3** — References come from `SymbolFinder.FindReferencesAsync` in every projection and are deduplicated by file + span key, so a reference in shared (non-conditional) code is reported once even though several projections see it (FindReferencesTool.cs - FindReferencesCoreAsync).
4. **FRF-4** — For a `Dispose` target, reference locations that `SpuriousDisposeReferences.IsSpuriousAsync` classifies as plain disposable local declarations (Roslyn reports the type token) are dropped; real `using` and call references survive (FindReferencesTool.cs - FindReferencesCoreAsync).
5. **FRF-5** — Each hit nests through `EnclosingDeclaration.ResolveAsync` under the namespace and its containing-declaration segments, inside a project bucket only when the file belongs to a project; generated paths are marked by `GeneratedSource.MarkPath`, and multiple hits on one declaration collapse into pipe-delimited location lists (`AddLocation`) (FindReferencesTool.cs - FindReferencesCoreAsync).
6. **FRF-6** — The result set is every hit; rendering follows the shared paging contract [SP-5](../../../../../../docs/specs/points.md) under a `resolvedSymbol` header (FindReferencesTool.cs - FindReferencesCoreAsync).

## Side Effects

7. **FRF-7** — Read-only per the shared side-effect contract [SP-2](../../../../../../docs/specs/points.md) (FindReferencesTool.cs - FindReferences).

## Verification

- See [R-1](../../../../../../docs/specs/README.md).
- Regression tests: `Source/App/Morris.Roslynk.Tests/Features/References/FindReferencesTests`.