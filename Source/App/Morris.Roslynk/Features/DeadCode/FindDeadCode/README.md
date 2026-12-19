# FindDeadCode

The `find_dead_code` tool: it scans each project's compilation for unreferenced types, methods, properties, fields and events, conservatively excluding members whose removal would be unsafe, and evaluates each candidate with Roslyn's reference finder. Tool registration follows [REG-1](../../../README.md); output framing and budget follow [OUT-1](../../../Infrastructure/Outlines/README.md).

## Interface

- (FindDeadCodeTool.cs - FindDeadCodeTool) — the `[McpServerToolType]` tool class, published as `find_dead_code` (FindDeadCodeTool.cs - FindDeadCodeName).
- (FindDeadCodeTool.cs - FindDeadCode) — tool method: `scope`, `includePublic`, `maxSize`, `startItem`, `countOnly`; executes the pinned-snapshot core through `QueryExecution.QueryAsync`.
- (FindDeadCodeTool.cs - FindDeadCodeCoreAsync) — internal core; also the `multi_query` entry point, with binder-supplied parameters per [MQ-5](../../MultiQuery/README.md).
- Parent: [DeadCode](../README.md).

## Invariants

1. **FDC-1** — A declaration compiled into several projects yields one finding: candidates deduplicate per the shared union contract [SP-4](../../../../../../docs/specs/points.md), so the reported name comes from where the signature binds; the key carries the signature, so two unused overloads stay two findings (FindDeadCodeTool.cs - FindDeadCodeCoreAsync).
2. **FDC-2** — Candidates are ordinary declarations with an in-source location: named types (class/struct/interface/enum/delegate), ordinary methods other than the entry point, properties, events, and non-enum fields; everything else is skipped (FindDeadCodeTool.cs - IsCandidate, EnumerateDeclarations).
3. **FDC-3** — Exclusions are conservative: symbols in generated files (`.g.cs`, `.g.i.cs`, `.designer.cs`, `.generated.cs`, anything under `bin`/`obj`), symbols carrying `[GeneratedCode]`/`[CompilerGenerated]`, test-attributed symbols or types (`Fact`/`Theory`/`Test`/`TestMethod`/`TestCase` methods; `TestFixture`/`TestClass` types or any type containing such a method), `[Export]`/`[ImportingConstructor]` (DI/reflection activation), virtual/abstract/override members, and interface implementations (explicit or matched through `FindImplementationForInterfaceMember`) are never reported (FindDeadCodeTool.cs - IsCandidate, IsInGeneratedFile, HasGeneratedCodeAttribute, IsTest, HasReflectionAttribute, IsOverridable, ImplementsInterfaceMember).
4. **FDC-4** — Public, protected and protected-or-internal members are excluded unless `includePublic=true` (FindDeadCodeTool.cs - IsCandidate, IsExternallyVisible).
5. **FDC-5** — A symbol is reported only when it has zero non-test references; `Medium` confidence marks test-only references ("Only referenced by test code") and unreferenced public API ("may be used externally"), otherwise `High` ("No references found"); test projects are recognized by metadata references to xunit, nunit, mstest or Microsoft.VisualStudio.TestPlatform (FindDeadCodeTool.cs - EvaluateAsync, IdentifyTestProjects).
6. **FDC-6** — A plain disposable local declaration reported as a `Dispose` reference does not keep an unused `Dispose` alive (FindDeadCodeTool.cs - EvaluateAsync; Infrastructure/References/SpuriousDisposeReferences.cs - IsSpuriousAsync).
7. **FDC-7** — `scope` is a case-insensitive namespace/type prefix matched against the fully qualified name (FindDeadCodeTool.cs - FindDeadCodeCoreAsync).
8. **FDC-8** — `maxSize` caps the scan itself, not only the listing: evaluation stops once the cap is reached and `truncated=Y` may mean the cap stopped scanning; omitting `maxSize` gives a complete scan; this is a deliberate exception to the complete-set promise of [SP-5](../../../../../../docs/specs/points.md) (FindDeadCodeTool.cs - FindDeadCodeCoreAsync).
9. **FDC-9** — A named type counts as referenced when its name is referenced, or when any of its members (including members of nested types such as C# 14 extension blocks) is referenced from outside the type's own declarations; a reduced extension call names only the method, so its containing static class is live. References from inside the type do not keep it alive (FindDeadCodeTool.cs - EvaluateAsync, CountMemberReferencesFromOutsideAsync).

## Side Effects

- Runs `SymbolFinder.FindReferencesAsync` per surviving candidate across the whole solution — the dominant cost: every candidate examined is searched, reported or not, until the scan cap stops evaluation; a type with no direct references additionally searches its members until one is referenced from outside the type (FindDeadCodeTool.cs - EvaluateAsync, CountMemberReferencesFromOutsideAsync).
- Read-only per [SP-2](../../../../../../docs/specs/points.md).

## Verification

- See [R-1](../../../../../../docs/specs/README.md).
- Focused tests: `Source/App/Morris.Roslynk.Tests/Features/DeadCode/FindDeadCodeTests`.