# ADR-0017: Cave-Style Layouts — Cellular Automata and Random Walk

| Field | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-23 |
| Decision scope | Generation algorithms (M4) |

## Context

`DUNGEONFORGE_SPEC.md` §6.3 and §6.4 require cellular automata and random walk for 1.0. Both are traditionally
*tile-map* algorithms: they operate on a grid of cells, not on a list of rooms.

DungeonForge's authoritative model is room-based (§4, ADR-0001). Rooms are rectangles with identifiers and roles; a tile
grid is derived later during rasterization (M6). So the specification's two grid algorithms need a defined relationship
to a room-based model — otherwise implementing them means either changing the model or shipping two unrelated systems.

## Problem

1. Do cellular automata and random walk produce rooms, cells, or a third thing?
2. How do grid-shaped algorithms honour the room contract (bounds, size ranges, spacing, count)?
3. Is it acceptable to approximate a cave by rectangles?

## Alternatives considered

**Introduce the tile grid in M4 and let these algorithms produce grids.** Rejected: it pulls rasterization forward,
creates a second authoritative output, and would make the pipeline produce two structures that can disagree — exactly
what ADR-0001 rules out. Serialization (§12) would then have to define both.

**Reject cellular automata and random walk as out of scope.** Rejected: they are named in the 1.0 scope.

**Keep the automaton's cell mask as an extra output of the placement stage.** Rejected for now: nothing consumes it until
rasterization, and a mask that only tests look at is a liability. When M6 rasterizes, the mask can be regenerated from
the same seed because the automaton is deterministic.

**Let these algorithms ignore the spacing rule, because caves are contiguous.** Rejected: a contract with exceptions is
not a contract, and every consumer would need to know which placer it is talking to. Spacing is honoured by treating each
open region as one room.

**Use recursion for flood fill.** Rejected: a 200×200 dungeon is 40 000 cells and recursion depth can reach the cell
count. An explicit stack is the same algorithm without the stack-overflow risk.

## Decision

**Both algorithms implement `IRoomPlacer` and return rectangles.** They are layout *strategies* that decide where rooms
go; the pipeline downstream is unchanged, and they are tested against the same contract as the other placers.

**Cellular automata: one room per open region.** The automaton runs on a mask of the dungeon bounds, starting from
`FillPercent` noise and smoothing for `Iterations` passes with the rule "more than four open neighbours → floor, fewer →
wall, exactly four → unchanged". Cells outside the bounds count as floor so regions stay attached to the edges. Regions
below `MinimumRegionArea` are discarded. Each surviving region becomes one room: the largest rectangle that fits inside
the region's bounding box and inside the configured size limits, centred on the region. Regions are processed largest
first, and a room that would violate spacing is skipped.

**Random walk: rooms along a path.** A walker starts at a random cell, steps to a random neighbour (reflecting at the
bounds), and every `StepsPerRoom` steps attempts to place a room centred on its position. This produces a connected,
meandering arrangement — the useful middle ground between scattered random placement and a partition.

**Both are best-effort and report shortfall through the stage.** A crowded space, a step budget that runs out, or an
automaton that produces only small regions all end in fewer rooms than the minimum, which `RoomPlacementStage` reports
as `layout.room-shortfall`.

**The approximation is documented, not hidden.** A cave rendered as a rectangle loses its shape. The automaton's value in
this model is spatial distribution — where open space is plausible — and that is what the documentation claims, nothing
more.

## Consequences

**Positive**

- Two required algorithms exist without a second authoritative output.
- They are interchangeable with the other placers, so composition, diagnostics, and tests are shared.
- Determinism holds: the automaton's iteration order and flood fill are fixed, and the walker consumes only its own
  stream.

**Negative**

- Cave shape is approximated by rectangles, so the output does not look like a cave until rasterization adds detail.
- The automaton can produce fewer rooms than requested; configuration cannot force a minimum.
- One room per region means large open areas become one big room rather than a hall with pillars.

## Known limitations

- The cell mask is not preserved; rasterization will regenerate it.
- No connectivity guarantee *within* a region — a region is a rectangle, so this does not arise yet, but it will once
  regions are rasterized as shapes.
- Cellular automata cost is `O(width × height × iterations)` per run, which is the largest per-seed cost in the library
  for big bounds.
- Random walk can stall in a corner; the step budget bounds the waste but does not prevent it.

## Status

Accepted. Implemented in M4 (`Generation/Algorithms/CellularAutomataRoomPlacer.cs`,
`Generation/Algorithms/RandomWalkRoomPlacer.cs`), available through `DungeonGenerator.CreateCellularAutomata` and
`CreateRandomWalk`.
