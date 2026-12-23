# DungeonForge — Product & Architecture Specification

| Field | Value |
|---|---|
| Document | Product & Architecture Specification |
| Product | DungeonForge |
| Version | 1.0 (baseline) |
| Status | Authoritative — source of truth for all engineering work |
| License | MIT |
| Last updated | 2026-12-23 |

This document is the canonical product baseline. Any implementation decision that conflicts with it must be raised with the project owner rather than silently changed. Consequential architectural decisions are recorded as ADRs under `docs/adr/`; when an ADR and this document disagree, this document wins until the ADR is amended or this document is revised.

---

## 1. Product Overview

**DungeonForge** is a modular procedural dungeon generation framework for C#, delivered as an engine-independent generation core plus a Unity integration layer.

| Attribute | Value |
|---|---|
| Product type | Procedural Dungeon Generation Toolkit |
| Primary environment | 2D top-down dungeon |
| Product ambition | Advanced |
| Primary consumers | C#/.NET developers and Unity developers |
| Target platforms | Standalone .NET applications; Unity projects (2022.3 LTS and Unity 6) |

The framework must provide both:

- A standalone, engine-independent C# generation core.
- Unity integration, covering runtime generation and supporting editor tooling.

The core implementation must not depend on Unity APIs.

### 1.1 Design values

Correctness, determinism, modularity, runtime performance, testability, maintainability, Unity compatibility, and documentation quality. These are ordered ahead of feature breadth.

---

## 2. Product Goals

Developers using DungeonForge must be able to:

1. Generate procedural dungeons at runtime.
2. Configure generation algorithms and their parameters.
3. Compose multiple generation stages into custom pipelines.
4. Define room types and gameplay-oriented room roles.
5. Control dungeon topology and connectivity.
6. Define spatial and gameplay constraints.
7. Validate generated results.
8. Reproduce generated dungeons deterministically from a seed.
9. Integrate the framework into Unity projects.
10. Inspect and configure generation through Unity tooling.

The architecture must support future expansion without major changes to the core domain model.

---

## 3. Scope of Version 1.0

### 3.1 Included

- Independent C# generation core.
- Hybrid spatial representation (logical model + derived grid).
- Logical dungeon representation.
- Grid rasterization.
- Runtime generation.
- Configurable generation pipelines.
- Multiple room placement algorithms.
- Graph-based connectivity.
- Room classification and role assignment.
- Constraint system.
- Validation system.
- Deterministic random number generation.
- Seed-based reproducibility.
- Versioned serialization architecture.
- Unity runtime integration.
- Unity Editor tooling.
- Automated testing (unit, integration, determinism, multi-seed, performance).
- Documentation and examples.

### 3.2 Explicitly out of scope for 1.0

- 3D dungeon generation.
- Multiplayer synchronization and networking.
- Built-in combat or gameplay systems.
- A complete visual level editor.
- Built-in asset libraries.
- Advanced navigation or pathfinding integration.

Out-of-scope items must not be partially implemented "for later"; the architecture must merely remain extensible enough to accommodate them.

---

## 4. Core Architectural Decision — Hybrid Spatial Model

DungeonForge uses a **Hybrid Spatial Model**. Generation must not be fundamentally tied to a fixed grid.

### 4.1 Logical representation (authoritative)

The logical model describes the dungeon before rasterization and must support:

- Rooms represented by spatial boundaries or geometric descriptions.
- Room dimensions and positions.
- Room relationships.
- Connections and corridors.
- Dungeon topology (graph structure).
- Semantic room roles.
- Spatial constraints.

### 4.2 Grid representation (derived)

A separate rasterization stage converts the logical dungeon into a grid-based representation suitable for:

- Tilemaps.
- Grid-based placement.
- Tile-based collision.
- Navigation systems.
- Procedural decoration.

### 4.3 Rules

- The logical representation must remain independent of Unity.
- The grid is a **derived artifact**; it must never become the authority that generation mutates.
- Rasterization must be reproducible from the logical model plus configuration alone.
- Complex geometry abstractions must not be introduced before a concrete requirement exists.

---

## 5. Generation Architecture

Generation happens primarily at **runtime**.

