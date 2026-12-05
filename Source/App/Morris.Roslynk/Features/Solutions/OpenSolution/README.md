# OpenSolution

The `open_solution` tool: it opens a `.sln`/`.slnx` through the instance registry, waits for the initial load (or returns immediately with `noWait`), and reports the normalized solution id, status, project count and load diagnostics with per-project document counts. Tool registration follows [REG-1](../../../README.md).

## Interface

- (OpenSolutionTool.cs - OpenSolutionTool) — the `[McpServerToolType]` tool class, published as `open_solution` (OpenSolutionTool.cs - OpenSolutionName).
- (OpenSolutionTool.cs - OpenSolution) — tool method: `solutionPath`, `noWait`.
- Parent: [Solutions](../README.md); siblings: [GetSolutionStatus](../GetSolutionStatus/README.md), [ReloadSolution](../ReloadSolution/README.md).

## Invariants

1. **OS-1** — A path that does not exist returns `NotFound` (with `Faulted` status) before any registry work (OpenSolutionTool.cs - OpenSolution).
2. **OS-2** — `noWait=true` starts or reuses the load without waiting (status `Building`, or no `status` header when already loaded, since an absent `status` means `Ready` per [OUT-1](../../../Infrastructure/Outlines/README.md)); the default path joins the in-flight initial load and waits up to the server's load timeout before reading the model, so repeated opens reuse the instance — on timeout the response reports the still-building status with `projects=0` (OpenSolutionTool.cs - OpenSolution [Description], OpenSolutionTool.cs - OpenSolution).
3. **OS-3** — A `Faulted` model returns `error=Faulted` carrying the model's fault message (OpenSolutionTool.cs - OpenSolution).
4. **OS-4** — Headers are `solutionId` (the normalized absolute path with forward slashes, reusable verbatim in JSON), `status` (omitted when the model is `Ready`, per [OUT-1](../../../Infrastructure/Outlines/README.md)), `projects`, `loadDiagnostics` (the workspace's load-diagnostic count); body rows are `<solution-relative project path>,<document count>`, falling back to the instance key's directory when no solution model exists yet (OpenSolutionTool.cs - OpenSolution).

## Side Effects

- Starts (or reuses) a solution load in the `InstanceRegistry`, creating the workspace, watcher and queue lifetime that other tools then join (OpenSolutionTool.cs - OpenSolution).

## Verification

- See [R-1](../../../../../../docs/specs/README.md).