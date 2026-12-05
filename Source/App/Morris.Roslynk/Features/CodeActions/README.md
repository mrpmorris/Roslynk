# CodeActions

The code-action tool group: listing fixes and refactorings (`get_code_actions`), applying a discovered action (`apply_code_action`), and applying a diagnostic's fix (`apply_code_fix`). All three are MCP tools sharing the [CodeActions](../../Infrastructure/CodeActions/README.md) infrastructure and the Razor seams ([RAZ-2](../../Infrastructure/Razor/README.md)): `get_code_actions` resolves paths and maps positions through `RazorSourceDocument`, the two write tools fold generated-C# changes back. `get_code_actions` enters through the shared read-only contract [SP-1](../../../../../docs/specs/points.md); the two write tools enter through a single `instance.CurrentModel` capture (ACA-1, ACF-1) and persist through the shared write contract [SP-7](../../../../../docs/specs/points.md).

## Subdirectories & Boundaries

- ApplyCodeAction: [ApplyCodeAction](ApplyCodeAction/README.md) - `apply_code_action`; applies an action id minted by `get_code_actions`.
- ApplyCodeFix: [ApplyCodeFix](ApplyCodeFix/README.md) - `apply_code_fix`; fixes a diagnostic by id and position.
- GetCodeActions: [GetCodeActions](GetCodeActions/README.md) - `get_code_actions`; lists fixes and refactorings at a position or selection.