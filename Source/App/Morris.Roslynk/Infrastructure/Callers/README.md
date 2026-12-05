# Callers

## Overview

The call-graph core behind `get_callees` and `get_callers`: one operation-model walker defines what a call is in both directions, and a targeted scan finds callers the compiler inserts without a spelled-out reference. Call attribution mirrors Roslyn's own enclosing-member rules.

## Interface

- Parent: [Infrastructure](../README.md)
- `CallCollector` (CallCollector.cs - CallCollector, internal): an `OperationWalker` reporting every bound callee with a `CallKind` (CallCollector.cs - CallKind); `Normalize` (CallCollector.cs - Normalize).
- `CalleeWalker` (CalleeWalker.cs - CalleeWalker): `CalleesOfAsync`.
- `CallerSymbol` (CallerSymbol.cs - CallerSymbol, internal): `Of`, `Normalize`.
- `ImplicitCallerScan` (ImplicitCallerScan.cs - ImplicitCallerScan, internal): `CallersAsync`.
- `ImplicitCallTargets` (ImplicitCallTargets.cs - ImplicitCallTargets, internal): `ScansFor`, `MayContain`, `Sites`; the `ImplicitCallScan` flags (ImplicitCallTargets.cs - ImplicitCallScan).
- `TargetIdentity` (TargetIdentity.cs - TargetIdentity, internal): `Of`, `Matches`.
- `CalleePlacement` (CalleePlacement.cs - CalleePlacement): `Place`, `IsExternal`, `ExternalBucket`.

## Invariants

- **CAL-1** — One definition of a call: `CallCollector` over the compiler's operation model is shared by `get_callees` (forward, over a member's roots) and `get_callers`' implicit scan (reverse, over candidate sites), so a caller is reported exactly when `get_callees` on it would list the target (CallCollector.cs - CallCollector; ImplicitCallerScan.cs - CallersAsync).
- **CAL-2** — Callees are reported as declared — a generic instantiation as its `OriginalDefinition`, a reduced extension call as its `ReducedFrom` — and `get_callees` reports only `Ordinary` calls plus the `Dispose` a `using` binds to; the compiler-inserted `foreach`/`await` plumbing is `CallKind.Plumbing` and excluded as noise (CallCollector.cs - Normalize; CalleeWalker.cs - CalleesOfAsync; CallCollector.cs - CallKind).
- **CAL-3** — A call is attributed to the nearest named declaration around it, mirroring Roslyn's `GetEnclosingMethodOrPropertyOrField`: lambdas and anonymous methods are transparent, accessors report their property/indexer/event, an auto-property's backing field reports the property, a field or auto-property initializer reports the field, and a top-level statement reports the synthesized entry point (CallerSymbol.cs - Of; CallerSymbol.cs - Normalize).
- **CAL-4** — A member's code is more than a method body: a constructor's walked roots include the field and property initializers it runs (instance or static matching, across every part of a partial type) unless it chains to `this(...)`; accessor bodies, expression bodies and initializers are walked for properties, indexers and events (CalleeWalker.cs - ExecutableRoots; CalleeWalker.cs - FieldAndPropertyInitializers).
- **CAL-5** — The implicit scan is deliberately sound, never complete: which scans apply is decided from the resolved target alone (`ScansFor`), the document pre-filter requires a verbatim token per scanned kind (`MayContain`; only `Conversions` has no sound marker and is never filtered, while `InterpolatedStrings` requires a verbatim `$`), and only outermost sites bind — a false hit costs one walk, a false miss loses a caller (ImplicitCallTargets.cs - ScansFor; ImplicitCallTargets.cs - MayContain; ImplicitCallTargets.cs - Sites).
- **CAL-6** — The implicit scan reads only documents of the declaring project and its transitive dependents (source-generated documents included), runs at a maximum degree of parallelism of 4, and a non-base projection re-scans only trees that contain directives (ImplicitCallerScan.cs - CallersAsync; ImplicitCallerScan.cs - CandidateDocuments).
- **CAL-7** — `TargetIdentity` matches a callee by the `(SyntaxTree, TextSpan)` of its declaring references within one projection solution, so a call bound in a dependent project's compilation still matches; a property target matches its accessors, and a partial member matches either part (TargetIdentity.cs - Of; TargetIdentity.cs - Matches).
- **CAL-8** — A derived constructor without an initializer — including a primary constructor whose base list carries no arguments — is reported as an implicit caller of the base constructor; implicitly declared constructors are never reported (ImplicitCallerScan.cs - FindDerivedConstructorCallers).
- **CAL-9** — `get_callees` placement (protocol [OUT-1](../Outlines/README.md), shared shape [OUT-5](../Outlines/README.md)): a source callee nests like `SymbolPlacement`; an external callee goes under a top-level `<external:AssemblySimpleName>` bucket (`<external>` when the assembly is unknown) with an empty `loc` field; the parameter-type field appears only when the callee's own type declares more than one method of that name — inherited methods do not count — with `()` for the parameterless overload (CalleePlacement.cs - Place).

## Side Effects

- **CAL-10** — The implicit scan emits `implicit_caller_scan` spans through the single activity source (see [OBS-1](../Observability/README.md)) (ImplicitCallerScan.cs - CallersAsync).
- **CAL-11** — `CandidateDocuments` compiles projects until it finds the declaring one (every project, for a target declared in metadata, which then yields no documents) and asks for source-generated documents; requesting a compilation can run the project's source generators (ImplicitCallerScan.cs - CandidateDocuments).

## Verification

- See [R-1](../../../../../docs/specs/README.md).
- Component checks: `Source/App/Morris.Roslynk.Tests/Features/Callers/`.