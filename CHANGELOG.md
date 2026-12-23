# Changelog

All notable changes to DungeonForge are documented here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project adheres to
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- Rasterization (M6): `TileKind`, `TileGrid` (dungeon-coordinate tiles, `ToAscii`), `RasterizationSettings`,
  `IDungeonRasterizer`, and `CorridorRasterizer` (rooms, L-shaped corridors, doors, 8-connected walls); corridors never
  overwrite room interiors.
- Versioned JSON serialization (M6): `IDungeonSerializer`, `DungeonJsonSerializer` (System.Text.Json `Utf8JsonWriter` /
  `JsonDocument`, no reflection), `DungeonDocument`, `DungeonFormat`, `DungeonSerializationException`; separate
  `dungeonforge.settings`, `dungeonforge.dungeon`, and `dungeonforge.document` formats with an explicit version-rejection
  policy and `ulong` seeds written as strings.
- 19 rasterization tests, 19 serialization tests including a pinned JSON shape, and 5 integration tests covering
  grid connectivity per seed and JSON round trips.
- `System.Text.Json` 8.0.5 added to `DungeonForge.Serialization` only; Core and Generation remain dependency-free.
- ADR-0020 (rasterization) and ADR-0021 (serialization, including the Unity dependency assessment).

- Constraints and validation (M5): `IDungeonValidator` with bounds, spacing, connectivity, room-count, required-role, and
  role-uniqueness validators plus a composite and a documented default set; `ValidationStage` in every generated
  pipeline; `IGenerationConstraint` with `RequiredRolesConstraint` and `LoopConstraint`; deterministic constraint retries
  in `DungeonGenerator` with `constraints.retried` and `constraints.exhausted` diagnostics.
- Role assignment (`RoleAssignmentStage`): start at the lowest identifier, exit farthest from it in graph hops, boss
  farthest from the exit, treasure on dead ends, shop and challenge from the stage stream; `RoleAssignmentSettings`.
- `GenerationSettings.WithSeed` so a retry is a new configuration rather than a mutated one.
- 34 new tests across validators, constraints, role assignment, and the retry loop; integration invariants now assert
  exactly one start and one exit per successful dungeon and that successful runs report no diagnostics.
- ADR-0018 (constraints vs validation) and ADR-0019 (role assignment); fingerprints re-pinned for role assignment.

- Advanced algorithms (M4): `MinimumSpanningTreeConnector` (Prim, Manhattan distance, identifier tie-breaks, no random
  consumption) and `LoopConnector` (decorator that adds shortest non-adjacent links, dead ends first, capped length);
  `CellularAutomataRoomPlacer` (smoothing automaton, one room per open region) and `RandomWalkRoomPlacer` (rooms along a
  bounded walk); `DungeonGenerator.CreateCellularAutomata`, `CreateRandomWalk`, and `DefaultConnector`.
- The default generator topology is now a spanning tree with loops; `SequentialConnector` remains as a documented
  baseline.
- 34 algorithm tests including a Kruskal cross-check for the spanning tree, loop-count and dead-end assertions, and the
  shared placement contract applied to all four placers; multi-seed integration coverage extended to every placer.
- ADR-0016 (connectivity strategy) and ADR-0017 (cave-style layouts).
- Dungeon fingerprints re-pinned for the new default topology (pre-release, so no generator version bump).

- Initial generation algorithms (M3): `IRoomPlacer` with `RandomRoomPlacer` (rejection sampling, attempt budget) and
  `BspRoomPlacer` (leaf-at-a-time partitioning with integer split ratios); `IRoomConnector` with `RoomLink` and
  `SequentialConnector`; `PlacementRequest`; `RoomPlacementStage`, `DungeonAssemblyStage`, `GenerationResultStage`;
  `DungeonGenerator` facade with `CreateRandom` / `CreateBsp`.
- Shortfall and under-connectivity are reported as structured diagnostics (`layout.room-shortfall`,
  `topology.under-connected`) instead of throwing.
- 32 algorithm, stage, and end-to-end tests, plus multi-seed invariant tests over 30 seeds per algorithm and pinned
  dungeon fingerprints for cross-process determinism.
- ADR-0014 (room placement strategies) and ADR-0015 (assembly and connector contract).
- README quick start showing the whole path from settings to rooms.

- Generation infrastructure (M2): `IRandomSource` and the PCG32 (`XSH-RR`) implementation, pinned by reference
  vectors produced by an independent implementation; `SeedDerivation.Derive(seed, stageId)` for per-stage streams
  (FNV-1a + splitmix64 finalizer, deliberately not `string.GetHashCode`); `IntRange`, `GenerationSettings`,
  `GeneratorVersion`; `IPipelineStage<TInput, TOutput>`, `StageContext`, `GenerationPipeline` and its typed builder;
  `GenerationResult` with derived `Succeeded`.
- Structured diagnostics in `DungeonForge.Core.Diagnostics`: `Diagnostic` (identifier, severity, subject, message),
  `DiagnosticSeverity`, and the per-run `DiagnosticBag` with insertion-order reporting and snapshot semantics.
- ADR-0013 records the diagnostics and result contract: diagnostics as core data, failure as data rather than
  exceptions, and success derived from the dungeon plus the absence of error diagnostics.
- 34 generation infrastructure tests plus 24 RNG, seed-derivation, and diagnostics tests: reference vectors,
  rejection-sampling bounds, stage-stream independence from composition order, pipeline composition guards, and
  result invariants.

- Core domain model (M1): `GridPoint` and `GridRect` spatial primitives with half-open bounds; `RoomId`,
  `ConnectionId`, `RoomRole`, `Room`; `Connection` as an undirected edge with canonical endpoint order;
  `DungeonGraph` with structural validation, adjacency, degree, reachability and connected components;
  `LogicalDungeon` and `LogicalDungeonBuilder`.
- ADR-0012 records the domain model decisions: immutable entities, open string-keyed room roles, rectangular geometry,
  structure-enforced-but-quality-permitted construction, and deferred connection kinds.
- 78 domain model tests, including construction guards, deterministic enumeration order, and read-only collections.
- Canonical documentation: `DUNGEONFORGE_SPEC.md` (product baseline) and `OPENHANDS_INSTRUCTIONS.md`
  (engineering governance).
- Solution and project structure for `netstandard2.1` libraries (`Core`, `Generation`, `Serialization`)
  and `net10.0` test projects (unit, generation, integration, performance).
- Central package management, pinned SDK (`global.json`), shared build properties, `.editorconfig`,
  `.gitignore`.
- Structural test suite: engine-independence guards, dependency-boundary guards, Unity assembly-definition
  validation, repository-layout validation, ADR template validation.
- CI workflow: Release build with warnings as errors, test run, SDK 8 `netstandard2.1` compatibility build,
  benchmark project smoke build.
- Architecture Decision Records ADR-0001 through ADR-0011.

### Changed

- Source-scan guards now ignore comments and string literals, so documentation may name the APIs the guards ban
  without tripping them. Real code is still scanned.

### Notes

- No generation functionality is implemented yet. Domain code starts at M1.
- Unity compatibility is structurally validated only; it has not been tested inside a Unity Editor.

## [0.1.0] - 2026-12-23

Initial repository scaffolding (M0). No published artifacts.
