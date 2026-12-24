---
name: open-solution
description: Open the workspace .sln/.slnx in Roslynk so semantic MCP tools are available
---

# Open solution in Roslynk

1. Locate the solution file in the workspace (prefer `.slnx`, else `.sln`). Use an absolute path.
2. Call the Roslynk MCP tool `open_solution` with that `solutionPath` (leave `noWait` unset).
3. Confirm readiness with `get_solution_status` if the response was incomplete or returned `error=Indexing`.
4. Briefly tell the user the `solutionId` and that Roslynk is ready for diagnostics, navigation, and edits.
