# Hosting

## Overview

Hosting layer of the Roslynk MCP host: it binds Kestrel to loopback only, loads the single `RoslynkSettings` object, runs the detached-daemon lifecycle (a Gradle-style version handshake that starts, replaces or recycles the shared daemon), bridges `stdio` clients to that daemon over HTTP, evicts idle solutions, and diagnoses malformed MCP JSON bodies. This layer is composed by the host project's `Program.cs`; see [Morris.Roslynk.Mcp](../README.md).

## Interface

- Parent contract: [Morris.Roslynk.Mcp](../README.md).
- (LoopbackOnlyExtensions.cs - AddLoopbackOnlyKestrel) — binds the host to loopback on a resolved port; (LoopbackOnlyExtensions.cs - DefaultPort) is 6502.
- (RoslynkSettings.cs - RoslynkSettings) — the one settings object; (RoslynkSettings.cs - Load) and (RoslynkSettings.cs - FromConfiguration) bind the `Roslynk` section; the `Effective` members (`EffectiveMaxChars`, `EffectiveLoadWaitSeconds`, `EffectiveLoadWaitTimeout`, `EffectiveIdleEvictionTimeout`, `EffectiveEvictionCheckInterval`, `EffectivePort`) apply the defaults.
- (DaemonEndpoints.cs - MapDaemonEndpoints) — maps `GET /version` (`VersionPath`), `POST /shutdown` (`ShutdownPath`) and `POST /restart` (`RestartPath`); (DaemonEndpoints.cs - ClientVersionParameter) names the shutdown caller's version; internal `ResetRestartState` clears the restart flag for test hosts.
- (DaemonVersion.cs - Current) — the running host's informational version; (DaemonVersion.cs - IsDevelopment) recognizes `0.0.1-local` builds.
- (DaemonHandshake.cs - EnsureRunningAsync) — the version handshake; (DaemonHandshake.cs - IDaemonControl) abstracts the daemon operations (production implementation: (HttpDaemonControl.cs - HttpDaemonControl)); (DaemonHandshake.cs - DaemonHandshakeOptions) carries port, expected version and budgets; outcomes (DaemonHandshake.cs - DaemonShutdownRequest) and (DaemonHandshake.cs - DaemonRestartRequest).
- (DaemonLauncher.cs - EnsureRunningAsync) — ensures the daemon runs, spawning it detached when needed; (DaemonLauncher.cs - LogFilePath) is the daemon's log file.
- (DaemonRunner.cs - RunAsync) — runs the daemon and returns its exit code, including when the port is already taken.
- (StdioBridge.cs - RunAsync) — the `stdio` entry point.
- (DaemonRecovery.cs - SendAsync) — sends a bridge request, starting the daemon again when it has stopped.
- (IdleEvictionService.cs - IdleEvictionService) — `BackgroundService` sweeping idle solutions.
- (McpBodyValidation.cs - UseMcpBodyValidation) — adds the JSON diagnosis middleware; (McpBodyValidation.cs - McpPath) is the only inspected route (`/`).

## Invariants

