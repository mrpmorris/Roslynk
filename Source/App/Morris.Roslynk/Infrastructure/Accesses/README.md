# Accesses

## Overview

The shared engine behind `find_reads` and `find_writes`: resolve a field, property or parameter across every projection, classify each reference by how it touches the symbol, and render the hits in the find-references outline shape with the access kind as a trailing field.

## Interface

- Parent: [Infrastructure](../README.md)
- `AccessQuery` (AccessQuery.cs - AccessQuery): `RunAsync`; `ParameterSeparator`, internal `Split` (AccessQuery.cs - Split).
- `AccessClassifier` (AccessClassifier.cs - AccessClassifier): `Classify`.
- `AccessKind` (AccessKind.cs - AccessKind): `Read`, `Assign`, `Compound`, `Increment`, `Ref`, `Out`, `Init`; `AccessKindText` (AccessKind.cs - AccessKindText): `Of`, `IsRead`, `IsWrite`.

## Invariants

- **ACC-1** — `find_reads` and `find_writes` share one engine: the tool supplies only the `AccessKind` predicate, so the two cannot classify the same reference differently (AccessQuery.cs - RunAsync).
- **ACC-2** — Targets are fields, properties, or parameters written `Member:parameter` (the `:` splits at top level only; `::` is never a separator): any other symbol kind is refused as `NotSupported`, an unknown parameter is `NotFound` with the member's real parameters as candidates, and a matching local variable is reported as `NotSupported` — local variables are unsupported (AccessQuery.cs - Split; AccessQuery.cs - RunAsync; AccessQuery.cs - DeclaresLocalAsync).
- **ACC-3** — `Compound`, `Increment` and `Ref` both read and write, so both tools report them (`Out` and `Init` are writes only); `IsRead`/`IsWrite` encode that split (AccessKind.cs - AccessKindText).
- **ACC-4** — Classification is purely syntactic around the reference, plus the semantic model to recognize `nameof` and constructor assignments; references that touch nothing — `nameof(...)`, doc-comment trivia, a named argument's `name:` — return null and are dropped (AccessClassifier.cs - Classify).
- **ACC-5** — Initializer-shaped assignments are distinguished: `new C { P = { X = 1 } }` reads `P` to populate it while `new C { P = value }` initializes it, and an assignment to a field or property of the constructor's own instance is `Init`, not a later mutation (AccessClassifier.cs - Classify; AccessClassifier.cs - IsConstructorAssignment).
- **ACC-6** — Declaration initializers count as `Init` writes although nothing references the symbol there (`int F = 1;`, `int P { get; } = 1;`) (AccessQuery.cs - DeclarationInitializers).
- **ACC-7** — Hits deduplicate by path, span and kind and sort by path then position; paging follows [SP-5](../../../../../docs/specs/points.md) (AccessQuery.cs - RunAsync).
- **ACC-8** — Leaves nest under the enclosing declaration chain with the access kind as the trailing field; the chain rules are [RES-11](../Resolution/README.md) (AccessQuery.cs - RunAsync).

## Side Effects

- **ACC-9** — Resolution and reference search run across every projection through `ProjectionService` and `SymbolFinder`; otherwise read-only per [SP-2](../../../../../docs/specs/points.md) (AccessQuery.cs - RunAsync).

## Verification

- See [R-1](../../../../../docs/specs/README.md).
- Component checks: `Source/App/Morris.Roslynk.Tests/Features/References/AccessTests/`.