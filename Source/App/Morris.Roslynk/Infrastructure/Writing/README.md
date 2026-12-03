# Writing

## Overview
Persists semantic edits to disk under the instance's single-writer queue: `ApplyPipeline` rebases a computed update onto the latest snapshot, validates every changed file against current disk content, and hands the batch to `AtomicFileWriter`, which commits each file with an atomic replace and best-effort batch rollback. The directory also defines the file-version hash and BOM-based encoding helpers both write paths share.

## Interface
- Parent: [Infrastructure](../README.md)
- `ApplyPipeline` — persists a changed solution on the write queue: `ApplyAsync(instance, updated, basedOn)` with rebase, `ApplyAsync(instance, updated)` without, and `GetChangedFilePaths` for previews (ApplyPipeline.cs - ApplyPipeline)
- `AtomicFileWriter` — atomic batch commit; `TempFileSuffix` (`.roslynk.tmp`) and `BackupFileSuffix` (`.roslynk.bak`) are public because the watcher filters them (AtomicFileWriter.cs - AtomicFileWriter)
- `AtomicWriteRollbackException` — names the files a failed batch could not restore (AtomicWriteRollbackException.cs - AtomicWriteRollbackException)
- `PendingWrite` — one file's full new text plus the encoding to write it with (PendingWrite.cs - PendingWrite)
- `FileEncoding` — BOM detection: UTF-8 or UTF-16 with its BOM, else UTF-8 without one (FileEncoding.cs - FileEncoding)
- `FileHash` — the single file-version definition: SHA-256 of the bytes, hex-encoded; `Of(string)` hashes the text as UTF-8; `TryOfFileAsync` tolerates missing or unreadable files (FileHash.cs - FileHash)
- `StaleWriteException` — a file changed on disk since it was loaded, so an apply was refused (StaleWriteException.cs - StaleWriteException)

## Invariants
1. **WRI-1** — Semantic writes pass `basedOn` (the snapshot the update was computed from); inside the queue `RebaseAsync` replays only the documents the update changed onto the latest snapshot and throws `StaleWriteException` when an intervening publication changed any of them, while intervening edits to other documents are kept, not reverted. A generated `.g.cs` document is never a conflict: if it was regenerated since the edit was computed, the regenerated text is kept. Without `basedOn`, `updated` is persisted as-is and can silently revert an intervening publication. (ApplyPipeline.cs - RebaseAsync; ApplyPipeline.cs - EnsureUnchangedAsync)
2. **WRI-2** — Before any file is written, the text Roslyn loaded is hash-compared against the file's current disk text with `FileHash` (SHA-256); a mismatch throws `StaleWriteException`. Additional documents, including Razor sources, receive the same check. (ApplyPipeline.cs - AddWriteAsync)
3. **WRI-3** — `AtomicFileWriter` stages each file to a sibling `<path>.roslynk.tmp` and commits it with `File.Replace`, parking the previous content at `<path>.roslynk.bak`: individual replacements are atomic and the batch rolls back best-effort on failure, but this is not a filesystem transaction visible atomically to external readers or crash-safe across power loss, and no cross-process lock spans the stale check and the replacement. (AtomicFileWriter.cs - WriteAllAsync; AtomicFileWriter.cs - Commit)
4. **WRI-4** — Generated paths ending in `.g.cs` are never persisted: they are skipped when building writes and excluded from previews, because they are in-memory model documents regenerated on the next load. (ApplyPipeline.cs - BuildWritesAsync; ApplyPipeline.cs - GetChangedFilePaths)
5. **WRI-5** — Every physical path appears at most once in a batch: the pipeline dedupes paths shared across target frameworks or linked documents, and the writer rejects a duplicate path before staging anything. The pipeline persists changed ordinary and additional documents only: project or file additions and removals in the solution's changes are not written. (ApplyPipeline.cs - AddWriteAsync; AtomicFileWriter.cs - WriteAllAsync)
6. **WRI-6** — Encoding is path-specific: each file is read with the encoding its BOM declares and written back with that encoding (default UTF-8 without BOM). The pipeline decodes leniently, as `File.ReadAllText` does, so a BOM-less file that is not valid UTF-8 fails the stale check instead of throwing. (ApplyPipeline.cs - ReadWithEncodingAsync; AtomicFileWriter.cs - WriteAllAsync)
7. **WRI-7** — `GetChangedFilePaths` is the preview seam: it lists the files an update would change without writing and without performing the complete disk stale validation; `checkOnly` must not publish or write changes through it. (ApplyPipeline.cs - GetChangedFilePaths)
8. **WRI-8** — Staging happens before the commit try/finally, so a staging failure or cancellation can leave temp files behind; on a commit failure the already-committed files are restored in reverse order, files that cannot be restored keep their `.roslynk.bak` and are named by `AtomicWriteRollbackException`. (AtomicFileWriter.cs - Commit; AtomicWriteRollbackException.cs - AtomicWriteRollbackException)

## Side Effects
9. **WRI-9** — All persistence runs as a transform enqueued on the instance's queue, so validation and disk writes execute under the single writer and the edited snapshot is published when they succeed ([LIF-1](../Lifecycle/README.md), [LIF-6](../Lifecycle/README.md)). (ApplyPipeline.cs - ApplyAsync)
10. **WRI-10** — Writes create and delete `.roslynk.tmp`/`.roslynk.bak` siblings inside watched directories; the watcher must treat those suffixes as the server's own write activity, never a user edit ([WAT-1](../Watching/README.md)). (AtomicFileWriter.cs - TempFileSuffix)

## Verification
- See [R-1](../../../../../docs/specs/README.md).
- Stale-write, preview and rollback regressions live under `Source/App/Morris.Roslynk.Tests/Infrastructure/Writing`.