# ApplyCodeAction

MCP write tool `apply_code_action`: applies an action id minted by `get_code_actions` by re-resolving it at its original position; no action state is retained between calls. The changed solution is computed against the captured model, folded back through the Razor seams when needed, and persisted through the semantic write pipeline.

## Interface

- `ApplyCodeActionTool` - sealed MCP tool class (`[McpServerToolType]`) publishing `apply_code_action` as a destructive, non-idempotent write (ApplyCodeActionTool.cs - ApplyCodeActionTool)
- `ApplyCodeActionName` - tool name constant, value `"apply_code_action"` (ApplyCodeActionTool.cs - ApplyCodeActionName)
- `ApplyCodeAction(solutionId, actionId, checkOnly, cancellationToken)` - tool method; applies the action, or with `checkOnly=true` previews the changed paths without writing (ApplyCodeActionTool.cs - ApplyCodeAction)
- Response outline: `applied`, `action` (the decoded id's key) and changed-file lines; outline protocol per [OUT-1](../../../Infrastructure/Outlines/README.md), MCP publication per [REG-1](../../../README.md)
- Parent contract: [CodeActions](../README.md)
- Sibling contracts: [ApplyCodeFix](../ApplyCodeFix/README.md), [GetCodeActions](../GetCodeActions/README.md)

## Invariants

1. **ACA-1** - Entry is `InstanceRegistry.GetOrBeginAsync` followed by a single `instance.CurrentModel` capture; while the solution's first load is pending (`model.Solution` is null) the tool returns `Indexing` and does nothing else (ApplyCodeActionTool.cs - ApplyCodeAction).
2. **ACA-2** - No action state is retained: `actionId` is decoded with `CodeActionService.TryDecodeId` (malformed ids return `Invalid`, an id whose document is gone returns `NotFound`) and the action is re-computed at its original document/span through `CodeActionService.ComputeChangedSolutionAsync`; an id whose action no longer computes returns `Conflict` (ApplyCodeActionTool.cs - ApplyCodeAction).
3. **ACA-3** - Razor ids resolve through the generated document recorded inside the id (`RazorSourceDocument.ResolveWithErrorAsync` with `actionRef.GeneratedDocumentName`), and generated-C# changes fold back via `RazorGeneratedChangeFolder.FoldAsync`; unmappable changes return the folder's formatted error - see [RAZ-2](../../../Infrastructure/Razor/README.md) (ApplyCodeActionTool.cs - ApplyCodeAction).
4. **ACA-4** - `checkOnly` previews per the shared preview contract [SP-6](../../../../../../docs/specs/points.md) (ApplyCodeActionTool.cs - ApplyCodeAction).
5. **ACA-5** - Persistence follows the shared write contract [SP-7](../../../../../../docs/specs/points.md) (ApplyCodeActionTool.cs - ApplyCodeAction).

## Side Effects

1. **ACA-6** - Without `checkOnly`, writes to disk per ACA-5 (ApplyCodeActionTool.cs - ApplyCodeAction).

## Verification

- See [R-1](../../../../../../docs/specs/README.md).
- Focused tests: `Source/App/Morris.Roslynk.Tests/Features/CodeActions/ApplyCodeActionTests`.