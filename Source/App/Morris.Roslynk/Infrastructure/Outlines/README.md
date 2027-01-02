# Outlines

## Overview

The shared output layer of every tool: the compact `key=value` outline protocol, the server-wide response budget, item-based paging, the symbol-tree placement helpers and the one failure shape. Tools compose their results here instead of keeping per-tool formats or DTOs.

## Interface

- Parent: [Infrastructure](../README.md)
- `OutlineBuilder` (OutlineBuilder.cs - OutlineBuilder): `Header`, `Status`, `BeginBody`, `Line`, `Field`, `Sanitize`, `LocationSeparator`.
- `ResponseBudget` (ResponseBudget.cs - ResponseBudget): `DefaultMaxChars`, `MinimumMaxChars`, `Default`, `Fit`, `SafeCut`.
- `ItemPaging` (ItemPaging.cs - ItemPaging, internal): `Render`, `AutoPageSize`, with `OutlineItem` and the `PagedRender` outcomes `Complete`/`Page`/`Invalid` (ItemPaging.cs - PagedRender).
- `SymbolNode` (SymbolNode.cs - SymbolNode): `Child`, `ChildPath`, `AddLeaf`, `AddLocation`, `Render`, `Items`.
- `SymbolPlacement` (SymbolPlacement.cs - SymbolPlacement): `Place`, `MetadataBucket`, `GlobalNamespace`.
- `OutlineError` (OutlineError.cs - OutlineError): `Format`.
- `ChangedFilesOutline` (ChangedFilesOutline.cs - ChangedFilesOutline): `Write`.
- `FolderFiles` (FolderFiles.cs - FolderFiles, internal): `Write`.
- `LineWindow` (LineWindow.cs - LineWindow, internal): `CountLines`.
- `OutlinePath` (OutlinePath.cs - OutlinePath, internal): `Split`.
- `ParameterTypes` (ParameterTypes.cs - ParameterTypes): `Of`.
- `OutlineDescriptions` (OutlineDescriptions.cs - OutlineDescriptions, internal): `AccessSymbolName`, `CountOnlyOutput`.

## Invariants

- **OUT-1** — The outline protocol: `key=value` header lines, one blank line, then a tab-indented body; newlines are always `\n`; any header or free-text value carrying a line break is sanitized so one record stays on one line; booleans render `Y`/`N`; `status` is omitted when the solution is Ready. Every response is held under the server-wide `ResponseBudget` ceiling — 80,000 characters by default, raised to at least 8,000 — and `Fit` cuts an oversized result after its last whole line behind `outputTruncated=Y` and `fullOutputChars=` headers (OutlineBuilder.cs - OutlineBuilder; ResponseBudget.cs - ResponseBudget).
- **OUT-2** — One failure shape for every tool: `OutlineError.Format` writes a header-only block of `error=`, `errorMessage=` (sanitized), zero or more repeatable `candidate=` and `stale=` records, then `status`; tools call it instead of hand-writing the error path, so the format never drifts (OutlineError.cs - Format).
- **OUT-3** — `ItemPaging` packs whole items greedily in render order; a page re-emits each item's container-chain suffix so it reads standalone, and the first page of a fitting result is byte-identical to the unpaged output; paging headers (`truncated=Y`, `count=`, `nextStartItem=`, `partialItem=`) appear only when items were left out; when a page's first item cannot be carried whole beside its chain, the page emits the chain plus as much of the item as fits and names it with `partialItem=` — `Invalid` is returned only when the item would fit a fresh page but not beside its chain, its context alone exceeds the body budget, or a multi-line item would emit nothing; `countOnly` returns headers plus `count=`/`count.<kind>=` with no body and no paging headers (ItemPaging.cs - Render).
- **OUT-4** — `SymbolNode` children are keyed by their line text so repeated paths collapse to one shared parent; render order is deterministic (ordinal sort key, then position, then text), and `Items()` is an exact decomposition of `Render`, so any page is a subsequence of the very lines the whole render writes (SymbolNode.cs - Render; SymbolNode.cs - Items).
- **OUT-5** — `SymbolPlacement` nests a symbol under project → file → namespace → containing type(s) → local-function containers, taking the file from the location's display span (which follows Razor `#line` mappings) rather than the virtual generated tree path; a symbol declared outside source goes under the `<metadata>` bucket (SymbolPlacement.cs - Place).
- **OUT-6** — Inside one leaf field several values are pipe-delimited (`|`) and a value that itself contains a comma is single-quoted by `Field`; `ParameterTypes.Of` renders method parameter types that way, minimally qualified and without ref kinds (OutlineBuilder.cs - Field; ParameterTypes.cs - Of).
- **OUT-7** — Body grouping is deterministic: `ChangedFilesOutline` de-duplicates changed paths with the platform path comparer (case-insensitive on Windows and macOS, ordinal elsewhere) and groups them under the owning project, and `FolderFiles` collapses files sharing a folder under one folder line, sorted ordinally (ChangedFilesOutline.cs - Write; FolderFiles.cs - Write).
- **OUT-8** — `LineWindow.CountLines` counts one line per `\n` plus a final line when the text does not end with one, keeping each `\r` attached to its own line so CRLF and LF sources count alike (LineWindow.cs - CountLines).
- **OUT-9** — Description fragments shared verbatim by several tools' `[Description]` attributes live as compile-time `const`s in `OutlineDescriptions` (legal inside attribute arguments); shared conventions belong in the server instructions, not here (OutlineDescriptions.cs - OutlineDescriptions).

## Side Effects

- None.

## Verification

- See [R-1](../../../../../docs/specs/README.md).
- Component checks: `Source/App/Morris.Roslynk.Tests/Infrastructure/Outlines/`.