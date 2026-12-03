# GetCodeActions

MCP read-only tool `get_code_actions`: lists the fixes and refactorings available at a source position or selection. It is the producer of the opaque action ids that `apply_code_action` consumes; nothing is retained between calls, and applying an id re-discovers the action from the id alone.

## Interface

- `GetCodeActionsTool` - sealed MCP tool class (`[McpServerToolType]`) publishing `get_code_actions` as a read-only, idempotent query (GetCodeActionsTool.cs - GetCodeActionsTool)
- `GetCodeActionsName` - tool name constant, value `"get_code_actions"` (GetCodeActionsTool.cs - GetCodeActionsName)
- `GetCodeActions(solutionId, filePath, line, column, endLine, endColumn, cancellationToken)` - tool method; `endLine`/`endColumn` turn the position into a selection span (GetCodeActionsTool.cs - GetCodeActions)
- `GetCodeActionsCoreAsync(SolutionModel, RoslynInstance, filePath, line, column, endLine, endColumn, cancellationToken)` - internal pinned-snapshot core; the public method runs it through `QueryExecution.QueryAsync` (GetCodeActionsTool.cs - GetCodeActionsCoreAsync)
- Response outline: `status`, optional `resolvedPath`, then one line per action `<actionId>,<kind>,<diagnosticId> <title>`; outline protocol per [OUT-1](../../../Infrastructure/Outlines/README.md), MCP publication per [REG-1](../../../README.md)
- Parent contract: [CodeActions](../README.md)
- Sibling contracts: [ApplyCodeAction](../ApplyCodeAction/README.md), [ApplyCodeFix](../ApplyCodeFix/README.md)

## Invariants

1. **GCA-1** - Snapshot-pinned read per the shared read-only contract [SP-1](../../../../../../docs/specs/points.md); a pending first load passes the core's `Indexing` result through unchanged (GetCodeActionsTool.cs - GetCodeActions, GetCodeActionsCoreAsync).
2. **GCA-2** - Action ids are opaque and stateless: `CodeActionService.EncodeId` serializes the document path, span, action identity and, for Razor, the owning generated document into a Base64 JSON id; the consumer re-resolves the action from the id alone - see [ACA-2](../ApplyCodeAction/README.md) (GetCodeActionsTool.cs - GetCodeActionsCoreAsync).
3. **GCA-3** - For Razor files, ids are encoded through the .razor/.cshtml source path plus the generated document that owns the span, and a position or selection that maps outside C# code returns `NotSupported` rather than a partial list (GetCodeActionsTool.cs - GetCodeActionsCoreAsync).
4. **GCA-4** - Output is bounded: discovery returns at most 50 actions (the cap `CodeActionService` enforces and the tool publishes), and refactorings are reported with `diagnosticId='-'` (GetCodeActionsTool.cs - GetCodeActionsCoreAsync).
5. **GCA-5** - `filePath` resolves per [WSP-8](../../../Infrastructure/Workspaces/README.md) (GetCodeActionsTool.cs - GetCodeActionsCoreAsync).

## Side Effects

- Read-only per [SP-2](../../../../../../docs/specs/points.md) (GetCodeActionsTool.cs - GetCodeActions).

## Verification

- See [R-1](../../../../../../docs/specs/README.md).
- Focused tests: `Source/App/Morris.Roslynk.Tests/Features/CodeActions/GetCodeActionsTests`.