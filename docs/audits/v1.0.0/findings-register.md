# DungeonForge v1.0.0 — Findings Register

Authoritative list of every finding raised by the independent audit. The four area reports
([architecture](01-architecture-and-code-quality.md), [algorithms](02-algorithms-determinism-and-performance.md),
[Unity](03-unity-integration.md), [quality and release](04-quality-dx-and-release-readiness.md)) reference these
identifiers; this file is the single source of truth for severity and status.

**Severity scale**

| Severity | Meaning |
|---|---|
| High | Blocks a stated v1.0 goal or makes the documented install path fail. Fix before the next release. |
| Medium | Material gap in correctness, robustness, or user-facing accuracy. Fix in the next minor. |
| Low | Quality, hygiene, or ergonomics defect with a workaround. Batch into routine maintenance. |

**Evidence labels** follow the repository convention: **Verified** (executed in this environment), **Structurally
validated** (established by reading the artefact), **Assumed** (reasoned from documentation), **Not tested**.

---

## High

### AUD-001 — The Unity adapter cannot compile in a Unity project as documented

- **Area:** Unity integration · **Role:** Unity Integration Engineer
- **Evidence (Verified / Structurally validated):** `src/DungeonForge.Unity.Runtime/DungeonForge.Unity.Runtime.asmdef:4-8`
  references the assemblies `DungeonForge.Core`, `DungeonForge.Generation`, and `DungeonForge.Serialization` by name.
  `find . -name "*.asmdef"` returns exactly two files, both under `src/DungeonForge.Unity.*`. No assembly definition
  exists for any of the three library projects.
- **Impact:** Unity resolves an asmdef reference by the `name` of another asmdef. Library sources copied into
  `Assets/` or `Packages/` without asmdefs compile into the predefined assemblies, which an asmdef cannot reference.
  Following `docs/guides/unity-integration.md` step 1 verbatim therefore leaves three unresolved references and an
  adapter that does not compile. `UnityPackageStructureTests` does not catch this: it validates the adapter asmdefs'
  JSON shape and platform separation, never that the referenced assemblies exist.
- **Recommendation:** ship `DungeonForge.Core.asmdef`, `DungeonForge.Generation.asmdef`, and
  `DungeonForge.Serialization.asmdef` (`autoReferenced: true`, `noEngineReferences: true`), and extend
  `UnityPackageStructureTests` to assert that every `references` entry resolves to an asmdef `name` present in the
  repository.

### AUD-002 — The `IsExternalInit` shim is outside the source tree a Unity project copies

- **Area:** Unity integration · **Role:** Unity Integration Engineer
- **Evidence (Verified):** `Directory.Build.props:18-20` adds `build/IsExternalInit.cs` to the compilation only when
  `TargetFramework == netstandard2.1`. The file lives in `build/`, not under `src/`. The integration guide instructs
  copying `src/DungeonForge.*` only.
- **Impact:** Unity compiles the `.cs` files it is handed and does not read MSBuild props. Without the shim, every
  positional `record` in Core, Generation, and Serialization fails with `CS0518: Predefined type
  'System.Runtime.CompilerServices.IsExternalInit' is not defined`. The library cannot be compiled by Unity at all,
  independent of AUD-001.
- **Recommendation:** move the shim into the library source tree (for example `src/Compatibility/IsExternalInit.cs`
  compiled into each project through `Directory.Build.props`), and name it in the integration guide's setup step.

### AUD-003 — v1.0.0 has no tag, no GitHub Release, and no installable package

- **Area:** Release engineering · **Role:** Technical Writer / Release Engineer
- **Evidence (Verified):** `git tag -l` and `git ls-remote --tags origin` are empty; the GitHub releases API returns
  zero releases; the repository has no `package.json` (not a UPM package); the library projects are not packable and
  no pack step exists in CI.
- **Impact:** "shipped v1.0.0" currently means a version string, a CHANGELOG entry, and a report. A consumer has no
  immutable artefact to depend on and no version to pin. Combined with AUD-001 and AUD-002, the Unity channel — the
  primary integration target in the specification — has no working install path.
- **Recommendation:** tag `v1.0.0`, publish a GitHub Release with the completion report, and choose a distribution
  channel explicitly (UPM package with `package.json` + `samples~`, or NuGet with `IsPackable=true`). Record the
  choice in an ADR; ADR-0009 currently decides only that the Unity projects stay out of the solution.

---

## Medium

### AUD-004 — `DungeonGeneratorBehaviour.Generate()` throws on invalid inspector configuration

