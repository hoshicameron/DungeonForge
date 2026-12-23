# Architecture Overview

This is a map of the system as designed. It describes intent and boundaries; it does not claim implemented behaviour.
See the milestone table in the root `README.md` for what actually exists.

## Layers

```text
                +-----------------------------+
                |  Unity game / .NET consumer |
                +--------------+--------------+
                               |
                +--------------v--------------+
                | DungeonForge.Unity.Runtime  |  adapter: MonoBehaviours, Tilemaps
                | DungeonForge.Unity.Editor   |  tooling: inspectors, windows
                +--------------+--------------+
                               | depends on
                +--------------v--------------+
                | DungeonForge.Serialization  |  versioned JSON (System.Text.Json)
                +--------------+--------------+
                               |
                +--------------v--------------+
                | DungeonForge.Generation     |  RNG, pipeline, algorithms, constraints
                +--------------+--------------+
                               |
                +--------------v--------------+
                | DungeonForge.Core           |  logical dungeon, rooms, connections, graph
                +-----------------------------+
```

Dependencies point downward only. `Core` depends on nothing; no library depends on Unity. Violations fail
`DependencyBoundaryTests`.

## Data flow

```text
GeneratorSettings + seed
        |
        v
  pipeline runner ----> derived per-stage RNG streams (ADR-0007)
        |
        +--> layout / placement --> logical rooms
        +--> graph construction  --> connections (MST + extra edges)
        +--> role assignment     --> semantic roles (Start, Exit, Boss, ...)
        +--> constraints         --> reject / adjust decisions
        +--> rasterization       --> tile grid (derived, ADR-0001)
        +--> validation          --> structured diagnostics
        |
        v
  GenerationResult { logical dungeon, grid, diagnostics, generator version }
```

A result with validation errors is **not** a success; callers receive diagnostics and must handle them.

## Key invariants

| Invariant | Enforced by |
|---|---|
| No Unity types in libraries | assembly-reference test + source scan |
| Libraries target `netstandard2.1` | project files + `TargetFrameworkAttribute` test |
| No ambient randomness (`System.Random`, `Guid.NewGuid`, `UnityEngine.Random`) | source scan test |
| Layering (Core ← Generation ← Serialization) | assembly-reference test |
| Logical model is authoritative; grid derived | design (ADR-0001), rasterization tests from M6 |
| Determinism per seed | per-stage seed derivation (ADR-0007), determinism tests from M2 |
| ADRs follow the required template | `AdrDocumentationTests` |
| Unity asmdefs valid and correctly separated | `UnityPackageStructureTests` |

## Deliberate simplifications

- No plugin framework, no dynamic discovery (ADR-0008).
- No general geometry kernel; rectangles and simple shapes only (ADR-0001).
- No asynchronous generation in the core (ADR-0002).
- No custom JSON parser/serializer (ADR-0006).
- Unity projects are validated structurally, not compiled in CI (ADR-0005, ADR-0009).
