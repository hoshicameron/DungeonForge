# Architecture Decision Records

Consequential architectural decisions for DungeonForge. Each record follows the template required by
`DUNGEONFORGE_SPEC.md` §17 (Context, Problem, Alternatives considered, Decision, Consequences, Known limitations,
Status). Template conformance is enforced by `tests/DungeonForge.Integration.Tests/AdrDocumentationTests.cs`.

| ADR | Title | Status |
|---|---|---|
| [ADR-0001](ADR-0001-hybrid-spatial-model.md) | Hybrid spatial model | Accepted |
| [ADR-0002](ADR-0002-runtime-generation.md) | Runtime generation | Accepted |
| [ADR-0003](ADR-0003-pure-csharp-core.md) | Pure C# engine-independent core | Accepted |
| [ADR-0004](ADR-0004-target-framework-strategy.md) | Target framework strategy | Accepted |
| [ADR-0005](ADR-0005-unity-verification-strategy.md) | Unity compatibility verification strategy | Accepted |
| [ADR-0006](ADR-0006-serialization-strategy.md) | Serialization strategy | Accepted |
| [ADR-0007](ADR-0007-deterministic-rng.md) | Deterministic random number generation | Accepted |
| [ADR-0008](ADR-0008-pipeline-architecture.md) | Pipeline architecture | Accepted |
| [ADR-0009](ADR-0009-repository-structure.md) | Repository structure | Accepted |
| [ADR-0010](ADR-0010-build-and-toolchain-strategy.md) | Build and toolchain strategy | Accepted |
| [ADR-0011](ADR-0011-testing-and-quality-gates.md) | Testing and quality gates | Accepted |
| [ADR-0012](ADR-0012-domain-model-shape.md) | Domain model shape | Accepted |
| [ADR-0013](ADR-0013-diagnostics-and-result-contract.md) | Diagnostics and generation result contract | Accepted |
| [ADR-0014](ADR-0014-room-placement-strategies.md) | Room placement strategies | Accepted |
| [ADR-0015](ADR-0015-assembly-and-connectors.md) | Dungeon assembly and the connector contract | Accepted |
| [ADR-0016](ADR-0016-connectivity-strategy.md) | Connectivity strategy: spanning tree plus loops | Accepted |
| [ADR-0017](ADR-0017-cave-style-layouts.md) | Cave-style layouts: cellular automata and random walk | Accepted |
| [ADR-0018](ADR-0018-constraints-and-validation.md) | Constraints and validation are different mechanisms | Accepted |
| [ADR-0019](ADR-0019-role-assignment.md) | Role assignment is a stage, not a placer concern | Accepted |
| [ADR-0020](ADR-0020-rasterization.md) | Rasterization is a derived artifact, not a pipeline stage | Accepted |
| [ADR-0021](ADR-0021-serialization.md) | Versioned JSON with System.Text.Json | Accepted |
| [ADR-0022](ADR-0022-unity-render-plan-boundary.md) | Unity consumes a render plan, not the generator | Accepted |
| [ADR-0023](ADR-0023-stub-compiled-unity-verification.md) | Compiling the Unity adapter against a stub API surface | Accepted |
| [ADR-0024](ADR-0024-distribution-and-packaging.md) | Distribution: a UPM package built from `src/`, installable from git, shipped as a reproducible archive | Accepted |

## Conventions

- Filename: `ADR-NNNN-kebab-case-title.md`, numbered sequentially.
- Status values: `Proposed`, `Accepted`, `Superseded by ADR-NNNN`, `Deprecated`.
- A decision that changes behaviour of generation output must state whether the generator version changes.
- ADRs are not edited to hide history: superseding records are added instead.
