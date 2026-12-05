# Patching

## Overview

Parsing and applying git-style unified diffs against file text: the model (`FilePatch`, `Hunk`), the lenient parser and the content-anchored applier (a pure transform, [PAT-6](#invariants)).

## Interface

- Parent: [Infrastructure](../README.md)
- `UnifiedDiffParser` (UnifiedDiffParser.cs - UnifiedDiffParser): `Parse`.
- `FilePatch` (FilePatch.cs - FilePatch): `OldPath`, `NewPath`, `IsCreation`, `IsDeletion`, `Path`, `Hunks`.
- `Hunk` (Hunk.cs - Hunk): the 1-based starts and lengths, `HasExplicitPosition`, `Lines`.
- `HunkLine` (HunkLine.cs - HunkLine) and `HunkLineKind` (HunkLineKind.cs - HunkLineKind): `Context`, `Added`, `Removed`.
- `PatchApplier` (PatchApplier.cs - PatchApplier): `Apply`.
- `PatchApplyResult` (PatchApplyResult.cs - PatchApplyResult): `Ok`, `Fail`, `Success`, `NewText`, `FailureReason`.

## Invariants

- **PAT-1** — Hunks are content-anchored: a hunk's old side (context plus removed lines) must match the current text ordinally. A ranged hunk anchors at its header line and searches outward; a bare `@@` hunk must match exactly one place — zero or several matches reject the patch rather than guess. A hunk whose surroundings have genuinely changed fails instead of corrupting the file, except a ranged pure-addition hunk (no context or removed lines), which is inserted at its header line unchecked (PatchApplier.cs - Apply; PatchApplier.cs - FindBlock; PatchApplier.cs - FindUniqueBlock).
- **PAT-2** — The file's newline style (CRLF if it contains any `\r\n`, so mixed endings are normalized) and trailing-newline state are preserved regardless of the patch's line endings; the `\ No newline at end of file` marker is informational only (PatchApplier.cs - Apply; UnifiedDiffParser.cs - ReadHunkBody).
- **PAT-3** — The parser is lenient about surrounding noise (`diff --git`, `index`, mode lines) and reads each hunk body by the counts in its `@@` header when both the old and the new length are declared, so trailing prose after a patch does not bleed into a hunk; with a partially ranged header (one length omitted, defaulted to 1) and with no declared counts the body runs to the next structural delimiter, and a truly empty line ends the hunk (a blank file line is encoded as a lone space) (UnifiedDiffParser.cs - Parse; UnifiedDiffParser.cs - ReadHunkBody).
- **PAT-4** — `/dev/null` on either side marks a file creation or deletion (`FilePatch.Path` is the old path for a deletion, the new path for an edit); the patch tool's handling of them is [APP-6](../../Features/Patching/ApplyPatch/README.md) (FilePatch.cs - FilePatch).
- **PAT-5** — Hunks apply in order with a running line-count offset, so later hunks locate correctly after earlier hunks changed the file's size (PatchApplier.cs - Apply).
- **PAT-6** — The layer is a pure string transform: no disk, workspace or solution access (PatchApplier.cs - Apply; UnifiedDiffParser.cs - Parse).

## Side Effects

- None.

## Verification

- See [R-1](../../../../../docs/specs/README.md).
- Component checks: `Source/App/Morris.Roslynk.Tests/Infrastructure/Patching/` and `Source/App/Morris.Roslynk.Tests/Features/Patching/`.