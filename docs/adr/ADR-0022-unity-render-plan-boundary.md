# ADR-0022: Unity Consumes a Render Plan, Not the Generator

| Field | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-23 |
| Decision scope | Boundary between the libraries and the Unity integration layer |

## Context

M7 adds the Unity integration layer. The library already produces a `LogicalDungeon` and, through
`CorridorRasterizer`, a `TileGrid`. Something still has to decide what a host should instantiate: which cells get which
tile, in what order, and which rooms deserve a marker prefab.

That decision could live in the adapter (a `MonoBehaviour` that loops over the grid) or in the engine-independent
library. The development environment has no Unity Editor (ADR-0005), so code placed in the adapter can be compiled and
reviewed but not run in its real host.

## Problem

Where does the "what to draw" logic belong, given that it cannot be executed in CI if it lives in the adapter?

## Alternatives considered

1. **Adapter does everything.** `DungeonGeneratorBehaviour` generates, rasterizes, and iterates the grid itself.
   Simple to write, but every rule — skip `Void`, fall back from door to floor, order tiles deterministically, pick the
   start room — becomes untestable code that only a human with an Editor can check.
2. **Engine-agnostic render plan in the library, adapter places what it says (chosen).** A new type,
   `DungeonRenderPlan`, enumerates `TilePlacement` and `RoomSpawn` values from a dungeon and its grid. The adapter is
   then a loop over that list.
3. **Emit Unity prefabs directly from the generator.** Rejected: it would put engine types in the library and break
   ADR-0003.

## Decision

The library owns the decision, and the adapter owns only the mapping to engine APIs.

- `DungeonRenderPlan` (in `DungeonForge.Generation.Presentation`) is built from a `LogicalDungeon` and the `TileGrid`
  rasterized from it. It exposes:
  - `Tiles`: every non-`Void` cell as a `TilePlacement`, ordered row by row, top row first, left to right.
  - `Rooms`: every room as a `RoomSpawn`, ordered by identifier, with bounds and role.
  - `Start` / `Exit`: the rooms carrying those roles, or `null` when the dungeon has none.
- `Create` rejects a grid whose bounds differ from the dungeon's: a plan built from mismatched inputs would be silently
  wrong, which is worse than an exception.
- The adapter (`DungeonForge.Unity.Runtime`) contains no generation, rasterization, or ordering logic. Its components
  read inspector values, call the library, and place results.

The plan is an immutable value with a fixed order, so an adapter that iterates it is deterministic without trying to be.

## Advantages

- Every rule that affects what a player sees is testable without Unity: ordering, `Void` exclusion, door fallback, role
  lookup. The tests run in CI.
- Adapters for other engines reuse the same plan; the seam is not Unity-shaped.
- The adapter surface stays small enough to review by inspection, which matters because it cannot be executed here.

## Disadvantages

- One more type and one more call (`DungeonRenderPlan.Create`) for consumers who only want the grid.
- A plan copies tile coordinates into a flat list; for very large grids that is an allocation the `TileGrid` alone would
  not need. Accepted: it is one array per generation, not per frame, and it keeps the adapter allocation-free.
- Consumers who need a different ordering or filtering must write their own loop over `TileGrid`, which is public.

## Consequences

- `DungeonForge.Generation` gains a `Presentation` namespace. It stays dependency-free and `netstandard2.1`.
- The adapter's contract is: place each tile, spawn each room. Any extra behaviour (autotiling, decoration, lighting)
  belongs in project code, not in DungeonForge.
- No generator version change: the plan is derived data and generation output is unchanged.

## Known limitations

- The plan flattens the grid into a list; consumers that need random access should read `TileGrid` instead.
- `Start` and `Exit` are found by role, so a dungeon whose roles were assigned by a custom stage with different
  semantics reports `null` rather than guessing. That is deliberate but surprising if the stage is misconfigured.
- The plan carries no corridor or connection information: a host that wants to light corridors or place doors
  semantically must read the `LogicalDungeon`.

## Status

Accepted. Implemented in M7.