### 5.1 Conceptual pipeline

1. Input configuration.
2. Random number generator initialization.
3. Logical layout generation.
4. Room placement.
5. Room relationship and graph construction.
6. Connection and corridor generation.
7. Room role assignment.
8. Constraint processing.
9. Spatial rasterization.
10. Validation.
11. Generation result construction.

This ordering is a conceptual baseline, not a hard-coded sequence: the pipeline must support replacing, reordering, and extending compatible stages.

### 5.2 Pipeline requirements

- Stages have explicit input/output contracts.
- A stage must be replaceable by a compatible alternative without modifying the runner.
- The runner must not depend on a stage's internal implementation.
- Stage execution must be deterministic given identical configuration, seed, and generator version.
- Failure reporting is a first-class output of the pipeline, not an exception-only path.

### 5.3 Anti-goals

A general-purpose plugin framework (dynamic discovery, external assemblies, versioned extension ABI) is explicitly **not** a 1.0 requirement. Composition is achieved through ordinary code (interfaces and constructors), not infrastructure.

---

## 6. Generation Algorithms

### 6.1 Room placement

- Random room placement.
- Binary Space Partitioning (BSP).

### 6.2 Organic layout generation

- Cellular automata.
- Random walk.

### 6.3 Graph and connectivity

- Minimum spanning tree (MST).
- Additional edges to create loops.
- Branching paths.
- Dead-end generation.

### 6.4 Algorithm composition rules

- Algorithms must be independent components where their responsibilities are separable.
- Algorithms with fundamentally different responsibilities must **not** be forced into a single universal interface.
- Every algorithm consumed by the pipeline must have a documented input/output contract.
- Every algorithm parameter that affects output must be exposed through configuration (§13 of the operating instructions).

---

## 7. Room Model

### 7.1 Semantic room roles

1.0 must support at minimum:

| Role | Meaning |
|---|---|
| Normal | Generic room |
| Start | Player entry point |
| Exit | Dungeon egress |
| Treasure | Reward room |
| Boss | Climactic encounter |
| Shop | Commerce room |
| Challenge | Optional high-difficulty room |

### 7.2 Requirements

- Role assignment must be separate from room geometry.
- A room's role must not dictate its spatial representation.
- Developers must be able to introduce custom roles without modifying the core library (role identity must be open for extension).
- Role assignment is a pipeline concern and must be replaceable.

---

## 8. Constraints and Validation

Constraints and validation are **separate responsibilities** and must not be merged.

### 8.1 Constraints — influence generation

Constraints steer or reject generation decisions. Examples:

- Minimum and maximum room dimensions.
- Minimum and maximum room count.
- Minimum corridor width.
- Required Start and Exit rooms.
- Required room roles.
- Minimum and maximum path length.
- Connectivity requirements.
- Spatial separation requirements.

### 8.2 Validation — evaluates the result

Validation inspects a produced dungeon. Examples:

- All required rooms exist.
- Required rooms are reachable.
- Connections are valid.
- No invalid overlaps exist.
- Spatial boundaries are respected.
- Rasterized output is consistent with the logical model.

### 8.3 Rules

- Validation failures must be reported explicitly and structurally (identifier, severity, subject, message).
- Invalid output must never be reported as a successful generation.
- Constraints must not perform validation work, and validators must not mutate the dungeon.
- Structured diagnostics are required; string-only error reporting is insufficient.

---

## 9. Deterministic Randomness

Deterministic generation is a fundamental requirement.

### 9.1 Requirements

- Explicit seed configuration.
- An independent random number generator abstraction (no direct use of `System.Random`, `UnityEngine.Random`, or any global random state).
- Reproducible output for identical seed, configuration, and generator version.
- A recorded generation algorithm/version identifier on every result.

### 9.2 Reproducibility scope

Guaranteed: identical seed + configuration + generator version produce identical results for the same library build on supported runtimes.

Not guaranteed: bitwise-identical output across different library versions. Generator version identifiers exist precisely so callers can detect such changes.

Limitations to cross-platform bitwise reproducibility (for example floating-point differences in future algorithms) must be documented where they apply.

---

## 10. Core Runtime Architecture

