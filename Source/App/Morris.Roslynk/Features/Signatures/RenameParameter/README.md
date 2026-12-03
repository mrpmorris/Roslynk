# RenameParameter

MCP write tool `rename_parameter`: renames one parameter of a method, local function, constructor or indexer overload, updating the declaration, body uses, named call arguments and `<paramref>` docs. It resolves the member across conditional-compilation projections and cascades the rename to every related declaration whose parameter list must stay in step.

## Interface

- `RenameParameterTool` - sealed MCP tool class (`[McpServerToolType]`) publishing `rename_parameter` as a destructive, non-idempotent write (RenameParameterTool.cs - RenameParameterTool)
- `RenameParameterName` - tool name constant, value `"rename_parameter"` (RenameParameterTool.cs - RenameParameterName)
- `RenameParameter(solutionId, symbolName, parameterName, newName, checkOnly, cancellationToken)` - tool method (RenameParameterTool.cs - RenameParameter)
- Response outline: `applied`, `resolvedMethod` (pre-rename member), `parameter` (old name), `renamedMembers` (declaration count including the target), optional `unchangedRelated` (semicolon-separated) and changed-file lines; outline protocol per [OUT-1](../../../Infrastructure/Outlines/README.md), MCP publication per [REG-1](../../../README.md)
- Parent contract: [Signatures](../README.md)
- Sibling contract: [ChangeSignature](../ChangeSignature/README.md)

## Invariants

1. **RPAR-1** - Entry validates `newName` (a valid C# identifier different from `parameterName`; both violations return `Invalid`), then resolves `symbolName` across conditional-compilation projections (`ProjectionService.BuildAsync` + `ProjectionService.ResolveAsync`, naming per [RES-1](../../../Infrastructure/Resolution/README.md)): no match returns `NotFound` with fuzzy suggestions, several groups return `Ambiguous`; a pending first load returns `Indexing` (RenameParameterTool.cs - RenameParameter).
2. **RPAR-2** - Supported parameter-bearing targets are methods (ordinary, constructor, explicit interface implementation, operator, conversion), local functions and indexers (`ParametersOf`); metadata-only declarations, generated-only targets ([SP-8](../../../../../../docs/specs/points.md)), and positional record constructors (renaming would also rename the generated property; the error points to `rename_symbol`) return `NotSupported`; an unknown `parameterName` returns `NotFound` listing the declared parameters (RenameParameterTool.cs - RenameParameter, ParametersOf).
3. **RPAR-3** - The cascade (`RelatedMembersAsync`) walks overrides, implemented interface members, implementations of interface members and partial-method parts transitively from any member of the family; a related member is renamed only when it is in source, not generated-only, and has a parameter at the same ordinal position named `parameterName` - everything else is reported in `unchangedRelated` rather than half-renamed (RenameParameterTool.cs - RenameParameter, RelatedMembersAsync).
4. **RPAR-4** - Conflicts are detected before any edit: the declaration-scope scan `FindConflictAsync` refuses when `newName` would collide with, or be captured by, an existing parameter, local, local function, lambda/query variable or type parameter in a renamed declaration (primary constructors are scoped to their parameter list); `RenameConflictException` from the rename surfaces as `Conflict` (RenameParameterTool.cs - RenameParameter, FindConflictAsync).
5. **RPAR-5** - The physical edit is produced by `ProjectionRenamer.RenameAsync` (Infrastructure/Renaming) over per-projection rename targets, so strings, comments and unrelated text are unchanged; Razor mapping failures map a text mismatch to `Conflict` and other failures to `NotSupported` (RenameParameterTool.cs - RenameParameter).
6. **RPAR-6** - `checkOnly` previews per the shared preview contract [SP-6](../../../../../../docs/specs/points.md); persistence follows the shared write contract [SP-7](../../../../../../docs/specs/points.md) (RenameParameterTool.cs - RenameParameter).

## Side Effects

1. **RPAR-7** - Without `checkOnly`, writes to disk per RPAR-6 (RenameParameterTool.cs - RenameParameter).

## Verification

- See [R-1](../../../../../../docs/specs/README.md).
- Focused tests: `Source/App/Morris.Roslynk.Tests/Features/Signatures/RenameParameterTests`.