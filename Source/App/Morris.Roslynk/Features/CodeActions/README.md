# CodeActions

The code-action tool group: listing fixes and refactorings (`get_code_actions`), applying a discovered action (`apply_code_action`), and applying a diagnostic's fix (`apply_code_fix`). All three are MCP tools sharing the [CodeActions](../../Infrastructure/CodeActions/README.md) infrastructure, the shared entry contract [SP-1](../../../../../docs/specs/points.md), and - for the two write tools - the shared write contract [SP-7](../../../../../docs/specs/points.md) plus the Razor seams ([RAZ-2](../../Infrastructure/Razor/README.md)).

## Subdirectories & Boundaries

- ApplyCodeAction: [ApplyCodeAction](ApplyCodeAction/README.md) - `apply_code_action`; applies an action id minted by `get_code_actions`.
- ApplyCodeFix: [ApplyCodeFix](ApplyCodeFix/README.md) - `apply_code_fix`; fixes a diagnostic by id and position.
- GetCodeActions: [GetCodeActions](GetCodeActions/README.md) - `get_code_actions`; lists fixes and refactorings at a position or selection.