# Working on Roslynk

This is a source-based implementation guide for future changes. Paths below are relative to the repository root unless a section says otherwise. Re-check the affected implementation before changing it; this guide describes the architecture and its current limits, not a substitute for the source.

## EGM artifact locations

- EGM artifact directory: .dev/docs

Briefs, drafts, review reports and other EGM working files go to `.dev/docs` (git-ignored). Finalized design documents live in `docs/designs/<feature>.md`, one file per feature, lowercase hyphenated names (e.g. `docs/designs/plugins.md`). When `/egm-draft` finalizes a design, save it there. The `199` worktree (`C:\Data\ZZZScratch\Source\Roslynk\199`) has the same AGENTS.md and inherits these locations.

## Start here

- The solution is `Source/Morris.Roslynk.slnx` (not under `Source/App`).
- Read `git status` before editing and preserve unrelated work.
- When Roslynk is connected, use its semantic tools for compiled C#, Razor and CSHTML: open the solution, use `get_members`/`get_symbol_body` to inspect implementations, and use reference/caller queries for impact analysis. Follow `skills/roslynk/SKILL.md` for routing; each tool's contract lives in its C# method's `[Description]` attribute and is published in MCP metadata. Retry `Indexing` while loading; do not manually reload for ordinary source edits.
- Batch related read-only questions with `multi_query`. Re-query after writes. A running Roslynk daemon can inspect edited source, but editing this repository does **not** replace the daemon's executing implementation; run tests against the checkout to validate new behavior.
- Use normal file tooling for non-source configuration, documentation, and new-file creation. Roslynk's patch tool only edits existing files, and its plain-text fallback is rooted at the solution directory (`Source`), not the repository root.
- The most important seams are `RoslynInstance`, `SolutionModel`, `ApplyPipeline`, `AtomicFileWriter`, `SolutionFileSync`, and the internal cores used by `MultiQueryCatalog`.
- When asked to run the Roslynk benchmarks, follow `Benchmarks/run.md`. It defines the two conditions, the worktrees, what to measure, the record format and the cleanup; never invent a measurement the harness does not expose. `Benchmarks/README.md` explains the suite and `Benchmarks/benchmark-results.md` holds the recorded results.

## Required workflow for feature and tool changes

