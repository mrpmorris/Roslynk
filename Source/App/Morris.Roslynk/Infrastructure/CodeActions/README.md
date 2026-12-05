# CodeActions

## Overview
Discovers Roslyn's built-in C# code fixes and refactorings headlessly and re-resolves a previously discovered action to the solution it produces: `CodeActionCatalog` reflects over the Roslyn feature assemblies once per process, and `CodeActionService` encodes an action's discovery coordinates into an opaque `actionId` the caller passes back to apply it.

## Interface
- Parent: [Infrastructure](../README.md)
- `CodeActionCatalog` — `Instance`, `FixProviders`, `RefactoringProviders`, `FixableDiagnosticIds`, `PublicId`, `IsPrivateFixTrigger`, `FixableIds` (CodeActionCatalog.cs - CodeActionCatalog)
- `CodeActionService` — `DiscoverAsync`, `ComputeChangedSolutionAsync`, `ChangedSolutionAsync`, `EncodeId`, `TryDecodeId`, `FindDocument`, `SpanFor`, `KeyOf` (CodeActionService.cs - CodeActionService)
- `DiscoveredAction` — an action with its `Fix`/`Refactoring` kind and the diagnostic id it addresses (DiscoveredAction.cs - DiscoveredAction)
- `ActionRef` — the stateless identity encoded into an `actionId` (ActionRef.cs - ActionRef)

## Invariants
1. **CA-1** — The catalog is built once per process by reflection over the feature assemblies (`Microsoft.CodeAnalysis.Features`, `Microsoft.CodeAnalysis.CSharp.Features`, plus the `CodeFixProvider` assembly): only types exported for C# with an accessible constructor are instantiated; providers needing host services Roslynk does not compose are skipped rather than failing the catalog. (CodeActionCatalog.cs - Build; CodeActionCatalog.cs - Instantiate)
2. **CA-2** — Private fixer trigger ids map to the public id a caller names (`RemoveUnnecessaryImportsFixable` → `IDE0005`), and such ids are listed nowhere by themselves (`IsPrivateFixTrigger`), because the diagnostic carries no message and duplicates the public one it accompanies. (CodeActionCatalog.cs - PublicId; CodeActionCatalog.cs - IsPrivateFixTrigger)
3. **CA-3** — An `actionId` is opaque base64 JSON of an `ActionRef` (document path, span, kind, equivalence key or title, generated document name). Applying re-discovers the action at that document and span and matches on kind + key: no Roslyn action objects are retained across calls, and discovery after an edit may legitimately differ. (CodeActionService.cs - EncodeId; CodeActionService.cs - ComputeChangedSolutionAsync)
4. **CA-4** — Only an `ApplyChangesOperation` produces the changed solution a write persists; an action without one yields null. (CodeActionService.cs - ChangedSolutionAsync)
5. **CA-5** — Group actions (such as "Add using" offering several namespaces) flatten to their nested leaves, since a group produces no changes of its own. (CodeActionService.cs - Leaves)
6. **CA-6** — Discovery is capped at 50 actions per call. (CodeActionService.cs - DiscoverAsync)
7. **CA-7** — Fixes are driven from the compiler and analyzer diagnostics overlapping the span — the whole document's set narrowed here ([DIA-5](../Diagnostics/README.md)) — so anything `get_diagnostics` lists is fixable here; relevance is gated by each provider's fixable ids, so every severity is kept. (CodeActionService.cs - DiscoverAsync)
8. **CA-8** — `SpanFor` clamps 1-based line/column into the text, and `FindDocument` resolves caller paths through `DocumentPathResolver`'s exact-first rules ([WSP-8](../Workspaces/README.md)). (CodeActionService.cs - SpanFor; CodeActionService.cs - FindDocument)

## Side Effects
9. **CA-9** — First use reflection-loads the feature assemblies and instantiates providers, and discovery invokes provider code (fix registration, refactoring computation) with a provider's exception swallowed so it cannot fail the discovery. (CodeActionCatalog.cs - FeatureAssemblies; CodeActionService.cs - DiscoverAsync)

## Verification
- See [R-1](../../../../../docs/specs/README.md).
- Catalog composition regressions live under `Source/App/Morris.Roslynk.Tests/Infrastructure/CodeActions`; apply-by-id regressions live under `Source/App/Morris.Roslynk.Tests/Features/CodeActions/ApplyCodeActionTests`, apply-by-diagnostic-id regressions under `Source/App/Morris.Roslynk.Tests/Features/CodeActions/ApplyCodeFixTests`.