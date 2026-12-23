# ADR-0009: Repository Structure

| Field | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-23 |
| Decision scope | Solution and folder layout |

## Context

The specification provides a suggested layout. It separates the engine-independent libraries from the Unity layer and
separates test kinds (unit, generation, integration, performance).

## Problem

Layouts that mix concerns (for example Unity code inside the core project) make the dependency rules from ADR-0003
unenforceable. Over-fragmented layouts, on the other hand, add friction without benefit.

## Alternatives considered

1. **Single project with folders.** Simplest, but nothing prevents Unity leakage and the whole library must be
   referenced even by consumers that only need the model.
2. **One project per feature area** (one per algorithm family). Rejected: excessive fragmentation for 1.0.
3. **Specification layout with enforced layering (chosen).**

## Decision

```text
src/
  DungeonForge.Core/            netstandard2.1  — domain model, primitives, contracts
  DungeonForge.Generation/      netstandard2.1  — RNG, pipeline, algorithms, constraints
  DungeonForge.Serialization/   netstandard2.1  — versioned persistence
  DungeonForge.Unity.Runtime/   Unity asmdef    — runtime adapter (no .csproj; compiled by Unity)
  DungeonForge.Unity.Editor/    Unity asmdef    — editor tooling (no .csproj; compiled by Unity)
tests/
  DungeonForge.Core.Tests/         unit + structural guards
  DungeonForge.Generation.Tests/   generation unit tests + dependency-boundary guards
  DungeonForge.Integration.Tests/  end-to-end pipelines, serialization, repository/Unity structure
  DungeonForge.Performance.Tests/  BenchmarkDotNet console project (not part of `dotnet test`)
samples/  docs/{architecture,adr,guides}  .github/workflows
```

Rules:

- Unity projects are **not** part of the .NET solution: they require `UnityEngine` and are compiled by Unity. They are
  validated structurally instead (ADR-0005). This is a deliberate, documented deviation from "every folder is a
  project".
- Shared test helpers live in `tests/Shared` and are linked into test projects, avoiding duplication.
- `DungeonForge.Performance.Tests` is a console application, because BenchmarkDotNet is not a test framework; it is
  built in CI but never run as a test.

## Consequences

### Positive

- Layering is enforceable by tests because boundaries map to assemblies.
- Consumers can reference only the model or only serialization.
- Test kinds are separated, so slow or structural suites can be run selectively.

### Negative

- Unity folders are invisible to the .NET build; a broken `.cs` file there would not fail CI until Unity compiles it.
- More project files to maintain.

## Known limitations

- Unity `.cs` sources are not compiled by CI at all; only their `.asmdef` structure is validated.
- `samples/` is populated from M3 onward.

## Status

Accepted.
