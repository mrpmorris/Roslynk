# Shared Points

Cross-cutting contracts shared by several component contracts. Each point is stated once here, with its code grounding; component contracts reference points by id instead of restating them. Repo-level facts are numbered `R-1`…`R-4` in [README.md](README.md); area-local invariants keep their area prefixes (`LIF-`, `WRI-`, `OUT-`, …) in their own contract files.

## SP-1 — Read-only tool entry and snapshot capture

A read-only tool's public method acquires the instance with `InstanceRegistry.GetOrBeginAsync`, captures one `SolutionModel`, and executes its internal core through `QueryExecution.QueryAsync`. While the solution's first load is pending (`model.Solution` is null) the response is `error=Indexing`; when the instance publishes a different `Solution` while the query runs, the finished result is replaced by the shared stale/retry response instead of being delivered. ([LIF-3](../../Source/App/Morris.Roslynk/Infrastructure/Lifecycle/README.md), [LIF-5](../../Source/App/Morris.Roslynk/Infrastructure/Lifecycle/README.md), [RSL-3](../../Source/App/Morris.Roslynk/Infrastructure/Results/README.md)) (InstanceRegistry.cs - GetOrBeginAsync; RoslynInstance.cs - ReadModelAsync; QueryExecution.cs - QueryAsync; Error.cs - Indexing)

## SP-2 — Read-only tools publish nothing

A read-only tool never writes to disk; its only effects are the instance acquisition — which may start a load, watcher or tracked-analyzer refresh — and reads against the captured snapshot. ([LIF-3](../../Source/App/Morris.Roslynk/Infrastructure/Lifecycle/README.md)) (RoslynInstance.cs - ReadModelAsync; InstanceRegistry.cs - GetOrBeginAsync)

## SP-3 — Projection-wide name resolution

A name-based tool resolves `symbolName` through `ProjectionService.ResolveAsync` across every conditional-compilation projection: zero matches return `error=NotFound`, with `SymbolResolver.SuggestAsync` candidates when the tool publishes them (e.g. `find_implementations` publishes none); more than one identity group returns `error=Ambiguous` via `SymbolAmbiguity.Ambiguous`. ([RES-1](../../Source/App/Morris.Roslynk/Infrastructure/Resolution/README.md), [PRJ-4](../../Source/App/Morris.Roslynk/Infrastructure/Projections/README.md)) (ProjectionService.cs - ResolveAsync; SymbolResolver.cs - SuggestAsync; SymbolAmbiguity.cs - Ambiguous)

## SP-4 — Projection union by stable identity

Results collected per projection are unioned in a `DeclarationCopies<Solution>` keyed by stable symbol identity — the `ProjectionService.KeyOf` signature — keeping the best-bound copy, so a declaration that only compiles in a branch inactive in the loaded configuration is still reported. ([PRJ-4](../../Source/App/Morris.Roslynk/Infrastructure/Projections/README.md), [PRJ-5](../../Source/App/Morris.Roslynk/Infrastructure/Projections/README.md), [PRJ-6](../../Source/App/Morris.Roslynk/Infrastructure/Projections/README.md)) (DeclarationCopies.cs - DeclarationCopies; ProjectionService.cs - KeyOf)

## SP-5 — Paged outline contract

A tool published with `SupportsPaging=Y` renders through `ItemPaging.Render` under its resolved-symbol header (`resolvedSymbol`/`resolvedType`) when the tool resolves a symbol: the returned set is complete — the response budget and `maxSize` bound only what one page carries, so paging loses no hits — and `countOnly=true` returns the headers plus `count=` with no body. ([OUT-1](../../Source/App/Morris.Roslynk/Infrastructure/Outlines/README.md), [OUT-3](../../Source/App/Morris.Roslynk/Infrastructure/Outlines/README.md)) (ItemPaging.cs - Render; ResponseBudget.cs - ResponseBudget)

## SP-6 — Write-tool preview contract

`checkOnly=true` runs the tool's validation and resolution path and returns `ApplyPipeline.GetChangedFilePaths`; it never queues a write, never publishes and never touches disk; the seam's own limits are in [WRI-7]. ([WRI-7](../../Source/App/Morris.Roslynk/Infrastructure/Writing/README.md)) (ApplyPipeline.cs - GetChangedFilePaths)

## SP-7 — Write-tool persistence contract

Persistence is `ApplyPipeline.ApplyAsync(instance, updated, basedOn: <the snapshot the edit was computed from>)` — rebase and disk-protection per [WRI-1](../../Source/App/Morris.Roslynk/Infrastructure/Writing/README.md) and [WRI-2](../../Source/App/Morris.Roslynk/Infrastructure/Writing/README.md); a caught `StaleWriteException` is formatted by the tool itself as `error=Stale` naming the solution-relative file, never left to the wrapper's generic mapping ([TOO-4](../../Source/App/Morris.Roslynk/Infrastructure/Tools/README.md)). The write runs on the instance's single-writer queue ([LIF-1](../../Source/App/Morris.Roslynk/Infrastructure/Lifecycle/README.md)), commits through `AtomicFileWriter` ([WRI-3](../../Source/App/Morris.Roslynk/Infrastructure/Writing/README.md)) and regenerates the Razor output its changes affect on publication ([RAZ-1](../../Source/App/Morris.Roslynk/Infrastructure/Razor/README.md)). (ApplyPipeline.cs - ApplyAsync; StaleWriteException.cs - StaleWriteException)

## SP-8 — Generated-only declarations are not editable

Write tools never write directly to source-generated files ([WRI-4](../../Source/App/Morris.Roslynk/Infrastructure/Writing/README.md)). `rename_symbol`, `rename_parameter` and `change_signature` refuse a target whose defining part is declared only in source-generated documents (`GeneratedSource.IsGeneratedOnly`), since the edit would be lost and the generator would re-emit the old declaration. ([WSP-10](../../Source/App/Morris.Roslynk/Infrastructure/Workspaces/README.md), [WRI-4](../../Source/App/Morris.Roslynk/Infrastructure/Writing/README.md)) (GeneratedSource.cs - IsGeneratedOnly)