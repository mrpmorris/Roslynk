# FindImplementations

## Overview

`find_implementations` is a read-only MCP tool that lists the implementations and overrides of an interface, an interface member or an abstract member. It resolves the target across every conditional compilation projection and unions the implementors by stable symbol identity, so implementors declared in inactive branches still appear.

## Interface

- `find_implementations` tool: `FindImplementations(solutionId, symbolName, startItem = 1, maxSize = 0, countOnly = false)` (FindImplementationsTool.cs - FindImplementations) — annotated `ReadOnly`/`Idempotent`; `SupportsPaging=Y` per its published description.
- Name constant `FindImplementationsName = "find_implementations"` (FindImplementationsTool.cs - FindImplementationsName).
- Internal pinned-model core `FindImplementationsCoreAsync(SolutionModel, RoslynInstance, ...)` (FindImplementationsTool.cs - FindImplementationsCoreAsync) — the entry `multi_query` binds instead of the public method; its `ResponseBudget?` is binder-supplied.
- Siblings: [FindDefinition](../FindDefinition/README.md), [GetExpressionInfo](../GetExpressionInfo/README.md), [GetMembers](../GetMembers/README.md), [GetSymbol](../GetSymbol/README.md), [GetSymbolBody](../GetSymbolBody/README.md), [GetTypeHierarchy](../GetTypeHierarchy/README.md), [SearchSymbols](../SearchSymbols/README.md) · Parent: [Symbols](../README.md).

## Invariants

1. **FIM-1** — Entry and snapshot capture follow the shared read-only contract [SP-1](../../../../../../docs/specs/points.md) (FindImplementationsTool.cs - FindImplementations, FindImplementationsCoreAsync).
2. **FIM-2** — `symbolName` resolves per the shared resolution contract [SP-3](../../../../../../docs/specs/points.md), except zero matches return `error=NotFound` without suggestion candidates, unlike several sibling tools (FindImplementationsTool.cs - FindImplementationsCoreAsync).
3. **FIM-3** — Implementors come from `SymbolFinder.FindImplementationsAsync` run in every projection, unioned per the shared union contract [SP-4](../../../../../../docs/specs/points.md), so the placement always describes a signature that bound (FindImplementationsTool.cs - FindImplementationsCoreAsync).
4. **FIM-4** — Rendering follows the shared paging contract [SP-5](../../../../../../docs/specs/points.md) under a `resolvedSymbol` header; body layout per the published `[Description]` (FindImplementationsTool.cs - FindImplementationsCoreAsync).

## Side Effects

5. **FIM-5** — Read-only per the shared side-effect contract [SP-2](../../../../../../docs/specs/points.md) (FindImplementationsTool.cs - FindImplementations).

## Verification

- See [R-1](../../../../../../docs/specs/README.md).
- Regression tests: `Source/App/Morris.Roslynk.Tests/Features/Symbols/FindImplementationsTests`.