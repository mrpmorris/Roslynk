# GetCallers

## Overview

`get_callers` is a read-only MCP tool that finds the members that call a given member, including the implicit calls the compiler inserts: `foreach`/`await` enumeration and awaiter members, `using` disposal, deconstruction and positional patterns, collection `Add`, operator tokens, query methods, interpolated-string handlers, implicit `base()`, and the `Length`/`Count`/indexer/`Slice` calls behind `^`, `..` and list/slice patterns. It complements `get_callees`, which excludes only the compiler-inserted plumbing — `foreach`/`await` enumeration and awaiter members, deconstruction and positional patterns, implicit `^`/`..` support and collection expressions — and reports the remaining implicit invocations (`using` disposal, collection-initializer `Add`, query methods, interpolated-string handler members, implicit `base()`, user-defined operators and conversions) as ordinary callees ([CAL-2](../../../Infrastructure/Callers/README.md)).

## Interface

- `get_callers` tool: `GetCallers(solutionId, symbolName, startItem = 1, maxSize = 0, countOnly = false)` (GetCallersTool.cs - GetCallers) — annotated `ReadOnly`/`Idempotent`; `SupportsPaging=Y` per its published description.
- Name constant `GetCallersName = "get_callers"` (GetCallersTool.cs - GetCallersName).
- Internal pinned-model core `GetCallersCoreAsync(SolutionModel, RoslynInstance, ...)` (GetCallersTool.cs - GetCallersCoreAsync) — the entry `multi_query` binds instead of the public method; its `ResponseBudget?` is binder-supplied.
- Siblings: [GetCallees](../GetCallees/README.md) · Parent: [Callers](../README.md).

## Invariants

1. **GCR-1** — Entry and snapshot capture follow the shared read-only contract [SP-1](../../../../../../docs/specs/points.md) (GetCallersTool.cs - GetCallers, GetCallersCoreAsync).
2. **GCR-2** — `symbolName` resolves across every projection per the shared resolution contract [SP-3](../../../../../../docs/specs/points.md) (GetCallersTool.cs - GetCallersCoreAsync).
3. **GCR-3** — Per projection the tool merges two sources: `SymbolFinder.FindCallersAsync` (explicit calls plus the compiler-inserted calls Roslyn indexes) and `ImplicitCallerScan.CallersAsync`, which adds the remaining implicit calls gated on the target's shape so ordinary targets pay nothing (GetCallersTool.cs - GetCallersCoreAsync).
4. **GCR-4** — For a `Dispose` target, callers whose every location `SpuriousDisposeReferences.AreAllSpuriousAsync` classifies as a plain disposable local declaration are dropped; real `using` and call references survive (GetCallersTool.cs - GetCallersCoreAsync).
5. **GCR-5** — Callers are unioned across all projections per the shared union contract [SP-4](../../../../../../docs/specs/points.md), after `CallerSymbol.Normalize` (GetCallersTool.cs - GetCallersCoreAsync).
6. **GCR-6** — Placement via `SymbolPlacement.Place` and paged rendering per the shared paging contract [SP-5](../../../../../../docs/specs/points.md) under a `resolvedSymbol` header; body layout per the published `[Description]` (GetCallersTool.cs - GetCallersCoreAsync).

## Side Effects

7. **GCR-7** — Read-only per the shared side-effect contract [SP-2](../../../../../../docs/specs/points.md) (GetCallersTool.cs - GetCallers).

## Verification

- See [R-1](../../../../../../docs/specs/README.md).
- Regression tests: `Source/App/Morris.Roslynk.Tests/Features/Callers/GetCallersTests`.