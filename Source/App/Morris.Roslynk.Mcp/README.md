# Morris.Roslynk.Mcp

## Overview

The shipped Roslynk host: an ASP.NET Core app published as the `Roslynk` .NET tool (command `roslynk`) that runs a loopback-only HTTP MCP daemon over the engine project [Morris.Roslynk](../Morris.Roslynk/README.md), plus a `stdio` mode that bridges a client-launched session to that daemon. This folder holds the composition root; the hosting mechanics and observability wiring live in their own contracts.

## Interface

- (Program.cs - top-level statements) — `roslynk stdio` runs the stdio bridge; every other invocation composes and runs the HTTP daemon.
- (McpServerRegistration.cs - Configure) — internal; sets the MCP `ServerInfo` (name `Roslynk`, title `Roslynk; C# semantic intelligence`, version from `AssemblyName.Version` with a `1.0.0` fallback — not the informational version `DaemonVersion` uses) and the shared `ServerInstructions`, then calls `NameTracesAfterTools`.
- Hosting: [Hosting](Hosting/README.md) - daemon lifecycle, settings, stdio bridge, eviction and body validation.
- Observability: [Observability](Observability/README.md) - OTLP wiring and tool-call trace naming.

## Invariants

- **MCP-1**: `roslynk stdio` runs the stdio bridge and never builds the HTTP host; any other invocation starts the daemon (Program.cs - top-level statements); see [HST-8](Hosting/README.md).
- **MCP-2**: The content root is the install directory (`AppContext.BaseDirectory`), not the working directory, so the host's recursive appsettings watcher cannot exhaust the OS watch limit in a caller's home directory and starve the solution file watchers (Program.cs).
- **MCP-3**: The `RoslynkSettings` object loaded per [HST-2](Hosting/README.md) is registered as a singleton with no `IOptionsMonitor` (Program.cs).
- **MCP-4**: Shared MCP guidance has one home: the server instructions live only in `McpServerRegistration.Configure`, while each tool's `[Description]` attribute carries only its own contract (McpServerRegistration.cs - Configure).
- **MCP-5**: The engine is configured with plain values, not configuration: `AddRoslynk(new ResponseBudget(settings.EffectiveMaxChars), settings.EffectiveLoadWaitTimeout)` (Program.cs); see [REG-2](../Morris.Roslynk/README.md).
- **MCP-6**: The project ships as a dotnet tool (`PackAsTool`, `ToolCommandName` `roslynk`, `PackageId` `Roslynk`), with `appsettings.json.example` copied beside the executable because the Web SDK does not treat the non-`.json` extension as content (Morris.Roslynk.Mcp.csproj).

## Side Effects

- Serves `MapMcp` and the daemon handshake endpoints over loopback Kestrel ([HST-1](Hosting/README.md), [HST-5](Hosting/README.md)).
- Registers the idle-eviction hosted service and eagerly resolves `SolutionMetrics` so its observable instrument exists for the process lifetime (Program.cs); see [HST-9](Hosting/README.md).
- Registers Windows-service support, which takes effect only when the process is launched by the Windows Service Control Manager (Program.cs).
- Adds the MCP body-validation middleware before `MapMcp` (Program.cs); see [HST-10](Hosting/README.md).
- Wires OpenTelemetry only when an OTLP endpoint is configured; see [OBS-1](Observability/README.md).

## Verification

- See [R-1](../../../docs/specs/README.md).