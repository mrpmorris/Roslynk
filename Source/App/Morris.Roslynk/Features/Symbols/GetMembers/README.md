# GetMembers

## Overview

`get_members` is a read-only MCP tool that lists a type's methods, properties, fields, events and nested types, grouped by declaring file. Members resolve across every conditional compilation projection, local functions nest under their declaring member, and Razor-generated members are placed under their `.razor`/`.cshtml` source file.

## Interface

- `get_members` tool: `GetMembers(solutionId, symbolName, includeInherited = false, nameFilter = null, includeMethods = true, includeFields = true, includeProperties = true, includeEvents = true, includeNestedTypes = true, startItem = 1, maxSize = 0, countOnly = false)` (GetMembersTool.cs - GetMembers) — annotated `ReadOnly`/`Idempotent`; `SupportsPaging=Y` per its published description.
- Name constant `GetMembersName = "get_members"` (GetMembersTool.cs - GetMembersName).
- Metadata bucket constant `MetadataBucket = "<metadata>"` (GetMembersTool.cs - MetadataBucket).
- Internal pinned-model core `GetMembersCoreAsync(SolutionModel, RoslynInstance, ...)` (GetMembersTool.cs - GetMembersCoreAsync) — the entry `multi_query` binds instead of the public method; its `ResponseBudget?` is binder-supplied.
- Siblings: [FindDefinition](../FindDefinition/README.md), [FindImplementations](../FindImplementations/README.md), [GetExpressionInfo](../GetExpressionInfo/README.md), [GetSymbol](../GetSymbol/README.md), [GetSymbolBody](../GetSymbolBody/README.md), [GetTypeHierarchy](../GetTypeHierarchy/README.md), [SearchSymbols](../SearchSymbols/README.md) · Parent: [Symbols](../README.md).

## Invariants

1. **GME-1** — Entry and snapshot capture follow the shared read-only contract [SP-1](../../../../../../docs/specs/points.md) (GetMembersTool.cs - GetMembers, GetMembersCoreAsync).
2. **GME-2** — Only named types resolve (`accept: symbol => symbol is INamedTypeSymbol`, metadata included); the type's copies across projections collapse into one group by stable symbol identity — the `ProjectionService.KeyOf` signature or the declaration location ([SP-4](../../../../../../docs/specs/points.md)) — and the best-bound copy is the representative whose signature is echoed as `resolvedType`; zero matches return `error=NotFound`, more than one `error=Ambiguous` (GetMembersTool.cs - GetMembersCoreAsync).
3. **GME-3** — Filters compose before rendering: `includeInherited` walks the base-type chain (`Collect`); `nameFilter` is a case-insensitive substring, or a prefix when it ends with `*`; the `include*` flags select kinds. Property/event accessors (Roslyn methods with an `AssociatedSymbol`) are excluded and represented once by their property/event leaf, so `includeMethods` covers ordinary methods, constructors and local functions only; implicitly declared members are always excluded (GetMembersTool.cs - GetMembersCoreAsync, Collect).
4. **GME-4** — Members are unioned across every projection instance of the type per the shared union contract [SP-4](../../../../../../docs/specs/points.md), keeping the best-bound copy so its parameter types are the ones echoed (GetMembersTool.cs - GetMembersCoreAsync).
5. **GME-5** — Local functions nest under their declaring member in declaration order, one outline level per nesting, discovered through `LocalFunctions.FindAllInAsync` (GetMembersTool.cs - AddLocalFunctionsAsync). See [RES-2](../../../Infrastructure/Resolution/README.md).
6. **GME-6** — A Razor-generated declaration that crosses `#line` regions (an `@inject` property, `BuildRenderTree`) has no single mapped span, so it is placed under the `.razor`/`.cshtml` file its first mapped region names, with that region's location, via `RazorMapping.MapToRazorSourceAsync` (GetMembersTool.cs - RenderAsync). See [RAZ-2](../../../Infrastructure/Razor/README.md).
7. **GME-7** — A member without source declarations renders under the `<metadata>` bucket with an empty `loc` (GetMembersTool.cs - RenderAsync, MetadataBucket).
8. **GME-8** — Grouping and paging: project buckets sort first (the null-project metadata bucket last), `FolderFiles` writes folder/file lines, members order by declaration line then text; paging follows the shared paging contract [SP-5](../../../../../../docs/specs/points.md), items carrying their project/folder/file chain so whole subtrees page under the `resolvedType` header (GetMembersTool.cs - GetMembersCoreAsync, RenderBody).

## Side Effects

9. **GME-9** — Read-only per the shared side-effect contract [SP-2](../../../../../../docs/specs/points.md) (GetMembersTool.cs - GetMembers).

## Verification

- See [R-1](../../../../../../docs/specs/README.md).
- Regression tests: `Source/App/Morris.Roslynk.Tests/Features/Symbols/GetMembersTests`.