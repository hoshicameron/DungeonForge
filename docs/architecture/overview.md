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

## Domain model (implemented, M1)

`DungeonForge.Core` currently contains the model every later stage builds on. All of it is immutable; see ADR-0012 for
why.

| Type | Namespace | Role |
|---|---|---|
| `GridPoint` | `Core.Geometry` | Integer cell coordinate |
| `GridRect` | `Core.Geometry` | Half-open rectangle: `X`/`Y` inclusive, `Right`/`Bottom` exclusive |
| `RoomId`, `ConnectionId` | `Core.Rooms`, `Core.Topology` | Strongly typed identifiers, so the two cannot be mixed |
| `RoomRole` | `Core.Rooms` | Open string-keyed role with the seven 1.0 roles as static properties |
| `Room` | `Core.Rooms` | Identifier + footprint + role; `WithRole` returns a copy |
| `Connection` | `Core.Topology` | Undirected edge with canonical endpoint order; carries no geometry |
| `DungeonGraph` | `Core.Topology` | Topology: adjacency, degree, reachability, connected components |
| `LogicalDungeon` | `Core` | Aggregate: bounds + graph; the authoritative generation output |
| `LogicalDungeonBuilder` | `Core` | Incremental construction with insertion-order identifiers and snapshot semantics |

Two boundaries are deliberate:

- **Structure is enforced, quality is not.** `DungeonGraph` rejects duplicate identifiers, dangling endpoints,
  self-connections, and duplicate edges. It accepts overlapping rooms, rooms outside the dungeon bounds, and
  disconnected graphs, because validation has to be able to describe a bad dungeon.
- **Every collection is deterministically ordered.** Rooms and connections by identifier, neighbours by room
  identifier, components by lowest room identifier — independent of the order the caller supplied.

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
| Graph structure valid (unique ids, existing endpoints, no self/duplicate edges) | `DungeonGraph` construction |
| Collection enumeration order deterministic | identifier ordering in `DungeonGraph` |
| Model stays immutable once built | sealed records + read-only collections (`DungeonGraphTests`) |

## Deliberate simplifications

- No plugin framework, no dynamic discovery (ADR-0008).
- No general geometry kernel; rectangles and simple shapes only (ADR-0001).
- No asynchronous generation in the core (ADR-0002).
- No custom JSON parser/serializer (ADR-0006).
- Unity projects are validated structurally, not compiled in CI (ADR-0005, ADR-0009).
