# ADR-0001: Hybrid Spatial Model

| Field | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-23 |
| Decision scope | Core domain model |
| Supersedes | — |

## Context

Dungeon generation can be expressed either as grid manipulation (cellular automata, random walk, tile maps) or as
graph/geometry manipulation (rooms, edges, corridors). Each representation is convenient for different algorithms
and different consumers.

Unity developers ultimately need tile-aligned data (Tilemaps, grid collision, navigation). Graph-based algorithms
need to move, merge, and reason about whole rooms without allocating tile buffers.

## Problem

Choosing a single representation forces a trade-off that damages one side:

- A grid-only core couples generation to a fixed resolution and makes room-level semantics (roles, required rooms,
  path length) awkward, and it ties the model to tile size.
- A geometry-only core cannot feed Tilemaps or grid collision without an ad-hoc conversion that is neither tested nor
  reproducible.

The core must also stay engine-independent, so the representation cannot depend on Unity's `Grid`/`Tilemap` types.

## Alternatives considered

1. **Grid-only model.** Simplest to implement, directly usable by Unity. Rejected: room-level semantics and
   resolution-independent layouts become second-class, and organic algorithms would dictate the whole architecture.
2. **Geometry-only model.** Clean and resolution independent, but leaves every consumer to reinvent rasterization,
   producing inconsistent, untested conversions.
3. **Hybrid model (chosen).** A logical model is authoritative; a rasterization stage derives a grid.
4. **Dual authoritative models** kept in sync by generation stages. Rejected: two sources of truth invite drift and
   double the invariant surface.

## Decision

The logical model is the single authority. It describes rooms as boundaries/dimensions/positions, room relationships,
connections, topology, semantic roles, and spatial constraints.

A dedicated rasterization stage converts the logical dungeon into a tile-indexed grid. The grid is a **derived
artifact**: generation never mutates it as the primary state, and it must be reproducible from the logical model plus
configuration alone.

No general-purpose geometry kernel (polygons, CSG, mesh boolean operations) is introduced; rectangles and simple
shapes satisfy current requirements.

## Consequences

### Positive

- Room-level and graph-level algorithms operate on a resolution-independent model.
- Grid consumers (Unity Tilemaps, collision, navigation) receive a derived, testable artifact.
- Organic and structured algorithms can coexist in one pipeline.
- The logical model is serializable without Unity types.

### Negative

- Two representations must be kept conceptually consistent, which requires explicit validation of the mapping.
- Rasterization needs its own tests (consistency between logical rooms and emitted tiles).

## Known limitations

- Only the spatial primitives actually required are supported; irregular or curved rooms are out of scope for 1.0.
- Rasterization is one-way (logical to grid). There is no supported grid-to-logical import in 1.0.

## Status

Accepted.
