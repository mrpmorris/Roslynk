# Signatures

The signature-editing tool group: appending an optional parameter (`change_signature`) and renaming a parameter (`rename_parameter`). Both are MCP write tools that persist per the shared write contract [SP-7](../../../../../docs/specs/points.md).

## Subdirectories & Boundaries

- ChangeSignature: [ChangeSignature](ChangeSignature/README.md) - `change_signature`; appends one optional parameter to an ordinary method or local function, optionally threading a named argument through call sites.
- RenameParameter: [RenameParameter](RenameParameter/README.md) - `rename_parameter`; renames one parameter across the declaration's override/interface/partial family, planned per conditional-compilation projection.