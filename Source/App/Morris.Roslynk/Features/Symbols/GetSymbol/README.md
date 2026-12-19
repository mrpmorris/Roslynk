# GetSymbol

## Overview

`get_symbol` is a read-only MCP tool that returns a symbol's declaration without its implementation: location headers plus the verbatim declaration text cut before the opening brace or `=>`. Source-declared symbols render from source; metadata-only symbols report their signature, kind and assembly instead.

## Interface

- `get_symbol` tool: `GetSymbol(solutionId, symbolName)` (GetSymbolTool.cs - GetSymbol) — annotated `ReadOnly`/`Idempotent`; no paging parameters (the result is a fixed header block; the server-wide response budget backstop applies, see [OUT-1](../../../Infrastructure/Outlines/README.md)).
- Name constant `GetSymbolName = "get_symbol"` (GetSymbolTool.cs - GetSymbolName).
- Internal pinned-model core `GetSymbolCoreAsync(SolutionModel, RoslynInstance, ...)` (GetSymbolTool.cs - GetSymbolCoreAsync).
- Siblings: [FindDefinition](../FindDefinition/README.md), [FindImplementations](../FindImplementations/README.md), [GetExpressionInfo](../GetExpressionInfo/README.md), [GetMembers](../GetMembers/README.md), [GetSymbolBody](../GetSymbolBody/README.md), [GetTypeHierarchy](../GetTypeHierarchy/README.md), [SearchSymbols](../SearchSymbols/README.md) · Parent: [Symbols](../README.md).

## Invariants

1. **GSY-1** — Entry and snapshot capture follow the shared read-only contract [SP-1](../../../../../../docs/specs/points.md) (GetSymbolTool.cs - GetSymbol, GetSymbolCoreAsync).
2. **GSY-2** — `symbolName` resolves per the shared resolution contract [SP-3](../../../../../../docs/specs/points.md), with the metadata fallback of [RES-5](../../../Infrastructure/Resolution/README.md) (GetSymbolTool.cs - GetSymbolCoreAsync).
3. **GSY-3** — A source symbol reports `project`/`path`/`loc` headers (display span via `GetDisplaySpan`, `GeneratedSource.AppendHeaders` for generated trees) and a body line holding the verbatim declaration cut before its implementation (GetSymbolTool.cs - DetailLeanAsync, DeclarationHeader).
4. **GSY-4** — The cut is syntax-driven (`DeclarationHeader`): methods, constructors, delegates and local functions slice through the closing `)` of the parameter list; properties/indexers cut before `=>` or reconstruct an accessor list; events with accessors slice after the identifier; fields (including field-like events) slice from the declaration's start through to the variable's name, so a multi-declarator declaration includes its preceding declarators; a type slices before its opening brace, or is returned whole, semicolon included, when it has no body; any other declaration kind is returned whole (GetSymbolTool.cs - DeclarationHeader, TypeHeader, AccessorHeader, FieldHeader).
5. **GSY-5** — A symbol without source declarations answers `source=metadata` with `kind`, `signature` (`ToDisplayString`) and `assembly` headers instead of a body (GetSymbolTool.cs - MetadataLean).
6. **GSY-6** — The `resolvedSymbol` header echoes the canonical fully qualified signature only when the request reached the symbol as a dotted-segment suffix (`SymbolSignature.ResolvedBySuffix`); fully qualified requests keep their output unchanged (GetSymbolTool.cs - AddResolvedHeader).
7. **GSY-7** — Razor-generated declarations report display positions mapped into the Razor source via `GetDisplaySpan` (GetSymbolTool.cs - DetailLeanAsync). See [RAZ-2](../../../Infrastructure/Razor/README.md).

## Side Effects

8. **GSY-8** — Read-only per the shared side-effect contract [SP-2](../../../../../../docs/specs/points.md) (GetSymbolTool.cs - GetSymbol).

## Verification

- See [R-1](../../../../../../docs/specs/README.md).
- Regression tests: `Source/App/Morris.Roslynk.Tests/Features/Symbols/GetSymbolTests`.