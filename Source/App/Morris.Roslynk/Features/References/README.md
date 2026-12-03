# References

## Overview

The References area holds the reference and impact tools — `find_references` plus the read/write split `find_reads`/`find_writes`, which share one access-query contract — and the area's single write tool, `rename_symbol`, which persists per the shared write contract [SP-7](../../../../../docs/specs/points.md).

## Subdirectories & Boundaries

- FindReads: [FindReads](FindReads/README.md) - `find_reads` finds reads of a field, property or parameter via the shared access query.
- FindReferences: [FindReferences](FindReferences/README.md) - `find_references` finds semantic references nested by enclosing declaration.
- FindWrites: [FindWrites](FindWrites/README.md) - `find_writes` finds writes of a field, property or parameter via the shared access query.
- RenameSymbol: [RenameSymbol](RenameSymbol/README.md) - `rename_symbol` renames a symbol and its references across projections, Razor included.

Parent: [Features](../README.md)