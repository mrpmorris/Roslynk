# Server

## Overview

Shared scaffolding for the published-MCP-surface tests in this folder: `ServerBuilder` composes the published tool set with the real host's tool registration, and `PublishedSchema` centralizes reading a published input schema. Both files are test support despite their non-test names; `ImpactAnalysisRecipeTests`, `MultiQuerySchemaTests` and `ToolSchemaTests` use `ServerBuilder` as a fixture.

## Interface

- Parent contract: [Morris.Roslynk.McpTests](../README.md).
- (ServerBuilder.cs - ServerBuilder) — public sealed `IDisposable` fixture exposing (ServerBuilder.cs - Tools), the resolved `IReadOnlyList<McpServerTool>`.
- (PublishedSchema.cs - Properties) — internal; the parameter names a published input schema declares, keyed ordinally; (PublishedSchema.cs - Required) — the names the schema requires.

## Invariants

- **SRV-1**: `ServerBuilder` registers `AddRoslynk()` plus `AddMcpServer().WithRoslynkTools()` — the real host's tool registration, with default engine values and no server options — so tests exercise the published tool set rather than a parallel one (ServerBuilder.cs); see [REG-1](../../Morris.Roslynk/README.md).
- **SRV-2**: `ServerBuilder` is shared as an xUnit class fixture: exactly one instance per test class, owned and disposed by the fixture lifetime, so no test can witness a second instance (ServerBuilder.cs).
- **SRV-3**: `PublishedSchema` reads only the `properties` and `required` members of a schema document, keeping the schema-reading shape in one place (PublishedSchema.cs - Properties, Required).

## Side Effects

- Builds a `ServiceProvider` owning the engine singletons for the fixture's lifetime and disposes it when the class's tests complete (ServerBuilder.cs - Dispose).

## Verification

- See [R-1](../../../../docs/specs/README.md).