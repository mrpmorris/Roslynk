# ReloadSolution

The `reload_solution` tool: it asks the instance registry to re-evaluate an open solution from disk with MSBuild and returns immediately, reporting the current model while the replacement load runs in the background. Tool registration follows [REG-1](../../../README.md).

## Interface

- (ReloadSolutionTool.cs - ReloadSolutionTool) — the `[McpServerToolType]` tool class, published as `reload_solution` (ReloadSolutionTool.cs - ReloadSolutionName).
- (ReloadSolutionTool.cs - ReloadSolution) — synchronous tool method: `solutionId`.
- Parent: [Solutions](../README.md); siblings: [GetSolutionStatus](../GetSolutionStatus/README.md), [OpenSolution](../OpenSolution/README.md).

## Invariants

1. **RS-1** — Reload is initiated through `InstanceRegistry.BeginReload` and the tool returns without waiting: `solutionId`, `status` and `projects` come from the current model, which keeps serving reads with `status=Building` until the replacement publishes; rebuild coalescing and queue publication follow [LIF-4](../../../Infrastructure/Lifecycle/README.md) (ReloadSolutionTool.cs - ReloadSolution).
2. **RS-2** — A `Faulted` current model returns `error=Faulted` with the model's fault message, defaulting to "The reload failed." (ReloadSolutionTool.cs - ReloadSolution).
3. **RS-3** — Source files are unchanged: the tool issues no disk writes; the reload is a re-evaluation of the solution's build inputs (ReloadSolutionTool.cs - ReloadSolution [Description]).

## Side Effects

- Triggers a background MSBuild re-evaluation of the solution; the replacement workspace's publication flows through the instance queue ([LIF-1](../../../Infrastructure/Lifecycle/README.md), [LIF-4](../../../Infrastructure/Lifecycle/README.md)) (ReloadSolutionTool.cs - ReloadSolution).

## Verification

- See [R-1](../../../../../../docs/specs/README.md).