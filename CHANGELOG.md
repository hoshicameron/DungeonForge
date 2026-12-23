# Changelog

All notable changes to DungeonForge are documented here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project adheres to
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- Independent technical audit of v1.0.0: `docs/audits/v1.0.0/` (verdict, four area reports, findings register
  AUD-001…AUD-023, remediation plan).
- Benchmarks now cover small (64×48), large (200×160) and world-sized (800×600) dungeons for generation, rasterization,
  render-plan construction, serialization, and the full load-time path (AUD-010).
- Fingerprints for the cellular-automata and random-walk placers, so every built-in algorithm has a pinned
  cross-process determinism check (AUD-018).

### Changed

- `RequiredRolesValidator` takes `RequiredRole` requirements with a minimum room count, and `DungeonValidator.Default`
  no longer requires an exit in a one-room dungeon. `RequiredRolesValidator.WithRoomThresholds(...)` is the factory for
  the new form (AUD-007).
- `BspPlacementSettings.MaxDepth` is a minimum recursion depth: the placer raises it when the requested room count needs
  more leaves, instead of silently capping the count at `2^MaxDepth` (AUD-008).
- `DungeonRenderPlan.Tiles` and `.Rooms` return a cached view instead of allocating one per property read (AUD-014).
- Wall placement dilates outward from floor instead of scanning every void cell, which cut rasterization time by 4.7× at
  64×48 and 3× at 800×600 on the audit's workloads (AUD-010).
- `GeneratorVersion.CurrentValue` is now `1.1.0`: one-room dungeons succeed and BSP honours room counts above
  `2^MaxDepth`, so output can differ from 1.0.0 for those configurations (ADR-0007).

### Fixed

- `RasterizationSettings` documentation said an even corridor width behaves like the odd width below it; widths 2 and 3
  both carve three cells (AUD-013).
- `GenerationPipelineBuilder.Build` rejects two stages that share an identifier, which would have made them share one
  random stream (AUD-016).
- A constraint that rejects a dungeon without reporting a diagnostic now throws instead of silently discarding the
  attempt (AUD-017).

## [1.0.0] - 2026-12-23

First release. The engine-independent library (M0–M6) and the Unity adapter (M7) are feature complete; Unity runtime
compatibility is not verified in a real Editor. See `docs/reports/v1.0.0-release-report.md`.

### Added

- Unity integration (M7): `DungeonForge.Unity.Runtime` gains `DungeonGenerationSettings` (a `ScriptableObject` covering
  seed, bounds, room ranges, spacing, wall thickness, and corridor width), `DungeonGeneratorBehaviour` (generates,
  rasterizes, and builds a plan; logs structured diagnostics; supports `Random`, `Bsp`, `CellularAutomata`, `RandomWalk`),
  `DungeonTilemapPainter`, and `DungeonRoomSpawner`. `DungeonForge.Unity.Editor` gains `DungeonPreviewWindow`
  (ASCII preview and JSON export from the same library code the runtime uses).
- Render plan (M7): `DungeonRenderPlan`, `TilePlacement`, and `RoomSpawn` in `Generation.Presentation` — an ordered,
  engine-agnostic description of what a host should place, so adapters contain no generation logic (ADR-0022).
- `DungeonForge.Unity.Compatibility.Tests`: the adapter sources are compiled against a stub of the Unity API surface and
  tested for settings mapping, generation, error logging, tile mapping, spawn placement, and editor preview (34 tests,
  ADR-0023).
- `samples/DungeonForge.Sample`: console walkthrough that generates, prints an ASCII map, saves JSON, reloads it, and
  verifies the reload is identical; exits non-zero on failure and runs in CI as a smoke test.
- `PipelineBenchmarks`: BenchmarkDotNet measurements for generation at two sizes, rasterization, render plan, and JSON
  round trip.
- `docs/guides/unity-integration.md`; ADR-0022 (render plan boundary) and ADR-0023 (stub-compiled adapter verification).

### Fixed

- `CellularAutomataRoomPlacer` now retries with a fresh automaton mask (up to 8) when the first mask yields fewer rooms
  than requested. In tight bounds (for example 72×40 with 8–10 rooms) it previously reported `layout.room-shortfall` for
  a large share of seeds. Generation output for affected seeds changes; no generator version bump, because the change
  restores the requested room count rather than altering the format.
- `DungeonGeneratorBehaviour.Generate()` returns `false` **and logs an error** when no settings asset is assigned; it
  previously returned `false` silently. A failed generation clears `Dungeon`, `Grid`, and `Plan` instead of leaving stale
  data, while `Result` keeps the diagnostics and the rejected dungeon.
- `IsExternalInit` is now a single shared source file in `build/`, included by every `netstandard2.1` project, instead of
  a copy per assembly.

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
