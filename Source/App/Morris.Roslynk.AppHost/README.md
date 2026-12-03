# Morris.Roslynk.AppHost

## Overview

The .NET Aspire development host for Roslynk: it launches the MCP project as an Aspire-managed resource for local development. It is a dev-only orchestration project and ships in no package.

## Interface

- (AppHost.cs - top-level statements) — adds `Projects.Morris_Roslynk_Mcp` as resource `roslynk-mcp` with launch profile `Aspire` and an unproxied HTTP endpoint on port 6502.
- (aspire.config.json - appHost.path) — points the Aspire CLI at `Morris.Roslynk.AppHost.csproj`.

## Invariants

- **APH-1**: The declared endpoint must be the exact unproxied loopback endpoint the MCP host binds itself — the default port 6502, matching [HST-1](../Morris.Roslynk.Mcp/Hosting/README.md), so it must change together with `Roslynk:Port` — because the MCP project owns its Kestrel binding; the explicit `Aspire` launch profile makes Visual Studio launch the MCP project itself instead of a broken executable-style launch (AppHost.cs).
- **APH-2**: The project audits only its own direct packages (`NuGetAuditMode=direct`) because Aspire's transitive graph pulls MessagePack 2.5.192 (GHSA-hv8m-jj95-wg3x) with no patched 2.5.x to pin to, and this never-shipped dev host gains no safety from failing the build on it (Morris.Roslynk.AppHost.csproj).

## Side Effects

- Launches the Morris.Roslynk.Mcp project as an Aspire resource on the APH-1 endpoint (AppHost.cs).

## Verification

- See [R-1](../../../docs/specs/README.md).