# GetSymbolBody

## Overview

`get_symbol_body` is a read-only MCP tool that returns the verbatim source text of a declaration: methods, constructors, properties, indexers, events, fields, local functions and types, including partial definitions and generated implementations. Razor declarations map back to their `.razor`/`.cshtml` source where a mapping exists. The text is paged with `startItem`/`maxSize`, split into parts for multi-part symbols, and countable via `countOnly`.

## Interface

- `get_symbol_body` tool: `GetSymbolBody(solutionId, symbolName, includeLeadingTrivia = false, startItem = 1, maxSize = 0, part = 0, countOnly = false)` (GetSymbolBodyTool.cs - GetSymbolBody) — annotated `ReadOnly`/`Idempotent`; `SupportsPaging=Y` per its published description.
- Name constant `GetSymbolBodyName = "get_symbol_body"` (GetSymbolBodyTool.cs - GetSymbolBodyName).
- Internal pinned-model core `GetSymbolBodyCoreAsync(SolutionModel, RoslynInstance, ...)` (GetSymbolBodyTool.cs - GetSymbolBodyCoreAsync) — the entry `multi_query` binds instead of the public method; its `ResponseBudget?` is binder-supplied.
- Siblings: [FindDefinition](../FindDefinition/README.md), [FindImplementations](../FindImplementations/README.md), [GetExpressionInfo](../GetExpressionInfo/README.md), [GetMembers](../GetMembers/README.md), [GetSymbol](../GetSymbol/README.md), [GetTypeHierarchy](../GetTypeHierarchy/README.md), [SearchSymbols](../SearchSymbols/README.md) · Parent: [Symbols](../README.md).

## Invariants

1. **GSB-1** — Entry and snapshot capture follow the shared read-only contract [SP-1](../../../../../../docs/specs/points.md) (GetSymbolBodyTool.cs - GetSymbolBody, GetSymbolBodyCoreAsync).
2. **GSB-2** — Resolution follows [SP-3](../../../../../../docs/specs/points.md) with the metadata fallback of [RES-5](../../../Infrastructure/Resolution/README.md): a metadata spelling of a symbol the solution declares in source renders from source, a genuinely metadata-only symbol is `error=NotSupported` (naming its assembly and pointing at `get_symbol`), and an unknown name is `error=NotFound` with `SymbolResolver.SuggestAsync` candidates when any exist; several declared matches are `error=Ambiguous`; `resolvedSymbol=` always echoes the canonical signature of the symbol the name resolved to (`AddResolvedHeader`) (GetSymbolBodyTool.cs - GetSymbolBodyCoreAsync).
3. **GSB-3** — A partial method, property or event contributes the defining declaration's syntax references followed by the implementation part's (`PartialDefinitionPart`/`PartialImplementationPart`), definition first, deduplicated (GetSymbolBodyTool.cs - DeclarationReferences).
4. **GSB-4** — Part building: a field symbol hoists to the whole field declaration owning the variable; `includeLeadingTrivia = true` extends the span back over leading comments, XML documentation and directives but not blank lines or indentation (GetSymbolBodyTool.cs - BuildPartsAsync, WithLeadingTrivia).
5. **GSB-5** — A declaration whose text maps into Razor source returns the mapped Razor ranges as parts (never marked generated); one with no mapping returns the generated C# with `generated=Y` and `generator=` when known (GetSymbolBodyTool.cs - BuildPartsAsync). See [RAZ-2](../../../Infrastructure/Razor/README.md).
6. **GSB-6** — Paging validation follows resolution, so a bad `part` on a nonexistent symbol is `NotFound`. Always enforced: `part` must be within `0..parts.Count`, and `startItem` 0 is treated as 1. Enforced only when `countOnly=false`: `maxSize` must be at least 0 (there is no unlimited mode), `startItem` must otherwise be at least 1, and paging with `startItem > 1` across several parts without `part=` is `Invalid`. With `countOnly=true`, `startItem` and `maxSize` are ignored and not validated (GetSymbolBodyTool.cs - RenderBodyAsync).
7. **GSB-7** — A single part, or a selected part, pages through `ItemPaging.Render`; a fitting result is byte-identical to the unpaged output — paging headers exist only when lines were dropped (GetSymbolBodyTool.cs - PagedText).
8. **GSB-8** — A multi-part listing dumps every part when it fits the response budget ceiling; otherwise it degrades to a whole-or-omitted greedy overview — parts are shown whole or listed with `lines=<n>` and `omitted=Y`, headers carry `truncated=Y` and `omittedParts=<k>`, and no part is ever cut (GetSymbolBodyTool.cs - SeveralParts, PartsOverview, PartLine).
9. **GSB-9** — `countOnly = true` returns the headers plus `count=<returned-text lines>` with no text, ignoring `startItem` and `maxSize`; when `part=0` spans several parts, every part's lines are counted (GetSymbolBodyTool.cs - RenderBodyAsync).

## Side Effects

10. **GSB-10** — Read-only per the shared side-effect contract [SP-2](../../../../../../docs/specs/points.md) (GetSymbolBodyTool.cs - GetSymbolBody).

## Verification

- See [R-1](../../../../../../docs/specs/README.md).
- Regression tests: `Source/App/Morris.Roslynk.Tests/Features/Symbols/GetSymbolBodyTests`.