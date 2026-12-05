# Observability

## Overview

The engine's single telemetry surfaces: one `ActivitySource` for spans, one `Meter` for metrics, the shared tag-name constants, and the observable open-solutions metric. The rest of the engine emits through these instances.

## Interface

- Parent: [Infrastructure](../README.md)
- `RoslynkActivitySource` (RoslynkActivitySource.cs - RoslynkActivitySource): `Name`, `Instance`.
- `ActivityTags` (ActivityTags.cs - ActivityTags): shared tag constants (`SolutionPathTag`, `ProjectCountTag`, `TargetFrameworkTag`, `ConfigurationTag`, `ResultTag`).
- `RoslynkMeter` (RoslynkMeter.cs - RoslynkMeter): `Name`, `Instance`, `LoadDurationName`, `SolutionPathTag`, `ResultTag`, `RecordLoadDuration`.
- `SolutionMetrics` (SolutionMetrics.cs - SolutionMetrics): `OpenSolutionsName`, `SolutionPathTag`.

## Invariants

- **OBS-1** — All Roslynk spans are emitted from the single `ActivitySource` named `Morris.Roslynk` and all metrics from the single `Meter` of the same name; new spans or instruments must use these instances, never a new source or meter (RoslynkActivitySource.cs - RoslynkActivitySource; RoslynkMeter.cs - RoslynkMeter).
- **OBS-2** — Instrument names and the cross-cutting tag keys are public constants, so emitters and dashboards share one vocabulary for them; span-local tag keys (scan, diagnostic-count, analyzer, resolve/match, position, load-progress, changed-count) are emitted as inline literals at their emit sites — `roslynk.diagnostic.count` is spelled in two files (ActivityTags.cs - ActivityTags; RoslynkMeter.cs - RoslynkMeter; SolutionMetrics.cs - SolutionMetrics; DiagnosticsService.cs - GetProjectDiagnosticsAsync; DocumentDiagnosticsProvider.cs - AnalyzerDiagnosticsAsync).
- **OBS-3** — The open-solution count is observed at collection time from `InstanceRegistry.OpenSolutionPaths` through an observable up-down counter, so the open, close, evict and reload paths never keep a running total in sync (SolutionMetrics.cs - SolutionMetrics).

## Side Effects

- **OBS-4** — `RecordLoadDuration` records into the `roslynk.solutions.load.duration` histogram, tagged by solution path and result (`ready`/`faulted`) (RoslynkMeter.cs - RecordLoadDuration).
- **OBS-5** — Constructing `SolutionMetrics` registers an observable instrument on the passed `Meter`; the meter owns the instrument's lifetime (SolutionMetrics.cs - SolutionMetrics).

## Verification

- See [R-1](../../../../../docs/specs/README.md).
- Component checks: `Source/App/Morris.Roslynk.Tests/Infrastructure/Observability/`.