# ADR-0015: Dungeon Assembly and the Connector Contract

| Field | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-23 |
| Decision scope | Generation algorithms (M3) |

## Context

M3 has to turn footprints into a `LogicalDungeon`: rooms with identifiers, a graph, and connections. It also has to
provide "basic connectivity" before the spanning-tree work of M4 exists.

Two questions follow: who owns identifiers, and what does a connector decide?

## Problem

1. Who assigns room identifiers, and in what order?
2. What role do rooms get before role assignment exists?
3. What is a connector's input and output, so M4 can replace the M3 baseline without touching the pipeline?
4. Should the assembly stage decide whether the dungeon is good?

## Alternatives considered

**Connectors receive footprints and return index pairs.** Rejected: a connector that needs "nearest neighbour" or
"smallest room first" needs positions and identifiers, and index arithmetic is exactly the kind of implicit contract
that breaks when a stage is inserted earlier.

**Connectors return `Connection` objects with identifiers.** Rejected: `ConnectionId` assignment belongs to the
`LogicalDungeonBuilder`, which owns identity. A connector inventing identifiers would collide with rooms added later.

**Assembly stage performs validation.** Rejected by §8: validation is a separate concept with its own stage, its own
diagnostics, and its own tests. Assembly builds; validation judges.

**Rooms start with no role and get one later.** Rejected: `Room` requires a role, and "no role" is a distinct third
state every consumer would have to handle. `RoomRole.Normal` is the honest default: a room that has no semantic role.

**Sequential connectivity deferred until MST exists (M4).** Rejected: M3's acceptance criteria include basic
connectivity, and a geometry-free connector is genuinely useful for testing placement in isolation.

## Decision

**Identifiers are assigned in footprint order.** `DungeonAssemblyStage` creates `RoomId(0..n-1)` in the order the placer
returned footprints. Both placers return a deterministic order (random placement: insertion order; BSP: sorted by
position), so identifiers are stable for a seed. Identifiers are dense and start at zero, which makes debugging and
serialization straightforward.

**Rooms start as `RoomRole.Normal`.** Role assignment is a separate stage with its own policy; assembly only guarantees
that every room has a role.

**Connectors produce `RoomLink` pairs.** `IRoomConnector.Connect(IReadOnlyList<Room>, IRandomSource)` returns
`IReadOnlyList<RoomLink>`, where `RoomLink` is an unordered pair of `RoomId`. The contract: distinct existing rooms, no
duplicate link in either direction, deterministic output, and no silent dropping of rooms. Assembly converts each link
into a `Connection`, letting the builder canonicalize endpoint order.

**`SequentialConnector` is the M3 baseline.** It links rooms in identifier order, producing a path with `n - 1` links.
It ignores geometry, so its corridors may cross the dungeon; it exists to make placement testable end to end and to
serve as a fallback. ADR-0016 (M4) introduces the spanning-tree connector that becomes the default for real use.

**Under-connectivity is reported, not repaired.** If a connector leaves more than one connected component, assembly
reports `topology.under-connected` as an error. Repairing topology silently would hide an algorithm bug behind a
plausible-looking dungeon.

## Consequences

**Positive**

- M4 can replace the connector without changing stages, settings, or tests.
- Identifier order is a documented, deterministic property, so serialized output is stable.
- Connector bugs surface as structured errors rather than as dungeons with unreachable rooms.

**Negative**

- Dense zero-based identifiers mean identifiers are not stable across configuration changes — only across seeds for the
  same configuration. Stable cross-configuration identity would need persistent identifiers, which nothing requires yet.
- The sequential baseline produces spatially poor dungeons; using it in a real game is a mistake the documentation must
  call out.

## Known limitations

- No connector yet considers corridor length or wall sharing, so "connected" says nothing about traversal quality.
- Room identifiers change when the room count or placer changes, so external references must be by position or role.
- Under-connectivity is detected but no repair strategy exists (M4 adds redundancy; repair remains out of scope).

## Status

Accepted. Implemented in M3 (`Generation/Stages/DungeonAssemblyStage.cs`, `Generation/Algorithms/IRoomConnector.cs`).
