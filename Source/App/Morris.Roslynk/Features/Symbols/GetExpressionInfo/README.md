# GetExpressionInfo

## Overview

`get_expression_info` is a read-only MCP tool that returns the compiler's facts about the expression at a source position: types with nullable annotations, nullability, conversion classification, constant value, the bound symbol with its origin, and the XML documentation summary. It also recognizes declared names (locals, parameters, fields, properties, methods, types, `foreach`/pattern variables), and it accepts C#, `.razor` and `.cshtml` positions.

## Interface

- `get_expression_info` tool: `GetExpressionInfo(solutionId, filePath, line, column)` (GetExpressionInfoTool.cs - GetExpressionInfo) — annotated `ReadOnly`/`Idempotent`; no paging parameters (the result is a fixed header block; the server-wide response budget backstop applies, see [OUT-1](../../../Infrastructure/Outlines/README.md)).
- Name constant `GetExpressionInfoName = "get_expression_info"` (GetExpressionInfoTool.cs - GetExpressionInfoName).
- Internal constants `MaxExpressionTextLength = 200`, `MaxDocumentationLength = 400` and `Unavailable = "none"` (GetExpressionInfoTool.cs - MaxExpressionTextLength, MaxDocumentationLength, Unavailable).
- Internal pinned-model core `GetExpressionInfoCoreAsync(SolutionModel, RoslynInstance, ...)` (GetExpressionInfoTool.cs - GetExpressionInfoCoreAsync); helpers `FindExpression` and `FindDeclaredName` are also internal (GetExpressionInfoTool.cs - FindExpression, FindDeclaredName).
- Siblings: [FindDefinition](../FindDefinition/README.md), [FindImplementations](../FindImplementations/README.md), [GetMembers](../GetMembers/README.md), [GetSymbol](../GetSymbol/README.md), [GetSymbolBody](../GetSymbolBody/README.md), [GetTypeHierarchy](../GetTypeHierarchy/README.md), [SearchSymbols](../SearchSymbols/README.md) · Parent: [Symbols](../README.md).

## Invariants

1. **GEI-1** — Entry and snapshot capture follow the shared read-only contract [SP-1](../../../../../../docs/specs/points.md); the document resolves through `RazorSourceDocument.ResolveWithErrorAsync` (C#, Razor or CSHTML), and a `line`/`column` outside the document returns `error=NotFound` (GetExpressionInfoTool.cs - GetExpressionInfo, GetExpressionInfoCoreAsync).
2. **GEI-2** — The position is tried in each projection: it is mapped into the projection's document (`RazorSourceDocument.MapToDocumentAsync`), and the first projection that yields an expression (`FindExpression`) or a declared name (`FindDeclaredName`) answers; code in a branch inactive in the loaded configuration is disabled trivia in the base projection but resolves where that branch is active; no hit anywhere returns `error=NotFound` with guidance (GetExpressionInfoTool.cs - GetExpressionInfoCoreAsync).
3. **GEI-3** — `FindExpression` widens a name to the construct an editor means — a member name reports its whole member access, a called name its invocation, a created type its object creation — and `TokenAt` accepts a position directly after a token (GetExpressionInfoTool.cs - FindExpression, TokenAt).
4. **GEI-4** — Declared names report `declaration=Y` with `expr`/`exprKind`, the declared type (a method's return type), declared nullability (initializer flow state when an initializer exists) and the constant value of a const local/field (GetExpressionInfoTool.cs - DescribeDeclaration).
5. **GEI-5** — Expression facts come from the semantic model: `type`/`convertedType` (distinguished only when they differ), `nullability` as annotation/flowState, `conversion` classified by `ConversionText`, `constant`, and `symbol`/`symbolKind` with an `instantiation` header for constructed generics and reduced extension methods; `origin=source` adds `symbolPath`/`symbolLoc`, `origin=metadata` adds `assembly`, and a `doc` header carries the XML summary with cref references rendered as pointed-at names (GetExpressionInfoTool.cs - Describe, AppendSymbol, ConversionText, DocumentationSummary, CrefText).
6. **GEI-6** — A binding failure reports `symbol=none` plus `candidateReason` and pipe-delimited distinct `candidates` (`OutlineBuilder.LocationSeparator`) (GetExpressionInfoTool.cs - Describe).
7. **GEI-7** — Truncation and absence: `expr` is cut at `MaxExpressionTextLength` (200) with an ellipsis, `doc` at `MaxDocumentationLength` (400), and a `type`, `constant`, `symbol` or `conversion` the compiler does not supply is reported as `none` rather than guessed, while `convertedType`, `doc` or `origin`/`assembly` are omitted when absent and a `conversion` header is also omitted for an identity conversion that leaves the type unchanged (GetExpressionInfoTool.cs - Truncate, Unavailable, ConversionText).
8. **GEI-8** — Razor positions are resolved and mapped through the `RazorSourceDocument` seam, verified positions only (GetExpressionInfoTool.cs - GetExpressionInfoCoreAsync). See [RAZ-2](../../../Infrastructure/Razor/README.md).

## Side Effects

9. **GEI-9** — Read-only per the shared side-effect contract [SP-2](../../../../../../docs/specs/points.md) (GetExpressionInfoTool.cs - GetExpressionInfo).

## Verification

- See [R-1](../../../../../../docs/specs/README.md).
- Regression tests: `Source/App/Morris.Roslynk.Tests/Features/Symbols/GetExpressionInfoTests`.