- **HST-1**: The MCP server is reachable from the local machine only: Kestrel is bound through `ListenLocalhost` and no option exists to bind an external interface; the default port is 6502 (LoopbackOnlyExtensions.cs - AddLoopbackOnlyKestrel, DefaultPort).
- **HST-2**: Bridge and daemon load settings through one object: `Load` reads `appsettings.json` beside the executable (`AppContext.BaseDirectory`), then environment variables, and binds the `Roslynk` section once; the daemon reads it once at startup, so changing any value requires a daemon restart (RoslynkSettings.cs - Load, FromConfiguration).
- **HST-3**: Every raw settings property is nullable so "not configured" is distinguishable from an explicit value, and only the `Effective` members own defaults: the response budget defaults to `ResponseBudget.DefaultMaxChars` and is raised to `ResponseBudget.MinimumMaxChars` (See [OUT-1](../../Morris.Roslynk/Infrastructure/Outlines/README.md)), the load wait defaults to 30 s with negatives clamped to zero, idle eviction defaults to 30 minutes with zero or less disabling it, the eviction sweep defaults to 5 minutes floored at 1, and the port defaults to `DefaultPort` (RoslynkSettings.cs - EffectiveMaxChars, EffectiveLoadWaitSeconds, EffectiveIdleEvictionTimeout, EffectiveEvictionCheckInterval, EffectivePort).
- **HST-4**: A running daemon is reused only when its `/version` answer equals the bridge's expected version; a development daemon (`0.0.1-local`, ignoring case and `+metadata`) is always reused; a mismatched daemon is asked to `/restart` with `/shutdown` as the fallback for daemons that predate it, and a shutdown answered 404 (`Unsupported`) throws naming both versions; `ForceRestart` (never set by `DaemonLauncher`) restarts even a matching daemon, reusing it if `/restart` is unsupported or unreachable; a freed port is awaited before a fresh daemon starts, and a listener that has not answered `/version` yet is treated as mid-startup and given the startup window rather than being declared mismatched (DaemonHandshake.cs - EnsureRunningAsync).
- **HST-5**: `POST /shutdown` refuses a client whose version equals the daemon's own (a concurrent bridge may already have replaced it) and refuses development daemons; `POST /restart` deliberately has no version guard, refuses development daemons and a second concurrent restart through the process-wide `RestartRequested` flag; both endpoints answer 202 before stopping the host, and `GET /version` returns the plain version (DaemonEndpoints.cs - MapDaemonEndpoints, ClientVersionParameter, RestartRequested).
- **HST-6**: The spawned daemon is detached and outlives the launcher so its warm workspaces are shared: a hidden window on Windows, `nohup` plus shell redirection on POSIX appending console output to `LogFilePath`; when the process host is `dotnet`, the daemon is relaunched as `dotnet <entry-assembly.dll>`; a port-bind race between bridges is benign — the loser's daemon exits per HST-12, and both bridges connect to the winner (DaemonLauncher.cs - StartDetached, DaemonCommand, LogFilePath).
- **HST-7**: Handshake HTTP calls are bounded by a 2 s request timeout via linked cancellation tokens so a half-started or wedged listener cannot stall the bridge, while a caller's own cancellation still propagates; the port probe is a synchronous `TcpClient.Connect` that reports `false` on `SocketException` (HttpDaemonControl.cs - TryGetVersionAsync, TryRequestShutdownAsync, TryRequestRestartAsync, IsListening).
- **HST-8**: The `stdio` bridge is only a doorbell and a pipe: it proxies `tools/list` and `tools/call` to the daemon through an MCP client over Streamable HTTP, reuses the daemon's `ServerInfo` and `ServerInstructions` verbatim, and registers no logging providers so nothing but JSON-RPC ever reaches stdout; the daemon-side session is disposed on exit so the daemon releases the session's solution ref-counts (StdioBridge.cs - RunAsync).
- **HST-9**: Idle eviction is disabled entirely when the idle window is zero or less; otherwise a `PeriodicTimer` fires every `EffectiveEvictionCheckInterval` and the decision to close a solution is made by `InstanceRegistry.EvictIdle`, not by this service (IdleEvictionService.cs - ExecuteAsync).
- **HST-10**: The body-validation middleware inspects only POSTs to `McpPath` with a non-whitespace body; the body is buffered with `EnableBuffering` and rewound on every path (including a parse failure) so the transport reads it unchanged, and is parsed once as raw UTF-8 with `Utf8JsonReader` (`isFinalBlock: true`, no decoded string or document tree); a `JsonException` is answered with HTTP 400 and JSON-RPC `-32700` carrying the line, the absolute byte offset and a hint, replacing the transport's generic rejection (McpBodyValidation.cs - ValidateMcpBodyAsync, ReadBodyAsync, WriteParseErrorAsync, McpPath).
- **HST-11**: A bridge outlives its daemon: when a request's connection is refused, the bridge runs the handshake of HST-4 again and repeats the request once. Only a refused connection is repeated, because the request never reached a daemon and so cannot apply a write twice; a connection that drops part-way fails that request and the next one recovers. One bridge's concurrent requests recover one at a time, and a daemon that cannot be started again is reported to the client as an `McpException` with the reason (DaemonRecovery.cs - SendAsync, RecoverAsync).
- **HST-12**: A daemon that finds its port taken never crashes: it exits 0 when the holder answers `/version`, and 1 with a logged error naming the port when the holder is gone or stays silent for the probe window (10 s), since a silent listener may be a daemon mid-startup; a stop requested during the window ends it at once with exit 0; the host is stopped only after the outcome is known, so a Windows service reports the same exit code; any other startup failure still throws (DaemonRunner.cs - RunAsync, IdentifyHolderAsync, SetServiceExitCode).

## Side Effects

- Spawns a detached daemon process per HST-6; `LogFilePath` is under the user's local application data (DaemonLauncher.cs - LogFilePath).
- Stops the host application on accepted shutdown and restart requests, logging both (DaemonEndpoints.cs - MapDaemonEndpoints).
- Opens loopback TCP probe connections and HTTP requests against the daemon port (HttpDaemonControl.cs - IsListening, TryGetVersionAsync).
- Closes idle solutions per HST-9 (IdleEvictionService.cs - ExecuteAsync).
- Buffers and rewinds request bodies of POSTs to the MCP route, renting buffers from `ArrayPool<byte>.Shared` (McpBodyValidation.cs - ValidateMcpBodyAsync, ReadBodyAsync).
- Opens an MCP client session to the daemon and serves stdio JSON-RPC for the launching client (StdioBridge.cs - RunAsync).

## Verification

- See [R-1](../../../../docs/specs/README.md).
- The layer's behavior tests live in the test project's Hosting folder (`Morris.Roslynk.McpTests/Hosting`).