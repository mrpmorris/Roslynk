# Morris.Roslynk.McpTests

## Overview

The xUnit test project for the MCP host (`IsTestProject`, references [Morris.Roslynk.Mcp](../Morris.Roslynk.Mcp/README.md)): it pins the published MCP tool surface — tool registration, published schemas, `multi_query` schema and transport-facing tool behavior — and the hosting layer. It declares no production source of its own.

## Subdirectories & Boundaries

- Server: [Server](Server/README.md) - shared composition (`ServerBuilder`) and published-schema reading (`PublishedSchema`) helpers behind this folder's tests.
- Hosting: [Hosting](Hosting/README.md) - transport-facing tests of the hosting layer (`AppSettingsExampleTests`, `DaemonEndpointsTests`, `DaemonHandshakeTests`, `InvalidJsonBodyTests`, `RoslynkSettingsTests`, `LoopbackOnlyTests`).