# ADR-0011: Testing and Quality Gates

| Field | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-23 |
| Decision scope | Quality assurance |

## Context

Correctness and determinism are the product's core promises, and the Unity layer cannot be exercised in this
environment. Tests are therefore the primary evidence that the framework works.

## Problem

Ad-hoc tests (only happy paths, no determinism coverage, no structural checks) would let the two most valuable
properties — reproducibility and layering — regress silently.

## Alternatives considered

1. **Unit tests only.** Cheap, but misses composition failures and layering drift.
2. **Unit + integration tests.** Better, but determinism and structural invariants still unguarded.
3. **Layered suites with structural guards in CI (chosen).**

## Decision

Test kinds and their owners:

| Suite | Purpose |
|---|---|
| `Core.Tests` | Domain model, spatial and graph operations, constraints, validation, RNG |
| `Generation.Tests` | Algorithms, pipeline behaviour, plus dependency-boundary guards |
| `Integration.Tests` | Full pipelines, rasterization, serialization round trips, repository/Unity structure, ADR format |
| `Performance.Tests` | BenchmarkDotNet baselines (console app, not `dotnet test`) |

Mandatory test classes of work:

- **Determinism**: same seed + configuration ⇒ equivalent results, including across separate processes; different
  seeds can differ; generator version is recorded.
- **Multi-seed property/invariant tests**: many seeds and configurations, asserting no exceptions, no disconnected
  rooms, no constraint violations, no degenerate output.
- **Regression**: golden/reference outputs for fixed seeds, updated deliberately with a version bump.
- **Structural**: engine independence, dependency boundaries, Unity asmdef/package structure, repository layout, ADR
  template conformance.

Quality gates (all must pass before a milestone is reported complete):

1. `dotnet build -c Release -warnaserror` succeeds.
2. `dotnet test -c Release` passes.
3. Structural guards pass (they are ordinary tests).
4. Milestone acceptance criteria are demonstrably met, with evidence in the report.

Mocks are avoided in favour of real implementations; where a test double is unavoidable, the justification must be
recorded in the test itself.

## Consequences

### Positive

- Layering and determinism regressions fail the build, not a review.
- Test kinds are separated, so failures are easier to attribute.

### Negative

- Multi-seed suites can become slow; they must be bounded (curated seed sets) rather than exhaustive.
- Structural tests couple to repository layout, so layout changes require test updates (accepted: the layout is
  deliberate).

## Known limitations

- No code-coverage gate yet; coverage will be measured once there is behaviour to cover (M1 onward).
- No mutation testing.
- Unity behaviour cannot be tested here at all (ADR-0005).

## Status

Accepted.
