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

## Generation infrastructure (implemented, M2)

`DungeonForge.Generation` holds the run machinery; `DungeonForge.Core` holds the two primitives it needs everywhere.

| Type | Namespace | Role |
|---|---|---|
| `IRandomSource` | `Core.Randomness` | Deterministic random source abstraction; no ambient randomness anywhere else |
| `Pcg32Random` | `Core.Randomness` | PCG32 (XSH-RR) implementation; pinned by reference vectors, part of the compatibility surface |
| `SeedDerivation` | `Core.Randomness` | `Derive(masterSeed, stageId)` → stage stream seed; FNV-1a + splitmix64 finalizer |
| `Diagnostic`, `DiagnosticSeverity` | `Core.Diagnostics` | Structured problem record: identifier, severity, subject, message |
| `DiagnosticBag` | `Core.Diagnostics` | Per-run accumulator, insertion-ordered, snapshot on demand |
| `IntRange` | `Generation` | Inclusive interval for designer-configurable values |
| `GenerationSettings` | `Generation` | Immutable, structurally comparable run configuration (seed, bounds, room count/size, spacing) |
| `GeneratorVersion` | `Generation` | Version identifier recorded on every result |
| `IPipelineStage<TInput, TOutput>` | `Generation.Pipeline` | Explicit stage contract: stable `Id`, typed input, typed output |
| `StageContext` | `Generation.Pipeline` | Settings, generator version, stage-scoped RNG stream, shared diagnostics |
| `GenerationPipeline` / `GenerationPipelineBuilder<TState>` | `Generation.Pipeline` | Typed composition; stages are appended, replaced, or reordered at the call site |
| `GenerationResult` | `Generation` | Dungeon (or `null`), diagnostics, version, settings; `Succeeded` is derived |

Three properties matter for everything that follows:

- **A stage's random stream depends only on `(seed, stageId)`.** Adding, removing, or reordering stages leaves other
  stages' streams untouched, so composition changes do not ripple through unrelated output.
- **Stages are stateless.** Everything mutable lives in the context for the run; nothing is cached between runs.
- **Failure is data.** Expected failure is reported through diagnostics; exceptions signal API misuse only (ADR-0013).

## Generation algorithms (implemented, M3)

| Type | Namespace | Role |
|---|---|---|
| `PlacementRequest` | `Generation.Algorithms` | What a placer needs: bounds, room count and size ranges, spacing |
| `IRoomPlacer` | `Generation.Algorithms` | Footprint producer; geometry only, no identities, no roles |
| `RandomRoomPlacer` | `Generation.Algorithms` | Rejection sampling with a per-room attempt budget |
| `BspRoomPlacer` | `Generation.Algorithms` | Binary space partitioning, one leaf split at a time, integer split ratios |
| `IRoomConnector` / `RoomLink` | `Generation.Algorithms` | Topology decision: which rooms are linked, as identifier pairs |
| `MinimumSpanningTreeConnector` | `Generation.Algorithms` | Prim over room-centre distance; deterministic, consumes no randomness |
| `LoopConnector` | `Generation.Algorithms` | Decorator adding shortest non-adjacent links (loops), dead ends first |
| `CellularAutomataRoomPlacer` | `Generation.Algorithms` | Smoothing automaton; one room per open region |
| `RandomWalkRoomPlacer` | `Generation.Algorithms` | Rooms placed along a bounded random walk |
| `SequentialConnector` | `Generation.Algorithms` | Baseline connector: a path in identifier order; tests and fallback only |
| `RoomPlacementStage` | `Generation.Stages` | Settings → footprints; reports `layout.room-shortfall` |
| `DungeonAssemblyStage` | `Generation.Stages` | Footprints → `LogicalDungeon`; assigns ids and `Normal` roles, applies links |
| `RoleAssignmentStage` | `Generation.Stages` | Assigns start, exit, boss, treasure, shop, challenge from the graph |
| `ValidationStage` | `Generation.Stages` | Runs the validator set; never changes the dungeon |
| `GenerationResultStage` | `Generation.Stages` | Dungeon + diagnostics → `GenerationResult` |
| `IDungeonValidator` | `Generation.Validation` | Reports violations (bounds, spacing, connectivity, count, roles) |
| `IGenerationConstraint` | `Generation.Constraints` | Rejects an attempt so the generator retries with a derived seed |
| `IDungeonRasterizer` / `CorridorRasterizer` | `Generation.Rasterization` | Logical dungeon → `TileGrid`; deterministic, no randomness |
| `TileGrid` / `TileKind` | `Generation.Rasterization` | Derived tile view in dungeon coordinates |
| `DungeonRenderPlan` / `TilePlacement` / `RoomSpawn` | `Generation.Presentation` | Ordered, engine-agnostic description of what a host should place (ADR-0022) |
| `DungeonGenerationSettings` | `Unity.Runtime` | `ScriptableObject` mapping inspector values to library settings |
| `DungeonGeneratorBehaviour` | `Unity.Runtime` | Generates, rasterizes, and builds a plan; logs diagnostics |
| `DungeonTilemapPainter` | `Unity.Runtime` | Paints a plan onto a `Tilemap`, one asset per `TileKind` |
| `DungeonRoomSpawner` | `Unity.Runtime` | Instantiates a prefab per bound room role at the room centre |
| `DungeonPreviewWindow` | `Unity.Editor` | ASCII preview and JSON export; uses the same library code as runtime |
| `IDungeonSerializer` / `DungeonJsonSerializer` | `DungeonForge.Serialization` | Versioned JSON for settings, dungeons, and documents |
| `DungeonGenerator` | `Generation` | Ready-made pipelines: `CreateRandom` / `CreateBsp` / `CreateCellularAutomata` / `CreateRandomWalk` / `Create` |

