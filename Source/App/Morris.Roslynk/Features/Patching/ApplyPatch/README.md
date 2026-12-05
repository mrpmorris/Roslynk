# ApplyPatch

The `apply_patch` tool: it parses content-anchored git unified diffs, applies them to existing text files, and persists the result through `AtomicFileWriter` inside the instance's write queue. It deliberately does not use the semantic write pipeline (`ApplyPipeline`/`basedOn` rebase); staleness is validated against current disk text instead — see [WRI-1](../../../Infrastructure/Writing/README.md) for the pipeline it bypasses and [WRI-3](../../../Infrastructure/Writing/README.md) for the writer it shares. Tool registration follows [REG-1](../../../README.md).

## Interface

- (ApplyPatchTool.cs - ApplyPatchTool) — the `[McpServerToolType]` tool class, published as `apply_patch` (ApplyPatchTool.cs - ApplyPatchName).
- (ApplyPatchTool.cs - ApplyPatch) — tool method: `solutionId`, `patch`, optional `baseVersions`, `checkOnly`; annotated `Destructive`.
- (FileVersion.cs - FileVersion) — caller-supplied pair of patch path and expected `documentVersion` hash.
- Parent: [Patching](../README.md).

## Invariants

1. **APP-1** — Hunk matching follows [PAT-1](../../../Infrastructure/Patching/README.md); `Compute` applies each file section with `PatchApplier.Apply` and any non-success aborts the whole patch as `error=Conflict` named `<path>: <reason>` (ApplyPatchTool.cs - ApplyPatch [Description], Compute).
2. **APP-2** — Several sections for the same file apply in order against the previous section's running text, and each physical path is read from disk once and written once (ApplyPatchTool.cs - Compute).
3. **APP-3** — `baseVersions` hashes are checked with `FileHash.Of` against the original disk text once per path before any hunk applies; a mismatch fails the whole patch with `error=Stale` and `stale=<path>` (a hunk Conflict takes precedence over Stale), and an omitted version performs no check — it is not the semantic pipeline's loaded-text guard ([WRI-2](../../../Infrastructure/Writing/README.md)) (ApplyPatchTool.cs - Compute, TryGetExpected; FileVersion.cs - FileVersion).
4. **APP-4** — The apply path computes everything — disk read, version check, hunk application — inside the instance's single-writer write queue, so it cannot race another write queued on this instance (there is no cross-process lock); queue semantics per [LIF-1](../../../Infrastructure/Lifecycle/README.md) (ApplyPatchTool.cs - ApplyPatch, EnqueueWriteAsync transform).
5. **APP-5** — Stale and conflict failures inside the queue are thrown as the private `PatchStaleException`/`PatchConflictException` and formatted by the tool itself as `error=Stale`/`error=Conflict`; they are not left to the generic wrapper's `Faulted` mapping (ApplyPatchTool.cs - ApplyPatch, PatchStaleException, PatchConflictException).
6. **APP-6** — Only existing text files are patchable: solution documents and additional documents resolve first through the shared document path resolution ([WSP-8](../../../Infrastructure/Workspaces/README.md)), then plain text files under the solution folder; file creation/deletion is rejected for every target; a NUL byte, `bin`/`obj` paths, paths outside the solution folder and bytes that fail strict decoding (invalid UTF-8, odd-length UTF-16) are rejected as NotSupported when a plain-text fallback target is resolved; a solution/additional document resolved through the model is not read or decoded until the queued compute reads it from disk, so a decode failure there escapes the transform and faults the call through the generic wrapper's `Faulted` mapping instead of returning a rejection (ApplyPatchTool.cs - ResolveTarget, ReadTextPreservingEncoding, IsBuildOutput, Compute).
7. **APP-7** — Several rejected paths aggregate into one error whose code is the most actionable kind — NotFound, then Ambiguous, then NotSupported — listing `rejected=` paths and `candidate=` candidates (ApplyPatchTool.cs - FormatRejections, RejectionKind).
8. **APP-8** — `checkOnly` runs the same conflict and stale validation but neither enqueues a write nor touches disk; the result carries `applied=N` (ApplyPatchTool.cs - ApplyPatch).
9. **APP-9** — After persistence the new text is folded into every solution document/additional document sharing the path so the published snapshot matches disk; a plain-text fallback target is written to disk only, so a change it makes to build inputs reaches the model through the watcher ([WAT-3](../../../Infrastructure/Watching/README.md)); Razor regeneration then follows from the queue publication per [RAZ-1](../../../Infrastructure/Razor/README.md) (ApplyPatchTool.cs - ApplyPatch, WithDocumentText/WithAdditionalDocumentText).
10. **APP-10** — Path comparison follows the filesystem's convention — `PathComparer` is case-insensitive on Windows/macOS and ordinal elsewhere — while the solution-folder containment check `IsUnder` is case-insensitive on every platform (ApplyPatchTool.cs - PathComparer, IsUnder).

## Side Effects

- Reads every target file from disk inside the queue transform (`File.ReadAllBytes`) (ApplyPatchTool.cs - ReadTextPreservingEncoding).
- Writes files through `AtomicFileWriter.WriteAllAsync`; atomicity and rollback semantics are [WRI-3](../../../Infrastructure/Writing/README.md)'s, not restated here (ApplyPatchTool.cs - ApplyPatch).
- Enqueues a write on the instance queue, publishing an updated solution snapshot [LIF-1](../../../Infrastructure/Lifecycle/README.md) (ApplyPatchTool.cs - ApplyPatch).

## Verification

- See [R-1](../../../../../../docs/specs/README.md).