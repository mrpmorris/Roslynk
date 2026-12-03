# installer

## Overview

A single Bash script that runs the Roslynk MCP host as a foreground console app on Linux, WSL or macOS by delegating to `dotnet run`. It is a launcher, not an installer of artifacts.

## Interface

- (run.sh - ROOT) — the repository root, resolved from the script's own location.
- (run.sh - PROJECT) — `Source/App/Morris.Roslynk.Mcp/Morris.Roslynk.Mcp.csproj` under ROOT.
- (run.sh - exec) — replaces the shell with a foreground `dotnet run --project "$PROJECT"` that forwards every script argument to the program.

## Invariants

- **INS-1**: `ROOT` and `PROJECT` are derived from `BASH_SOURCE`, so the script works from any working directory and always targets the MCP project of this repository (run.sh - ROOT, PROJECT).
- **INS-2**: The script runs under `set -euo pipefail`: a failed command or an unset variable aborts it (run.sh).
- **INS-3**: `dotnet` must be on PATH; when the command is missing the script writes an error to stderr asking for the .NET 11 SDK and exits 1 without starting anything (run.sh).

## Side Effects

- Replaces the shell process with `dotnet run` (`exec`), which builds and runs the MCP project with the caller's arguments (run.sh - exec).

## Verification

- See [R-1](../docs/specs/README.md).