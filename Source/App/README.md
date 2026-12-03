# App

## Overview

`Source/App` holds the Roslynk solution's projects: the engine, the shipped host, the Aspire development host and the two test projects. The solution file and shared build configuration live one level up; see [Source](../README.md).

## Subdirectories & Boundaries

- Morris.Roslynk: [Morris.Roslynk](Morris.Roslynk/README.md) - the engine: feature tools, shared infrastructure, composition root.
- Morris.Roslynk.Mcp: [Morris.Roslynk.Mcp](Morris.Roslynk.Mcp/README.md) - the shipped `Roslynk` .NET tool: loopback HTTP daemon and stdio bridge.
- Morris.Roslynk.AppHost: [Morris.Roslynk.AppHost](Morris.Roslynk.AppHost/README.md) - the Aspire development host.
- Morris.Roslynk.Tests: [Morris.Roslynk.Tests](Morris.Roslynk.Tests/README.md) - the engine's behavioral tests and their fixture-and-registry discipline.
- Morris.Roslynk.McpTests: [Morris.Roslynk.McpTests](Morris.Roslynk.McpTests/README.md) - the published MCP surface and hosting-layer tests.