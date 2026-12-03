# Common

## Overview

Two small enums that name orthogonal axes of a tool call's outcome. Neither is referenced elsewhere in `Source` yet; they exist so both axes have one shared vocabulary in one place.

## Interface

- Parent: [Infrastructure](../README.md)
- `OperationalStatus` (OperationalStatus.cs - OperationalStatus): `Ok`, `StaleSnapshot`, `NotReady`.
- `ResultStatus` (ResultStatus.cs - ResultStatus): `Ok`, `NotFound`, `NotSupported`.

## Invariants

- **COM-1** — The two enums model separate axes and must stay separate: `ResultStatus` is the resolution outcome of a call (answered, genuinely absent, or outside Roslynk's C#/solution scope), while `OperationalStatus` is the operational axis — a well-formed call that is not currently serviceable because the write base is stale or the solution is still loading (OperationalStatus.cs - OperationalStatus; ResultStatus.cs - ResultStatus).

## Side Effects

- None.

## Verification

- See [R-1](../../../../../docs/specs/README.md).