# DungeonForge v1.0.0 — Independent Technical Audit

**Date:** 2026-12-23
**Baseline audited:** `main` @ `b83d85a` ("Release v1.0.0: version bump and completion report (#9)"), working tree clean.
**Audit type:** independent, read-only review of the repository at its released state.
**Auditor roles:** Principal Software Architect · Senior C#/.NET Engineer · Procedural Generation Specialist ·
Unity Integration Engineer · Senior QA / Test Automation Engineer · Performance Engineer · Developer Experience &
API Design Reviewer.

---

## Verdict

| Question | Answer | Confidence |
|---|---|---|
| Does the engine-independent core meet the specification's goals? | **Yes.** Generation, connectivity, roles, constraints, validation, rasterization, and versioned serialization are implemented, deterministic, and correct across 4,800 audited generations. | High — executed |
| Is the code production quality? | **Yes.** Clean layered build with warnings as errors, enforced API docs, 72 public types across 7,624 lines, test-to-source ratio ≈ 0.93, no ambient randomness, no global state, no premature abstraction. | High — executed |
| Is the Unity integration ready for a Unity project? | **No.** The adapter design is sound and its logic is tested, but the documented import path cannot compile: the adapter's assembly definitions reference three library assemblies that have no asmdef, and the `IsExternalInit` shim the libraries require is outside the source tree a Unity project copies. | High — structurally validated, reproduced against stubs |
| Is v1.0.0 actually released? | **No.** There is no tag, no GitHub Release, and no package (no UPM `package.json`, not packable to NuGet). "Released" currently means a version string and a report. | High — executed |
| Are the documentation's claims accurate? | **Mostly.** Three user-facing claims are wrong (`never throws`, two diagnostic ids, "nine validators") and one ADR claim is unqualified (BSP exact room count). | High — executed |

**Summary:** a genuinely good library with a distribution problem. The generation core deserves the 1.0 label; the
Unity layer is a well-designed adapter that a consumer cannot install; the release is versioned but not published.

---

## Method and evidence base

Every finding in this audit was produced by executing code or reading a specific artefact. Nothing here is inferred
from the project's own reports.

| Evidence | How it was produced |
|---|---|
| Baseline | `git status`, `git log`, `git branch -vv`, `git tag -l`, `git ls-remote --tags`, GitHub REST API (repo metadata, releases) |
| Build | `dotnet build -c Release -warnaserror` — 0 warnings, 0 errors |
| Tests | `dotnet test -c Release` — 376 tests, 0 failed, 0 skipped (Core 107, Generation 162, Serialization 19, Integration 54, Unity.Compatibility 34) |
| Determinism | Two independent process invocations producing SHA-256 fingerprints for four placers and a constraint run; repeat runs after unrelated RNG consumption |
| Invariants | 4,800 generations (6 configurations × 4 placers × 200 seeds) checking success, room count, bounds, overlap, connectivity, roles, exceptions, diagnostics |
| Rasterization | 50 seeds flood-filled from room 0 to every room centre |
| Edge cases | one-room and two-room configurations, BSP at 70–80 rooms, oversized rooms, spacing 20, rooms outside bounds, unsatisfiable constraint, corridor width 1/2/3 measured on a synthetic two-room dungeon |
| Serialization | byte-identical round trip; nine malformed documents (invalid JSON, array root, missing format, missing property, `max < min`, whitespace role, negative seed, duplicate room id, unknown room, duplicate edge, out-of-order connections, bumped `formatVersion`) |
| Performance | BenchmarkDotNet `--job short` on the existing suite; a separate scaling probe at 64×48 → 800×600 with `Stopwatch` and per-thread allocation counters |
| Unity adapter | the real adapter sources compiled against the repository's own Unity stubs, driven through the failure paths the suite does not cover |
| Documentation | every claim checked against source, with line references |

