# ADR-0012: Domain Model Shape

| Field | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-23 |
| Decision scope | Core domain model (M1) |

## Context

M1 introduces the types every later stage consumes: spatial primitives, rooms, connections, the graph, and the
logical dungeon aggregate. Their shape determines what the pipeline can express, how determinism is preserved, and
how much friction a Unity consumer meets.

`DUNGEONFORGE_SPEC.md` fixes several constraints up front: the logical model is authoritative (§4), rooms are
described by spatial boundaries (§4.1), role identity must be open for extension (§7.2), constraints and validation
are separate from the model (§8), and unnecessary abstraction is prohibited (§10).

## Problem

The model must answer five questions without over-building:

1. Are entities mutable, so stages can patch them in place, or immutable, so stage outputs stay independent?
2. How is room role identity represented so custom roles need no library change?
3. How much geometry does the logical model carry?
4. What does the model enforce on construction, and what is left to validation?
5. Should connection kinds (door, secret passage) exist before anything consumes them?

## Alternatives considered

**Mutable entities with property setters.** Familiar for Unity developers and cheap for in-place role assignment.
Rejected: a stage that mutates a shared dungeon makes earlier stage outputs change retroactively, which breaks
determinism testing, result comparison, and caching. It also invites hidden coupling between stages.

**Enumerated `RoomRole`.** Simplest to serialize and switch on. Rejected: it fails §7.2 — adding a role would require
modifying and republishing the library, which is exactly the extension friction the specification forbids.

**Class-based open role with a registry.** A role registry keyed by string, with lookup and discovery. Rejected as
premature: nothing needs discovery, and a registry reintroduces global state. A value type wrapping the key gives the
same extensibility with no infrastructure.

**General geometry (polygons, arbitrary shapes).** Rejected by §4.3 and ADR-0001: rectangles satisfy current
requirements, and a geometry kernel would dominate the codebase before a single algorithm exists.

**Rich connection model with kinds, widths, and corridor waypoints now.** Rejected as speculative: no consumer exists
until corridor generation (M4) and rasterization (M6). Adding fields later is cheap because serialization (M6) has not
been implemented yet.

## Decision

**Entities are immutable.** `Room` and `Connection` are sealed records with read-only state; `Room.WithRole` returns a
new instance. A stage that changes roles produces a new `LogicalDungeon` rather than patching the input.

**Role identity is an open string key.** `RoomRole` is a readonly struct wrapping a non-empty, whitespace-trimmed key,
with the seven roles required by 1.0 exposed as static properties (`Normal`, `Start`, `Exit`, `Treasure`, `Boss`,
`Shop`, `Challenge`). `RoomRole.Create` accepts any other key. Comparison is ordinal and case-sensitive, so `Boss` and
`boss` are distinct roles.

**Geometry is rectangular and half-open.** `GridRect` is `X`, `Y`, `Width`, `Height` with exclusive `Right`/`Bottom`.
Half-open bounds make edge-adjacent rooms non-overlapping and make tile counts equal to `Area`. Negative coordinates are
legal; the dungeon origin is defined by `LogicalDungeon.Bounds`.

**Identifiers are strongly typed.** `RoomId` and `ConnectionId` are distinct value types over `int`, so a connection
cannot accidentally be given a room identifier. The builder assigns them in insertion order.

**Connections are undirected edges with canonical endpoint order.** `From` always holds the lower `RoomId`, so the same
edge discovered in either direction compares and serializes identically. A connection carries no geometry.

**The model enforces structure, not quality.** Construction rejects duplicate identifiers, dangling endpoints,
self-connections, and duplicate edges. It permits overlapping rooms, rooms outside the dungeon bounds, and disconnected
graphs — those are reported by validation (§8), which must be able to describe a bad dungeon rather than be unable to
construct one.

**Enumeration order is deterministic.** Rooms and connections are ordered by identifier, neighbours by room identifier,
and connected components by their lowest room identifier, regardless of the order the caller supplied.

**A builder provides incremental construction.** `LogicalDungeonBuilder` assigns identifiers in insertion order and
`Build` returns an immutable snapshot, so later builder calls cannot alter an already-produced dungeon.

## Consequences

### Positive

- Stage outputs are values: comparing two generations is a structural comparison, and caching or re-running a stage is
  safe.
- Custom roles work without touching the library, satisfying §7.2 with no registry, no reflection, and no global state.
- Half-open rectangles remove an entire class of off-by-one bugs at the rasterization boundary.
- Validation can express real failures because the model does not refuse to represent invalid layouts.
- Deterministic ordering means multi-seed tests and regression baselines can assert on sequences, not just sets.

### Negative

- Role reassignment copies rooms; for a few hundred rooms this is irrelevant, and it keeps stages honest.
- `RoomRole` is not a closed set, so a consumer cannot exhaustively `switch` over roles. Consumers that need the
  well-known roles must compare against the static properties.
- `GridRect` is a value type whose `default` is empty; code must not assume an uninitialized rectangle is valid.

## Known limitations

- No corridor or door geometry: a connection states adjacency only. Width, shape, and door placement arrive with
  corridor generation and rasterization.
- No connection kinds (door, secret passage, locked). Deferred until a consumer exists.
- No room tags, names, or metadata beyond the role. Add when a generator or validator needs them.
- `GridRect` covers axis-aligned rectangles only; rotated or irregular rooms would require a new spatial type.
- Reachability is breadth-first over the undirected graph. Path length, path shape, and weighted routing are not
  modelled; M5 constraints that need path length will add a path query.
- Serialization of these types is not implemented; ADR-0006 schedules it for M6.

## Status

Accepted. Implements `DUNGEONFORGE_SPEC.md` §4, §7, §10 and ADR-0001. Generation output does not exist yet, so no
generator version is affected.
