# Results

## Overview
The structured failure payload a tool returns when a call fails: `Error` pairs a machine-branchable `ErrorCode` with a human message, plus the only payloads a caller acts on — `Candidates` for the ambiguous/not-found/conflict cases and `StaleFiles` for the stale case. Pure data, shared across the engine's failure paths (path resolution, Razor mapping, lifecycle queries).

## Interface
- Parent: [Infrastructure](../README.md)
- `Error` — a failure with `Code`, `Message` and optional payloads; factories per kind: `Indexing`, `Faulted`, `NotFound`, `Ambiguous`, `NotSupported`, `Stale`, `Invalid`, `UnknownArgument`, `Conflict`, `Truncated` (Error.cs - Error)
- `ErrorCode` — the ten failure categories a caller branches on without parsing the message (ErrorCode.cs - ErrorCode)

## Invariants
1. **RSL-1** — `Code` and `Message` are always present; payloads are optional and case-specific — `Candidates` only where several candidates help the caller retry, `StaleFiles` only for staleness. (Error.cs - Error)
2. **RSL-2** — `UnknownArgument` is the code for the refusal defined by [TOO-2](../Tools/README.md). (ErrorCode.cs - UnknownArgument)
3. **RSL-3** — `Indexing` reports a still-loading model with the live project count (`projects=<loaded>/<total|?>`) and retry guidance; `Truncated` means an op-count or response-budget limit was crossed with the unexecuted operations returned as error slots, while a slot cut mid-output is marked `truncated=Y` in its body instead. (Error.cs - Indexing; ErrorCode.cs - Truncated)
4. **RSL-4** — Two `Stale` factories exist: one taking an explicit `StaleFiles` list, one defaulting it to an empty list. (Error.cs - Stale)

## Side Effects
- None.

## Verification
- See [R-1](../../../../../docs/specs/README.md).
- Error-shape regressions live under `Source/App/Morris.Roslynk.Tests/Infrastructure/Results`.