**Environment:** Debian 13, .NET SDK 10.0.405 (host 10.0.16), 4 logical cores (AMD EPYC 9B14). No Unity Editor is
available, which is why Unity behaviour is labelled structurally validated rather than verified — the same limitation
the project itself documents.

**Not performed:** Unity Editor execution, IL2CPP/AOT validation, cross-platform (Mono/IL2CPP) determinism
confirmation, profiling under Unity's GC, load testing beyond 800×600, security review of third-party dependencies
beyond inventory.

---

## Reports

| Report | Roles | Focus |
|---|---|---|
| [01 — Architecture and code quality](01-architecture-and-code-quality.md) | Architect, Senior C# Engineer | layering, domain model, pipeline contracts, code metrics, specification conformance |
| [02 — Algorithms, determinism, performance](02-algorithms-determinism-and-performance.md) | Procedural Generation Specialist, Performance Engineer | determinism evidence, placer/connector/rasterizer review, invariant sweep, measured cost |
| [03 — Unity integration](03-unity-integration.md) | Unity Integration Engineer | adapter design, distribution defects, probed runtime behaviour, what each verification tier proves |
| [04 — Quality, DX, release readiness](04-quality-dx-and-release-readiness.md) | QA Engineer, DX Reviewer, Release Engineer | test coverage and gaps, CI, API ergonomics, documentation accuracy, Definition of Done, release artefacts |
| [Findings register](findings-register.md) | all | authoritative list of AUD-001…AUD-023 and positive observations P-01…P-10 |

## Findings at a glance

| Severity | Count | Identifiers |
|---|---:|---|
| High | 3 | AUD-001 (asmdef references), AUD-002 (`IsExternalInit` shim), AUD-003 (no tag/release/package) |
| Medium | 9 | AUD-004 … AUD-012 |
| Low | 11 | AUD-013 … AUD-023 |

The three High findings share one theme: **the library is ready, the delivery is not.** None of them requires changing
the core, and all three are invisible to the current CI, which is the more important observation — the test suite
validates the artefacts the repository contains, not the contract a consumer depends on.

## Remediation plan

| Priority | Work | Findings | Effort (assumption, medium confidence) |
|---|---|---|---|
| **P0** | Ship asmdefs for the three libraries; move the shim into `src/`; add tests that fail if either regresses | AUD-001, AUD-002, AUD-022 | 0.5–1 day |
| **P0** | Tag `v1.0.0`, publish a GitHub Release, choose and document a distribution channel (ADR) | AUD-003, AUD-019 | 0.5 day + decision |
| **P0** | Adapter: validate configuration instead of throwing; spawner lifecycle | AUD-004, AUD-005 | 0.5 day |
| **P1** | One-room minimum and BSP depth ceiling: reject or document with dedicated diagnostics | AUD-007, AUD-008 | 0.5 day |
| **P1** | Documentation corrections + a test that quoted diagnostic ids exist | AUD-009, AUD-013, AUD-023 | 0.5 day |
| **P1** | `DungeonRolePrefab` constructor; drop the unused Serialization reference | AUD-006, AUD-020 | hours |
| **P1** | Large-size benchmark, then rasterizer optimization measured against it | AUD-010 | 1 day |
| **P2** | Remaining Low findings, batched with routine maintenance | AUD-012, AUD-014–AUD-018, AUD-021 | 1 day |
| **Gate** | Execute the Unity Editor checklist against a project built from the packaged artefacts | AUD-011 | 1 day, needs an Editor |

Effort figures are order-of-magnitude estimates with stated assumptions (one engineer familiar with the codebase, no
blocking external dependencies). They are not commitments.

## What the project should keep

The audit's positive observations (P-01…P-10 in the register) are as much a part of the result as the findings. In
particular: determinism verified across processes rather than asserted; 4,800 generations with zero invariant
violations; a serialization layer that round-trips byte-identically and rejects malformed input with actionable
messages; enforced API documentation; and a habit of labelling claims as verified, assumed, or untested. That habit is
what made this audit tractable, and it is the reason the three High findings are the only surprises.