- When creating a new read-only tool, assess whether it is a candidate for `multi_query` and **ask the user whether to include it**, unless the user's request already explicitly says to add the tool to `multi_query` (then include it without asking). Otherwise do not silently include or exclude it. Continue independent implementation work while that choice is pending; if included, implement the pinned-model core, catalog/enum integration and relevant tests described below.
- Add every new feature and feature change to the `# Unreleased` section at the top of `releases.md`. Create that section at the top if it is missing, preserving existing release history. Each addition is a terse one-line bullet ending with `(Fixes #xx)`, where `xx` is the GitHub issue number, e.g. ``- New `get_callees` tool: the inverse of `get_callers` (Fixes #58)``. Detail belongs in the skill/tool docs, not in `releases.md`. If the issue number is unknown, ask the user.
- Documentation ownership: routing guidance lives in the roslynk skill (`skills/roslynk/SKILL.md`); shared workflows live in `McpServerRegistration.Configure` as MCP server instructions; each tool's complete contract lives in its C# method's `[Description]` attribute and is published in MCP metadata; parameter contracts stay in code as `[Description]` attributes on parameters, with identical parameter contracts reusing `ParameterDescriptions`. Server instructions carry shared conventions once; tool descriptions contain only their own contracts. When a tool's contract or behavior changes, update its method description and the matching contract `README.md` beside the code in the same change (and `SKILL.md` when routing changes), and check for contradictory or obsolete copies of the guidance.
- Docs are DRY: state each fact once, in the document that owns it — a cross-component rule as an `SP-n` point in `docs/specs/points.md`, an area rule as an invariant in that area's `README.md`, a tool's public contract in its `[Description]` — and everywhere else reference it by id and link (e.g. `[PAT-1](<relative path to Infrastructure/Patching/README.md>)`) instead of restating it. When you find a restated copy, replace it with a reference. Published `[Description]` text and server instructions are the one exception: MCP clients cannot follow links, so they stay self-contained, and contract READMEs reference them rather than copy them.

## Repository map and build conventions

| Location | Responsibility |
| --- | --- |
| `Source/App/Morris.Roslynk` | Engine, feature tools, shared infrastructure, DI and MCP tool registration. |
| `Source/App/Morris.Roslynk.Mcp` | ASP.NET Core host, loopback HTTP transport, stdio bridge/daemon startup, idle eviction and OpenTelemetry integration. Ships as the `Roslynk` .NET tool, command `roslynk`. |
| `Source/App/Morris.Roslynk.AppHost` | Aspire development host. |
| `Source/App/Morris.Roslynk.Tests` | Engine, feature, concurrency, file synchronization and writing tests. |
| `Source/App/Morris.Roslynk.McpTests` | Host composition, published MCP schemas, tool invocation and transport-facing tests. |
| `Source/TestFixtures` | Small independent solutions: Simple, Broken, References, Conditional, Razor, Cshtml, LocalFunction, CodeStyle and Generator. |
| `skills/roslynk` | User-facing skill (`SKILL.md`): minimal routing guidance. Update a tool's C# method description whenever its contract or behavior changes; update `SKILL.md` when activation or routing changes. |
| `Benchmarks` | Reproducible AI benchmark suite: self-contained `TestSolution`, use-case prompts, `run.md` run instructions, and `benchmark-results.md`. |
| `docs/specs`; `README.md` in documented folders | EGM contract documentation: a directory's contract is the `README.md` beside the code it documents; `docs/specs` holds the repository blueprint (`README.md`, `R-1`…`R-4` conventions) and the shared tool contracts (`SP-1`…`SP-8` in `points.md`). |
| `README.md`, `releases.md` | Setup/tool guidance and release history. |

Build conventions are owned by [Source/README.md](Source/README.md); the engine's composition roots and `InternalsVisibleTo` by [Morris.Roslynk](Source/App/Morris.Roslynk/README.md); the feature layout by [Features](Source/App/Morris.Roslynk/Features/README.md).

- Package versions are central: do not add local versions to individual project references.
- Namespaces follow directories. Follow nearby code (PascalCase private fields, explicit constructor injection) without unrelated formatting churn.

## Lifecycle, snapshots and ordering

Contracts: [Lifecycle](Source/App/Morris.Roslynk/Infrastructure/Lifecycle/README.md) (LIF-1…), [Workspaces](Source/App/Morris.Roslynk/Infrastructure/Workspaces/README.md) (WSP-1…).

- Do not invent a second registry or a cache keyed by an unnormalized path; key by `SolutionKey`.
- Data tools enter through `GetOrBeginAsync` and must handle a null `model.Solution` as `Indexing`; `GetOrAddAsync` is for tests, not interchangeable with it.
- Within one logical read, capture one model and use it throughout: never re-consult `CurrentModel` halfway or combine symbols/trees from different solutions.
- Publish rebuild results and failures only through the instance queue (LIF-4); direct publication can race a queued fold and lose an update.
- Map diagnostics against `DiagnosticsResult.Solution`, never whichever solution is current later.
- Do not treat generation equality as text equality (LIF-2).
- Compiler-argument cache: a new kind of build input belongs in `BuildInputs.Of`; a new project fact the cache must reproduce belongs in `ProjectFacts` (compared by the store-time check and `CompilerArgumentCacheTests`); raise `CompilerArgumentCache.Format` when an entry's contents or reading change.
- In-process MSBuild evaluation is unavailable (WSP-4, WSP-13): derive per-project build facts from the Roslyn `Project` (`CompilationOutputInfo`, `ParseOptions`, `AnalyzerOptions`).

## Disk writes

Contracts: [Writing](Source/App/Morris.Roslynk/Infrastructure/Writing/README.md) (WRI-1…), the shared write points SP-6–SP-8 in [points.md](docs/specs/points.md), [ApplyPatch](Source/App/Morris.Roslynk/Features/Patching/ApplyPatch/README.md) (APP-1…), [Patching](Source/App/Morris.Roslynk/Infrastructure/Patching/README.md) (PAT-1…).

- New write tools must pass `basedOn` to `ApplyPipeline.ApplyAsync` and test the intervening-edit case.
- An edit must update every document sharing a physical path consistently, since each path is written once (WRI-5).
- Preserve `AtomicFileWriter`'s two public suffix constants: the watcher filters them (WRI-10).
- Do not strengthen atomicity or rollback claims in tool documentation (WRI-3, WRI-8) without changing the implementation and testing the failure cases.
- Keep the two decoding policies distinct: lenient in `ApplyPipeline` (WRI-6), strict in `ApplyPatchTool` (APP-6).
- A `StaleWriteException` reaching the wrapper becomes `Faulted` (TOO-4): format each write tool's stale failure deliberately and test the public response. Do not copy an older caller assuming it exercises every protection.

## File watching and freshness

Contracts: [Watching](Source/App/Morris.Roslynk/Infrastructure/Watching/README.md) (WAT-1…); tracked analyzer DLLs are WSP-6 in [Workspaces](Source/App/Morris.Roslynk/Infrastructure/Workspaces/README.md).

- Treat unusual item conditions, exclusions and nested projects carefully: default-glob detection is a text heuristic (WAT-7).
- For concurrency work, test intervening edits and rebuilds explicitly.

## Semantic identity, conditional code and Razor

Contracts: [Resolution](Source/App/Morris.Roslynk/Infrastructure/Resolution/README.md) (RES-1…), [Projections](Source/App/Morris.Roslynk/Infrastructure/Projections/README.md) (PRJ-1…), [Renaming](Source/App/Morris.Roslynk/Infrastructure/Renaming/README.md) (REN-1…), [Razor](Source/App/Morris.Roslynk/Infrastructure/Razor/README.md) (RAZ-1…), SP-3, SP-4 and SP-8 in [points.md](docs/specs/points.md).

- Use `SymbolResolver`, `SymbolSignature`, `SymbolAmbiguity` and `EnclosingDeclaration` for names, overload parsing, candidates and enclosing identity — never ad hoc `ToDisplayString()` identities or string matching. Candidate strings must round-trip into the same tool and resolve the intended overload; preserve the overload, generic, indexer and partial-declaration tests.
- Keep the local-function fallback lazy: it walks syntax (RES-2, RES-3).
- Resolve and query within each projection's own solution, then deduplicate with `ProjectionService.KeyOf` (PRJ-5). For multi-projection edits follow `RenameSymbolTool` (REN-1) and preserve inactive-branch and multi-target consistency.
- Use `RazorMapping.GetDisplaySpan` for user-facing source positions.
- Add new Razor-capable write tools through the two seams (RAZ-2), and map `RazorMappingException` with `RazorGeneratedChangeFolder.ErrorFor` (RAZ-6). Never write generated C# to disk.

## Diagnostics and code actions

Contracts: [Diagnostics](Source/App/Morris.Roslynk/Infrastructure/Diagnostics/README.md) (DIA-1…), [CodeActions](Source/App/Morris.Roslynk/Infrastructure/CodeActions/README.md) (CA-1…), [GetDiagnostics](Source/App/Morris.Roslynk/Features/Diagnostics/GetDiagnostics/README.md) (GD-1…).

- Preserve `project.AnalyzerOptions` (additional files, editorconfig) and the isolation of analyzer failures (DIA-4).
- Keep diagnostics caches bounded and version-keyed (LIF-7, DIA-7); `get_diagnostics` filters must not enter the cache key (GD-5).
- Never retain Roslyn code-action objects across calls (CA-3). Check neighboring behavior when introducing support for a new provider or operation type.

## MCP contracts and adding tools

Contracts: [Morris.Roslynk](Source/App/Morris.Roslynk/README.md) registration (REG-1…), [Tools](Source/App/Morris.Roslynk/Infrastructure/Tools/README.md) (TOO-1…), [Outlines](Source/App/Morris.Roslynk/Infrastructure/Outlines/README.md) (OUT-1…), [MultiQuery](Source/App/Morris.Roslynk/Features/MultiQuery/README.md) (MQ-1…), SP-1 and SP-5 in [points.md](docs/specs/points.md).

- Give public tool classes explicit tool annotations and parameter descriptions. Add shared dependencies to `AddRoslynk` and keep singleton state thread-safe.
- Test schema behavior through the published MCP surface, not by reflecting on method signatures.
- Render through `OutlineBuilder`, `OutlineError`, `ChangedFilesOutline`, `FolderFiles`, `SymbolNode`, `ProjectName`, `SolutionRelativePath`, `ResponseBudget`/`ItemPaging` and `LineWindow.CountLines`. Sanitize free-text record fields; return source bodies verbatim. Trust the implementation and contract tests when changing output.
- Outline leaf standards for new and changed tools (field pipes and quoting: OUT-6):
  - Leaves are positional, `kind,name,loc[,extra...]`; a later field keeps its position, so an inapplicable `loc` is present but empty (`method,get_Length,`, `method,WriteLine,,int`).
  - Show parameter types only to disambiguate overloads: only when the symbol's own type declares more than one method of that name (inherited overloads do not count), with `()` for the parameterless one.
  - Report symbols as declared: a generic instantiation as its `OriginalDefinition`, a reduced extension call as its static declaration (`ReducedFrom`).
  - Group referenced-assembly symbols under a top-level `<external:AssemblyName>` bucket (`<external>` if unknown), as `get_callees` does; `get_members` and `SymbolPlacement` still use the older `<metadata>` bucket (OUT-5).
  - Do not sanitize metadata names against hostile assemblies; newline sanitizing is for free text.
  - Name new boolean parameters so their default is `false` (`excludeExternal = false`, not `includeExternal = true`).
- Read-only tools follow the public-method/internal-core split (SP-1, exemplified by `GetSymbolTool`); never reacquire current state inside a core.
- Adding a tool to `multi_query` (after asking, per the workflow above): update `MultiQueryOp` and `MultiQueryCatalog.Entries` together with the tool's name constant and internal core (MQ-3); keep public and core bindable parameter names and defaults identical; give the core a binder-supplied `ResponseBudget?` plus explicit `startItem`/`maxSize` (MQ-5); extend binder and schema tests deliberately before adding an argument type outside MQ-6.
- When extending a tool: preserve the response/error contract, add behavior tests and schema/composition tests for public changes, keep the tool descriptions (and `SKILL.md` when routing changes) and the contract README aligned, and record the change in `releases.md`. A similar existing tool is a starting point, not proof that it handles every concurrency or Razor case.

## Testing and useful regression locations

Tests use xUnit and descriptive `When..._Then...` names. `TestSolutions` lazily restores read-only fixtures. Write tests must use its `CreateScratch...` helpers (source-only temporary copies, excluding `bin/obj`) or their own isolated fixture. Do not mutate committed fixtures during tests. Generator fixtures explicitly build their analyzer project before loading because MSBuildWorkspace's design-time load does not build the generator DLL. `TestServices` centralizes code-action helper composition.

| Change area | Start with tests under `Source/App` |
| --- | --- |
| Queue, locks, diagnostics ordering/cache | `Morris.Roslynk.Tests/Infrastructure/Lifecycle` (including `RoslynInstanceTests` and read/write lock tests) |
| Persistence/stale behavior | `Morris.Roslynk.Tests/Infrastructure/Writing`, plus patch, rename and code-action feature tests |
| Watcher classification/self-write filtering | `Morris.Roslynk.Tests/Infrastructure/Watching/SolutionFileSyncTests.cs` |
| Batch snapshot pinning, framing, limits/binding | `Morris.Roslynk.Tests/Features/MultiQuery` |
| Name identity/overload candidate round trips | `Morris.Roslynk.Tests/Infrastructure/Resolution`, `Infrastructure/Projections/ProjectionServiceKeyOfTests.cs` |
| Conditional semantic behavior | `Morris.Roslynk.Tests/Features/ConditionalBranchCoverageTests.cs`, conditional reference/rename tests |
| Razor mapping, generation and build snapshots | `Morris.Roslynk.Tests/Infrastructure/Razor`, `Features/References/RenameSymbolTests/RazorRenameTests.cs` |
| Analyzer isolation/cache/fix discovery | `Morris.Roslynk.Tests/Infrastructure/Diagnostics`, `Infrastructure/CodeActions`, `Features/Diagnostics` |
| Tool registration/schema/wire behavior | `Morris.Roslynk.McpTests/Server` and `Morris.Roslynk.Tests/Server/ToolCompositionTests.cs` |

Run focused tests for the affected behavior, and use Roslynk diagnostics during source editing. Compilation diagnostics do not replace behavioral tests, real builds needed for generator fixtures, or release packaging checks. From the repository root:

```powershell
dotnet test Source/App/Morris.Roslynk.Tests/Morris.Roslynk.Tests.csproj --filter FullyQualifiedName~ApplyPipelineTests
dotnet test Source/App/Morris.Roslynk.McpTests/Morris.Roslynk.McpTests.csproj
dotnet test Source/Morris.Roslynk.slnx --configuration Release
```

For a write feature, cover preview/no disk change, successful disk plus model update, external edit rejection, queued snapshot change, and shared physical paths where relevant. Concurrency tests should use controlled tasks/signals and bounded waits rather than timing guesses. The existing atomic-writer test checks successful batch content/cleanup; it is not evidence of coverage for all rollback, staging or crash scenarios.

## Hosting and release touchpoints

Contracts: [Morris.Roslynk.Mcp](Source/App/Morris.Roslynk.Mcp/README.md) (MCP-1…), [Hosting](Source/App/Morris.Roslynk.Mcp/Hosting/README.md) (HST-1…).

- Keep protocol stdout free of ordinary logs (HST-8). Startup, tracing and observability changes belong in the MCP host; semantic behavior belongs in the core.
- Preserve cross-platform file and path behavior even when developing on Windows.
- The release workflow `.github/workflows/workflow.yml` triggers on numeric version tags (no `v` prefix), runs the full solution tests in Release on Linux, packs the MCP project with the tag version and publishes to NuGet via OIDC. Ordinary feature work does not require starting a daemon, publishing a package or tagging a release.
