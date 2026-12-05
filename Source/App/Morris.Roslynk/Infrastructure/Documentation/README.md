# Documentation

## Overview

Reading a symbol's XML documentation comment as normalized markdown: the standard sections, inline tags reduced to markdown, and `<inheritdoc/>` resolved by hand where Roslyn does not expand it. Also holds the parameter-description constants shared verbatim by the tools that take each parameter.

## Interface

- Parent: [Infrastructure](../README.md)
- `DocumentationReader` (DocumentationReader.cs - DocumentationReader): `Read`.
- `SymbolDocumentation` (SymbolDocumentation.cs - SymbolDocumentation): the normalized, read-only view; `None` (SymbolDocumentation.cs - None).
- `DocumentationParam` (DocumentationParam.cs - DocumentationParam), `DocumentationException` (DocumentationException.cs - DocumentationException), `DocumentationInheritedFrom` (DocumentationInheritedFrom.cs - DocumentationInheritedFrom).
- `ParameterDescriptions` (ParameterDescriptions.cs - ParameterDescriptions, internal): `SolutionId`, `SolutionPath`, `SymbolName`, `SymbolNameFilter`, `FilePath`, `StartItem`, `MaxSize`, `CheckOnly`, `CountOnly`.

## Invariants

- **DOC-1** — `<inheritdoc/>` is resolved here because Roslyn does not expand it: the reader follows the overridden member, else the explicitly implemented interface member, else the first implemented interface member (a type follows its base type unless that is `object`), recursively to a maximum depth of 8, and marks the result `Source = "inherited"` with `InheritedFrom` naming the base symbol and its source path or assembly (DocumentationReader.cs - Read; DocumentationReader.cs - GetInheritedSymbol).
- **DOC-2** — Inline tags normalize to markdown: `see`/`seealso` with a `cref` become the backticked simple name, `langword` becomes backticked text, `paramref`/`typeparamref` become backticked names, `c`/`code` become inline code, `para` becomes spaces, and whitespace collapses to single spaces (DocumentationReader.cs - Normalize; DocumentationReader.cs - AppendElement).
- **DOC-3** — Documentation is derived text, never source: `IsLiteralSourceText` is always false, so it is not a span a tool could edit (SymbolDocumentation.cs - SymbolDocumentation).
- **DOC-4** — A symbol with no comment, or XML that fails to parse, yields `SymbolDocumentation.None` (`Source = "none"`), never an error (DocumentationReader.cs - Read).
- **DOC-5** — `ParameterDescriptions` holds parameter contracts stated verbatim wherever the parameter appears — most are shared by several tools, and a constant may serve a single tool (`SolutionPath`, `SymbolNameFilter` each have one consumer); a parameter whose meaning differs across tools keeps its own text, and defaults are never stated here because the MCP wrapper moves each schema default into the published description (see [REG-1](../../README.md)) (ParameterDescriptions.cs - ParameterDescriptions).

## Side Effects

- None.

## Verification

- See [R-1](../../../../../docs/specs/README.md).
- Component checks: `Source/App/Morris.Roslynk.Tests/Infrastructure/Documentation/`.