- **Area:** Unity runtime · **Role:** Unity Integration Engineer
- **Evidence (Verified):** with `minimumRooms = 10`, `maximumRooms = 5`, `Generate()` throws
  `ArgumentOutOfRangeException: The upper bound must not be less than the lower bound`. With `width = 0` it throws
  `ArgumentOutOfRangeException: Width must be positive`. Both originate in
  `DungeonGenerationSettings.ToGenerationSettings()` (`DungeonGenerationSettings.cs:119-125`), which constructs
  `IntRange` and `GridRect` from serialized fields.
- **Impact:** contradicts `docs/guides/unity-integration.md:93` ("It never throws"). `[Min]` and `[Range]` are
  inspector hints, not runtime guards; values can arrive from a hand-edited asset, a merge conflict, or a script. A
  throw from `Start()` leaves the component half-initialised and the exception escapes into Unity's player loop.
- **Recommendation:** validate in the adapter and report through the diagnostic path (log error, clear `Plan`/`Grid`,
  return `false`). Keep the library's throwing constructors: there, a bad value is a programmer error (ADR-0013).

### AUD-005 — `DungeonRoomSpawner` has no cleanup; regenerating duplicates every spawned object

- **Area:** Unity runtime · **Role:** Unity Integration Engineer
- **Evidence (Verified):** calling `Spawn(plan)` twice with one role binding instantiates four objects and destroys
  none (`Object.Instantiated.Count == 4`, `Object.Destroyed.Count == 0`). `DungeonRoomSpawner.cs:73` is the only
  public entry point; there is no `Clear`/`Despawn`.
- **Impact:** the regeneration flow recommended by the guide (`painter.Clear(); painter.Paint(...); spawner.Spawn(...)`)
  and the README snippet both leak a full set of prefab instances per regeneration. A game that regenerates on death
  or level restart accumulates them indefinitely.
- **Recommendation:** track spawned instances in the component and destroy them at the start of `Spawn` (or expose
  `Clear()` mirroring `DungeonTilemapPainter.Clear`), and document the lifecycle.

### AUD-006 — `DungeonRolePrefab` cannot be populated from code

- **Area:** Unity API design · **Role:** Developer Experience Reviewer
- **Evidence (Verified):** the type is a public `struct` with two private `[SerializeField]` fields, getters only,
  and no constructor. Assigning through the public `DungeonRoomSpawner.Prefabs` setter from code is impossible without
  reflection; the audit probe had to box the struct and set fields reflectively.
- **Impact:** the only programmatic configuration path for role→prefab bindings is closed, so procedurally built
  scenes cannot configure the spawner, and the type is awkward to test.
- **Recommendation:** add `public DungeonRolePrefab(string role, GameObject prefab)` (or make the type a serializable
  class with a constructor). Unity serializes either shape.

### AUD-007 — A one-room configuration can never succeed, and the diagnostic misattributes the cause

- **Area:** Generation correctness · **Role:** Procedural Generation Specialist
- **Evidence (Verified):** `RoomCount = IntRange.Exactly(1)` yields `Succeeded = false` with the single diagnostic
  `validation.missing-role [role:exit]: The dungeon contains no room with role 'exit'.` A two-room configuration
  succeeds with roles `start,exit`. In the 4,800-generation sweep, the `16x16, rooms 1..2` configuration failed on
  95/200 seeds (Random), 97/200 (BSP), 100/200 (RandomWalk), and 180/200 (CellularAutomata) — every failure was
  `validation.missing-role`.
- **Impact:** `GenerationSettings` accepts `RoomCount.Min = 1`, so a legal configuration is guaranteed to fail, and
  the message points at roles rather than at the real constraint (a dungeon needs two rooms for start and exit).
  Roughly half of all seeds fail for a `1..2` range, which reads as flakiness rather than a rule.
- **Recommendation:** state the two-room minimum in `GenerationSettings` and the README, and reject `RoomCount.Max < 2`
  at configuration time with a dedicated diagnostic; alternatively make the exit role optional for single-room
  dungeons.

### AUD-008 — BSP silently caps room count at `2^MaxDepth` (64 by default), and ADR-0014 claims otherwise

- **Area:** Generation algorithms · **Role:** Procedural Generation Specialist
- **Evidence (Verified):** requesting 70–80 rooms in a 300×200 map with default `BspPlacementSettings` produces 64
  rooms and fails with `layout.room-shortfall` + `validation.room-count`. `Partition` stops pushing leaves when
  `depth + 1 >= MaxDepth` (`BspRoomPlacer.cs`, default `maxDepth = 6`). `docs/adr/ADR-0014-room-placement-strategies.md`
  states "BSP honours the room count exactly, so configuration means what it says".
