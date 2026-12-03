# Resolution

## Overview

Symbol identity and name resolution for every name-based tool: rendering a symbol's fully qualified name, parsing a caller-supplied name back into symbols, and resolving a source position. This is the layer that decides which Roslyn symbol a query means, including local functions, source-generated declarations and referenced-assembly metadata.

## Interface

- Parent: [Infrastructure](../README.md)
- `SymbolResolver` (SymbolResolver.cs - SymbolResolver) — the resolution entry points:
  - `FullyQualifiedName` (SymbolResolver.cs - FullyQualifiedName): the namespace-qualified identity; local functions named `N.T.Method.local`, operators and conversions by metadata name (`N.T.op_Addition`).
  - `SignatureName` (SymbolResolver.cs - SignatureName): the round-tripping name with a parameter list, delegated to `SymbolSignature.Of`.
  - `FindByFullyQualifiedNameAsync` (SymbolResolver.cs - FindByFullyQualifiedNameAsync) and internal `FindRankedAsync` (SymbolResolver.cs - FindRankedAsync): exact-then-relaxed matching with the fallback passes.
  - `FindByFullyQualifiedNameWithMetadataAsync` (SymbolResolver.cs - FindByFullyQualifiedNameWithMetadataAsync): the metadata fallback for referenced-assembly symbols.
  - `SuggestAsync` (SymbolResolver.cs - SuggestAsync): ranked suggestions for a near miss.
  - `ResolveAtPositionAsync` (SymbolResolver.cs - ResolveAtPositionAsync): 1-based line/column resolution across every project compiling the file.
- `SymbolSignature` (SymbolSignature.cs - SymbolSignature) — the one place a symbol's name is rendered for a caller and parsed back: `Of` (SymbolSignature.cs - Of), `Distinguish` (SymbolSignature.cs - Distinguish), `Narrow` (SymbolSignature.cs - Narrow), `TryParse` (SymbolSignature.cs - TryParse), `TryGetContainer` (SymbolSignature.cs - TryGetContainer), `Matches` (SymbolSignature.cs - Matches), plus internal `Classify`, `SuffixMatches`, `ContainerQualifiedMatches`, `SuffixNameMatches`, `ResolvedBySuffix` and `MetadataNameOf` (SymbolSignature.cs - Classify).
- `LocalFunctions` (LocalFunctions.cs - LocalFunctions): `IsLocalFunction`, `NamedContainer`, `FindInAsync`, `FindAllInAsync`, `FindAllAsync`, `ContainerChain`.
- `GeneratedDeclarations` (GeneratedDeclarations.cs - GeneratedDeclarations, internal) and `SourceGeneratedDeclarations` (SourceGeneratedDeclarations.cs - SourceGeneratedDeclarations): declarations only a source generator emits.
- `ErrorTypeCount` (ErrorTypeCount.cs - ErrorTypeCount): how many types of a symbol's declared signature failed to bind.
- `EnclosingDeclaration` (EnclosingDeclaration.cs - EnclosingDeclaration) with `EnclosingPath` (EnclosingPath.cs - EnclosingPath) and `EnclosingSegment` (EnclosingSegment.cs - EnclosingSegment): the declaration chain that lexically contains a location.
- `SymbolAmbiguity` (SymbolAmbiguity.cs - SymbolAmbiguity): the one ambiguous-match failure every name-based tool returns.
- `SymbolKinds` (SymbolKinds.cs - SymbolKinds) and `SymbolKindText` (SymbolKindText.cs - SymbolKindText): the outline kind vocabulary and its filter parsing.
- Data types: `SymbolSignatureQuery` (SymbolSignatureQuery.cs - SymbolSignatureQuery), `SymbolSignatureParameter` (SymbolSignatureParameter.cs - SymbolSignatureParameter), `SymbolNameSegment` (SymbolNameSegment.cs - SymbolNameSegment), `ParameterListKind` (ParameterListKind.cs - ParameterListKind), `SignatureTier` (SignatureTier.cs - SignatureTier).

## Invariants