The core library must:

- Be pure C#.
- Be independent of Unity (no `UnityEngine`/`UnityEditor` references).
- Avoid global mutable state.
- Avoid hidden dependencies.
- Prefer composition over inheritance.
- Use explicit dependencies (constructor injection of collaborators, including RNG).
- Provide clear error reporting.
- Support automated testing outside Unity.
- Keep domain logic independent of infrastructure and presentation.

Unnecessary abstraction and over-engineering of small components are prohibited.

---

## 11. Unity Integration

Unity integration is a **separate layer** and must not contaminate the pure C# core.

### 11.1 Expected capabilities

- Runtime dungeon generation.
- Configuration through Unity-compatible assets where appropriate.
- Conversion of generated output into Unity representations.
- Tilemap integration.
- Editor inspection and configuration tools.
- Example scenes.

### 11.2 Unity compatibility verification

The development environment has **no Unity Editor installed**. Verification therefore uses:

1. Automated engine-independence checks (no Unity references in core; enforced in CI).
2. Structural validation of Unity package files.
3. Assembly Definition (asmdef) validation.
4. Unity package structure validation.
5. A manual Unity Editor verification checklist.

**Compatibility may not be reported as verified until the package has been tested in an actual supported Unity Editor version.** Structural checks must never be described as an Editor integration test.

---

## 12. Serialization

Generated dungeon data and generation configuration have **separate serialization responsibilities**.

### 12.1 Requirements

- Versioned serialized data.
- Explicit schema/version handling and version rejection policy.
- Configuration persistence.
- Generated dungeon output persistence.
- Forward-compatible design where practical.

### 12.2 Constraints

- A custom JSON parser or serializer must **not** be written from scratch.
- Serialization lives outside the domain core, behind an abstraction.
- `System.Text.Json` is the candidate for .NET tooling; its Unity compatibility implications must be evaluated (assembly availability, version conflicts, IL2CPP behavior).
- An unverified runtime dependency must not be introduced into the Unity package.
- The final decision and its trade-offs must be recorded in an ADR.

---

## 13. Framework and Toolchain Targets

| Concern | Target |
|---|---|
| Development and automated tests | `net10.0` |
| Engine-independent core | `netstandard2.1` |
| Unity integration | Must match the selected Unity API compatibility profile (.NET Standard 2.1) |

Rules:

- The core must not accidentally use APIs available only in .NET 10; `netstandard2.1` reference assemblies are the enforcement mechanism.
- The development environment may require .NET SDK 8 (compatibility checks) and .NET SDK 10 (primary builds). Both are installed and recorded.
- .NET 10 is the primary development SDK.
- Actual SDK and runtime versions used must be documented in the repository.

---

## 14. Repository Structure

Baseline layout (adjustable when justified, with deviations documented):

```text
DungeonForge/
├── src/
│   ├── DungeonForge.Core/
│   ├── DungeonForge.Generation/
│   ├── DungeonForge.Serialization/
│   ├── DungeonForge.Unity.Runtime/
│   └── DungeonForge.Unity.Editor/
├── tests/
│   ├── DungeonForge.Core.Tests/
│   ├── DungeonForge.Generation.Tests/
│   ├── DungeonForge.Integration.Tests/
│   └── DungeonForge.Performance.Tests/
├── samples/
├── docs/
│   ├── architecture/
│   ├── adr/
│   └── guides/
├── .github/
│   └── workflows/
├── DUNGEONFORGE_SPEC.md
├── OPENHANDS_INSTRUCTIONS.md
├── README.md
└── LICENSE
```

### 14.1 Layering rules

- `DungeonForge.Core` — domain model and primitives. No dependency on any other DungeonForge project.
- `DungeonForge.Generation` — pipeline, algorithms, RNG, constraints. Depends on Core only.
- `DungeonForge.Serialization` — versioned persistence. Depends on Core and Generation.
- `DungeonForge.Unity.Runtime` / `.Editor` — adapters only. May depend on the core projects; the core projects must never depend on them.
- Test projects may reference any project.

---

## 15. Testing Strategy

Testing is a first-class requirement.

### 15.1 Unit tests

