# Solutions

Feature slice for solution lifecycle tools: opening, reloading and inspecting loaded solutions. It holds no direct source; each tool lives in its own subdirectory.

## Subdirectories & Boundaries

- GetSolutionStatus: [GetSolutionStatus](GetSolutionStatus/README.md) — the `get_solution_status` tool: the status of loaded solutions (GSS-1…GSS-5).
- OpenSolution: [OpenSolution](OpenSolution/README.md) — the `open_solution` tool: opens a solution, waiting or `noWait` (OS-1…OS-4).
- ReloadSolution: [ReloadSolution](ReloadSolution/README.md) — the `reload_solution` tool: immediate, non-blocking MSBuild re-evaluation (RS-1…RS-3).