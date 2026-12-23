# ADR-0020: Rasterization Is a Derived Artifact, Not a Pipeline Stage

| Field | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-23 |
| Decision scope | Rasterization (M6) |

## Context

`DUNGEONFORGE_SPEC.md` §4.2 defines a hybrid spatial model: the logical dungeon is authoritative, and a rasterization
stage derives a tile grid for engines. §5.1 lists spatial rasterization as step 9 of the pipeline, and §15.2 requires
that rasterized output be consistent with the logical model.

The logical model is room-based: rectangles, connections, roles. The grid is what a Tilemap, a collision mesh, or a
navigation bake actually consumes.

## Problem

1. Is rasterization a pipeline stage, a service, or a standalone function?
2. Where does the tile grid live, and who may mutate it?
3. How much presentation policy belongs in the library?
4. What happens when a corridor crosses a room it is not connected to?

## Alternatives considered

**A pipeline stage producing `TileGrid`.** Rejected: the pipeline's result type is a validated logical dungeon, and
rasterizing inside it would make the grid part of every generation result whether the caller wants it or not. It would
also force rasterization settings into `GenerationSettings`, mixing "what to generate" with "how to draw it", and it would
rasterize before a caller can adjust a dungeon that came from a file.

**Rasterization in Core.** Rejected: Core is the domain model, and tiles are a presentation concern. A caller that only
needs the graph should not link tile code.

**A separate `DungeonForge.Rasterization` assembly.** Rejected for now: the spec's layering (§14.1) names five projects,
rasterization needs nothing beyond Core, and a second small assembly adds packaging work for Unity users without a
dependency win. It lives in `DungeonForge.Generation.Rasterization` and can be split out later without a breaking change,
because callers only touch the interface and the grid.

**Mutable public grid with free-form editing.** Rejected: the grid is derived, so an edited grid is a second authority.
`TileGrid` exposes `Set` for rasterizers and documents that it is not meant for post-hoc edits.

**Randomised corridor routing.** Rejected: rasterization must be reproducible from the logical model and configuration
alone (§4.2). A random choice would make the same dungeon rasterize differently between runs.

## Decision

**Rasterization is a standalone, deterministic operation behind `IDungeonRasterizer`.** `DungeonGenerator` does not call
it; the caller decides when to pay for it, which keeps generation results pure and lets a saved dungeon be re-rasterized
with different presentation settings.

**The grid covers exactly the dungeon bounds.** No padding, no offsets: tile `(x, y)` is the same cell a room footprint
refers to. Padding would make room-to-tile mapping require arithmetic and invites off-by-one bugs.

**`CorridorRasterizer` uses the plainest algorithm that satisfies the spec**: fill rooms, carve L-shaped corridors between
room centres (horizontal then vertical), mark corridor cells that touch a room as doors, then wall every void cell within
the configured thickness of floor using an 8-connected neighbourhood so diagonal gaps close.

**Corridors never overwrite room interiors.** A corridor that crosses a third room stops at its wall and resumes on the
far side. This is what keeps "rasterized output consistent with the logical model": a room's tiles are its footprint,
whatever the topology says.

**Presentation settings are explicit and few**: wall thickness, corridor width, whether to carve corridors, whether to add
doors. Anything more (tilesets, decorations, lighting) belongs to the host, which has the assets.

## Consequences

**Positive**

- The grid cannot disagree with the model: it is produced from it, never edited into it.
- Determinism is trivial to test — same dungeon, same ASCII grid — and is asserted in unit and integration tests.
- A host can rasterize at load time with settings that suit its art, without regenerating the dungeon.

**Negative**

- Corridors are straight L-shapes, so they can look mechanical and can cross each other awkwardly. Routing around
  obstacles is a future feature, not an oversight.
- Rooms touching the dungeon bounds have no wall on that side, because there is no cell outside the grid.
- Corridor width is applied as `2 * (width / 2) + 1` cells, so an even width behaves like the odd width *above* it:
  widths 2 and 3 both carve three cells. The v1.0.0 documentation said the opposite, which the audit caught (AUD-013).
- The grid duplicates the dungeon's extent in memory; a 200×200 dungeon costs 40 000 enum-sized cells.

## Known limitations

- No door orientation or per-connection door placement; a door is "a corridor cell touching a room".
- No cave shapes: cellular automata rooms rasterize as rectangles (ADR-0017).
- No multi-level dungeons, and therefore no stairs.
- Wall thickness above one cell thickens the ring but does not merge adjacent rooms' walls into clean corridors.

## Status

Accepted. Implemented in M6 (`Generation/Rasterization/`), tested in `DungeonForge.Generation.Tests.Rasterization` and
in `DungeonForge.Integration.Tests.RasterizationAndSerializationTests`.
