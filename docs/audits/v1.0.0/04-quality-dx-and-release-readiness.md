# Audit Report 04 — Quality, Developer Experience, and Release Readiness

**Roles:** Senior QA / Test Automation Engineer, Developer Experience & API Design Reviewer, Technical Writer /
Release Engineer
**Scope:** test strategy and coverage, CI, API ergonomics, documentation accuracy, samples, versioning, and release
artefacts.
**Verdict:** the test suite is the best-evidenced part of the project and the API reads well; documentation accuracy and
release engineering are the weak spots. The project is "version 1.0.0" in the source tree but not "released" in any
channel a consumer can use.

---

## 1. Test inventory

**Verified.** 376 tests, 0 failed, 0 skipped:

| Suite | Tests | What it covers |
|---|---:|---|
| `DungeonForge.Core.Tests` | 107 | geometry, identifiers, topology, graph, diagnostics, PCG32 vectors, engine-independence guards |
| `DungeonForge.Generation.Tests` | 162 | placers, connectors, role assignment, constraints, validators, rasterizer, render plan, pipeline, configuration validation, dependency-boundary guards |
| `DungeonForge.Serialization.Tests` | 19 | round trips, version rejection, malformed input |
| `DungeonForge.Integration.Tests` | 54 | end-to-end pipelines, multi-seed invariants, determinism fingerprints, repository and ADR structure, Unity asmdef structure |
| `DungeonForge.Unity.Compatibility.Tests` | 34 | adapter compiled against Unity stubs: settings mapping, generation, failure logging, painting, spawning, editor window |

The suite covers the four categories the specification asks for (§15): unit, integration, determinism, and multi-seed,
plus structural tests and adapter tests. `GenerationInvariantTests` is the strongest file in the repository: it asserts
invariants across 30 seeds per placer rather than pinning one layout, and it pins two fingerprints for change
detection.

**Coverage gaps found by the audit** (each corresponds to a defect that the suite does not catch):

| Gap | Consequence | Finding |
|---|---|---|
| No test that asmdef references resolve | Unity import is broken and CI is green | AUD-001 |
| No test that the library source set compiles without MSBuild props | shim omission is invisible | AUD-002 |
| No test for `RoomCount` below 2 | a legal configuration always fails | AUD-007 |
| No test for BSP above `2^MaxDepth` rooms | the ceiling is undiscovered | AUD-008 |
| No test for invalid inspector ranges in the adapter | `Generate()` throws against its documentation | AUD-004 |
| No test that repeated `Spawn` does not duplicate | leak in the recommended flow | AUD-005 |
| Fingerprints for two of four placers only | silent output drift | AUD-018 |
| No test that documentation diagnostic ids exist | two wrong ids shipped | AUD-009 |

None of these is a testing-process failure; they are the areas where the contract and the artefact diverged, which is
precisely what tests should have caught. Each is cheap to add.

## 2. CI

**Verified** (`.github/workflows/ci.yml`):

| Job | Purpose | Assessment |
|---|---|---|
| Build and test (.NET 10) | restore, `-warnaserror` build, full test run, sample end-to-end smoke with `--seed 7` | good: warnings are errors and the sample is a real integration test |
| netstandard2.1 compatibility (SDK 8) | rewrites `global.json` to SDK 8 and builds the three libraries | good: proves the older toolchain builds the shipped targets |
| Benchmark project smoke build | builds the BenchmarkDotNet project | necessary but minimal — benchmarks are never executed in CI |

Both action versions used (`actions/checkout@v7`, `actions/setup-dotnet@v6`) exist upstream (verified through the
GitHub API), so the workflow is not pinned to a missing tag.

Gaps worth closing: no coverage collection or threshold, no `dotnet format`/analyser pass beyond the compiler, no
packaging validation, and no execution of the benchmarks (only compilation). A nightly benchmark run would have exposed
AUD-010 without anyone profiling by hand.

## 3. API ergonomics

Read as a new consumer, the API is good: `DungeonGenerator.CreateBsp(settings).Generate()` is the whole happy path, the
result tells you whether it worked and why, and the README quick start is executable as written (verified by running
the sample).

Positive details worth keeping:

- `GenerationResult.ToString()` prints version, seed, success and diagnostic count — a one-line log line that is
  actually useful.
- Diagnostics carry a stable `Id`, a `Subject` (`room:3`, `role:exit`) and a message, so tooling can group them.
- `RoomRole` is extensible, and custom roles survive serialization.
- Factories (`CreateRandom`, `CreateBsp`, `CreateCellularAutomata`, `CreateRandomWalk`, `Create`) cover the common cases
  without hiding the constructor.
- The seed is a `ulong` in the API and a `long` in the inspector, with the bit-pattern reinterpretation documented —
  a real detail that most libraries get wrong.

Ergonomics defects:

- **AUD-006** — `DungeonRolePrefab` cannot be constructed from code, so `DungeonRoomSpawner.Prefabs` is inspector-only
  despite being a public settable property.
- **AUD-012** — `GenerationResult.Dungeon` is non-null on failure; a `ValidatedDungeon` or `RejectedDungeon` would make
  the contract self-describing.