- **RES-1** — Name resolution is exact-first with round-tripping overload candidates: the strict fully-qualified comparison runs before the relaxed segment-by-segment pass, in which a written arity (`Box<T>` or its metadata form) constrains the declared arity and an unwritten one matches any; so a bare generic name resolves when unique, several arities are `Ambiguous` with one candidate per arity, and a same-named non-generic wins; `Distinguish` renders candidates at the lowest `SignatureTier` that tells them apart, so every name a tool echoes resolves verbatim when sent back (SymbolResolver.cs - FindRankedAsync; SymbolSignature.cs - Distinguish; SymbolSignature.cs - Of).
- **RES-2** — Local functions are addressed container-qualified (`N.T.Method.local`, `N.T.M.outer.inner`): `NamedContainer` walks past lambdas and anonymous methods and maps accessors to their property/event, `ContainerChain` gives the outer-to-inner chain, a container segment may itself carry a parameter list (`N.T.M(int).local(string)`), and lookup scans the container's syntax because Roslyn's declaration index holds no local functions (a bare name scans every document, source-generated ones included). Roslyn's display string and documentation id flatten the container away, so neither identifies a local function. Resolving a dotted name through a container is sound because C# forbids a nested type and a member of the same name in one type (CS0102) (LocalFunctions.cs - NamedContainer; SymbolSignature.cs - NameMatches; SymbolResolver.cs - FindLocalFunctionsAsync).
- **RES-3** — Fallback passes run in a fixed order and only on prior misses: exact/relaxed sweep, then generated declarations (only on a total miss or a bare name), then local functions, then `op_`-prefixed operator members of the named container; whole-segment suffix matching runs last and only when every full-name pass missed, so it can never widen an earlier match (SymbolResolver.cs - FindRankedAsync).
- **RES-4** — Every name lookup combines two Roslyn searches, source declarations and `SymbolFinder.FindDeclarationsAsync` (metadata), because each covers what the other misses: a positional record's property is invisible to the source search, and referenced-assembly symbols only the metadata search reports (SymbolResolver.cs - FindSourceAndMetadataDeclarationsAsync).
- **RES-5** — The `GetTypeByMetadataName` fallback runs only when the ordinary lookup (which already includes metadata declarations per RES-4) matched nothing, and only for the callers that request it (`FindByFullyQualifiedNameWithMetadataAsync`); it looks names up via `GetTypeByMetadataName` re-spelled through `MetadataNameOf` (a generic type looked up under its canonical `` `n `` metadata name however it was written) (SymbolResolver.cs - FindByFullyQualifiedNameWithMetadataAsync; SymbolSignature.cs - MetadataNameOf).
- **RES-6** — A position in a file compiled into several projects resolves in each, keeping the answer whose signature has the fewest unresolved types and stopping at the first zero-error answer; `ErrorTypeCount` counts exactly what an echoed name can show and deliberately excludes type-parameter constraints (SymbolResolver.cs - ResolveAtPositionAsync; ErrorTypeCount.cs - Of).
- **RES-7** — Name parsing is lenient: `TryParse` fails only for a blank name or an unbalanced parameter list; anything else parses and becomes a resolution miss rather than a parse failure (SymbolSignature.cs - TryParse).
- **RES-8** — Ref modifiers: a written one must match, with `in` and `ref readonly` normalized to the same thing; an unwritten one matches any ref kind, and `Narrow` then prefers the by-value overloads so the emitted candidate stays exact (SymbolSignature.cs - Narrow; SymbolSignature.cs - RefKindMatches).
- **RES-9** — Generated declarations are consulted only where the cost is acceptable — a resolution miss, a bare name, or a suggestion list — because of the compilation cost ([RES-14](#side-effects)); Razor generated documents are ordinary model documents already indexed by the declaration search and are never returned here (GeneratedDeclarations.cs - FindAsync; SourceGeneratedDeclarations.cs - FindAsync).
- **RES-10** — One kind vocabulary: `SymbolKindText.Of` is the single source of the lower-cased kind words on outline leaves (see [OUT-1](../Outlines/README.md)), and `SymbolKinds.Parse` throws `FormatException` naming the accepted set for an unknown kind rather than silently matching nothing (SymbolKindText.cs - Of; SymbolKinds.cs - Parse).
- **RES-11** — `EnclosingDeclaration` resolves the lexical chain namespace → containing types → member, nesting local functions under their containers, and falls back to the synthetic `<global>`/`<file>`/`<top-level>` path for a location with no enclosing declaration (EnclosingDeclaration.cs - ResolveAsync).
- **RES-12** — `SymbolAmbiguity.Ambiguous` builds the one ambiguous-match failure, carrying one candidate per distinct match; it lives here so the results layer stays free of Roslyn, and the failure shape itself is [OUT-2](../Outlines/README.md) (SymbolAmbiguity.cs - Ambiguous).

## Side Effects

- **RES-13** — Resolution emits `resolve_symbol` and `resolve_position` spans through the single activity source (see [OBS-1](../Observability/README.md)) (SymbolResolver.cs - FindRankedAsync; SymbolResolver.cs - ResolveAtPositionAsync).
- **RES-14** — The metadata fallback and the generated-declaration passes request project compilations, which run the projects' source generators (SymbolResolver.cs - FindByFullyQualifiedNameWithMetadataAsync; GeneratedDeclarations.cs - FindAsync).

## Verification

- See [R-1](../../../../../docs/specs/README.md).
- Component checks: `Source/App/Morris.Roslynk.Tests/Infrastructure/Resolution/`; local functions: `Source/App/Morris.Roslynk.Tests/Features/LocalFunctions` against `Source/TestFixtures/LocalFunctionSolution`.