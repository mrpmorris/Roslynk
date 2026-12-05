# Symbols

## Overview

The Symbols area holds the name- and position-based symbol inspection tools: search, type hierarchy, member listing, declaration and body retrieval, position-based definition lookup, implementation listing, and expression facts. All are read-only MCP tools following the shared read-only contracts [SP-1](../../../../../docs/specs/points.md)–[SP-5](../../../../../docs/specs/points.md).

## Subdirectories & Boundaries

- FindDefinition: [FindDefinition](FindDefinition/README.md) - `find_definition` resolves the symbol bound at a source position and reports its declaration location.
- FindImplementations: [FindImplementations](FindImplementations/README.md) - `find_implementations` lists implementations and overrides of interfaces and abstract members.
- GetExpressionInfo: [GetExpressionInfo](GetExpressionInfo/README.md) - `get_expression_info` reports compiler facts (types, nullability, conversion, constant, symbol, docs) at a position or declared name.
- GetMembers: [GetMembers](GetMembers/README.md) - `get_members` lists a type's members grouped by declaring file, with local functions and Razor-generated members placed.
- GetSymbol: [GetSymbol](GetSymbol/README.md) - `get_symbol` returns a symbol's declaration without implementation, or its metadata signature.
- GetSymbolBody: [GetSymbolBody](GetSymbolBody/README.md) - `get_symbol_body` returns verbatim declaration text, paged and split into parts, with Razor mapping.
- GetTypeHierarchy: [GetTypeHierarchy](GetTypeHierarchy/README.md) - `get_type_hierarchy` returns base types, interfaces and derived types.
- SearchSymbols: [SearchSymbols](SearchSymbols/README.md) - `search_symbols` searches symbol names, including generated declarations and local functions.

Parent: [Features](../README.md)