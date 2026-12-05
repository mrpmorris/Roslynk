# Diagnostics

## Overview
Computes compiler and analyzer diagnostics: `DiagnosticsService` runs one pass per project ([DIA-1](#invariants), [DIA-2](#invariants)), while `DocumentDiagnosticsProvider` produces the diagnostics a code fix can be offered for in one document, with a narrowed analyzer set and a time budget. `AnalyzerDriverFactory` builds the drivers both paths share and isolates analyzer failures.

## Interface
- Parent: [Infrastructure](../README.md)
- `DiagnosticsService` — `GetAllDiagnosticsAsync` (whole solution, solution order) and `GetProjectDiagnosticsAsync` (one project, compiler and analyzer in one pass) (DiagnosticsService.cs - DiagnosticsService)
- `DocumentDiagnosticsProvider` — `GetForDocumentAsync`; budget override setting `ROSLYNK_ANALYZER_BUDGET_SECONDS` (DocumentDiagnosticsProvider.cs - DocumentDiagnosticsProvider)
- `AnalyzerDriverFactory` — `AnalyzersFor`, `Narrow`, `Create` (AnalyzerDriverFactory.cs - AnalyzerDriverFactory)

## Invariants
1. **DIA-1** — `DiagnosticsService` memoizes nothing: caching lives in the instance's per-publication `SolutionSnapshot`, which keys per-project computation tasks by project instance ([LIF-7](../Lifecycle/README.md)) and queues new computations after pending writes ([LIF-1](../Lifecycle/README.md)). (DiagnosticsService.cs - DiagnosticsService)
2. **DIA-2** — One pass per project: with analyzers, `CompilationWithAnalyzers.GetAllDiagnosticsAsync` yields compiler and analyzer diagnostics together; with no applicable analyzers, the compiler diagnostics alone. (DiagnosticsService.cs - GetProjectDiagnosticsAsync)
3. **DIA-3** — Solution-level parallelism is capped at four projects (each analyzer run is internally parallel), and results are concatenated in solution order so the output does not depend on which project finished first. (DiagnosticsService.cs - GetAllDiagnosticsAsync)
4. **DIA-4** — Analyzer failures never propagate: the driver is created with a non-null `onAnalyzerException` (what makes Roslyn swallow the fault), references that fail to enumerate are skipped, and `SupportedDiagnostics` is guarded. (AnalyzerDriverFactory.cs - Create; AnalyzerDriverFactory.cs - AnalyzersFor)
5. **DIA-5** — `DocumentDiagnosticsProvider` always analyses the whole document — a span-filtered analyzer run would drop caret-remote diagnostics such as IDE0005 and IDE0130 — and narrows the analyzer set to those reporting a fixable id that is not suppressed for the tree: suppression, not severity, disqualifies, so hidden-but-fixable rules run; only the per-document analyzer APIs run (syntax and semantic passes with `filterSpan: null`), so diagnostics reported solely from a compilation-end action (many CA rules) never appear in the document or fix path. (DocumentDiagnosticsProvider.cs - ComputeAsync; DocumentDiagnosticsProvider.cs - AnalyzerDiagnosticsAsync; AnalyzerDriverFactory.cs - Narrow)
6. **DIA-6** — The analyzer pass has a five-second budget (`ROSLYNK_ANALYZER_BUDGET_SECONDS` overrides it with positive seconds in invariant culture); an overrun or any analyzer failure falls back to compiler diagnostics alone rather than throwing. (DocumentDiagnosticsProvider.cs - AnalyzerBudget; DocumentDiagnosticsProvider.cs - AnalyzerDiagnosticsAsync)
7. **DIA-7** — Its per-document cache holds at most four entries keyed by (document id, dependent version) — the dependent version, not the dependent *semantic* version, so a method-body edit recomputes instead of serving the previous text; the compute task is created under the lock so concurrent callers share one run, and the shared task runs on `CancellationToken.None` and the caller's token is not observed once that shared task exists. (DocumentDiagnosticsProvider.cs - GetForDocumentAsync; DocumentDiagnosticsProvider.cs - Add)
8. **DIA-8** — Exactly one reusable analyzer driver is held, reused only for the same project id, version and analyzer set and — the authoritative guard — a reference-equal `Compilation`; the driver pins that compilation. (DocumentDiagnosticsProvider.cs - DriverFor)
9. **DIA-9** — The fixable-id set used for narrowing comes from `CodeActionCatalog` ([CA-1](../CodeActions/README.md)), so the diagnostic path and the code-fix path agree on what exists. (DocumentDiagnosticsProvider.cs - ComputeAsync)

## Side Effects
10. **DIA-10** — Computing diagnostics requests compilations, which run source generators and load analyzer assemblies, and traces runs through `RoslynkActivitySource`; nothing is published by a diagnostics computation — it never changes the `Solution`. (DiagnosticsService.cs - GetProjectDiagnosticsAsync)
11. **DIA-11** — The analyzer budget is read once per process from `AppContext` data or the `ROSLYNK_ANALYZER_BUDGET_SECONDS` environment variable. (DocumentDiagnosticsProvider.cs - AnalyzerBudget)

## Verification
- See [R-1](../../../../../docs/specs/README.md).
- Analyzer isolation, cache and budget regressions live under `Source/App/Morris.Roslynk.Tests/Infrastructure/Diagnostics`.