# Changelog

All notable changes to DungeonForge are documented here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project adheres to
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

Nothing yet.

## [1.1.0] - 2026-12-23

Remediation of the independent v1.0.0 audit, plus distribution. 20 of 23 findings fixed, AUD-019 partially fixed (the
repository description and topics still need a credential with repository admin), AUD-011 stays open until the package
is verified in a Unity Editor, and AUD-012 is deferred to 2.0. See
[the remediation status](docs/audits/v1.0.0/remediation-status.md) and the
[v1.1.0 release report](docs/reports/v1.1.0-release-report.md).

### Added

- Unity package `com.dungeonforge.runtime`: `src/package.json` makes `src/` an installable UPM package, so a project can
  add `https://github.com/hoshicameron/DungeonForge.git?path=src#v1.1.0` instead of copying files (AUD-003, ADR-0024).
- `tools/DungeonForge.Package`: builds the package, validates the assembly-definition graph, compiles each
  engine-independent library with no repository build infrastructure in scope, and writes a reproducible archive with a
  per-file hash manifest.
- CI job `unity-package`, which runs the packager and uploads the archive.
- Assembly definitions for `DungeonForge.Core`, `DungeonForge.Generation`, and `DungeonForge.Serialization`, all with
  `noEngineReferences: true` (AUD-001).
- `RequiredRole` with a minimum room count, and `RequiredRolesValidator.WithRoomThresholds(...)` (AUD-007).
- `DungeonRolePrefab(string role, GameObject prefab)` and a `DungeonRoomSpawner.Prefabs` setter, so role bindings can be
  built from code (AUD-006).
- `DungeonRoomSpawner.Clear()`, which destroys exactly what the spawner created (AUD-005).
- `DungeonTilemapPainter.ClearAll()`; `Clear()` now clears only painted cells (AUD-015).
- `DungeonGenerationSettings` support in the editor preview window (AUD-021).
- Benchmarks at 64x48, 200x160 and 800x600 for generation, rasterization, render-plan construction, serialization, and
  the full load-time path, with memory diagnostics (AUD-010).
- Determinism fingerprints for the cellular-automata and random-walk placers (AUD-018).
- `docs/guides/installation.md`, `docs/guides/release-checklist.md`, `docs/reports/v1.1.0-release-report.md`, and
  `docs/audits/v1.0.0/remediation-status.md`.
- `DiagnosticIdentifierDocumentationTests`, which fails when documentation quotes a diagnostic identifier the source does
  not define (AUD-009).
- `UnityPackageBuildTests`, which check the shipped package layout, manifest version, asmdef graph, and archive
  reproducibility (AUD-003).

### Changed

- `GeneratorVersion.CurrentValue` is `1.1.0`: one-room dungeons succeed and BSP honours room counts above `2^MaxDepth`,
  so output can differ from 1.0.0 for those configurations (ADR-0007).
- `BspPlacementSettings.MaxDepth` is a minimum recursion depth rather than a cap (AUD-008).
- `DungeonGeneratorBehaviour.Generate()` returns `false` and logs diagnostics instead of throwing on invalid inspector
  configuration; a failed regeneration clears the previous result (AUD-004).
- The runtime assembly definition no longer references `DungeonForge.Serialization`, which it never used (AUD-020).
- `DungeonRenderPlan.Tiles` and `.Rooms` return cached views instead of allocating on every access (AUD-014).
- Wall placement dilates outward from floor instead of scanning every void cell: rasterization is 4.7x faster at 64x48
  and 3.1x faster at 800x600 on the audit's workloads (AUD-010).
- The `IsExternalInit` shim lives in `src/DungeonForge.Core/Compatibility/`, inside the tree a Unity project imports
  (AUD-002).
- `GenerationPipelineBuilder.Build` rejects two stages that share an identifier, which would have shared one random
  stream (AUD-016).
- The v1.0.0 report's validator count is corrected to six plus the composite (AUD-023).

### Fixed

- One-room dungeons no longer fail with a missing exit role (AUD-007).
- A constraint that rejects a dungeon without reporting a diagnostic now throws instead of silently discarding the
  attempt (AUD-017).
- `RasterizationSettings` documentation said an even corridor width behaves like the odd width below it; widths 2 and 3
  both carve three cells (AUD-013).
- The Unity troubleshooting table listed two identifiers no validator emits (AUD-009).

### Known limitations

- Unity runtime compatibility is still **not verified**; no Unity Editor is available in this environment (AUD-011).
- A failed `GenerationResult` can still carry the rejected dungeon. Documented on the property; the API change is
  deferred to 2.0 (AUD-012).
- No Unity sample scene ships: scene assets cannot be authored credibly without an Editor.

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
