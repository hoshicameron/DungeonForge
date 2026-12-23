# ADR-0016: Connectivity Strategy — Spanning Tree Plus Loops

| Field | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-23 |
| Decision scope | Generation algorithms (M4) |

## Context

`DUNGEONFORGE_SPEC.md` §6.2 requires three connectivity properties for 1.0: a spanning tree so every room is reachable,
additional connections that create loops, and enough branching that a dungeon is not a corridor with rooms.

M3 shipped `SequentialConnector` as a baseline: it links rooms in identifier order, guaranteeing connectivity and
nothing else. Corridors would cross each other, follow no spatial logic, and every dungeon would be a line.

## Problem

1. Which spanning-tree algorithm, and what is the edge weight?
2. How is determinism guaranteed when several trees are equally cheap?
3. How are loops added without turning the dungeon into a complete graph?
4. Should loops be a connector, a stage, or a setting?

## Alternatives considered

**Kruskal with a global edge sort.** Equivalent result, and simpler to explain. Rejected for two reasons: it materialises
`n²/2` edges up front, and its tie-breaking depends on the edge sort order, which is harder to state as a rule than
Prim's "nearest first, then lowest identifiers".

**Euclidean distance.** Rejected: corridors on a grid are rectilinear, so Manhattan distance is what the corridor
actually costs. Euclidean would prefer diagonal pairs that are expensive to route.

**Random weights to break ties.** Rejected: it makes the topology depend on the connector's random stream, so changing
anything upstream that consumes randomness changes the corridors too. Ties broken by identifiers are deterministic by
construction.

**Loops as a separate pipeline stage.** Rejected: a stage would need to receive and return `LogicalDungeon`, duplicating
what assembly already does. A decorator over `IRoomConnector` composes with any connector, keeps the stage count fixed,
and needs no new stage contract.

**Loops by random selection of pairs.** Rejected: random extra edges can be absurdly long, cutting across the dungeon.
Choosing the shortest non-adjacent pairs produces loops where they help — between neighbouring rooms — and a length cap
keeps the corridor budget sane.

**Guaranteeing loops by construction.** Rejected: a dungeon with three rooms in a line has no room for a loop that is
shorter than the dungeon. Loops are best-effort, and the connector documents that.

## Decision

**Prim's algorithm, Manhattan distance between room centres, no randomness.** The tree starts at the lowest room
identifier and repeatedly adds the nearest room outside the tree. Ties resolve by distance, then by lower endpoint
identifier, then by higher. Because the algorithm consumes no random values, the topology is a pure function of room
positions and identifiers, and it cannot perturb another stage's stream.

**Loops are a decorator.** `LoopConnector` wraps any `IRoomConnector`: it keeps the inner links, then adds extra links
until `innerCount × ExtraLinkPercent / 100` (at least one when the percentage is positive) have been added. Dead ends are
served first — each degree-one room is linked to its nearest non-adjacent room — then the shortest remaining pairs are
used. Extra links longer than `MaximumExtraLinkLength` (24 cells by default) are skipped.

**The default generator uses `LoopConnector(new MinimumSpanningTreeConnector())`.** Reachability first, then
navigability. `SequentialConnector` remains available for tests and as a fallback, and its documentation says plainly
that it is not for real use.

**Branching is a property of the tree, not a knob.** A spanning tree over spatially scattered rooms branches on its own;
the tests assert that a dungeon of nine or more rooms has at least one room of degree three, which is what "branching"
means in practice.

## Consequences

**Positive**

- Topology is deterministic without touching a random stream, so reordering stages cannot change corridors.
- Loops reduce dead ends, which is measurable and asserted.
- The decorator composes: a future corridor-length-aware connector works with the same loop logic.

**Negative**

- The tree is built on centre distance, ignoring walls and existing corridors, so some links will cross rooms. Corridor
  routing (M6) has to handle that, and a crossing is a visible artefact.
- Loops are best-effort: in a sparse dungeon there may be none.
- `O(n²)` Prim is fine for tens of rooms and would need a heap for thousands.

## Known limitations

- No corridor-length minimisation that accounts for obstacles; only straight-line distance.
- No guarantee that the graph is two-connected (no single corridor is critical). Adding that would need a bridge-finding
  pass.
- Dead ends are reduced, not eliminated: a designer may want more of them, and there is no setting for that yet.

## Status

Accepted. Implemented in M4 (`Generation/Algorithms/MinimumSpanningTreeConnector.cs`,
`Generation/Algorithms/LoopConnector.cs`), and used as the default by `DungeonGenerator`.