- **Impact:** a natural large-map configuration fails with a message that blames the space, not the depth cap, and the
  ceiling is not discoverable from the documentation.
- **Recommendation:** document the ceiling next to `MaxDepth` and in the guide's troubleshooting table; consider
  deriving a minimum depth from `RoomCount.Max`, or reporting a dedicated `layout.bsp-depth-exhausted` diagnostic.

### AUD-009 — The troubleshooting table lists two diagnostic identifiers that do not exist

- **Area:** Documentation accuracy · **Role:** Developer Experience Reviewer
- **Evidence (Verified):** `docs/guides/unity-integration.md:107-108` lists `validation.spacing` and
  `validation.connectivity`. The identifiers emitted by the code are `validation.room-overlap`
  (`RoomSpacingValidator.DiagnosticId`) and `validation.disconnected` (`ConnectivityValidator.DiagnosticId`).
- **Impact:** the table exists so a user can match a Console line to a rule; two of its four rows cannot match
  anything.
- **Recommendation:** correct both rows and add a test that every diagnostic identifier quoted in user documentation
  exists in the source (the pattern already used by `AdrDocumentationTests`).

### AUD-010 — Rasterization dominates runtime cost, is unbenchmarked above 64×48, and allocates megabytes

- **Area:** Performance · **Role:** Performance Engineer
- **Evidence (Verified):** BenchmarkDotNet (`--job short`, this environment): generation 11.0 µs at 64×48 and
  81.9 µs at 200×160, against rasterization 64.2 µs for the 64×48 dungeon — rasterization costs about six times more
  than generation. A warm single-run scaling probe measured 20.8 ms rasterization versus 4.2 ms generation for
  800×600 (480k cells, 26,902 plan tiles), with 4.59 MB allocated per generate+rasterize+plan cycle at that size.
  `CorridorRasterizer.AddWalls` is O(W·H·8·thickness) and buffers wall cells in a `List` before writing them.
- **Impact:** the benchmark suite measures only the small configuration, so the dominant cost is invisible in CI. At
  level-load time the numbers are still acceptable; the allocation rate is what matters for Unity GC.
