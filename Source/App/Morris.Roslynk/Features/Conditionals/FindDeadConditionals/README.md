# FindDeadConditionals

The `find_dead_conditionals` tool: it reports `#if`/`#elif`/`#else` branches that no checked configuration compiles, delegating the coverage computation to `ConditionalCoverage` and rendering file-grouped results through the shared pager. Tool registration follows [REG-1](../../../README.md); output framing and budget follow [OUT-1](../../../Infrastructure/Outlines/README.md).

## Interface

- (FindDeadConditionalsTool.cs - FindDeadConditionalsTool) — the `[McpServerToolType]` tool class, published as `find_dead_conditionals` (FindDeadConditionalsTool.cs - FindDeadConditionalsName).
- (FindDeadConditionalsTool.cs - FindDeadConditionals) — tool method: `startItem`, `maxSize`, `countOnly`; executes the pinned-snapshot core through `QueryExecution.QueryAsync`.
- (FindDeadConditionalsTool.cs - FindDeadConditionalsCoreAsync) — internal core; also the `multi_query` entry point, with binder-supplied parameters per [MQ-5](../../MultiQuery/README.md).
- Parent: [Conditionals](../README.md).

## Invariants

1. **FDCN-1** — Coverage is computed by `ConditionalCoverage.FindNeverBuiltAsync` over the pinned snapshot's solution; the checked configurations are each loaded project's define symbols and those symbols without DEBUG, across loaded frameworks (FindDeadConditionalsTool.cs - FindDeadConditionalsCoreAsync; published contract in FindDeadConditionalsTool.cs - FindDeadConditionals [Description]).
2. **FDCN-2** — Results are possible, not certain, dead code: missing workloads or CI-only defines can produce false positives (FindDeadConditionalsTool.cs - FindDeadConditionals [Description]).
3. **FDCN-3** — The `deadConditionals=<n>` header counts every finding; body leaves are `<line:col>,<directive>,<condition>` with `directive=if|elif|else` and the raw condition expression or `(else)`, grouped by solution-relative file path and ordered by line then column within a file (FindDeadConditionalsTool.cs - FindDeadConditionalsCoreAsync, its local function RenderBody).
4. **FDCN-4** — Paging and `countOnly` follow the shared paging contract [SP-5](../../../../../../docs/specs/points.md) (FindDeadConditionalsTool.cs - FindDeadConditionalsCoreAsync).

## Side Effects

- Read-only per [SP-2](../../../../../../docs/specs/points.md).

## Verification

- See [R-1](../../../../../../docs/specs/README.md).
- Focused tests: `Source/App/Morris.Roslynk.Tests/Features/Conditionals/FindDeadConditionalsTests.cs`.