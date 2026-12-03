# References

## Overview

One narrowly scoped filter for the reference- and caller-finding tools: dropping the spurious `Dispose`/`DisposeAsync` references Roslyn 5.9 reports on plain local declarations. Consumed by `find_references`, `get_callers` and `find_dead_code`.

## Interface

- Parent: [Infrastructure](../README.md)
- `SpuriousDisposeReferences` (SpuriousDisposeReferences.cs - SpuriousDisposeReferences, internal): `IsDisposeMethod`, `IsSpurious`, `IsSpuriousAsync`, `AreAllSpuriousAsync`.

## Invariants

- **REF-1** — The filter works around a Roslyn 5.9 defect: `CSharpSemanticFactsService.TryGetDisposeMethod` matches every single-variable local declaration with an initializer, with or without `using`, so a location inside the type span of a declaration with no `using` keyword is never a real `Dispose`/`DisposeAsync` reference; a real `using` reports at its `using` keyword, `await using` declarations keep their keyword and are never spurious, and the filter is a no-op once fixed upstream (SpuriousDisposeReferences.cs - IsSpurious).
- **REF-2** — A caller or reference is dropped only when none of its locations is real; the empty set counts as vacuously all-spurious, matching the original `get_callers` filter (SpuriousDisposeReferences.cs - AreAllSpuriousAsync).

## Side Effects

- None.

## Verification

- See [R-1](../../../../../docs/specs/README.md).
- Component checks: `Source/App/Morris.Roslynk.Tests/Features/References/FindReferencesTests/FindReferencesDisposeTests.cs` and `Source/App/Morris.Roslynk.Tests/Features/Callers/GetCallersTests/GetCallersDisposeTests.cs`.