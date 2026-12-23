# ADR-0010: Build and Toolchain Strategy

| Field | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-23 |
| Decision scope | Build configuration and dependencies |

## Context

The project must build reproducibly on developer machines and in CI, with a small, auditable dependency set and
warnings that do not silently accumulate.

## Problem

Unpinned SDKs, floating package versions, and per-project property duplication produce builds that differ between
environments. Loose warning settings let quality issues rot.

## Alternatives considered

1. **Per-project properties, floating versions.** Flexible, but not reproducible.
2. **Central build properties + central package management + pinned SDK (chosen).**
3. **Adding a build framework (Nuke/Cake) or a third-party analyzer suite.** Rejected for 1.0: extra dependency and
   maintenance without a demonstrated need.

## Decision

- `global.json` pins SDK 10.0.405 (`rollForward: latestFeature`); SDK 8.0.428 is installed for compatibility builds.
- `Directory.Build.props` centralizes: `LangVersion 12.0`, `Nullable enable`, `ImplicitUsings disable`,
  `Deterministic true`, `TreatWarningsAsErrors true`, `EnableNETAnalyzers true`, `AnalysisLevel latest`, version and
  licence metadata.
- `Directory.Packages.props` enables Central Package Management; all package versions are declared once.
- `tests/Directory.Build.props` inherits the root settings and disables *design/style* analyzers for test code while
  keeping compiler warnings as errors. Rationale: CA1xxx design rules target shipped API shape and produce noise on
  test naming; the compiler still fails the build on real defects.
- `GenerateDocumentationFile` is enabled for the library projects, so undocumented public API surfaces as a build
  failure — public API documentation is a requirement, not a preference.
- `ContinuousIntegrationBuild` is enabled in CI to keep builds path-deterministic.
- Dependencies are limited to: NUnit, NUnit3TestAdapter, Microsoft.NET.Test.Sdk (tests), BenchmarkDotNet (benchmarks),
  and — from M6 — `System.Text.Json` in `DungeonForge.Serialization` only (ADR-0006).

## Consequences

### Positive

- One place to change versions; no version drift between projects.
- Undocumented public APIs and compiler warnings break the build immediately.
- CI and local builds use identical settings.

### Negative

- Central settings can be inconvenient for a project that genuinely needs to differ.
- `TreatWarningsAsErrors` with analyzers enabled raises the cost of adding new APIs (intended).

## Known limitations

- No lock file (`packages.lock.json`) yet; transitive resolution may still drift. Revisit if reproducibility issues
  appear.
- No `dotnet format --verify-no-changes` gate yet; formatting is guided by `.editorconfig` but not enforced in CI.

## Status

Accepted.
