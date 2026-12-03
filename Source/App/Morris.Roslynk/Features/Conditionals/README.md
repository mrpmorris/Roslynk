# Conditionals

Feature slice for never-compiled conditional branches. It holds no direct source; the tool lives in its subdirectory.

## Subdirectories & Boundaries

- FindDeadConditionals: [FindDeadConditionals](FindDeadConditionals/README.md) — the `find_dead_conditionals` tool: `#if`/`#elif`/`#else` branches absent from every checked configuration (FDCN-1…FDCN-4).