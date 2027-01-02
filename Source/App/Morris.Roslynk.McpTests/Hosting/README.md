# Hosting

## Overview

Transport-facing tests of the [hosting layer](../../Morris.Roslynk.Mcp/Hosting/README.md): every class pins one hosting behavior against a real loopback Kestrel host or the handshake's control seam, so the daemon's wire behavior — not a mock of it — is what is asserted. Sibling contract: [Server](../Server/README.md).

## Interface

- Parent contract: [Morris.Roslynk.McpTests](../README.md) · Sibling: [Server](../Server/README.md).
- (AppSettingsExampleTests.cs - AppSettingsExampleTests) — daemon defaults with no `appsettings.json`, and the shipped example file.
- (DaemonEndpointsTests.cs - DaemonEndpointsTests) — `/version`, `/shutdown` and `/restart` against a real Kestrel host.
- (DaemonHandshakeTests.cs - DaemonHandshakeTests) — `DaemonHandshake.EnsureRunningAsync` against a fake `IDaemonControl` (DaemonHandshakeTests.cs - FakeDaemonControl).
- (DaemonRecoveryTests.cs - DaemonRecoveryTests) — a bridge request whose daemon has stopped.
- (DaemonRunnerTests.cs - DaemonRunnerTests) — a daemon whose port is already taken.
- (InvalidJsonBodyTests.cs - InvalidJsonBodyTests) — the malformed-body diagnosis over the real MCP composition (InvalidJsonBodyTests.cs - McpTestHost).
- (RoslynkSettingsTests.cs - RoslynkSettingsTests) — every `Effective` default and clamp.
- (LoopbackOnlyTests/DefaultPortTests.cs - DefaultPortTests) — the default port constant.

## Invariants

1. **HTS-1** — [HST-5](../../Morris.Roslynk.Mcp/Hosting/README.md) is asserted over real HTTP (the own-version refusal answers 409), with the restart marker reset between hosts via `DaemonEndpoints.ResetRestartState` (DaemonEndpointsTests.cs - DaemonTestHost.StartAsync, ResetRestartState, Stopped).
2. **HTS-2** — [HST-4](../../Morris.Roslynk.Mcp/Hosting/README.md) is tested through its `IDaemonControl` seam with a fake covering: a version match reused, a mismatch restarted then started or fallen back to shutdown, mid-startup tolerance, a port never freed failing while naming both versions, an `AlreadyMatching` race starting nothing, development-daemon reuse, a forced restart of a matching daemon, an unsupported shutdown failing, a started daemon reporting another version, and a listener that never answers (DaemonHandshakeTests.cs - FakeDaemonControl, Options).
3. **HTS-3** — The malformed-body diagnosis uses the daemon's middleware and transport pipeline (`AddRoslynk`, `AddMcpServer().WithHttpTransport().WithRoslynkTools()`, `UseMcpBodyValidation`, `MapMcp`) and is driven by real requests asserting [HST-10](../../Morris.Roslynk.Mcp/Hosting/README.md), plus that valid non-JSON-RPC keeps the transport's `-32600` and a valid `initialize` passes through untouched (InvalidJsonBodyTests.cs - McpTestHost.StartAsync, PostJsonAsync).
4. **HTS-4** — Every default and clamp of [HST-3](../../Morris.Roslynk.Mcp/Hosting/README.md) is pinned through `RoslynkSettings.FromConfiguration` (RoslynkSettingsTests.cs - Bind).
5. **HTS-5** — The daemon runs without an `appsettings.json` (code defaults answer `/version`, and none is created), and the shipped `appsettings.json.example` binds nothing, so its commented keys leave the defaults standing (AppSettingsExampleTests.cs - WhenTheDaemonStartsWithNoAppSettingsFile_ThenItRunsOnCodeDefaultsAndAnswersTheVersionEndpoint, WhenTheExampleFileIsLoadedAsAppSettings_ThenTheCodeDefaultsApply). See [MCP-6](../../Morris.Roslynk.Mcp/README.md).
6. **HTS-6** — The default port of [HST-1](../../Morris.Roslynk.Mcp/Hosting/README.md) is pinned (LoopbackOnlyTests/DefaultPortTests.cs - WhenNoPortIsConfigured_ThenTheDefaultLoopbackPortIs6502).
7. **HTS-7** — [HST-11](../../Morris.Roslynk.Mcp/Hosting/README.md) is asserted with a real `McpClient` whose daemon is stopped and started again on the same port, and with fakes for concurrent refusals, a connection dropped part-way and a daemon that cannot be started (DaemonRecoveryTests.cs - StartDaemonAsync, PingAsync).
8. **HTS-8** — [HST-12](../../Morris.Roslynk.Mcp/Hosting/README.md) is asserted with two real Kestrel hosts on one port, and with a plain TCP listener holding it while a fake `IDaemonControl` plays a slow, silent or departed holder; a captured log shows that running background services are not reported as failed, and a fake service lifetime records the exit code it holds when stopped, on Windows only (DaemonRunnerTests.cs - CreateDaemon, FakeControl, CapturingLoggerProvider, FakeServiceLifetime).

## Side Effects

- Binds free loopback ports with `TcpListener` probes and starts real Kestrel hosts per test (AppSettingsExampleTests.cs - TestHost.FreePort; DaemonEndpointsTests.cs - DaemonTestHost.FreePort; InvalidJsonBodyTests.cs - McpTestHost.FreePort; DaemonRecoveryTests.cs - FreePort; DaemonRunnerTests.cs - FreePort).
- Creates and deletes temp directories under `%TEMP%/roslynk-tests` (AppSettingsExampleTests.cs - CreateEmptyDirectory).
- Resets the process-wide restart marker between endpoint tests (DaemonEndpointsTests.cs - ResetRestartState).

## Verification

- See [R-1](../../../../docs/specs/README.md).