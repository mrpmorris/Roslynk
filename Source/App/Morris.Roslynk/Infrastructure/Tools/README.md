# Tools

## Overview

The MCP wrapper every published tool passes through and the argument-hardening helpers it uses: schema republishing, unknown-argument refusal, tolerant array binding, the response-budget backstop and the shared exception-to-error mapping.

## Interface

- Parent: [Infrastructure](../README.md)
- `RoslynkTool` (RoslynkTool.cs - RoslynkTool, internal): the `DelegatingMcpServerTool` wrapper; `ProtocolTool`, `InvokeAsync`, `ToErrorResult`, `ToError`.
- `JsonArrayArgument` (JsonArrayArgument.cs - JsonArrayArgument, internal): `Normalize`, `Strings`.
- `UnknownArgument` (UnknownArgument.cs - UnknownArgument, internal): `Reject`; `UnknownArgumentException` (UnknownArgument.cs - UnknownArgumentException).

## Invariants

- **TOO-1** — Every published tool is wrapped by `RoslynkTool`, which republishes the protocol tool as a JSON clone with the schema's `default` keywords moved into descriptions — SDK-generated suffixes shortened to `Default: ...`, authored description text preserved verbatim, an empty description normalized to null — leaving the original instance untouched because the SDK caches and shares it; registration itself is [REG-1](../../README.md) (RoslynkTool.cs - Republish; RoslynkTool.cs - ShortenDefaults).
- **TOO-2** — An argument the tool does not declare is refused before anything runs as `error=UnknownArgument`: names compare ordinally against the published schema properties, the message lists the valid parameters, and a did-you-mean suggestion is made only within edit distance 2 and only when unique at that distance (RoslynkTool.cs - InvokeAsync; UnknownArgument.cs - Reject; UnknownArgument.cs - Suggest).
- **TOO-3** — An array-typed argument accepts a real JSON array or a JSON-array string (parsed); null stays null; anything else raises `ArgumentException` naming the parameter and the accepted form — never silently dropped, never read as one element (JsonArrayArgument.cs - Normalize; JsonArrayArgument.cs - Strings).
- **TOO-4** — Exceptions map by one rule: cancellation is rethrown, `UnknownArgumentException` becomes `UnknownArgument`, a binding failure (`ArgumentException`, `FormatException`, `JsonException`, `NotSupportedException`) is the caller's fault and becomes `Invalid`, and anything else is `Faulted`; every mapped failure is formatted through the shared failure shape [OUT-2](../Outlines/README.md) (RoslynkTool.cs - ToError; RoslynkTool.cs - ToErrorResult).
- **TOO-5** — The wrapper applies the response-budget cut ([OUT-1](../Outlines/README.md)) to every result — the backstop for tools that cannot page; `multi_query` is exempt because it enforces the budget itself with whole-or-drop selection, and paging tools page themselves before this point (RoslynkTool.cs - InvokeAsync).

## Side Effects

- **TOO-6** — `InvokeAsync` normalizes array-typed arguments in place in the request's argument dictionary before binding; otherwise the wrapper only transforms the call result, touching no disk, workspace or solution state (RoslynkTool.cs - InvokeAsync).

## Verification

- See [R-1](../../../../../docs/specs/README.md).
- Component checks: `Source/App/Morris.Roslynk.Tests/Server/ToolCompositionTests.cs` and `Source/App/Morris.Roslynk.McpTests/Server/RoslynkToolTests.cs`.