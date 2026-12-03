# Observability

## Overview

OpenTelemetry wiring for the Roslynk MCP host: OTLP traces, metrics and logs that are activated only when an OTLP endpoint is configured, trace names that follow the MCP tool that ran, and an exporter-level filter that keeps MCP protocol chatter off the dashboard.

## Interface

- Parent contract: [Morris.Roslynk.Mcp](../README.md).
- (OpenTelemetryExtensions.cs - AddRoslynkObservability) — wires traces, metrics and logs; configuration keys (OpenTelemetryExtensions.cs - OtlpEndpointKey), `OtlpProtocolKey`, `OtlpHeadersKey`.
- (McpToolTraceNaming.cs - NameTracesAfterTools) — installs the CallTool filter; constants (McpToolTraceNaming.cs - ToolNameTag) `mcp.tool.name`, `ArgumentTagPrefix` `mcp.tool.arg.`, `SessionIdTag` `mcp.session.id`, `SessionIdHeader` `Mcp-Session-Id`, `McpActivitySourceName`, `AspNetCoreActivitySourceName`; (McpToolTraceNaming.cs - RecordSessionId).
- (McpToolSpanNameProcessor.cs - OnEnd) — promotes the tool-name tag to the request span's display name at span end.
- (McpTransportNoiseFilterExporter.cs - Export) — the filtering OTLP trace exporter.

## Invariants

- **OBS-1**: OpenTelemetry is wired only when `OTEL_EXPORTER_OTLP_ENDPOINT` is set to a non-whitespace value; with no endpoint nothing is registered and nothing is emitted (OpenTelemetryExtensions.cs - AddRoslynkObservability, OtlpEndpointKey).
- **OBS-2**: The CallTool filter tags every span of the call's ancestry with `mcp.tool.name` and records each argument as `mcp.tool.arg.<name>` on the outermost span (strings as their value, everything else as raw JSON text) (McpToolTraceNaming.cs - NameTracesAfterTools, Record).
- **OBS-3**: Only ASP.NET Core request spans are renamed: at span end, after the instrumentation has applied its own `{method} {route}` name, a non-empty `mcp.tool.name` tag is promoted to the display name; the MCP SDK's own `tools/call` span keeps its name to stay distinguishable (McpToolSpanNameProcessor.cs - OnEnd).
- **OBS-4**: The exporter drops transport-noise spans before OTLP: the MCP SDK's `initialize`, `tools/list`, `ping`, `server/discover` and `notifications/*` spans, plus ASP.NET Core server spans whose request carried no tool call; it derives from `OtlpTraceExporter` rather than wrapping one so the SDK's `ParentProvider` (and with it the trace resource) stays intact, because filtering inside the exporter is the only place an ended span can still be stopped (McpTransportNoiseFilterExporter.cs - Export, IsTransportNoise).
- **OBS-5**: The OTLP trace exporter is constructed by hand (not via `AddOtlpExporter`) so the noise filter can be added before the SDK owns it, behind a `BatchActivityExportProcessor`; the protocol defaults to gRPC, `http/protobuf` selects `HttpProtobuf`, and `OTEL_EXPORTER_OTLP_HEADERS` is forwarded (OpenTelemetryExtensions.cs - AddOtlpExporterWithNoiseFilter).
- **OBS-6**: Tracing listens to the engine's `RoslynkActivitySource` and the MCP SDK's activity source; ASP.NET Core request spans are enriched with the `Mcp-Session-Id` header value as `mcp.session.id`; metrics listen to `RoslynkMeter` and ASP.NET Core instrumentation; logs are exported with formatted messages and scopes (OpenTelemetryExtensions.cs - AddRoslynkObservability; McpToolTraceNaming.cs - RecordSessionId, SessionIdHeader).

## Side Effects

- Exports traces, metrics and logs to the configured OTLP endpoint while OBS-1's condition holds (OpenTelemetryExtensions.cs - AddRoslynkObservability).
- Mutates spans: tool-name and argument tags are set across a call's ancestry, the session id tag is set on the request span, and the request span's display name is rewritten at span end (McpToolTraceNaming.cs - Record; McpToolSpanNameProcessor.cs - OnEnd).
- Drops filtered spans so they never reach the OTLP endpoint (McpTransportNoiseFilterExporter.cs - Export).

## Verification

- See [R-1](../../../../docs/specs/README.md).