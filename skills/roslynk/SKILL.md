---
name: roslynk
description: >-
  Use Roslynk MCP tools for semantic inspection and edits of C#, Razor, and
  CSHTML in a loaded .NET solution. Prefer over grep, file reads, hand edits,
  and dotnet build for diagnostics, navigation, references, renames, and code
  actions. Use when working with *.cs, *.razor, *.cshtml, .sln/.slnx, or when
  the user asks to open a solution in Roslynk.
---

# Roslynk

Roslynk holds a live Roslyn compilation of a C# solution. Prefer it over grep,
file reads, hand-written edits, and `dotnet build` for anything semantic: it
answers from the compiler's symbol model (partial classes, generated code,
inactive `#if`, Razor) and never matches names inside comments or strings.

Tool schemas and server instructions win when they disagree with this skill.
See [references/tools.md](references/tools.md) for a compact tool map.

## First step

Call `open_solution` with the absolute path to a `.sln` / `.slnx`. The returned
`solutionId` is required by every other tool. Leave `noWait` unset so the call
waits for load. Only if you get `error=Indexing` should you retry shortly.

Never call `reload_solution` on your own — a file watcher picks up edits
(unless `get_solution_status` lists `watchDiagnostic=`). Suggest a reload
instead.

## Prefer these tools

| Need | Tool |
| --- | --- |
| Compile check (replaces `dotnet build`) | `get_diagnostics` |
| Go to definition / expression facts | `find_definition`, `get_expression_info` |
| Find symbol / members / body | `search_symbols`, `get_symbol`, `get_members`, `get_symbol_body` |
| Impact ("what uses X?") | Batch in `multi_query`: `find_references`, `get_callers`, `get_callees`, `find_implementations`, `get_type_hierarchy` |
| Fix / refactor at a position | `get_code_actions` → `apply_code_action`, or `apply_code_fix` |
| Safe rename / patch | `rename_symbol`, `rename_parameter`, `apply_patch` (`checkOnly=true` first for broad changes) |
| Dead code candidates | `find_dead_code`, `find_dead_conditionals` |

## Conventions

- Symbol names are `Namespace.Type.Member` (no `global::`).
- Positions are 1-based; `.cs`, `.razor`, and `.cshtml` are all supported.
- Errors are header-only: `Indexing` (retry), `Ambiguous`/`NotFound` (pick a
  `candidate=`), `Stale` (re-read), `Conflict` (re-run discovery).
- Watch `truncated=Y` and continue with `startItem`; use `countOnly=true` for totals.
- Do not reuse stale tool results after edits — re-query.

## Edit loop

1. Make the task's changes with Roslynk write tools.
2. Call `get_diagnostics` once at the end (bare call; read the counts).
3. If errors appeared, re-call with `includeErrors=true`.
4. Fix with `apply_code_fix` / `apply_code_action` / `apply_patch`, then repeat.