- **Recommendation:** add a large-size benchmark before changing anything (the repository's own "measure before
  optimizing" rule). Then write wall cells directly instead of buffering them, and reuse the two `bool[]` masks
  across connections.

### AUD-011 — No Unity Editor verification has been executed

- **Area:** Unity integration · **Role:** Unity Integration Engineer
- **Evidence (Structurally validated / Not tested):** `docs/guides/unity-verification.md` exists and is honest about
  this; README and the release report both state that Unity runtime compatibility is not verified. No `.meta` files,
  no `package.json`, and no Editor run are present in the repository.
- **Impact:** everything Unity-specific is "compiled against a stub". Stub compilation cannot detect asmdef wiring
  problems (AUD-001), missing shims (AUD-002), IL2CPP stripping behaviour, or `System.Text.Json` availability — the
  exact class of defect that blocks adoption.
- **Recommendation:** treat the checklist as the release gate for any Unity claim, and run it against a project
  created from the packaged artefacts rather than from a hand-assembled `Assets/` folder.

### AUD-012 — A failed result still carries a dungeon

- **Area:** API shape · **Role:** Principal Software Architect
- **Evidence (Verified):** with a constraint that can never be satisfied, the result reports `Succeeded = false`,
  `Dungeon` non-null (8 rooms), diagnostics `constraint.unsatisfied` + `constraints.exhausted`. This is deliberate:
  ADR-0013 rejects discarding the rejected dungeon so callers can inspect it.
- **Impact:** `result.Dungeon!` compiles on a failed result and hands back a dungeon that never passed validation or
  constraints. The Unity adapter gates on `Succeeded`, so the adapter is safe; library consumers who read the
  property first are not.
- **Recommendation:** keep the behaviour (it is useful) but make the footgun visible: expose `RejectedDungeon` on
  failure, or add `ValidatedDungeon` (null unless succeeded). This is a breaking change, so schedule it with the next
  major.

---

## Low

### AUD-013 — `corridorWidth = 2` produces three-cell corridors; the doc's prose contradicts its own formula

- **Area:** Rasterization · **Role:** Senior C#/.NET Engineer
- **Evidence (Verified):** with two rooms 20 cells apart, measured corridor thickness is 1, 3, 3 for requested widths
  1, 2, 3. `RasterizationSettings.cs:19-20` documents the formula `2 * (width / 2) + 1` (correct) and then says an
  even value "behaves like the odd value below it" (wrong: 2 behaves like 3, the odd value above). The Unity
  `corridorWidth` field has no tooltip and a `[Range(1, 3)]` slider.
- **Recommendation:** fix the sentence, and either reject even widths or relabel the parameter as a width band.

### AUD-014 — `DungeonRenderPlan.Tiles` and `.Rooms` allocate on every access

- **Area:** API ergonomics · **Role:** Performance Engineer
- **Evidence (Verified):** `DungeonRenderPlan.cs:81,86` return `Array.AsReadOnly(...)`, constructing a new
  `ReadOnlyCollection` per property read.
- **Impact:** a consumer that iterates `plan.Tiles` inside a loop or `Update` allocates per frame for no benefit.
- **Recommendation:** build the read-only wrappers once in the constructor and return the cached fields.

### AUD-015 — `DungeonTilemapPainter.Clear()` wipes the whole tilemap

- **Area:** Unity runtime · **Role:** Unity Integration Engineer
- **Evidence (Verified):** a tile placed at `(999, 999, 0)` by unrelated code is gone after `Clear()`; the method
  calls `Tilemap.ClearAllTiles()` (`DungeonTilemapPainter.cs:88`).
- **Impact:** a project that shares one Tilemap between the dungeon and hand-authored decoration loses that
  decoration on every regeneration.
- **Recommendation:** document the behaviour prominently, or clear only the cells present in the last painted plan.

### AUD-016 — Duplicate stage identifiers are accepted, and a placer's identifier becomes a stage identifier

- **Area:** Pipeline contracts · **Role:** Principal Software Architect
- **Evidence (Verified):** `GenerationPipelineBuilder.Then` rejects empty identifiers only;
  `GenerationPipeline.Execute` derives each stage's RNG from `SeedDerivation.Derive(seed, step.Id)`.
  `RoomPlacementStage.Id => _placer.Id`, so a custom placer named `validation` would share a stream with the
  validation stage (harmless today, because validation draws no randomness, but the collision is silent).
- **Recommendation:** reject duplicate identifiers in `Build()`; keep placer ids namespaced (`placement.*`) and assert
  the prefix.

### AUD-017 — A constraint that returns `false` with a null violation is treated as satisfied

- **Area:** Constraints · **Role:** QA / Test Automation Engineer
- **Evidence (Verified):** `DungeonGenerator.cs:272` — `if (!constraint.IsSatisfied(dungeon, out var violation) &&
  violation is not null)` — a `false` result with a null violation adds nothing to `violations`, so the attempt is
  accepted.
- **Impact:** fail-open behaviour for a misbehaving third-party constraint, which contradicts the library's
  "invalid output is never reported as success" rule.
- **Recommendation:** treat a missing violation as API misuse (exception), or synthesise a diagnostic naming the
  constraint.

### AUD-018 — Golden fingerprints cover only Random and BSP

- **Area:** Test coverage · **Role:** QA / Test Automation Engineer
- **Evidence (Verified):** `GenerationInvariantTests` pins fingerprints for `Bsp` and `Random` only; the
  CellularAutomata and RandomWalk placers are covered by invariants but not by a pinned output.
- **Impact:** an unintended output change in those two placers would pass CI, although ADR-0007 requires a
  generator-version bump for output changes.
- **Recommendation:** add the two missing fingerprints.

### AUD-019 — Repository metadata is incomplete for a public release

- **Area:** Release engineering · **Role:** Technical Writer / Release Engineer
- **Evidence (Verified):** the GitHub API reports `description: null`, `topics: []`, zero releases, zero tags.
- **Recommendation:** set a description and topics (`unity`, `procedural-generation`, `dungeon`, `csharp`,
  `deterministic`), and publish the release (AUD-003).

### AUD-020 — The runtime asmdef references `DungeonForge.Serialization` without using it

- **Area:** Unity integration · **Role:** Unity Integration Engineer
- **Evidence (Verified):** `grep -rn "DungeonForge.Serialization\|DungeonJsonSerializer" src/DungeonForge.Unity.Runtime`
  returns nothing, yet the asmdef lists it in `references`.
- **Impact:** every consumer of the runtime adapter inherits a dependency on `System.Text.Json`, which is not part of
  the Unity API profile and must be supplied separately (ADR-0021 acknowledges the risk). Only the Editor assembly
  needs it, and that one already references `DungeonForge.Serialization` directly.
- **Recommendation:** drop the reference from the runtime asmdef.

### AUD-021 — The editor preview hard-codes its own configuration

- **Area:** Unity editor tooling · **Role:** Unity Integration Engineer
- **Evidence (Verified):** `DungeonPreviewWindow.GeneratePreview()` builds `GridRect(0, 0, 72, 40)` with
  `IntRange(8, 10)` / `(4, 7)` / `(4, 6)`; it never reads a `DungeonGenerationSettings` asset. The verification
  checklist asks that "the preview's seed produces the same dungeon as a runtime generation with that seed", which
  holds only when the asset happens to match those constants.
- **Recommendation:** add a settings-asset field to the window and fall back to the hard-coded values only when none
  is assigned; reword the checklist item to say "with the same settings".

### AUD-022 — `.gitignore` ignores `build/`, where a tracked source file lives

- **Area:** Repository hygiene · **Role:** Technical Writer / Release Engineer
- **Evidence (Verified):** `.gitignore:29` (`/[Bb]uild/`) matches `build/anything.cs` (checked with
  `git check-ignore -v`), while `build/IsExternalInit.cs` is tracked. New files under `build/` are silently ignored.
- **Recommendation:** resolved by the move proposed in AUD-002; otherwise add `!build/` or `!/build/*.cs`.

### AUD-023 — The release report says "nine validators"; there are six (plus a composite)

- **Area:** Documentation accuracy · **Role:** Technical Writer / Release Engineer
- **Evidence (Verified):** `docs/reports/v1.0.0-release-report.md:25` says "nine validators". The validation namespace
  contains `RoomBoundsValidator`, `RoomSpacingValidator`, `ConnectivityValidator`, `RoomCountValidator`,
  `RequiredRolesValidator`, `RoleUniquenessValidator`, and the `DungeonValidator` composite.
- **Recommendation:** correct the count. Release reports are cited as evidence, so their numbers must be checkable.

---

## Positive observations

Recorded so that remediation does not disturb what works.

| ID | Observation | Evidence |
|---|---|---|
| P-01 | Determinism holds across processes, not just within one | Five configurations (four placers plus a constraint run) produced byte-identical fingerprints in two separate process invocations; unrelated RNG use in between changed nothing (**Verified**) |
| P-02 | Generation invariants hold under load | 4,800 generations (6 configurations × 4 placers × 200 seeds): zero exceptions, zero overlaps, zero out-of-bounds rooms, zero disconnected dungeons, zero missing start/exit roles among successes; every failure carried an error diagnostic (**Verified**) |
| P-03 | Rasterized output is connected | 50/50 BSP seeds produced grids in which every room centre is reachable from room 0 by 4-neighbour flood fill (**Verified**) |
| P-04 | Serialization round-trips byte-identically and rejects malformed input cleanly | Round trip is byte-identical, `ulong.MaxValue` survives, custom roles survive, unknown properties are tolerated; invalid JSON, wrong format, missing properties, out-of-range values, bad seeds, duplicate ids, unknown rooms, duplicate edges and out-of-order connections each raise `DungeonSerializationException` with an actionable message (**Verified**) |
| P-05 | The engine-independence guard is real | `EngineIndependenceTests` checks the assembly's referenced assemblies, greps sources for Unity markers, and greps for ambient randomness (`System.Random`, `Guid.NewGuid`); it runs in CI (**Verified**) |
| P-06 | Public API documentation is enforced by the build | `GenerateDocumentationFile=true` plus `TreatWarningsAsErrors` plus `-warnaserror` in CI means an undocumented public member breaks the build; the build is clean (**Verified**) |
| P-07 | Test-to-source ratio and structure are healthy | 54 test files / 7,113 lines against 62 source files / 7,624 lines; unit, integration, determinism, multi-seed, structural and adapter suites; 376 tests, 0 failed, 0 skipped (**Verified**) |
| P-08 | Decisions are recorded and honest | 23 ADRs; ADR-0017 states plainly that caves are approximated by rectangles and that the automaton's value is spatial distribution, which the audit confirmed by rendering ASCII output (**Verified**) |
| P-09 | Library failure reporting is structured and non-throwing | Library failures produce `Diagnostic` records with stable ids; the only exception path found in the adapter is AUD-004 (**Verified**) |
| P-10 | Benchmarks exist and run | `PipelineBenchmarks` measures generation (two sizes), rasterization, render plan, and JSON round trip with `MemoryDiagnoser`; executed successfully in this environment (**Verified**) |
