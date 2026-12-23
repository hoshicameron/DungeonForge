# Changelog

All notable changes to DungeonForge are documented here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project adheres to
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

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

### Notes

- No generation functionality is implemented yet. Domain code starts at M1.
- Unity compatibility is structurally validated only; it has not been tested inside a Unity Editor.

## [0.1.0] - 2026-12-23

Initial repository scaffolding (M0). No published artifacts.
