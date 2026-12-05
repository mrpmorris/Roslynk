# ExtractMethod

MCP write tool `extract_method`: extracts a contiguous selection of statements or a single expression into a new method or local function, replacing the selection with a call. Extraction itself is Roslyn's `ExtractMethodCodeRefactoringProvider`; the tool drives it, validates the produced solution, and persists it through the semantic write pipeline.

## Interface

- `ExtractMethodTool` - sealed MCP tool class (`[McpServerToolType]`) publishing `extract_method` as a destructive, non-idempotent write (ExtractMethodTool.cs - ExtractMethodTool)
- `ExtractMethodName` - tool name constant, value `"extract_method"` (ExtractMethodTool.cs - ExtractMethodName)
- `ExtractMethod(solutionId, filePath, line, column, endLine, endColumn, methodName, asLocalFunction, checkOnly, cancellationToken)` - tool method (ExtractMethodTool.cs - ExtractMethod)
- Response outline: `applied`, `method` (final name), optional `resolvedPath`, `symbolName` (usable in name-based tools), `kind` (`Method`|`LocalFunction`), `signature` (declaration header), `call` (statement containing the call) and changed-file lines; outline protocol per [OUT-1](../../../Infrastructure/Outlines/README.md), MCP publication per [REG-1](../../../README.md)
- Parent contract: [Refactorings](../README.md)

## Invariants

1. **EXM-1** - Entry validates `methodName` (a valid C# identifier that is no keyword, else `Invalid`); a pending first load returns `Indexing` (ExtractMethodTool.cs - ExtractMethod, IsValidMethodName).
2. **EXM-2** - Selections are 1-based and end-exclusive, then trimmed of surrounding whitespace so a whole-line selection counts as the code on it; out-of-range, reversed or empty selections return `Invalid` (ExtractMethodTool.cs - TryGetSelection, TryGetOffset).
3. **EXM-3** - Extraction runs Roslyn's `ExtractMethodCodeRefactoringProvider` (looked up by type name in `CodeActionCatalog.Instance.RefactoringProviders`) at the mapped span, selecting the nested action whose `EquivalenceKey` is `Extract_method` or `Extract_local_function`; no matching action returns `NotSupported` with the jump/`yield` selection rules, and a method extraction that fails only because generated code hides the insertion point suggests `asLocalFunction=true` (ExtractMethodTool.cs - FindActionAsync, ExtractMethod).
4. **EXM-4** - The produced solution is validated before any write: behavior-change `WarningAnnotation`s and new compile errors in changed documents (matched by id+message against the original, up to 5 reported) return `NotSupported`; no call binding to the final name, or a custom-name rename that produces no such declaration, returns `Conflict`; an unresolvable extraction or rename target returns `NotSupported` (ExtractMethodTool.cs - ExtractMethod, NewErrorsAsync).
5. **EXM-5** - Roslyn marks nothing on what it generated, so the extracted declaration is identified as the first method/local-function name whose occurrence count grew between the original and extracted roots (`FindNewDeclaration`); a custom `methodName` is applied with Roslyn's `Renamer.RenameSymbolAsync` (ExtractMethodTool.cs - FindNewDeclaration, ExtractMethod).
6. **EXM-6** - Generated `.g.cs` targets (including Razor output) are refused for non-Razor files - pass the `.razor`/`.cshtml` source instead -, a document whose project is not C# returns `NotSupported`, and Razor selections outside C# return `NotSupported`; the changed solution folds through `RazorGeneratedChangeFolder.FoldAsync` - see [RAZ-2](../../../Infrastructure/Razor/README.md) (ExtractMethodTool.cs - ExtractMethod).
7. **EXM-7** - `checkOnly` previews per the shared preview contract [SP-6](../../../../../../docs/specs/points.md); persistence follows the shared write contract [SP-7](../../../../../../docs/specs/points.md) (ExtractMethodTool.cs - ExtractMethod).

## Side Effects

1. **EXM-8** - Without `checkOnly`, writes to disk per EXM-7 (ExtractMethodTool.cs - ExtractMethod).

## Verification

- See [R-1](../../../../../../docs/specs/README.md).
- Focused tests: `Source/App/Morris.Roslynk.Tests/Features/Refactorings/ExtractMethodTests`.