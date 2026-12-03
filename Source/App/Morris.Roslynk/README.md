# Morris.Roslynk

## Overview

The Roslynk engine: Roslyn workspace loading, feature tools and shared infrastructure in one assembly. This folder holds only the two composition-root classes that bind the engine's services and publish its MCP tool surface; the subfolders are listed under Interface.

## Interface

- (McpToolsRegistration.cs - WithRoslynkTools) — `IMcpServerBuilder` extension hosts must use to publish the tool set.
- (_ServicesRegistration.cs - AddRoslynk) — `IServiceCollection` extension registering the engine's services; the optional `ResponseBudget` and `LoadWaitTimeout` parameters default them when the host passes none.
- Internals are visible to the test assemblies `Morris.Roslynk.Tests` and `Morris.Roslynk.McpTests` (Morris.Roslynk.csproj - InternalsVisibleTo).
- Features: [Features](Features/README.md) - the `[McpServerToolType]` feature tool slices.
- Infrastructure: [Infrastructure](Infrastructure/README.md) - the shared engine mechanisms.

## Invariants

- **REG-1**: MCP tool registration contract — tool classes carry `[McpServerToolType]`, hosts bind them through `WithRoslynkTools()` rather than a bare `WithToolsFromAssembly`, and each tool method's `[Description]` attribute is its published contract: `WithRoslynkTools` discovers the tools from this assembly via `WithToolsFromAssembly(typeof(ServicesRegistration).Assembly)` and then replaces every non-keyed `McpServerTool` descriptor in the `IServiceCollection` with a `RoslynkTool` wrapper (resolved from the original registration together with the host's `ResponseBudget`), so the published schema and failure shape are identical everywhere Roslynk is hosted (McpToolsRegistration.cs - WithRoslynkTools, Resolve).
- **REG-2**: `AddRoslynk` registers the singletons the feature tools depend on — `InstanceRegistry`, `DiagnosticsService`, `SymbolResolver`, `ProjectionService`, `ConditionalCoverage`, `ApplyPipeline`, `DocumentDiagnosticsProvider`, `CodeActionService`, and `SolutionMetrics` built on the process-wide `RoslynkMeter.Instance` — plus the `ResponseBudget` and `LoadWaitTimeout` plain values, so the engine stays config-free (_ServicesRegistration.cs - AddRoslynk).
- **REG-3**: The MSBuild assemblies are compile-only: `Microsoft.Build`, `Microsoft.Build.Framework` and `Microsoft.NET.StringTools` are referenced with `ExcludeAssets="runtime"` (`PrivateAssets="all"`), so their runtime assemblies must come from the SDK that MSBuildLocator resolves (MSBL001); `Microsoft.Build` is loaded only to write and replay the design-time load's binary log (Morris.Roslynk.csproj).

## Side Effects

- Both extensions mutate the host's `IServiceCollection` in place, as [REG-1](#invariants) and [REG-2](#invariants) describe.

## Verification

- See [R-1](../../../docs/specs/README.md).
- Composition parity with the published surface is exercised by [Server](../Morris.Roslynk.McpTests/Server/README.md).