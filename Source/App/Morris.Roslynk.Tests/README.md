# Morris.Roslynk.Tests

## Overview

The engine's behavioral test project (`IsTestProject` in Morris.Roslynk.Tests.csproj, referencing [Morris.Roslynk](../Morris.Roslynk/README.md)): xUnit tests organized by the engine area they cover. Its architecture is not the test classes but the fixture-and-registry discipline (TST-1, TST-2) that keeps the suite fast.

## Interface

- (TestSolutions.cs - TestSolutions) — locates the checked-in fixtures under `TestFixtures/`, restores them on demand, and hands out paths: committed fixtures for read-only tests (TestSolutions.cs - Simple, Razor, Cshtml), writable scratch copies for tests that write (TestSolutions.cs - CreateScratchSimpleSolution, CreateScratchRazorSolution), and prepared-once shared copies that only add source (TestSolutions.cs - CreateScratchSimpleSolutionWithPositionalRecord, RazorWithUnusedCode).
- (TestSolutions.cs - SharedAsync) — the process-wide `InstanceRegistry` for read-only tests; (TestSolutions.cs - SharedInstanceAsync) for tests reading the snapshot directly.
- (TestServices.cs - TestServices) — composes the code-action services the way `AddRoslynk` does, so a tool test and the service it calls share one `DocumentDiagnosticsProvider` (TestServices.cs - CodeActions, ApplyCodeFix).
- (Helpers/MutatingTestBase.cs - MutatingTestBase) — base class owning a private registry and per-test scratch copies; (Helpers/OutlineAssert.cs - OutlineAssert) — outline assertions that ignore the shared snapshot's `status` header; (Helpers/ScratchDirectories.cs - ScratchDirectories) — scratch-directory lifetime; (Helpers/ScratchDirectorySweeper.cs - ScratchDirectorySweeper) — module-initializer sweep of previous runs; scenario builders (Helpers/UnnecessaryUsingScenario.cs - UnnecessaryUsingScenario, Helpers/UnusedLocalScenario.cs - UnusedLocalScenario).

## Subdirectories & Boundaries

- `Features/`, `Infrastructure/`, `Server/` — the regression test classes per engine area; test-only code with no contracts of their own (scope: [R-4](../../../docs/specs/README.md)).

## Invariants

1. **TST-1** — One loaded instance per unchanged solution: a test that only reads a committed fixture uses the process-wide shared registry (`SharedAsync`/`SharedInstanceAsync`) and never disposes it; a test that writes, or asserts instance state, gets its own registry through `MutatingTestBase` (TestSolutions.cs - SharedRegistry, SharedAsync; Helpers/MutatingTestBase.cs - Registry).
2. **TST-2** — Committed fixtures are never written to: tests that mutate files copy a fixture to `%TEMP%/roslynk-tests/<guid>` through the `CreateScratch...` helpers, excluding `bin`/`obj` (TestSolutions.cs - CreateScratch, CopyExcludingBuildOutput).
3. **TST-3** — Restore once per fixture, then clone: each fixture is restored once per process, before its first load, and each scratch copy receives the restore output with the fixture's absolute path rewritten, so a copy pays no `dotnet restore`; a copy a test builds is built with `--no-restore`, because a restore would rewrite its assets file and reload the solution (TestSolutions.cs - EnsureSourceRestored, CloneRestoreOutputs, BuildScratchGenerator).
4. **TST-4** — The generator fixture's generator project is built once per process before that solution loads, because the design-time build never compiles an analyzer reference; scratch copies receive the built DLL (TestSolutions.cs - SourceGeneratorBuilt, CreateScratchGeneratorSolution).
5. **TST-5** — The LargeType fixture's huge sources are generated at prepare time, never committed, and written temp-then-move so two test assemblies preparing the fixture concurrently never expose a partial file (TestSolutions.cs - WriteLargeTypeGeneratedSources, WriteGeneratedSource).
6. **TST-6** — Teardown disposes the registry before deleting scratch copies, because the registry owns the build host holding the files; a deletion that still fails is retried in the background and never fails the test (Helpers/MutatingTestBase.cs - DisposeAsync; Helpers/ScratchDirectories.cs - Delete, RetryPendingAsync).
7. **TST-7** — Scratch debris from a killed run is cleared when the test assembly loads, before any test has created a directory (Helpers/ScratchDirectorySweeper.cs - SweepPreviousRuns).
8. **TST-8** — A shared snapshot's `status` header is not part of what a query produced — a concurrent diagnostics build republishes the shared instance `Building` — so content assertions go through `OutlineAssert` instead of pinning the whole string (Helpers/OutlineAssert.cs - HeadersAre, HasNoSymbols, WithoutStatus).
9. **TST-9** — The analyzer budget is raised for the suite (`ROSLYNK_ANALYZER_BUDGET_SECONDS=60` via `RuntimeHostConfigurationOption`) so a busy machine does not flip code-action tests to the compiler-only fallback ([DIA-6](../Morris.Roslynk/Infrastructure/Diagnostics/README.md)) (Morris.Roslynk.Tests.csproj).
10. **TST-10** — Service composition in tests mirrors `AddRoslynk`: a shared `DocumentDiagnosticsProvider` between a tool and the diagnostics service behind it, as the server composes them ([REG-2](../Morris.Roslynk/README.md)) (TestServices.cs - ApplyCodeFix, RemoveUnusedUsings).

## Side Effects

11. **TST-11** — Runs `dotnet restore`/`dotnet build` processes for fixtures (with the MSBuild environment variables removed) and creates and deletes scratch directories under `%TEMP%/roslynk-tests`; a process-exit hook deletes directories a shared instance still holds open (TestSolutions.cs - RunDotnet; Helpers/ScratchDirectories.cs - Track).

## Verification

- See [R-1](../../../docs/specs/README.md).
- The regression folders mirror the engine's areas: `Features/`, `Infrastructure/`, `Server/`.