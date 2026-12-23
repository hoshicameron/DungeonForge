# ADR-0002: Runtime Generation

| Field | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-23 |
| Decision scope | Generation architecture |

## Context

Dungeons may be produced ahead of time (baked assets) or while the game is running. Baking enables heavy
optimization but prevents seed-driven, per-playthrough variety, which is a core product goal.

## Problem

If generation is designed as an offline/editor-only tool, runtime use becomes a special case requiring a parallel
code path. If it is designed as runtime-first, offline baking is simply "run the same code in the editor".

## Alternatives considered

1. **Offline/baked only.** Fast load times, but no per-run variety and no seed-driven content; contradicts the product
   goal of runtime procedural generation.
2. **Separate runtime and offline implementations.** Two implementations to keep in sync; unacceptable duplication.
3. **Runtime-first with optional baking (chosen).** One implementation; baking becomes an optimization using the same
   pipeline.

## Decision

Generation is designed and optimized for runtime execution. Editor tooling consumes the same runtime API. There is no
separate "editor generation" implementation.

Consequences for the design:

- Generation must complete within interactive budgets and must not block on editor-only services.
- No file I/O, asset database, or scene access is permitted inside the core or generation libraries.
- Diagnostics are returned as data, so a caller can surface failures without exception-driven control flow.

## Consequences

### Positive

- A single code path serves runtime, tests, and tooling.
- Seeds allow per-playthrough variety and reproducible debugging.
- Benchmarks measure the same code that ships.

### Negative

- Performance work is constrained to interactive budgets; heavy precomputation must be optional and explicit.
- Very large dungeons may need asynchronous invocation by the caller (the core itself stays synchronous).

## Known limitations

- The core is synchronous by design. Asynchronous execution is the caller's concern and is not provided in 1.0.
- Actual runtime performance is unmeasured until algorithms exist (M3 onward).

## Status

Accepted.
