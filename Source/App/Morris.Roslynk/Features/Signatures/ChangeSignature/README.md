# ChangeSignature

MCP write tool `change_signature`: appends one optional parameter to a single ordinary method or local function and optionally threads a named argument through its call sites. The edit is computed with a Roslyn `SolutionEditor` against the captured model and persists through the semantic write pipeline.

## Interface

- `ChangeSignatureTool` - sealed MCP tool class (`[McpServerToolType]`) publishing `change_signature` as a destructive, non-idempotent write (ChangeSignatureTool.cs - ChangeSignatureTool)
- `ChangeSignatureName` - tool name constant, value `"change_signature"` (ChangeSignatureTool.cs - ChangeSignatureName)
- `ChangeSignature(solutionId, symbolName, parameterType, parameterName, defaultValue, callSiteArgument, checkOnly, cancellationToken)` - tool method (ChangeSignatureTool.cs - ChangeSignature)
- Response outline: `applied`, `resolvedMethod` (pre-edit signature with parameter types), `updatedCallSites` and changed-file lines; outline protocol per [OUT-1](../../../Infrastructure/Outlines/README.md), MCP publication per [REG-1](../../../README.md)
- Parent contract: [Signatures](../README.md)
- Sibling contract: [RenameParameter](../RenameParameter/README.md)

## Invariants

1. **CSIG-1** - Entry validates first: `parameterName` must be a valid C# identifier and `parameterType`/`defaultValue` must be non-empty (all `Invalid`); `defaultValue` is required so the appended parameter is optional and the change stays backward-compatible (ChangeSignatureTool.cs - ChangeSignature).
2. **CSIG-2** - The target must resolve to exactly one ordinary method or local function via `SymbolResolver.FindByFullyQualifiedNameAsync` (naming rules per [RES-1](../../../Infrastructure/Resolution/README.md), [RES-2](../../../Infrastructure/Resolution/README.md)): no match returns `NotFound` with fuzzy suggestions, several matches return `Ambiguous`, a non-method returns `NotSupported`; a pending first load returns `Indexing` (ChangeSignatureTool.cs - ChangeSignature).
3. **CSIG-3** - `Reject` refuses signatures that cannot change alone: virtual/override/abstract methods, interface declarations and their implementations (transitively detected by `ImplementsInterfaceMember`), partial methods (more than one declaration), `params` methods, constructors/operators/accessors, and a `parameterName` that already exists (ChangeSignatureTool.cs - Reject).
4. **CSIG-4** - Generated-only declarations are refused per the shared generated-code contract [SP-8](../../../../../../docs/specs/points.md) (ChangeSignatureTool.cs - ChangeSignature).
5. **CSIG-5** - The declaration edit replaces only the parameter list, keeping the body untouched; when `callSiteArgument` is supplied, only references sitting in an invocation's callee position are rewritten - method groups, `nameof` and cref uses stay valid because the added parameter is optional (ChangeSignatureTool.cs - ChangeSignature, FindCallSitesAsync).
6. **CSIG-6** - Razor support follows the shared seams: the declaration may live in a mapped Razor document and the changed solution folds through `RazorGeneratedChangeFolder.FoldAsync` - see [RAZ-2](../../../Infrastructure/Razor/README.md) (ChangeSignatureTool.cs - ChangeSignature).
7. **CSIG-7** - `checkOnly` previews per the shared preview contract [SP-6](../../../../../../docs/specs/points.md); persistence follows the shared write contract [SP-7](../../../../../../docs/specs/points.md) (ChangeSignatureTool.cs - ChangeSignature).

## Side Effects

1. **CSIG-8** - Without `checkOnly`, writes to disk per CSIG-7 (ChangeSignatureTool.cs - ChangeSignature).

## Verification

- See [R-1](../../../../../../docs/specs/README.md).
- Focused tests: `Source/App/Morris.Roslynk.Tests/Features/Signatures/ChangeSignatureTests`.