The pipeline for a default run is three stages:

```text
settings ──▶ placement.<algorithm> ──▶ topology.assembly ──▶ roles.assignment ──▶ validation ──▶ result
                    │                        │                     │                 │
                 footprints              logical dungeon       roles            diagnostics
```

When constraints are configured, `DungeonGenerator` wraps that pipeline in an attempt loop:

```text
attempt 0 ──▶ pipeline ──▶ constraints pass? ──▶ result
                          │ no
attempt 1 (derived seed) ─┘ ... up to MaxAttempts
```

Swap the placer or connector and the rest of the pipeline is unchanged. M4 proved it: the default topology became a
spanning tree with loops, and no stage, setting, or test needed restructuring.

## Key invariants

| Invariant | Enforced by |
|---|---|
| No Unity types in libraries | assembly-reference test + source scan |
| Libraries target `netstandard2.1` | project files + `TargetFrameworkAttribute` test |
| No ambient randomness (`System.Random`, `Guid.NewGuid`, `UnityEngine.Random`) | source scan test |
| Layering (Core ← Generation ← Serialization) | assembly-reference test |
| Logical model is authoritative; grid derived | design (ADR-0001), rasterization tests from M6 |
| Determinism per seed | per-stage seed derivation (ADR-0007), pinned RNG/derivation reference vectors, pipeline determinism tests |
| ADRs follow the required template | `AdrDocumentationTests` |
| Unity asmdefs valid and correctly separated | `UnityPackageStructureTests` |
| Graph structure valid (unique ids, existing endpoints, no self/duplicate edges) | `DungeonGraph` construction |
| Collection enumeration order deterministic | identifier ordering in `DungeonGraph` |
| Model stays immutable once built | sealed records + read-only collections (`DungeonGraphTests`) |
| A result without a dungeon explains itself | `GenerationResult` constructor requires an error diagnostic |
| Success cannot be claimed with errors present | `GenerationResult.Succeeded` is derived, not supplied |
| Placed rooms never overlap and keep the configured spacing | placer contract + multi-seed invariant tests |
| Room count never exceeds the configured maximum | placer contract + multi-seed invariant tests |
| Room identifiers are dense and assigned in footprint order | `DungeonAssemblyStage` |
| Topology is deterministic without consuming randomness | `MinimumSpanningTreeConnector` design + order-independence test |
| Every room is reachable | spanning tree by construction; connectivity asserted per seed |
| A successful result is validated | `ValidationStage` is part of every generated pipeline |
| A successful result has exactly one start and one exit | `RoleAssignmentStage` + `validation.required-roles` |
| Constraints either hold or the result fails | retry loop in `DungeonGenerator`, `constraints.exhausted` |
| The grid never disagrees with the logical model | rasterization reads the dungeon and never writes to it |
| A saved dungeon reloads identically | round-trip tests over generated dungeons and `ulong` seeds |
| A render plan lists every non-void tile in row-major order | `DungeonRenderPlanTests` |
| The adapter holds no generation logic | adapter tests run against the library, not a copy of it (ADR-0022) |

## Deliberate simplifications

- No plugin framework, no dynamic discovery (ADR-0008).
- No general geometry kernel; rectangles and simple shapes only (ADR-0001).
- No asynchronous generation in the core (ADR-0002).
- No custom JSON parser/serializer (ADR-0006).
- Unity projects are not compiled by Unity in CI. Their sources are compiled and behaviourally tested against a stub of
  the Unity API (ADR-0023); Editor verification stays manual (ADR-0005, ADR-0009).