Domain model, spatial operations, graph operations, constraints, validation, random number generation.

### 15.2 Integration tests

Complete generation pipelines, algorithm composition, rasterization, serialization round trips.

### 15.3 Determinism tests

- Same seed and configuration produce equivalent results (across repeated runs and separate processes).
- Different seeds can produce different layouts.
- The generator version is recorded on results.

### 15.4 Multi-seed tests

Generation is executed across multiple seeds and configurations, detecting: invalid layouts, disconnected rooms, unexpected exceptions, constraint violations, degenerate results.

### 15.5 Performance tests

BenchmarkDotNet where appropriate. Baselines must be **measured**, not invented; no fabricated performance claims.

### 15.6 Structural tests (Unity)

Engine-independence guards, asmdef validation, and package-structure validation, as described in §11.2.

---

## 16. Roadmap

Milestones are completed incrementally with explicit acceptance criteria. **M1 must not begin until explicitly authorized.**

### M0 — Project Foundation
Repository inspection and initialization; project structure; SDK/toolchain setup; target framework decisions; initial CI pipeline; ADRs; build and test infrastructure; documentation foundation.

### M1 — Core Domain Model
Logical dungeon model; room model; spatial primitives; connection model; graph representation.

### M2 — Generation Infrastructure
Deterministic RNG; pipeline contracts; generation configuration; generation result model.

### M3 — Initial Generation Algorithms
Random room placement; BSP; basic connectivity.

### M4 — Graph and Organic Generation
MST; additional edges; branching; dead ends; cellular automata; random walk.

### M5 — Constraints and Validation
Constraint processing; validation framework; generation failure reporting.

### M6 — Rasterization and Serialization
Logical-to-grid conversion; versioned serialization; round-trip tests.

### M7 — Unity Integration and Tooling
Unity runtime adapter; Tilemap integration; editor tooling; example scenes; manual Unity verification.

### 16.1 Milestone acceptance rule

A milestone is complete only when: its code builds, its tests pass, its acceptance criteria are demonstrably met, and a completion report has been delivered. A milestone may not be reported complete on the basis of compiling code alone.

---

## 17. Architecture Decision Records

Consequential decisions are recorded under `docs/adr/`. At minimum:

1. Hybrid spatial model.
2. Runtime generation.
3. Pure C# core (engine independence).
4. Target framework strategy.
5. Unity compatibility verification strategy.
6. Serialization strategy.
7. Deterministic RNG.
8. Pipeline architecture.
9. Repository structure.

Additional required records: build/toolchain strategy and testing/quality-gate strategy.

Every ADR must contain: **Context, Problem, Alternatives considered, Decision, Consequences (positive and negative), Known limitations, Status**.

---

## 18. Version 1.0 Definition of Done

1. Core generates dungeons at runtime with no Unity dependency (verified by automated guard).
2. Random placement, BSP, MST-based connectivity, cellular automata, and random walk are implemented and tested.
3. Constraints and validation are separate, both implemented, with structured diagnostics.
4. Rasterization produces a grid consistent with the logical model, verified by tests.
5. Determinism is verified across seeds, repeated runs, and separate processes.
6. Versioned serialization round-trips configuration and output.
7. Unity runtime and editor integration exist as a separate layer with a documented manual verification checklist.
8. Unit, integration, determinism, multi-seed, and performance test suites exist and pass.
9. Public APIs and algorithms are documented; examples are executable and reproducible.
10. ADRs cover all consequential decisions; the specification remains consistent with the code.

---

## 19. Glossary

| Term | Definition |
|---|---|
| Logical dungeon | Engine-independent graph/geometry description produced by generation. |
| Grid / raster | Tile-indexed representation derived from the logical dungeon. |
| Stage | A unit of pipeline work with an explicit input/output contract. |
| Pipeline | An ordered composition of stages producing a generation result. |
| Constraint | A rule that influences generation decisions. |
| Validation | Post-generation evaluation producing structured diagnostics. |
| Diagnostic | Structured record of a problem (identifier, severity, subject, message). |
| Generator version | Identifier recorded on results to detect output-affecting changes. |
| Determinism | Identical seed + configuration + version ⇒ identical result. |
