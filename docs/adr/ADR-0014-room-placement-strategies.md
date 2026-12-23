# ADR-0014: Room Placement Strategies

| Field | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-23 |
| Decision scope | Generation algorithms (M3) |

## Context

`DUNGEONFORGE_SPEC.md` §6 requires two placement approaches for 1.0: random placement and binary space partitioning
(BSP). Both must be deterministic, both must respect room size, count, and spacing configuration, and neither may
produce overlapping rooms.

Placement is also where a layout most often fails: a designer asks for ten rooms in a space that holds four. That case
has to be reportable, not thrown.

## Problem

1. What does a placer return — footprints, rooms, or a full dungeon?
2. How are the two algorithms kept comparable and testable without a pipeline?
3. How does BSP keep an exact room count when recursion naturally overshoots it?
4. What does a placer do when the space cannot satisfy the request?

## Alternatives considered

**Placers return `Room` instances.** Rejected: identifiers and roles would be invented by whichever algorithm ran first,
so "which room is the boss room" would depend on the placement algorithm. Roles must be assigned by a separate stage
(§7.2), and identifiers are the assembly stage's business.

**Placers take `GenerationSettings`.** Rejected: it couples algorithms to the pipeline's configuration type, so an
algorithm cannot be unit-tested or reused without a full run configuration. A small `PlacementRequest` states exactly
what the algorithm needs.

**A single placer with a strategy enum.** Rejected by §10: an enum parameter forces every algorithm into one shape and
makes adding one a library change. Two implementations of a narrow interface is simpler.

**BSP with floating-point split ratios.** Rejected: floating-point arithmetic is deterministic per runtime but invites
platform differences once values are rounded, and the layout would then differ between Unity's Mono, IL2CPP, and .NET.
Integer percentages keep the partition bit-identical everywhere (ADR-0007).

**Throwing when the space is too small.** Rejected: a tight space is a configuration problem with a known, reportable
outcome. The placer returns what fits and the stage reports the shortfall as a diagnostic (ADR-0013).

**Random placement with a spatial hash for collision checks.** Rejected as premature: room counts in 1.0 are in the tens,
so `O(rooms)` scanning per candidate is not a measurable cost (§10).

## Decision

**Placers produce footprints only.** `IRoomPlacer.Place(PlacementRequest, IRandomSource)` returns
`IReadOnlyList<GridRect>` in a deterministic order. The contract — inside bounds, no overlap, minimum spacing, sizes in
range, never more than the maximum, possibly fewer than the minimum — is documented on the interface and enforced by
tests for both implementations.

**`PlacementRequest` is the algorithm-facing configuration.** Bounds, room count range, width and height ranges, and
minimum spacing. `PlacementRequest.FromSettings` converts a run configuration, so the pipeline needs no special case.

**Random placement is rejection sampling.** Sample a size, sample a position, keep the candidate if it does not come
within `MinimumRoomSpacing` of an existing room. Attempts are budgeted (`AttemptsPerRoom`, default 96) so a crowded space
terminates quickly instead of spinning. This is the baseline: irregular and organic, and it degrades to fewer rooms.

**BSP splits one leaf at a time.** The partition keeps a stack of splittable leaves, pops one, splits it, and pushes the
children back, stopping when the target leaf count is reached. A recursive descent cannot do this: it only learns the
target was reached after it has already emitted sibling leaves, which overshoots the requested count. Splitting one leaf
at a time makes the count exact. Splits are axis-aligned, prefer the longer axis, and place the cut at an integer
percentage of the leaf extent (35–65% by default).

**Rooms are inset by half the required spacing.** Each room is placed inside its leaf with a margin of
`ceil(spacing / 2)`, so neighbouring leaves always leave the requested gap. When the margin leaves no room, it is
dropped before the leaf is abandoned.

**Shortfall is a diagnostic, not an exception.** `RoomPlacementStage` compares the produced count with the configured
minimum and reports `layout.room-shortfall` as an error. The dungeon is still built so callers can inspect what was
produced.

## Consequences

**Positive**

- Both algorithms are testable with a seed and a request, no pipeline required.
- Placement cannot smuggle in role or identity decisions.
- BSP honours the room count exactly, so configuration means what it says. `BspPlacementSettings.MaxDepth` is a
  minimum recursion depth, not a ceiling: the placer raises it when the requested count needs more than `2^depth`
  leaves (AUD-008). The space available still bounds the result.
- Integer arithmetic keeps layouts identical across .NET, Mono, and IL2CPP.

**Negative**

- Two implementations of a narrow interface, and the caller must choose between them.
- Random placement can still return fewer rooms than requested; the failure is reported, not prevented.
- BSP layouts look regular — a known aesthetic limit, not a defect, and cellular automata (M4) is the irregular
  alternative.

## Known limitations

- Only rectangular rooms; no L-shaped or circular rooms (ADR-0001).
- BSP does not guarantee that leaves are balanced, so room sizes vary with the split order.
- Random placement has no spatial index; cost grows quadratically with room count.
- Neither placer reserves space for corridors, so rasterization (M6) must route around rooms.

## Status

Accepted. Implemented in M3 (`Generation/Algorithms`, `Generation/Stages/RoomPlacementStage.cs`).
