# ApplyCodeFix

MCP write tool `apply_code_fix`: fixes one diagnostic identified by id and 1-based position, using `get_diagnostics` output as input. The fix is discovered fresh through `CodeActionService`, Razor inputs are mapped through the Razor seams, and the result persists through the semantic write pipeline.

## Interface

- `ApplyCodeFixTool` - sealed MCP tool class (`[McpServerToolType]`) publishing `apply_code_fix` as a destructive, non-idempotent write (ApplyCodeFixTool.cs - ApplyCodeFixTool)
- `ApplyCodeFixName` - tool name constant, value `"apply_code_fix"` (ApplyCodeFixTool.cs - ApplyCodeFixName)
- `ApplyCodeFix(solutionId, filePath, diagnosticId, line, column, checkOnly, cancellationToken)` - tool method; applies the fix, or with `checkOnly=true` previews the changed paths without writing (ApplyCodeFixTool.cs - ApplyCodeFix)
- `Contains(RazorSourceDocument, Location, LinePosition)` - private helper deciding whether the position lies within the diagnostic, ends included, using `GetMappedLineSpan` for Razor (ApplyCodeFixTool.cs - Contains)
- Response outline: `applied`, `action` (fix title), optional `resolvedPath` and changed-file lines; outline protocol per [OUT-1](../../../Infrastructure/Outlines/README.md), MCP publication per [REG-1](../../../README.md)
- Parent contract: [CodeActions](../README.md)
- Sibling contracts: [ApplyCodeAction](../ApplyCodeAction/README.md), [GetCodeActions](../GetCodeActions/README.md)

## Invariants

1. **ACF-1** - Entry is `InstanceRegistry.GetOrBeginAsync` followed by a single `instance.CurrentModel` capture; a pending first load returns `Indexing`, and `line`/`column` below 1 return `Invalid` (positions are 1-based: `LinePosition(line - 1, column - 1)`) (ApplyCodeFixTool.cs - ApplyCodeFix).
2. **ACF-2** - The diagnostic must match on id and location: candidates from `DocumentDiagnosticsProvider.GetForDocumentAsync` are filtered to the requested id, `source.MapsToSource(candidate.Location)`, and containment of the caller's position (`Contains`); the shortest matching span wins, and no match returns `NotFound` (ApplyCodeFixTool.cs - ApplyCodeFix, Contains).
3. **ACF-3** - For a Razor file with a non-import fix, discovery runs on the generated document at the matched diagnostic's span (the `source.MapToDocumentAsync` result is not used); conflict candidates are encoded through the .razor/.cshtml source path, not the generated path (ApplyCodeFixTool.cs - ApplyCodeFix).
4. **ACF-4** - CS8019/IDE0005 on a Razor file never reach action discovery: `RazorUnusedUsings.RemoveAsync(line: position.Line)` performs the `@using` removal, because the compiler reports neither id in generated code; zero removals return `NotFound` (ApplyCodeFixTool.cs - ApplyCodeFix).
5. **ACF-5** - Several distinct fixes (deduplicated by `CodeActionService.KeyOf`) return `Conflict` with `candidate=<actionId>,<kind>,<diagnosticId> <title>` lines; the tool never picks one itself - the caller applies the chosen id through `apply_code_action`; no registered fix returns `NotSupported`, and a fix that changes nothing returns `Conflict` without candidates (ApplyCodeFixTool.cs - ApplyCodeFix).
6. **ACF-6** - Razor folding per [RAZ-2](../../../Infrastructure/Razor/README.md) (ApplyCodeFixTool.cs - ApplyCodeFix).
7. **ACF-7** - `checkOnly` previews per the shared preview contract [SP-6](../../../../../../docs/specs/points.md); persistence follows the shared write contract [SP-7](../../../../../../docs/specs/points.md) (ApplyCodeFixTool.cs - ApplyCodeFix).

## Side Effects

1. **ACF-8** - Without `checkOnly`, writes to disk per ACF-7 (ApplyCodeFixTool.cs - ApplyCodeFix).

## Verification

- See [R-1](../../../../../../docs/specs/README.md).
- Focused tests: `Source/App/Morris.Roslynk.Tests/Features/CodeActions/ApplyCodeFixTests`.