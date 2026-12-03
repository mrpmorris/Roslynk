# RemoveUnusedUsings

MCP write tool `remove_unused_usings`: removes unnecessary using directives (CS8019) solution-wide or in one file, including Razor `@using` lines. The compiler's CS8019 selects the files worth touching; each is rewritten by Roslyn's IDE0005 fix when available, or syntactically otherwise.

## Interface

- `RemoveUnusedUsingsTool` - sealed MCP tool class (`[McpServerToolType]`) publishing `remove_unused_usings` as a destructive but idempotent write (RemoveUnusedUsingsTool.cs - RemoveUnusedUsingsTool)
- `RemoveUnusedUsingsName` - tool name constant, value `"remove_unused_usings"` (RemoveUnusedUsingsTool.cs - RemoveUnusedUsingsName)
- `RemoveUnusedUsings(solutionId, filePath, checkOnly, cancellationToken)` - tool method; `filePath` omitted cleans the whole solution (RemoveUnusedUsingsTool.cs - RemoveUnusedUsings)
- Response outline: `applied`, `removedCount`, optional `resolvedPath` and changed-file lines; outline protocol per [OUT-1](../../../Infrastructure/Outlines/README.md), MCP publication per [REG-1](../../../README.md)
- Parent contract: [Usings](../README.md)

## Invariants

1. **RUU-1** - CS8019 only selects the files worth rewriting; the rewrite prefers Roslyn's IDE0005 fix (`UnnecessaryImportIds` = `IDE0005`/`IDE0005_gen`, discovered through `CodeActionService`), which gets surrounding trivia right; when the IDE0005 analyzer is not referenced by the project, `RemoveByHandAsync` removes the directives syntactically with `KeepUnbalancedDirectives | KeepLeadingTrivia`, so a comment or conditional directive above a using survives (RemoveUnusedUsingsTool.cs - RemoveUnusedUsings, TryFixAsync, RemoveByHandAsync).
2. **RUU-2** - Only editable on-disk sources are touched: `IsEditableSource` requires a `.cs` path outside `bin`/`obj` and rejects generated suffixes (`.g.cs`, `.g.i.cs`, `.designer.cs`, `.generated.cs`) (RemoveUnusedUsingsTool.cs - IsEditableSource, GeneratedSuffixes).
3. **RUU-3** - Razor `@using` lines never come from CS8019 (the compiler reports no such id in generated code): they are removed through `RazorUnusedUsings.RemoveAsync`, for the targeted file or for every compiled `.razor`/`.cshtml` source when `filePath` is omitted; `_Imports.razor`/`_ViewImports.cshtml` imports files are left alone (`RazorSourcesAsync` applies `RazorUnusedUsings.IsImportsFile`) - see [RAZ-2](../../../Infrastructure/Razor/README.md) (RemoveUnusedUsingsTool.cs - RemoveUnusedUsings, RazorSourcesAsync).
4. **RUU-4** - Targeting is exclusive: a targeted Razor file runs only the Razor analysis and a targeted `.cs` file only the CS8019 loop; with `filePath` omitted both passes run (RemoveUnusedUsingsTool.cs - RemoveUnusedUsings).
5. **RUU-5** - Nothing to remove is a no-op: `removedCount=0` returns `applied=N` without queueing any write, so reruns are safe (published `Idempotent=true`); `checkOnly` previews per the shared preview contract [SP-6](../../../../../../docs/specs/points.md) with `applied=N` (RemoveUnusedUsingsTool.cs - RemoveUnusedUsings).
6. **RUU-6** - A pending first load returns `Indexing`; persistence follows the shared write contract [SP-7](../../../../../../docs/specs/points.md) (RemoveUnusedUsingsTool.cs - RemoveUnusedUsings).

## Side Effects

1. **RUU-7** - Without `checkOnly` and with `removedCount > 0`, writes to disk per RUU-6 (RemoveUnusedUsingsTool.cs - RemoveUnusedUsings).

## Verification

- See [R-1](../../../../../../docs/specs/README.md).
- Focused tests: `Source/App/Morris.Roslynk.Tests/Features/Usings/RemoveUnusedUsingsTests`.