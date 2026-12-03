# Infrastructure

## Overview

The shared engine mechanisms every feature tool composes (composition: [Morris.Roslynk](../README.md)). Publication, staleness, output shape and identity are decided here once; the tool slices reference these contracts instead of restating them, alongside the shared points [SP-1](../../../../docs/specs/points.md)–[SP-8](../../../../docs/specs/points.md).

## Subdirectories & Boundaries

- Accesses: [Accesses](Accesses/README.md) - the shared `find_reads`/`find_writes` access query and classifier.
- Callers: [Callers](Callers/README.md) - one operation-model definition of a call behind `get_callees`/`get_callers`, with the implicit-caller scan.
- CodeActions: [CodeActions](CodeActions/README.md) - headless discovery of Roslyn's fixes/refactorings and opaque `actionId` re-resolution.
- Common: [Common](Common/README.md) - the two outcome-vocabulary enums (`OperationalStatus`, `ResultStatus`).
- Diagnostics: [Diagnostics](Diagnostics/README.md) - per-project diagnostics computation, code-action diagnostics with budgets, the shared analyzer driver factory.
- Documentation: [Documentation](Documentation/README.md) - XML doc comments as normalized markdown, `<inheritdoc/>` resolution, shared parameter descriptions.
- Lifecycle: [Lifecycle](Lifecycle/README.md) - one instance per solution: the registry, single-writer publication, snapshot reads, rebuilds and diagnostics ordering.
- Observability: [Observability](Observability/README.md) - the engine's single `ActivitySource`/`Meter` and the open-solutions metric.
- Outlines: [Outlines](Outlines/README.md) - the compact `key=value` outline protocol, response budget, paging and placement helpers.
- Patching: [Patching](Patching/README.md) - the unified-diff model, lenient parser and content-anchored applier.
- Projections: [Projections](Projections/README.md) - conditional-compilation projections, identity grouping and dead-branch coverage.
- Razor: [Razor](Razor/README.md) - Razor generated C# in the model and the two seams every Razor-aware tool uses.
- References: [References](References/README.md) - the spurious `Dispose` reference filter shared by the reference, caller and dead-code tools.
- Renaming: [Renaming](Renaming/README.md) - multi-projection rename with Razor mapping, unioned in memory.
- Resolution: [Resolution](Resolution/README.md) - symbol identity, name parsing and resolution, local functions, generated declarations.
- Results: [Results](Results/README.md) - the structured failure payload (`Error`/`ErrorCode`) shared by every failure path.
- Tools: [Tools](Tools/README.md) - the MCP tool wrapper: schema republishing, unknown-argument refusal, exception mapping, budget backstop.
- Watching: [Watching](Watching/README.md) - file-event debouncing, classification and folding; freshness only, correctness from the write guards.
- Workspaces: [Workspaces](Workspaces/README.md) - fast solution loading (compiler-argument cache, shadow-copied analyzers) and the shared path/project helpers.
- Writing: [Writing](Writing/README.md) - semantic edit persistence: rebase, stale checks, the atomic batch writer, encoding.