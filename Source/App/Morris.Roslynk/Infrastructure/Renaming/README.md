# Renaming

## Overview

Semantic rename across conditional projections: run Roslyn's rename per projection, union the per-file text changes, map Razor-generated changes back to their sources, and return the base solution with everything applied in memory. The `rename_symbol` and `rename_parameter` tools are the consumers.

## Interface

- Parent: [Infrastructure](../README.md)
- `ProjectionRenamer` (ProjectionRenamer.cs - ProjectionRenamer): `RenameAsync`.
- `RenameTarget` (ProjectionRenamer.cs - RenameTarget): the projection-solution/symbol pair.
- `RenameConflictException` (ProjectionRenamer.cs - RenameConflictException): `FilePath`.

## Invariants

- **REN-1** — Rename runs per projection and unions the per-file text changes deduplicated by span (paths keyed with `AtomicFileWriter.PathComparer`), so a symbol used in both `#if` branches or across target frameworks is rewritten everywhere instead of leaving the inactive branch stale; the base solution is what comes back (ProjectionRenamer.cs - RenameAsync).
- **REN-2** — Changes that landed in Razor-generated `.g.cs` documents are kept in memory so the published snapshot stays consistent, but never persisted (generated files are never written, see [SP-8](../../../../../docs/specs/points.md) and [WRI-4](../Writing/README.md)): each is mapped back to its `.razor`/`.cshtml` source through `RazorChangeMapper` and deduplicated by span; a change that cannot be mapped and verified, or conflicting edits mapped to the same location, aborts with nothing applied (ProjectionRenamer.cs - MapRazorGeneratedChangesAsync).
- **REN-3** — The union is applied to every document sharing the physical path — ordinary documents as document text, Razor paths as additional-document text — ordered by span, and different replacement text for the same span, or overlapping edits, throw `RenameConflictException` before anything is applied (ProjectionRenamer.cs - RenameAsync; ProjectionRenamer.cs - Ordered).
- **REN-4** — `RenameAsync` computes and returns an updated solution in memory only; it performs no disk access — reading the current disk text and persisting belong to the calling tool's write path (ProjectionRenamer.cs - RenameAsync).

## Side Effects

- **REN-5** — Runs Roslyn's semantic `Renamer.RenameSymbolAsync` per projection and rewrites documents and additional documents in memory (`WithDocumentText`/`WithAdditionalDocumentText`), reading Razor additional-document text where the mapping needs it (ProjectionRenamer.cs - RenameAsync).

## Verification

- See [R-1](../../../../../docs/specs/README.md).
- Component checks: `Source/App/Morris.Roslynk.Tests/Features/References/RenameSymbolTests/`.