- **AUD-014** — `DungeonRenderPlan.Tiles`/`.Rooms` allocate per read.
- **AUD-004** — the adapter throws where the documentation promises a `false` return.
- `DungeonGenerationSettings` has no public setters, so runtime configuration must go through the library directly.
  That is defensible (assets are the Unity way) but should be stated in the guide.

## 4. Documentation accuracy

Documentation volume and structure are strong: 23 ADRs, an architecture overview, three guides, a release report, and a
documentation index that states the labelling rules. The audit verified the claims that could be verified and found
these inaccuracies:

| Claim | Reality | Finding |
|---|---|---|
| `Generate()` "never throws" | throws on invalid inspector ranges | AUD-004 |
| `validation.spacing` / `validation.connectivity` | actual ids are `validation.room-overlap` / `validation.disconnected` | AUD-009 |
| "nine validators" | six concrete validators plus a composite | AUD-023 |
| ADR-0014: "BSP honours the room count exactly" | exact only up to `2^MaxDepth` | AUD-008 |
| `RasterizationSettings` doc: even width "behaves like the odd value below it" | it behaves like the odd value *above* | AUD-013 |
| README: same seed produces the same dungeon "on every platform" | true by design, verified only on one platform | labelled **Assumed** here, not a defect |

Two documentation gaps that are not errors but omissions:

- **Cave-style placers** are named in the API and the guide but their rectangle approximation is explained only in
  ADR-0017. A one-line note in the README's algorithm list would prevent the "why is my cave a box" question.
- **Capacity limits** (BSP depth, walker step budget, one-room minimum) appear nowhere in user documentation.

## 5. Release readiness

**Verified** against the specification's Definition of Done (§18):

| # | Item | Status |
|---|---|---|
| 1 | Runtime generation with no Unity dependency, automated guard | **Met** — `EngineIndependenceTests` |
| 2 | Random, BSP, MST, CA, random walk implemented and tested | **Met** |
| 3 | Constraints and validation separate, structured diagnostics | **Met** |
| 4 | Rasterization consistent with the logical model, verified by tests | **Met** (tests; no runtime validator — report 01 §7) |
| 5 | Determinism across seeds, repeated runs, separate processes | **Met** — audited independently |
| 6 | Versioned serialization round-trips configuration and output | **Met** |
| 7 | Unity runtime and editor integration as a separate layer with a manual checklist | **Met** as an artefact; **not installable** (AUD-001, AUD-002) and **not verified** (AUD-011) |
| 8 | Unit, integration, determinism, multi-seed, performance suites exist and pass | **Met** |
| 9 | Public APIs and algorithms documented; examples executable | **Met** (sample verified end-to-end) |
| 10 | ADRs cover consequential decisions; spec consistent with code | **Met** with the exceptions in §4 |

Release engineering is where the project is weakest:

- **AUD-003** — no tag, no GitHub Release, no package. There is nothing for a consumer to depend on.
- **AUD-019** — the repository has no description and no topics.
- **AUD-022** — `build/` is gitignored, so the directory that holds a compiled source file is a place where new files
  silently disappear.
- **Versioning policy** is sound in principle: `GeneratorVersion.CurrentValue = "1.0.0"` gates output changes, the JSON
  format carries its own `formatVersion` and rejects unknown versions with a clear message (verified: `1.1` is
  rejected), and CHANGELOG has a `[1.0.0]` entry. It just is not attached to a release.

## 6. Recommendations by priority

**P0 — before the next release**

1. asmdefs for the three libraries + shim inside `src/` (AUD-001, AUD-002) and structural tests that fail if either
   regresses.
2. Tag `v1.0.0`, publish a GitHub Release, and pick a distribution channel (AUD-003).
3. Adapter configuration validation instead of exceptions (AUD-004) and spawner lifecycle (AUD-005).

**P1 — next minor**

4. One-room minimum and BSP depth ceiling: reject or document, and improve the diagnostics (AUD-007, AUD-008).
5. Correct the documentation defects (AUD-009, AUD-013, AUD-023) and add a test that quoted diagnostic ids exist.
6. `DungeonRolePrefab` constructor (AUD-006); drop the unused Serialization reference (AUD-020).
7. Large-size benchmark, then the rasterization work (AUD-010).

**P2 — routine maintenance**

8. Fingerprints for CA and RandomWalk (AUD-018); render-plan allocation (AUD-014); constraint fail-open (AUD-017);
   duplicate stage ids (AUD-016); painter `Clear` scope (AUD-015); preview window settings asset (AUD-021); repository
   metadata (AUD-019); `.gitignore` for `build/` (AUD-022); `Dungeon` on failure (AUD-012, next major).

## 7. Conclusion

Quality engineering is the project's strongest discipline: the suite is broad, the invariants are tested across seeds,
determinism is pinned, and CI treats warnings as errors. The failures are at the boundary between the repository and the
outside world — a documentation table with wrong ids, a guide that promises no exceptions, and a 1.0 release with
nothing to download. All of them are cheap to fix and none of them requires touching the core.
