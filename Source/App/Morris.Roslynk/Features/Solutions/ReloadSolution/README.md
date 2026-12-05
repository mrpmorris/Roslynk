# ReloadSolution

The `reload_solution` tool: it asks the instance registry to re-evaluate a solution from disk with MSBuild and returns immediately, reporting the current model while the replacement load runs in the background. The solution does not need to be open and the path is not validated: a never-opened path opens here (its initial load continues in the background), and a path that cannot load reports `status=Building` with `projects=0` and later `Faulted` rather than `NotFound`. Tool registration follows [REG-1](../../../README.md).

## Interface

- (ReloadSolutionTool.cs - ReloadSolutionTool) — the `[McpServerToolType]` tool class, published as `reload_solution` (ReloadSolutionTool.cs - ReloadSolutionName).
- (ReloadSolutionTool.cs - ReloadSolution) — synchronous tool method: `solutionId`.
- Parent: [Solutions](../README.md); siblings: [GetSolutionStatus](../GetSolutionStatus/README.md), [OpenSolution](../OpenSolution/README.md).

## Invariants

1. **RS-1** — Reload is initiated through `InstanceRegistry.BeginReload` and the tool returns without waiting: `solutionId`, `status` and `projects` come from the current model, which keeps serving reads with `status=Building` until the replacement publishes; an instance that was never opened keeps its initial load instead of rebuilding, and the path is not validated — a nonexistent or unloadable path reports `Building`/`projects=0` and later `Faulted`, not `NotFound`; rebuild coalescing and queue publication follow [LIF-4](../../../Infrastructure/Lifecycle/README.md) (ReloadSolutionTool.cs - ReloadSolution; InstanceRegistry.cs - BeginReload).
2. **RS-2** — A `Faulted` current model returns `error=Faulted` with the model's fault message, defaulting to "The reload failed." (ReloadSolutionTool.cs - ReloadSolution).
3. **RS-3** — Source files are unchanged: the tool issues no disk writes; the reload is a re-evaluation of the solution's build inputs (ReloadSolutionTool.cs - ReloadSolution [Description]).

## Side Effects

- Triggers a background MSBuild re-evaluation of the solution; the replacement workspace's publication flows through the instance queue ([LIF-1](../../../Infrastructure/Lifecycle/README.md), [LIF-4](../../../Infrastructure/Lifecycle/README.md)) (ReloadSolutionTool.cs - ReloadSolution).

## Verification

- See [R-1](../../../../../../docs/specs/README.md).