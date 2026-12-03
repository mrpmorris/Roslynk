# GetSolutionStatus

The `get_solution_status` tool: it lists every loaded solution — or one, filtered by `solutionId` — with status, project counts and load/watch diagnostics, reading each instance's live model. Tool registration follows [REG-1](../../../README.md).

## Interface

- (GetSolutionStatusTool.cs - GetSolutionStatusTool) — the `[McpServerToolType]` tool class, published as `get_solution_status` (GetSolutionStatusTool.cs - GetSolutionStatusName).
- (GetSolutionStatusTool.cs - GetSolutionStatus) — synchronous tool method: `allLoadDiagnostics`, optional `solutionId`.
- (GetSolutionStatusTool.cs - MaxLoadDiagnostics) — public constant: 20 messages per kind per solution unless everything is requested.
- (GetSolutionStatusTool.cs - AppendMessages) — internal shared appender writing `key=` lines plus a `keysTruncated=` count.
- Parent: [Solutions](../README.md); siblings: [OpenSolution](../OpenSolution/README.md), [ReloadSolution](../ReloadSolution/README.md).

## Invariants

1. **GSS-1** — Rows read each instance's live `CurrentModel` directly rather than the fenced `ReadModelAsync` snapshot ([LIF-3](../../../Infrastructure/Lifecycle/README.md)); `loaded` comes from the model only when `Ready`, otherwise from `instance.LoadedProjects`, and `total` is `?` until the solution exists (GetSolutionStatusTool.cs - GetSolutionStatus).
2. **GSS-2** — `loadDiagnostic=`/`loadWarning=` lines appear only for `Ready` solutions (messages are final only once loading finished); `watchDiagnostic=` lines appear in any state when the watcher failed in a way a reload would not fix (GetSolutionStatusTool.cs - GetSolutionStatus).
3. **GSS-3** — At most `MaxLoadDiagnostics` (20) messages of each kind are listed unless `allLoadDiagnostics=true`; omitted ones are counted in `loadDiagnosticsTruncated=`/`loadWarningsTruncated=`/`watchDiagnosticsTruncated=`, including watch messages already dropped by the instance (beyond 100 the text is not kept) (GetSolutionStatusTool.cs - GetSolutionStatus, AppendMessages).
4. **GSS-4** — Messages are sorted with ordinal order before the cap is applied, so the cap is stable regardless of reporting order (GetSolutionStatusTool.cs - AppendMessages).
5. **GSS-5** — `solutionId` filtering: whitespace-only or unusable paths are `Invalid`; matching uses `SolutionKey` equality, which accepts the echoed id or an absolute path in either slash form; no match returns `NotFound` with `candidate=` lines for every loaded solution (GetSolutionStatusTool.cs - GetSolutionStatus).

## Side Effects

None.

## Verification

- See [R-1](../../../../../../docs/specs/README.md).