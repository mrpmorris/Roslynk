# Releases

## Unreleased

- Path grouping for writes and rename/fold operations uses the same case policy as `AtomicFileWriter` (ordinal on Linux, case-insensitive on Windows and macOS), so edits to paths that differ only by case are not combined or dropped on Linux (`ApplyPipeline`, `ProjectionRenamer`, `RazorGeneratedChangeFolder`; Fixes #213)

## 3.1.0

- A solution opened before `dotnet restore` reloads on the next call after the restore, instead of reporting missing references until `reload_solution` (Fixes #233)
- `rename_symbol` and `rename_parameter` report different edits to the same span of a C# file as `error=Conflict` instead of silently applying the last one (Fixes #216)
- A `stdio` bridge starts the daemon again when it has stopped, instead of failing every later call (Fixes #236)
- `find_dead_code` no longer reports a type whose members are used without naming it, such as a static class reached only through extension calls or C# 14 extension blocks (Fixes #229)
- Every telemetry tag key is a public constant on `ActivityTags` (multi-part keys nested, e.g. `ActivityTags.Load.DurationTag`), so emitters and dashboards share one vocabulary and no key is spelled twice — `roslynk.diagnostic.count` had two spellings and the compiler-argument-cache reason key was a private constant of `SolutionWorkspace` (Fixes #226)

## 3.0.0

- Target .NET 11, update compatible dependencies, and support newer MSBuild binary logs (Fixes #205)
- Diagnostics are computed for the exact snapshot a caller pins: each publication carries a `SolutionSnapshot` whose per-project computation tasks are keyed by project instance and carried forward while a project is unaltered, so a reader holding snapshot A keeps receiving A's diagnostics (including the Razor set captured when A was published) after snapshot B is published. `DiagnosticsService` no longer memoizes and always computes with analyzers; `get_diagnostics`' `includeAnalyzers` now filters the response instead of changing the computation, and a failed or cancelled computation can be retried (Fixes #202)
- The code-action analyzer budget can be raised with `ROSLYNK_ANALYZER_BUDGET_SECONDS` (Fixes #190)
- Cancelling `get_diagnostics` or `change_signature` now stops the work instead of letting it run on (Fixes #189)
- A failed batch-write rollback keeps the backups of files it could not restore and names them (Fixes #188)
- `apply_patch` applies several sections for the same file in order instead of failing (Fixes #186)
- Code actions no longer use diagnostics from before a method-body edit (Fixes #187)
- Transport-noise traces are dropped from the OTLP export: the MCP SDK spans for `initialize`, `tools/list`, `ping`, `server/discover` and every `notifications/*` method, and the HTTP request spans that carried them, so the dashboard shows tool calls and their engine spans only (Fixes #182)
- Every test that writes creates its scratch copy through `MutatingTestBase`, which disposes the registry and deletes the copy when the test finishes; the few copies a shared instance keeps open are deleted when the test process exits, so `%TEMP%/roslynk-tests` no longer grows across runs (Fixes #160)
- Test scratch copies clone the fixture's restore output instead of each running `dotnet restore`, and the fixture's generator is built once, so the suite runs about 25% faster (Fixes #160)
- `get_symbol` returns the whole declaration, semicolon included, for a type declared without a body (`record X(...);`, `class X;`, `record struct`, `interface`), instead of throwing `ArgumentOutOfRangeException` and reporting `error=Faulted` (Fixes #179)
- A positional record's property resolves by name, so `rename_symbol`, `get_symbol` and `get_symbol_body` find it instead of returning `NotFound` for the very candidate they suggest (Fixes #176)
- Development daemons reporting `0.0.1-local` refuse remote shutdown and restart requests, and clients reuse them regardless of their own version.
- Reproducible AI benchmark suite comparing Roslynk with standard tools: a self-contained `Benchmarks/TestSolution`, the `find_symbol` use case, run instructions in `Benchmarks/run.md` and recorded results in `Benchmarks/benchmark-results.md` (Fixes #174)
- OpenTelemetry span and metric tag values are recorded in full instead of being silently capped at 64 characters, so `mcp.tool.arg.*` tool-call arguments, `roslynk.solution.path`, `roslynk.symbol.name` and `roslynk.file.path` are usable in Aspire (Fixes #172)
- Opening a solution again reuses each project's compiler arguments, captured during the previous MSBuild load, instead of running a design-time build of every project, until a project, build, restore or environment input or the set of source files changes; the cache is under local application data, in `Roslynk/CompilerArguments` (Fixes #170)
- Read-only tools run through a shared snapshot guard that returns `error=Stale` (with the current `snapshot=<id>`) when the solution changes mid-query or the query is cancelled, and `multi_query` rejects the whole batch rather than mixing generations; write tools stay on the write pipeline (Fixes #165)
- `get_solution_status` reports NuGet restore warnings (NU1902/NU1903/NU1510 ...) as `loadWarning=<code>: <message>` instead of `loadDiagnostic=`, by matching each load failure's text against the Warning-level entries the restore wrote to the projects' `project.assets.json` (Fixes #163)
- `search_symbols`, `get_callees`, `get_callers` and `find_implementations` report a symbol declared in a `.razor`/`.cshtml` file under that file with its mapped position instead of the virtual generated `.g.cs` path, which has no file on disk (Fixes #164)
- Semantic write tools (`rename_symbol`, `rename_parameter`, `change_signature`, `extract_method`, `remove_unused_usings`, `apply_code_fix`, `apply_code_action`) keep each rewritten file's BOM-declared encoding instead of rewriting it as UTF-8 without a BOM, so a `.cs`/`.razor` file with a UTF-8 BOM keeps it and a BOM-less file still gains none (Fixes #162)
- Every paging tool accepts `countOnly=true`, returning the headers plus `count=` and one `count.<kind>=` line per kind present instead of the body, with no `truncated=`/`nextStartItem=` and `startItem`/`maxSize` page limits ignored (`get_diagnostics`' row cap and `find_dead_code`'s scan cap still apply) (Fixes #153)
- `get_members` no longer lists property/event accessors as `method` leaves: each property/event appears once as its own leaf, so `includeMethods` covers ordinary methods, constructors and local functions (Fixes #149)
- `search_symbols`' `query` parameter is renamed to `symbolNameFilter`, a breaking rename that states it matches a symbol's own name rather than free text (Fixes #152)
- Paged tools treat `startItem=0` as page 1 instead of rejecting it; a negative `startItem` is still `error=Invalid` (Fixes #150)
- The tool ships a commented `appsettings.json.example` instead of `appsettings.json`, so every setting is discoverable and no packaged file is silently replaced on upgrade; `appsettings.json` stays optional and the daemon runs on code defaults when it is absent (Fixes #143)
- The daemon exposes a loopback-only `POST /restart` (no version guard, unlike `/shutdown`) and the stdio bridge uses it to recycle a daemon when the version mismatches, falling back to `/shutdown` for older daemons (Fixes #144)
- All `Roslynk:*` settings come from one typed object bound from the `Roslynk` configuration section and read once at startup, with nullable values so an absent key takes the default and the bridge and daemon resolve the port from the same object (Fixes #142)
- `get_diagnostics` with `summaryOnly` and no severity flags summarises errors, warnings and infos; hidden diagnostics are listed only with `includeHidden=true`, while the header counts still count every severity (Fixes #137)
- open_solution echoes solutionId with forward slashes so it can be reused verbatim in JSON (Fixes #107)
- find_references and find_dead_code no longer treat a plain disposable local declaration as a Dispose reference (Fixes #88)
- Precise pre-validation errors: invalid JSON bodies report position and token; malformed multi_query operations name the offending argument (Fixes #108)
- The stdio bridge handshakes with the daemon's version (`GET /version`) before piping a session: a matching daemon is reused, a daemon of another version is asked to shut down (`POST /shutdown`) and replaced by the current one, and a daemon that will not go away fails the handshake naming both versions (Fixes #113)
- `search_symbols` accepts container-qualified dotted queries: the last segment names the symbol and the preceding segments must be a whole-segment suffix of its containing type/namespace chain (`objInv.BeforeSave`, `ContractInv.objInv.BeforeSave`), while a bare name stays a case-insensitive substring search (Fixes #116)
- `search_symbols` gains a `kinds` filter, and array-typed arguments (`kinds`, `get_diagnostics`' `ids`) accept both a JSON array and a JSON-array string, with a malformed value refused as `error=Invalid` naming the parameter instead of being silently dropped (Fixes #114)
- Solution-scoped tools wait server-side (up to the configurable `Roslynk:LoadWaitSeconds`, default 30s) for an in-flight load instead of failing fast with `error=Indexing`; the timeout response carries live `projects=loaded/?` progress, `open_solution` waits by default (`noWait=true` pre-warms), and concurrent callers join the same load task (Fixes #119)
- A `filePath` that matches no solution file exactly but names exactly one loaded file by path suffix or file name is used automatically and echoed as `resolvedPath=<solution-relative path>`; several matches still return `NotFound` with candidates (Fixes #117)
- A `filePath` naming several loaded files now returns `Ambiguous` with those solution-relative paths as candidates instead of a contradictory `NotFound` claiming the file is not loaded (Fixes #136)
- A partially qualified `symbolName`/`typeName` resolves when its dotted segments are a whole-segment suffix of exactly one symbol's fully-qualified name; several matches stay `Ambiguous`, exact/relaxed names always win, and `get_symbol`/`get_symbol_body` echo `resolvedSymbol` for a suffix-resolved request (Fixes #118)
- One name per concept across every tool: `symbolName` replaces `typeName`/`memberName`/`methodName`/`methodId`, `filePath` replaces `documentPath`, and `maxResults` merges into `maxSize` so no query drops results (Fixes #121)
- An argument the tool does not declare is rejected before anything runs with `error=UnknownArgument` naming the valid parameters (and the closest name when it is a plausible typo), so a misspelled argument can no longer silently fall back to defaults; `multi_query` operations get the same check (Fixes #122)
- File watcher errors are no longer ignored: dropped events reload the solution on next use, and errors a reload cannot fix (such as the Linux inotify limits) are listed by `get_solution_status` as `watchDiagnostic=` (Fixes #105)
- The daemon roots its host content at its install directory, so starting `roslynk` from a home directory no longer recursively watches it and exhausts Linux inotify watches (Fixes #103)
- Server instructions and tool descriptions are held to the published schemas by tests: every parameter-shaped name they mention must be a real parameter, a tool name or a documented result field, so prose can no longer name an argument the tools do not take (Fixes #120)
- `get_symbol_body` and `get_members` map Razor `@inject` members and `BuildRenderTree` markup back to the `.razor`/`.cshtml` source through the `#line` directives instead of reporting the generated `.g.cs` path and C# (Fixes #138)
- `get_solution_status` accepts an optional `solutionId` to report one loaded solution, returning `NotFound` with the loaded ids as candidates when nothing matches (Fixes #148)

## 2.2.0

- Server instructions route diffs and line-range reads, including PR diff locations, to standard file tools (Fixes #100)
- Published parameter default suffixes use `Default: ...`, preserving values and optionality (Fixes #100)
- Tool and parameter descriptions are shortened; shared parameter, write-result and access-kind contracts live in server instructions, with explicit startItem continuation syntax (Fixes #100)
- Published tool prose and shared server instructions are ~10% smaller overall (shared instructions -19%; no tool description longer than before except `apply_patch`'s corrected `documentVersion` contract), with no contract, schema, parameter, default or annotation changes (Fixes #100)
- Obsolete `#`-prefixed header examples in `get_symbol`, `find_definition`, `find_dead_conditionals` and the shared output wording now match the unprefixed keys `OutlineBuilder` emits; `get_members`/`get_type_hierarchy` type-name guidance no longer suggests parameter lists; `get_diagnostics` documents its exact severity-flag interaction; `apply_patch` documents its SHA-256 `documentVersion` contract (no read tool emits it yet) (Fixes #100)
- `multi_query` no longer hand-enumerates its supported operations (the schema enum is authoritative; the prose list had drifted to 13 names while the catalog has 15), and its `ceil(size)` page estimate and `Roslynk:MaxResponseChars` note are gone, keeping omitted-result retries distinct from slot-body paging (Fixes #100)
- Server instructions add a discovery-first workflow (names → relationships → member bodies) and a batching decision rule for `multi_query`; the roslynk skill mirrors both routing habits — measured ~16–24% fewer agent calls and 3.5× less tool output in A/B runs (Fixes #101)
- Current tool guidance is published from C# method `[Description]` attributes; per-tool Markdown copies are removed, while the skill retains minimal routing guidance (Fixes #99, Fixes #100)
- Shared workflows (scope, lifecycle, output, names, paging, freshness, editing, diagnostics and Razor) are returned in MCP server instructions from `McpServerRegistration.Configure`; the skill is reduced to routing guidance (Fixes #100)
- The roslynk skill is reduced to routing guidance; the duplicated tool-reference file is removed (Fixes #99)
- `multi_query` runs every operation, then delivers whole results smallest-first until the response budget is filled, naming the rest in a `retry=<index>:<size>` header (each size is that result's cost as a ratio of the budget, rounded up to 0.1); batch order no longer matters, slots are complete or absent, and nothing is ever cut mid-body (Fixes #96)
- `multi_query` runs its operations in parallel and derives its operation limit from the framing itself (a batch whose retry line cannot fit is refused with `error=Invalid` before anything runs) instead of a fixed 25 (Fixes #96)
- Oversized results from find_references, find_reads, find_writes, get_callers, get_callees, get_members, search_symbols, find_implementations, get_type_hierarchy, find_dead_code, find_dead_conditionals, get_diagnostics and get_symbol_body page by item with `startItem`/`maxSize` (`count=`/`truncated=Y`/`nextStartItem=`), and every page repeats its container lines so it reads standalone; a result that fits whole carries no paging headers (Fixes #96)
- `maxResults` on the query tools now defaults to uncapped - omit it and page when you want everything; passing it bounds the result set and paging walks that capped set, with `count=` naming its size (Fixes #96)
- `get_symbol_body` renames `startLine`/`maxLines` to `startItem`/`maxSize` and reports `totalLines=`/`nextStartLine=` as `count=`/`nextStartItem=` (`partialLine=` becomes `partialItem=`); pages are character-bounded rather than line-bounded (Fixes #96)
- Name lookup resolves a bare generic type or member written without its type parameters (`Repro.Box`, `Repro.Box.Get`) when only one arity exists, reports `error=Ambiguous` with one candidate per arity when several do, and still lets a non-generic of that name win (Fixes #72)
- Metadata-spelled names (``Repro.Box`1``, ``Repro.Outer`1+Inner``) and constructed spellings (`Repro.Box<int>`) are accepted wherever a name is accepted, including `get_symbol_body`, which returns the source body (Fixes #72)
- `get_diagnostics` accepts `projectName`, `filePath`, `ids` and `maxResults` to narrow and cap the listed diagnostics; filtered per-severity counts stay in the header with a `filter=` line, and capped bodies report `count=`/`truncated=Y` (Fixes #73)
- `get_diagnostics` accepts `summaryOnly` to return per-id counts with one example location and message instead of every diagnostic (Fixes #73)
- `multi_query` enforces its response budget within a slot: an over-budget slot is cut at a line boundary and marked `truncated=Y`, remaining slots are whole `error=Truncated` blocks, and the default budget is 80,000 characters (configurable via `Roslynk:MaxResponseChars`) (Fixes #71)
- `get_symbol_body` pages long declarations with `startLine`/`maxLines` (default 400 lines) and lists a partial type's oversized parts with line counts for `part=<n>` selection (Fixes #71)
- Every tool's result is capped by the response budget: an oversized result is cut after its last whole line and starts with `outputTruncated=Y`/`fullOutputChars=<n>` (Fixes #71)
- `get_callers` reports the compiler-inserted calls `FindCallersAsync` misses (enumerator/awaiter plumbing of `foreach`/`await foreach`/`await using`, implicit conversions, `true`/`false` operators in conditions, C# 14 instance compound operators, positional-pattern `Deconstruct`, query methods, interpolated-string handler members, `Length`/`Count` behind `^`/`..`), no longer lists a method as calling `Dispose` for merely declaring a disposable local, and names an auto-property initializer's caller as the property (Fixes #62)
- `get_callers` and `get_callees` accept operator names such as `N.Money.op_Addition(Money, Money)` (Fixes #62)
- Declarations emitted by source generators resolve by name in every tool even when no hand-written code mentions them, and `rename_symbol`/`rename_parameter`/`change_signature` refuse a symbol only a generator declares (Fixes #81)
- `search_symbols` finds declarations a source generator emits (types, members, nested types, namespaces and local functions inside generated members) even when no hand-written declaration matches the query (Fixes #82)
- Names Roslynk echoes for a multi-targeted or `#if`-projected declaration (`resolvedSymbol`, `resolvedType`, `#fullName`, `candidate=` lines, outline parameter lists) come from a copy whose types bind, and positions resolve through every target framework that compiles their file (Fixes #83)
- `find_references` handles unresolved analyzers without crashing (Fixes #66)
- `get_solution_status` lists load diagnostic messages (Fixes #69)
- Multi-targeted projects no longer list duplicate members or report `Ambiguous` (Fixes #67)
- `apply_patch` resolves repo-root-relative paths in multi-targeted projects and reports `NotFound`/`Ambiguous` instead of a generic `NotSupported` (Fixes #74)
- `get_symbol_body` returns a partial method/property/event's implementation part (hand-written or generator-supplied); locations declared by source generators are marked `generated=Y` (Fixes #70)
- A generator project built (or rebuilt) after the solution loaded is picked up on the next call without a reload, and a missing generator DLL's load diagnostic names the project to build (Fixes #68)

## 2.1.0

- Faster loading of solutions with Razor projects (Fixes #64)
- `get_diagnostics` recomputes only the projects an edit can affect, so a repeat call with nothing changed is near-instant (Fixes #64)
- Edits to `.razor`/`.cshtml` files, C# files and source generator inputs (e.g. a `.csv` listed in `AdditionalFiles`) are applied in place without reloading the solution, and generated Razor code follows C# declaration changes such as a renamed `[Parameter]` (Fixes #64)
- Files that cannot reach the compiler (content, embedded resources, a build tool's output, `.git`/`.vs` activity) no longer reload the solution; `.ruleset`, `global.json` and `NuGet.config` changes now do (Fixes #64)
- Faster `rename_symbol` and reference searches in solutions using `#if` (Fixes #64)
- Razor: multi-targeted projects get generated code for every target framework, and a referenced library's components bind instead of becoming plain HTML (Fixes #64)
- `get_diagnostics` reports the Razor compiler's own `RZ*` errors against the `.razor`/`.cshtml` file (Fixes #64)
- `get_diagnostics` guidance: call it once after a task's edits rather than after every edit (Fixes #64)
- New `get_callees` tool: the inverse of `get_callers` (Fixes #58)
- `rename_symbol` and `rename_parameter` no longer fail with `error=NotSupported` when the renamed member is referenced from a Razor `@bind-X="Expr"`, `@bind-X:get`/`:set`/`:after` or `@bind="Expr"` attribute (e.g. `<InputDate @bind-Value="Model.InstallDate" />`): the Razor compiler expands the attribute into hidden setter/`ValueExpression` lambdas with no `#line` mapping of their own, and those unmapped edits aborted the whole rename. They are now recognised as copies of the edit already made at the user-written span and collapse into the single `.razor` edit. A scaffolding edit nothing accounts for (e.g. renaming a component whose class is generated) still returns `error=NotSupported` with nothing written (Fixes #59)

## 2.0.0

**Important** Tell your agent
`Reimport SKILL.md and tools.md for Roslynk from https://github.com/mrpmorris/Roslynk/tree/07b64a6eaaf1b3af946ba1b3b8d92c1978168b96/skills/roslynk`

- **Breaking:** `apply_code_fix` now requires `line` and `column` (1-based, as `get_diagnostics` prints them) and fixes the diagnostic at that position, instead of the first occurrence of the id in the file. No diagnostic with that id at the position → `error=NotFound`. In `.razor`/`.cshtml` the position is in the Razor file; `CS8019`/`IDE0005` remove the unnecessary `@using` on that line (Fixes #53)
- `rename_symbol` no longer overwrites edits made while it was computing: only the documents it changed are replayed onto the latest model, edits to other files are kept, and a changed file it touches, or a file changed on disk, returns `error=Stale` with a `stale=` path instead of `error=Faulted`. The tool can now be cancelled (Fixes #54)
- `apply_code_fix` no longer picks one fix arbitrarily when a diagnostic has several (e.g. `CS0535` implement vs implement explicitly, `CS0246` add using vs generate type): it writes nothing and returns `error=Conflict` with a `candidate=<actionId>,Fix,<diagnosticId> <title>` header per distinct fix, to be applied with `apply_code_action` (Fixes #53)
- `get_code_actions` lists the individual fixes and refactorings inside a grouped action (such as the choices under a "Generate type" group) instead of the group itself, which produced no changes when applied
- New `find_reads` and `find_writes` tools: semantic reads/writes of a field, property or parameter (addressed as `Namespace.Type.Member:parameter`), each location tagged `read`, `assign`, `compound`, `increment`, `ref`, `out` or `init`. Dual read/write accesses (`compound`, `increment`, `ref`) appear in both tools. Output follows `find_references` with one location per leaf. Available in `multi_query` (Fixes #27)
- New `get_expression_info` tool: position-based compiler facts about an expression in a `.cs`, `.razor` or `.cshtml` file — its type and converted type, the symbol it binds to (with the overload selected, generic/extension instantiation, and candidates when unresolved), nullable annotation and flow state, constant value, implicit conversion kind, source/metadata origin and XML-doc summary. Unavailable facts are reported as `none`; a position on a declared name (local, parameter, field, member, type) reports the declared symbol and its type like an editor hover; a keyword, punctuation, comment or whitespace is `error=NotFound`. Available in `multi_query` (Fixes #26)
- New `rename_parameter` tool: rename one parameter of a method, constructor or indexer overload via Roslyn rename, updating named arguments and `<paramref>` docs and cascading across override/interface groups; reports related declarations left unchanged, and refuses on name conflicts (Fixes #44)
- Fully-qualified names now resolve explicitly declared constructors, written `Namespace.Type.Type(...)`
- `rename_symbol` reports overlapping edits as `error=Conflict` instead of faulting
- New `extract_method` tool: extract a selection of statements or an expression into a method or local function via Roslyn's Extract Method refactoring, with optional naming and preview; refuses without writing when Roslyn cannot extract the selection, flags a behavior change, or the result would add compile errors (Fixes #46)
- `change_signature` supports methods declared in `.razor`/`.cshtml` `@code` blocks and call sites in Razor markup: edits are mapped back through `#line` directives and written to the Razor source. Previously they were reported as applied but never written to disk. Unmappable edits are refused without writing, and stale files return `error=Stale`
- `get_code_actions`, `apply_code_action`, `apply_code_fix`, `extract_method` and `remove_unused_usings` work on `.razor` and `.cshtml` files: positions are given in the Razor file, Roslyn runs on the generated C#, and the result is written back to the Razor source in the file's own indentation. Edits to generated scaffolding with no Razor source are refused (`error=NotSupported`) with nothing written
- `remove_unused_usings` (and `apply_code_fix` with `CS8019`/`IDE0005`) removes unnecessary `@using` lines from `.razor`/`.cshtml` files, including in a whole-solution run; `_Imports.razor`/`_ViewImports.cshtml` are never edited because other files share them
- `extract_method` in a `.cshtml` view where Roslyn cannot add a new method suggests `asLocalFunction=true`
- `apply_code_action`, `apply_code_fix` and `remove_unused_usings` report a file edited on disk since load as `error=Stale` instead of faulting
- Local functions can be named: `Namespace.Type.Method.local`, or `Namespace.Type.Method.outer.inner` for one declared inside another, through any nesting of classes. Any segment may carry a parameter list to pick an overload (`Namespace.Type.Method(int).local`). Supported by every name-based tool (`get_symbol`, `get_symbol_body`, `find_references`, `get_callers`, `rename_symbol`, `rename_parameter`, `change_signature`, and the same operations in `multi_query`). Tools emit the fully signed form, and `Ambiguous` candidates for overloaded containers round-trip
- `rename_parameter` and `change_signature` accept local functions
- `search_symbols` finds local functions; outlines report them as kind `localfunction`, nested under their containing member, in `search_symbols`, `get_callers` and `find_references`, and `find_definition` returns their full name
- `extract_method` reports the extracted method's full name in a new `symbolName` header
- `get_members` lists each member's local functions nested beneath it, including local functions declared inside other local functions
- Write pipeline can guard a precomputed update against an intervening edit to the same documents, without reverting unrelated intervening edits

## 1.2.0

- Steer impact/usage questions to multi_query: impact-analysis recipe in the roslynk skill plus multi_query/find_references description hints and schema tests (Fixes #22)
- Multi query: batch multiple read-only tool calls in one request (Fixes #31)
- Ambiguous requests: clarify before acting (Fixes #34)
- New `get_symbol_body` tool (Fixes #35)
- Fix analyzer diagnostics through the code-fix path (Fixes #9)
- Defaulted tool parameters genuinely omittable (Fixes #30)
- Docs: DeepSeek harness instructions, agent configuration section, manual mcp.json setup for non-Claude AI tools

## 1.1.0
- Allow apply_patch to work on any solution file

## 1.0.0

- Don't lock analyzer DLLs (Closes #1)
- New logos
- Add roslynk skill teaching AI agents effective use of the MCP tools
- Stability fixes

## 1.0.0-beta.2

- Fix NullReferenceException
- Remove multi-target framework handling
- Updated instructions

## 1.0.0-beta.1

Initial public beta — full MCP server over Roslyn, cross-platform stdio bridge + dotnet tool (dnx/NuGet), replacing the Windows installer.

- Tools: open/close_solution, get_solution_status, reload_solution, clear_cache, build_solution; get_symbol, find_references, find_definition, find_implementations, get_type_hierarchy, get_members, rename_symbol, change_signature, apply_patch, apply_code_action/apply_code_fix, get_code_actions, get_diagnostics, find_dead_code, remove_unused_usings, get_method
- Fuzzy resolution with ranked candidates on ambiguous get_symbol
- Metadata reads from referenced assemblies
- Pagination + near-miss suggestions on find_references
- Razor support (*.razor, *.razor.g.cs, additional files, generated-file tracking)
- Run analyzers and code generators; incremental diagnostics
- Atomic, hash-checked writes; file watcher resync (excludes obj/bin)
- Result envelope for all tools; background solution loading; idle eviction
- Shadow-copied binaries, faster startup, optional error details, OTEL tracing
