# GetDiagnostics

The `get_diagnostics` tool: it returns compiler and analyzer diagnostics for the pinned solution snapshot, computed through the instance's queued diagnostics path and rendered with the shared paged outline. Tool registration follows [REG-1](../../../README.md); output framing and budget follow [OUT-1](../../../Infrastructure/Outlines/README.md).

## Interface

- (GetDiagnosticsTool.cs - GetDiagnosticsTool) — the `[McpServerToolType]` tool class, published as `get_diagnostics` (GetDiagnosticsTool.cs - GetDiagnosticsName).
- (GetDiagnosticsTool.cs - GetDiagnostics) — tool method; executes the pinned-snapshot core through `QueryExecution.QueryAsync`.
- (GetDiagnosticsTool.cs - GetDiagnosticsCoreAsync) — internal core doing filtering, counting and rendering against the captured model.
- Parent: [Diagnostics](../README.md).

## Invariants

1. **GD-1** — Diagnostics are requested through the instance's queued diagnostics API against the caller's captured snapshot, and every count, filter and label maps against the `Solution` the result was compiled with, never a later current solution; queue ordering per [LIF-1](../../../Infrastructure/Lifecycle/README.md) (GetDiagnosticsTool.cs - GetDiagnosticsCoreAsync, RequestDiagnosticsAsync, DiagnosticsResult.Solution).
2. **GD-2** — Analyzers always run as part of the computation; `includeAnalyzers` (default true) only filters the response, where compiler diagnostics are those carrying the `Compiler` custom tag (GetDiagnosticsTool.cs - GetDiagnostics, IsCompilerDiagnostic).
3. **GD-3** — Razor compiler diagnostics are appended from the snapshot's publication-time capture (`DiagnosticsResult.Razor`, external-file locations displayed through the Razor display span), not read from the live generator (GetDiagnosticsTool.cs - GetDiagnosticsCoreAsync, ProjectOf, FileOf).
4. **GD-4** — Private fixer-trigger ids are dropped before counting and rendering; callers fix the public rule instead (e.g. IDE0005) (GetDiagnosticsTool.cs - GetDiagnosticsCoreAsync, CodeActionCatalog.IsPrivateFixTrigger).
5. **GD-5** — `projectName`/`filePath`/`ids` filters are validated before the compile is queued (unknown project or file → `NotFound` with candidates) and applied to the memoized result afterwards, so cached per-project results are reused; active filters echo `filter=<parameter>:<value>`, and an empty filtered result does not prove the solution clean (GetDiagnosticsTool.cs - GetDiagnosticsCoreAsync, MatchesFilter).
6. **GD-6** — `filePath` resolves per [WSP-8](../../../Infrastructure/Workspaces/README.md) (GetDiagnosticsTool.cs - GetDiagnosticsCoreAsync, DocumentPathResolution.Of).
7. **GD-7** — The `errors`/`warnings`/`infos`/`hidden` headers count the content-filtered set across all severities regardless of the include flags; the body lists only flagged severities, hidden rows require `includeHidden=true`, and with no flags `summaryOnly` covers every severity except Hidden (GetDiagnosticsTool.cs - GetDiagnosticsCoreAsync, SummarizeById).
8. **GD-8** — Detail rows order project (null-last, ordinal) > folder > file > severity (descending) > has-file > line > column, using the same label functions the filters use so filtering and printing agree; summary rows order by count descending then id (GetDiagnosticsTool.cs - OrderedForListing, SummarizeById).
9. **GD-9** — Paging and `countOnly` follow the shared paging contract [SP-5](../../../../../../docs/specs/points.md); `maxSize` caps the listed rows without changing the severity count headers (GetDiagnosticsTool.cs - GetDiagnosticsCoreAsync).

## Side Effects

- Triggers compilation and analyzer runs through the queued diagnostics path; results are memoized per project by the instance's `SolutionSnapshot` task table ([LIF-7](../../../Infrastructure/Lifecycle/README.md)) — `DiagnosticsService` itself memoizes nothing ([DIA-1](../../../Infrastructure/Diagnostics/README.md)) (GetDiagnosticsTool.cs - GetDiagnosticsCoreAsync).
- Never writes to disk ([SP-2](../../../../../../docs/specs/points.md)).

## Verification

- See [R-1](../../../../../../docs/specs/README.md).