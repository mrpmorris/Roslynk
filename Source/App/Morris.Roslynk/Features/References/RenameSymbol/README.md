# RenameSymbol

## Overview

`rename_symbol` is the semantic write tool of this area: it renames a symbol and its references across partial classes, code-behind and conditional-compilation projections, keeping Razor source in sync through its generated C#. It computes the renamed solution per projection, then persists through the semantic write pipeline with stale-write protection.

## Interface

- `rename_symbol` tool: `RenameSymbol(solutionId, symbolName, newName, checkOnly = false)` (RenameSymbolTool.cs - RenameSymbol) — annotated `ReadOnly=false`, `Idempotent=false`, `Destructive=true`; no paging parameters (the result is a fixed header block).
- Name constant `RenameSymbolName = "rename_symbol"` (RenameSymbolTool.cs - RenameSymbolName).
- Siblings: [FindReads](../FindReads/README.md), [FindReferences](../FindReferences/README.md), [FindWrites](../FindWrites/README.md) · Parent: [References](../README.md).

## Invariants

1. **RNS-1** — Unlike the read-only tools, the tool captures `instance.CurrentModel` directly instead of running through `QueryExecution.QueryAsync`; `newName` is validated with `SyntaxFacts.IsValidIdentifier` before any work, failing `error=Invalid` otherwise (RenameSymbolTool.cs - RenameSymbol).
2. **RNS-2** — `symbolName` resolves across every projection per the shared resolution contract [SP-3](../../../../../../docs/specs/points.md) (RenameSymbolTool.cs - RenameSymbol).
3. **RNS-3** — If any projection copy of the target is generated-only, the rename is refused per the shared generated-code contract [SP-8](../../../../../../docs/specs/points.md), naming the generator (RenameSymbolTool.cs - RenameSymbol).
4. **RNS-4** — The renamed solution is computed by `ProjectionRenamer.RenameAsync` over one rename target per projection, so edits cover every conditional branch under shared coverage; `RazorMappingException` maps to `error=Conflict` for `TextMismatch` and `error=NotSupported` otherwise, and `RenameConflictException` maps to `error=Conflict` (RenameSymbolTool.cs - RenameSymbol). See [RAZ-2](../../../Infrastructure/Razor/README.md).
5. **RNS-5** — Persistence follows the shared write contract [SP-7](../../../../../../docs/specs/points.md); intervening edits to other files are preserved (RenameSymbolTool.cs - RenameSymbol).
6. **RNS-6** — See RNS-5.
7. **RNS-7** — `checkOnly = true` previews per the shared preview contract [SP-6](../../../../../../docs/specs/points.md) (RenameSymbolTool.cs - RenameSymbol).
8. **RNS-8** — The response carries `applied=<Y/N>`, `resolvedSymbol` holding the pre-rename canonical name, the post-publication `status`, and a `ChangedFilesOutline` of the changed paths against the post-write solution (RenameSymbolTool.cs - RenameSymbol).

## Side Effects

9. **RNS-9** — When `checkOnly` is false, writes to disk per RNS-5 (RenameSymbolTool.cs - RenameSymbol).
10. **RNS-10** — With `checkOnly = true`, preview only per RNS-7 (RenameSymbolTool.cs - RenameSymbol).

## Verification

- See [R-1](../../../../../../docs/specs/README.md).
- Regression tests: `Source/App/Morris.Roslynk.Tests/Features/References/RenameSymbolTests`.