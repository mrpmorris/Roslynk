# Projections

## Overview
Covers conditionally-compiled code: `ProjectionService` builds the base solution plus derived solutions that toggle `#if` symbols, and resolves a name across every projection into logical groups of the same declaration. `ConditionalCoverage` complements it by flagging branches no real configuration ever takes. All copies of one declaration across projections are merged by `SymbolIdentityIndex`.

## Interface
- Parent: [Infrastructure](../README.md)
- `Projection` / `ProjectionSymbol` — a labelled solution view (`base`, `!DEBUG`, `FEATURE_X`) and a symbol resolved within it (Projection.cs - Projection)
- `ProjectionService` — `BuildAsync`, `ResolveAsync`, `KeyOf` (ProjectionService.cs - ProjectionService)
- `ConditionalCoverage` — `FindNeverBuiltAsync` returning `DeadConditional` records (ConditionalCoverage.cs - ConditionalCoverage)
- `SymbolIdentityIndex` (internal) — per-query grouping of copies by signature/location keys (SymbolIdentityIndex.cs - SymbolIdentityIndex)
- `DeclarationCopies<T>` (internal) — the best-bound copy per declaration, in first-seen order (DeclarationCopies.cs - DeclarationCopies)

## Invariants
1. **PRJ-1** — `BuildAsync` produces the base projection plus one derived projection per `#if`/`#elif` condition symbol that is uniformly defined or uniformly undefined across every loaded C# project: flipping one symbol at a time is linear, not the 2^N powerset, so a branch needing several simultaneous toggles may remain uncovered. A symbol whose defined-state varies across projects is skipped — the per-TFM projects already cover it. (ProjectionService.cs - BuildCoreAsync)
2. **PRJ-2** — A variant toggles the symbol only in the projects that test it; the others keep their parse trees and only recompile where they reference a toggled project. (ProjectionService.cs - BuildCoreAsync)
3. **PRJ-3** — Built projections are cached per `Solution` instance in a `ConditionalWeakTable` (weakly, by instance): any edit producing a new `Solution` misses, and concurrent callers join the first build task rather than starting another. (ProjectionService.cs - Built)
4. **PRJ-4** — `ResolveAsync` resolves the name in every projection and groups the results by identity; the strictest matching level any projection reached decides for every projection (exact-first matching: [RES-1](../Resolution/README.md)), a group's head is its best-bound copy (`ErrorTypeCount`, stable order otherwise), and referenced-assembly metadata is consulted only when no projection matched in source. The `accept` filter is applied before a matching level is judged. (ProjectionService.cs - ResolveAsync)
5. **PRJ-5** — `KeyOf` is the `SymbolSignature` rendering at the fully-qualified-with-ref-kinds tier — deliberately the same renderer the candidate strings tools emit use, so the two spellings cannot drift — and it intentionally collapses identical qualified signatures across projects; it is not assembly-qualified identity. (ProjectionService.cs - KeyOf)
6. **PRJ-6** — `SymbolIdentityIndex` groups copies by the `KeyOf` signature or by declaration location (kind, method kind, file with the `obj/<configuration>/<framework>/` segment normalized, span); its instances are not thread-safe and live for one query. (SymbolIdentityIndex.cs - GroupOf)
7. **PRJ-7** — `ConditionalCoverage` deliberately does not use the toggle projections (they define every referenced symbol and would hide exactly the dead branches it flags): it re-parses each file under the real configurations — each project's loaded symbols and that set minus `DEBUG` — and reads Roslyn's `BranchTaken`. Reliability is bounded by the configurations considered, so results are possible dead code, and an intentional `#if false` is reported like any other branch. (ConditionalCoverage.cs - FindNeverBuiltAsync)

## Side Effects
8. **PRJ-8** — Pure computation, no disk or network access: building walks syntax for directives, and coverage re-parses files per configuration; the only retained state is the weak per-solution projection cache. (ProjectionService.cs - DiscoverConditionSymbolsAsync)

## Verification
- See [R-1](../../../../../docs/specs/README.md).
- Projection keying regressions live under `Source/App/Morris.Roslynk.Tests/Infrastructure/Projections`; conditional-coverage regressions live under `Source/App/Morris.Roslynk.Tests/Features/Conditionals/FindDeadConditionalsTests.cs`.