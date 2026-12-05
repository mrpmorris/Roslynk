# Roslynk tool map

Compact map from the upstream Roslynk docs. Prefer live MCP tool schemas when present.

## Lifecycle

- `open_solution` — `solutionPath` (absolute), optional `noWait`
- `get_solution_status` — optional `solutionId`, `allLoadDiagnostics`
- `reload_solution` — only when the user explicitly asks

## Navigation

- `find_definition`, `get_expression_info` — position-based (`filePath`, `line`, `column`)
- `get_symbol`, `get_symbol_body`, `get_members`, `search_symbols`
- `multi_query` — batch read-only queries against one snapshot

## Relationships

- `find_references`, `find_reads`, `find_writes`
- `get_callers`, `get_callees`
- `find_implementations`, `get_type_hierarchy`

## Diagnostics and actions

- `get_diagnostics` — replaces `dotnet build`; severity flags default **false**
- `get_code_actions`, `apply_code_action`, `apply_code_fix`

## Editing

- `apply_patch` — git unified diff; paths relative to solution folder
- `rename_parameter`, `rename_symbol`, `change_signature`
- `extract_method`, `remove_unused_usings`
- All write tools support `checkOnly=true`

## Dead code

- `find_dead_code` — candidates, never deletes
- `find_dead_conditionals` — `#if` branches never compiled
