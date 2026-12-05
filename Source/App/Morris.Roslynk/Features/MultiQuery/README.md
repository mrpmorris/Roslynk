# MultiQuery

The `multi_query` tool: a batch of independent read-only operations against one pinned snapshot (MQ-1…MQ-11). Tool registration follows [REG-1](../../README.md); result framing rides the outline protocol of [OUT-1](../../Infrastructure/Outlines/README.md).

## Interface

- (MultiQueryTool.cs - MultiQueryTool) — the `[McpServerToolType]` tool class, published as `multi_query` (MultiQueryTool.cs - MultiQueryName).
- (MultiQueryTool.cs - MultiQuery) — tool method: `solutionId`, `operations`, `expectSnapshot`; pins the snapshot and delegates to the internal batch seam (MultiQueryTool.cs - ExecuteBatchAsync).
- (MultiQueryOperation.cs - MultiQueryOp) — public enum naming the 15 multi-queryable read-only tools.
- (MultiQueryOperation.cs - MultiQueryOperation) — public record of `Tool` + `Arguments`; (MultiQueryOperation.cs - MultiQueryOperationConverter) records uninterpretable operations as `BindingError` instead of throwing.
- (MultiQueryCatalog.cs - MultiQueryCatalog) — internal static allow-list (MultiQueryCatalog.cs - Entries) and reflective core binder (MultiQueryCatalog.cs - InvokeCoreAsync).
- (MultiQuerySchema.cs - MultiQuerySchema) — internal repair of the published operations item schema (MultiQuerySchema.cs - RestoreOperationsItem).

## Invariants

1. **MQ-1** — One pinned snapshot: the tool pins a single `SolutionModel` through `ReadModelAsync` and hands that model to every core, so no two slots can observe different generations (snapshot ids are publication generations per [LIF-2](../../Infrastructure/Lifecycle/README.md)); while the solution is still loading the whole batch answers `error=Indexing` instead of per-slot copies (MultiQueryTool.cs - MultiQuery, ExecuteBatchAsync).
2. **MQ-2** — `expectSnapshot` is checked before any operation runs: a non-GUID id is `Invalid`; a mismatch returns `Stale` with both ids plus a `snapshot=` echo and refuses the whole batch (MultiQueryTool.cs - MultiQuery).
3. **MQ-3** — The batchable set is a contract, not a discovery result: `MultiQueryOp` names exactly the read-only pinned-model cores, `MultiQueryCatalog.Entries` maps each name to the tool's public name constant and core method, and the enum, catalog and name constants are kept in lockstep by a resolution test; write tools and `get_diagnostics` are not batchable (MultiQueryOperation.cs - MultiQueryOp; MultiQueryCatalog.cs - Entries).
4. **MQ-4** — Every operation runs — speculatively, in parallel, with `CancellationToken.None` — and one malformed operation (a converter-recorded `BindingError`, whose slot also echoes the raw operation) or a failing core is reported as its own slot's error block naming the index — a failing core reports only the mapped error, not the raw operation; the rest of the batch still runs (MultiQueryTool.cs - ExecuteOperationAsync; MultiQueryOperation.cs - MultiQueryOperationConverter).
5. **MQ-5** — The binder itself supplies `SolutionModel`, `RoslynInstance`, the slot's `ResponseBudget?` (`null` in a batch, so a core renders whole; explicit `startItem`/`maxSize` still page) and the cancellation token — never from caller arguments; caller arguments bind by parameter name against the core's declared C# defaults, and unknown keys are rejected, never ignored (MultiQueryCatalog.cs - InvokeCoreAsync, IsSupplied).
6. **MQ-6** — Supported argument types are string/bool/int/int?/string[]; bool and int accept string forms and `string[]` accepts a JSON array or array string; anything else is a caller error surfaced as slot `Invalid`, never a silent fallback (MultiQueryCatalog.cs - Coerce).
7. **MQ-7** — Whole-slot delivery: each result costs its frame plus body; results are selected smallest-first (ties by request index, the count-optimal greedy), delivered slots are emitted in request order, and dropped operations become one `retry=<index>:<ratio>` line in request order — the ratio is cost/net budget rounded up to 0.1 with a 0.1 floor; `budget=` echoes the net allowance after the envelope's own framing and a reserved retry line (MultiQueryTool.cs - ExecuteBatchAsync, RetryEntry, BaseHeader).
8. **MQ-8** — The batch limit is derived from framing, not a constant: the pre-flight check sizes every retry entry at its narrowest `<index>:0.1` form and refuses the batch with `error=Invalid` before anything executes only when even that minimum-width retry line cannot fit the budget; the actual all-dropped retry line is measured again after the operations run (MultiQueryTool.cs - ExecuteBatchAsync).
9. **MQ-9** — A publication that lands while the batch runs supersedes the pin: the whole envelope is refused as `Stale` with both ids before any slot is rendered (MultiQueryTool.cs - ExecuteBatchAsync).
10. **MQ-10** — Envelope integrity is checked, not assumed: a random boundary frames verbatim slot bodies, and the delimiter occurrence count must equal delivered frames plus terminator, or the tool faults loudly with `InvalidOperationException` (MultiQueryTool.cs - ExecuteBatchAsync, SlotFrame, Terminator).
11. **MQ-11** — The published operations item schema is regenerated from a converter-free mirror record (`PublishedOperation`) with the record's own `[Description]` texts copied back, because the lenient converter suppresses the schema exporter's item schema (MultiQuerySchema.cs - RestoreOperationsItem).

## Side Effects

- Resolves and constructs each entry's tool instance per operation through DI (`ActivatorUtilities.CreateInstance`), retaining no state between calls (MultiQueryCatalog.cs - ConstructTool).
- Runs every operation even when its result is dropped from the response (speculative cost, by design) (MultiQueryTool.cs - ExecuteBatchAsync).
- Read-only per [SP-2](../../../../../docs/specs/points.md).

## Verification

- See [R-1](../../../../../docs/specs/README.md).
- The enum/catalog/tool-name lockstep is asserted by a dedicated catalog resolution test (MultiQueryCatalog.cs - Entries).