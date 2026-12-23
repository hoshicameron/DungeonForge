# ADR-0008: Pipeline Architecture

| Field | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-23 |
| Decision scope | Generation composition |

## Context

Generation is a multi-step process (layout, placement, connectivity, roles, constraints, rasterization, validation).
Different games need different algorithms and orderings, and some need to replace one step while keeping the rest.

## Problem

Hard-coding the sequence into one method prevents variation and makes each variant a fork. Conversely, a general
plugin framework (dynamic discovery, external assemblies, versioned extension ABI) is infrastructure that the product
does not need and cannot test cheaply.

## Alternatives considered

1. **One monolithic generator method with flags.** Simple, but every variation adds branches and untestable
   combinations.
2. **Full plugin framework** (assembly scanning, dependency resolution, versioned contracts). Rejected: unjustified
   complexity for 1.0, and it complicates determinism (stage identity must be stable).
3. **Explicit stage contracts composed in ordinary code (chosen).**

## Decision

- A stage is a unit of work with an explicit input/output contract, a stable `Id`, and no hidden dependencies.
- A pipeline is an ordered composition of stages; the runner is generic over the data it threads through, and does not
  know stage internals.
- Stages are supplied by the caller (composition, not discovery). Reordering, replacing, or omitting a stage is a
  normal code change, not a configuration hack.
- Stages are stateless with respect to generation: all mutable state lives in the context passed to them.
- Each stage receives a deterministically derived RNG stream keyed by its `Id` (ADR-0007), so composition changes do
  not perturb unrelated stages.
- Diagnostics are accumulated in the context as structured data, not thrown.
- Algorithms with fundamentally different responsibilities are not forced into one universal interface; only the
  pipeline-facing contract is shared.

## Consequences

### Positive

- Replacing BSP with random placement is a one-line composition change.
- Each stage is unit-testable in isolation.
- Determinism is preserved under composition changes.

### Negative

- The generic threading of intermediate types can become verbose; a pragmatic number of concrete context/result types
  is expected instead of maximal genericity.
- Stage `Id` becomes a compatibility-relevant string; renaming a stage changes its RNG stream and therefore output.

## Known limitations

- No dynamic discovery, no external plugin loading, no stage versioning beyond the generator version.
- Parallel stage execution is not supported (and is not needed: determinism is per-stage anyway).

## Status

Accepted.
