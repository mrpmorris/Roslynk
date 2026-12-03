# GetTypeHierarchy

## Overview

`get_type_hierarchy` is a read-only MCP tool that returns a type's base types (metadata bases included), its implemented interfaces, and the derived types known across every conditional compilation projection. Output is three ordered sections rendered as a paged outline.

## Interface

- `get_type_hierarchy` tool: `GetTypeHierarchy(solutionId, symbolName, startItem = 1, maxSize = 0, countOnly = false)` (GetTypeHierarchyTool.cs - GetTypeHierarchy) — annotated `ReadOnly`/`Idempotent`; `SupportsPaging=Y` per its published description.
- Name constant `GetTypeHierarchyName = "get_type_hierarchy"` (GetTypeHierarchyTool.cs - GetTypeHierarchyName).
- Internal pinned-model core `GetTypeHierarchyCoreAsync(SolutionModel, RoslynInstance, ...)` (GetTypeHierarchyTool.cs - GetTypeHierarchyCoreAsync) — the entry `multi_query` binds instead of the public method; its `ResponseBudget?` is binder-supplied.
- Siblings: [FindDefinition](../FindDefinition/README.md), [FindImplementations](../FindImplementations/README.md), [GetExpressionInfo](../GetExpressionInfo/README.md), [GetMembers](../GetMembers/README.md), [GetSymbol](../GetSymbol/README.md), [GetSymbolBody](../GetSymbolBody/README.md), [SearchSymbols](../SearchSymbols/README.md) · Parent: [Symbols](../README.md).

## Invariants

1. **GTH-1** — Entry and snapshot capture follow the shared read-only contract [SP-1](../../../../../../docs/specs/points.md) (GetTypeHierarchyTool.cs - GetTypeHierarchy, GetTypeHierarchyCoreAsync).
2. **GTH-2** — Only source-declared named types resolve (`includeMetadata: false`, `accept: symbol => symbol is INamedTypeSymbol`); match and no-match handling per the shared resolution contract [SP-3](../../../../../../docs/specs/points.md) (GetTypeHierarchyTool.cs - GetTypeHierarchyCoreAsync).
3. **GTH-3** — Base types walk `BaseType` to the root (metadata bases included); interfaces are `AllInterfaces` deduplicated and ordered by fully-qualified name (GetTypeHierarchyTool.cs - GetTypeHierarchyCoreAsync).
4. **GTH-4** — Derived types union `SymbolFinder.FindDerivedClassesAsync` over every projection copy of the type, deduplicated by fully-qualified name and ordered, so a derived type that compiles only in a branch inactive in the loaded configuration is still listed (GetTypeHierarchyTool.cs - GetTypeHierarchyCoreAsync).
5. **GTH-5** — Sections `base`, `interfaces` and `derived` are omitted when empty; entries are `<typeKind>,<fully-qualified name>`; paging follows the shared paging contract [SP-5](../../../../../../docs/specs/points.md), items carrying their section as the open container line so whole entries page under the `resolvedType` header (GetTypeHierarchyTool.cs - Collect, Section, GetTypeHierarchyCoreAsync).

## Side Effects

6. **GTH-6** — Read-only per the shared side-effect contract [SP-2](../../../../../../docs/specs/points.md) (GetTypeHierarchyTool.cs - GetTypeHierarchy).

## Verification

- See [R-1](../../../../../../docs/specs/README.md).
- Regression tests: `Source/App/Morris.Roslynk.Tests/Features/Symbols/GetTypeHierarchyTests`.