# Roslynk Blueprint

## System Overview

Roslynk is an MCP server that gives coding agents semantic tools over a loaded C# solution — symbol inspection, reference finding, diagnostics, code actions and guarded write operations — including Razor/CSHTML sources through their generated C#. It ships as the `Roslynk` .NET tool: an ASP.NET Core host exposing a loopback-only HTTP MCP daemon that a `stdio` bridge connects client-launched sessions to. Its process model is stated under Global Invariants below.

The engine ([Morris.Roslynk](../../Source/App/Morris.Roslynk/README.md)) owns workspace loading, the solution lifecycle, the feature tools and the shared mechanisms (resolution, projections, outlines, writing, watching, Razor). The host ([Morris.Roslynk.Mcp](../../Source/App/Morris.Roslynk.Mcp/README.md)) owns the daemon lifecycle, settings, idle eviction, observability and the stdio bridge. Two test projects pin the engine behavior and the published MCP surface; the repository also carries the Aspire development host and a POSIX launcher script for the MCP project.

## Reading These Contracts

- **R-2** — Contract map: a directory's contract is the `README.md` beside the code it documents. A folder with documented subdirectories is a blueprint (Hay) whose contract lists them; a folder with direct source files is a component package (Peanut). This blueprint and the shared points live in `docs/specs/`. Invariant ids are stable per contract file; where a prefix appears twice (`OBS-` in the engine's and the host's observability contracts, `GCA-` in the get_code_actions and get_callees contracts), citations name the file.
- **R-3** — Shared points: contracts that apply across many components are stated once in [points.md](points.md) as `SP-1`…`SP-8` and referenced by id wherever they apply; area-local invariants keep their own prefixes in their contract files.
- **R-4** — Scope. Documented: the production source under `Source/App` (including the test projects' fixture-and-support architecture) and `installer/`. Excluded: `Source/TestFixtures` (fixture solutions restored by the tests), `Benchmarks` (benchmark harness and its self-contained fixture solution), `skills/roslynk` (the user-facing skill document), `.github`, `Images`, hidden and generated directories (`bin`, `obj`, `artifacts`, `TestResults`), the test projects' per-area regression folders, and their test-support folders `Morris.Roslynk.Tests/Helpers`, `Morris.Roslynk.Tests/Server` and `Morris.Roslynk.McpTests/Hosting/LoopbackOnlyTests` (test-only code; their support architecture is covered by the project contracts).

## Subdirectories & System Boundaries

- Source: [Source](../../Source/README.md) - the solution, shared build configuration and the projects.
- installer: [installer](../../installer/README.md) - the POSIX launcher that runs the MCP host in the foreground via `dotnet run`.
- Benchmarks — the AI benchmark suite with its own self-contained fixture solution; excluded (R-4).
- skills — the roslynk user-facing skill document; excluded (R-4).
- docs — this specification tree.

## Global Invariants

The system-wide constraints are stated once where they are enforced and referenced elsewhere:

- One `RoslynInstance` per solution (any number per process), stated by the [Lifecycle contract](../../Source/App/Morris.Roslynk/Infrastructure/Lifecycle/README.md); one single-consumer queue per instance ([LIF-1](../../Source/App/Morris.Roslynk/Infrastructure/Lifecycle/README.md)), one publication generation per write ([LIF-2](../../Source/App/Morris.Roslynk/Infrastructure/Lifecycle/README.md)), one response budget per server ([OUT-1](../../Source/App/Morris.Roslynk/Infrastructure/Outlines/README.md)).
- Stale-write protection for every semantic edit: [WRI-1](../../Source/App/Morris.Roslynk/Infrastructure/Writing/README.md)/[WRI-2](../../Source/App/Morris.Roslynk/Infrastructure/Writing/README.md), formatted by the tools per [SP-7](points.md).
- One outline protocol, one failure shape and one response budget for every tool: [OUT-1](../../Source/App/Morris.Roslynk/Infrastructure/Outlines/README.md)/[OUT-2](../../Source/App/Morris.Roslynk/Infrastructure/Outlines/README.md), enforced again by the wrapper ([TOO-4](../../Source/App/Morris.Roslynk/Infrastructure/Tools/README.md), [TOO-5](../../Source/App/Morris.Roslynk/Infrastructure/Tools/README.md)).
- The shared tool patterns — read-only entry and capture, projection-wide resolution and union, paging, preview, persistence, generated-only refusals — are [SP-1](points.md)–[SP-8](points.md).

## Global Side Effects

- Disk writes only through the atomic batch writer, inside watched solution directories; the `.roslynk.tmp`/`.roslynk.bak` siblings are the server's own write signature ([WRI-3](../../Source/App/Morris.Roslynk/Infrastructure/Writing/README.md), [WAT-1](../../Source/App/Morris.Roslynk/Infrastructure/Watching/README.md)).
- Per-user caches and shadow copies under the local application data and `%TEMP%` ([WSP-14](../../Source/App/Morris.Roslynk/Infrastructure/Workspaces/README.md)).
- A loopback-only HTTP daemon on port 6502 by default, a detached daemon process with its log file, and a stdio bridge reusing it ([HST-1](../../Source/App/Morris.Roslynk.Mcp/Hosting/README.md), [HST-6](../../Source/App/Morris.Roslynk.Mcp/Hosting/README.md), [HST-8](../../Source/App/Morris.Roslynk.Mcp/Hosting/README.md)).
- OpenTelemetry export only when an OTLP endpoint is configured (host [OBS-1](../../Source/App/Morris.Roslynk.Mcp/Observability/README.md)); the engine emits through its single activity source ([OBS-1](../../Source/App/Morris.Roslynk/Infrastructure/Observability/README.md)).

## System Verification

- **R-1** — Full suite: `dotnet test Source/Morris.Roslynk.slnx --configuration Release`. Engine tests: `dotnet test Source/App/Morris.Roslynk.Tests/Morris.Roslynk.Tests.csproj`. Published-surface and host tests: `dotnet test Source/App/Morris.Roslynk.McpTests/Morris.Roslynk.McpTests.csproj`. A contract's Verification section cites `R-1` for this shared command and names its focused regression folders itself.