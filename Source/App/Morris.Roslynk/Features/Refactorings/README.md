# Refactorings

The refactoring tool group: extracting a selection into a method or local function (`extract_method`). The tool persists per the shared write contract [SP-7](../../../../../docs/specs/points.md).

## Subdirectories & Boundaries

- ExtractMethod: [ExtractMethod](ExtractMethod/README.md) - `extract_method`; extracts contiguous statements or one expression into a new method/local function, replacing the selection with a call.