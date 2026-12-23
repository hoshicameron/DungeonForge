# Audit remediation status

Status of every finding in the [v1.0.0 findings register](findings-register.md) after 1.1.0. The register is the
authoritative description of each finding; this file records only what happened to it and where the evidence is.

| Finding | Severity | Status | Where |
|---|---|---|---|
| AUD-001 | High | **Fixed** | asmdefs for `DungeonForge.Core`, `.Generation`, `.Serialization` (`noEngineReferences: true`); `AssemblyDefinitionValidator` rejects unresolvable references (PR #11) |
| AUD-002 | High | **Fixed** | `IsExternalInit` shim moved into `src/DungeonForge.Core/Compatibility/`; `StandaloneCompiler` compiles each library outside the repository so a recurrence fails CI |
| AUD-003 | High | **Fixed** | `src/package.json`, `tools/DungeonForge.Package`, reproducible archive, `unity-package` CI job, [installation guide](../guides/installation.md), ADR-0024 |
| AUD-004 | Medium | **Fixed** | `DungeonGeneratorBehaviour.Generate()` returns `false` and logs instead of throwing on invalid configuration (PR #11) |
| AUD-005 | Medium | **Fixed** | `DungeonRoomSpawner.Clear()` tracks and destroys what it spawned; `Spawn` clears first (PR #11) |
| AUD-006 | Medium | **Fixed** | `DungeonRolePrefab(string, GameObject)` constructor and `Prefabs` setter (PR #11) |
| AUD-007 | Medium | **Fixed** | `RequiredRole` minimum room count; one-room dungeons succeed (PR #12) |
| AUD-008 | Medium | **Fixed** | `BspPlacementSettings.MaxDepth` is a floor, not a cap (PR #12) |
| AUD-009 | Medium | **Fixed** | troubleshooting table names real identifiers; `DiagnosticIdentifierDocumentationTests` enforces it |
| AUD-010 | Medium | **Fixed** | wall pass dilates from floor (4.7× at 64×48, 3.1× at 800×600); benchmarks cover three sizes with memory diagnostics (PR #12) |
| AUD-011 | Medium | **Open — blocked** | needs a Unity Editor. Checklist ready in [unity-verification.md](../guides/unity-verification.md); README still says *not verified* |
| AUD-012 | Medium | **Deferred to 2.0** | ADR-0013 deliberately keeps the rejected dungeon. Adding `ValidatedDungeon` is a breaking API change, scheduled with the next major. Documented on `GenerationResult.Dungeon` |
| AUD-013 | Low | **Fixed** | corridor-width prose corrected in `RasterizationSettings` and ADR-0020 (PR #12) |
| AUD-014 | Low | **Fixed** | `DungeonRenderPlan` caches its read-only views (PR #12) |
| AUD-015 | Low | **Fixed** | `DungeonTilemapPainter.Clear()` clears only painted cells; `ClearAll()` remains for the whole tilemap (PR #11) |
| AUD-016 | Low | **Fixed** | `GenerationPipelineBuilder.Build` rejects duplicate stage identifiers (PR #12) |
| AUD-017 | Low | **Fixed** | a constraint rejecting without a diagnostic throws (PR #12) |
| AUD-018 | Low | **Fixed** | fingerprints for all four placers (PR #12) |
| AUD-019 | Low | **Partially fixed** | `v1.1.0` tag and GitHub release published with the archive and manifest, and the published asset re-downloads to the recorded SHA-256. Repository description and topics are **not** set: the available credential is an installation token without permission to edit repository metadata (`PATCH /repos/...` returns `Resource not accessible by integration`). Needs a token with `administration: write`, or a human edit in the repository settings |
| AUD-020 | Low | **Fixed** | unused `DungeonForge.Serialization` reference removed from the runtime asmdef (PR #11) |
| AUD-021 | Low | **Fixed** | preview window reads a `DungeonGenerationSettings` asset, falling back to defaults (PR #11) |
| AUD-022 | Low | **Fixed** | `build/IsExternalInit.cs` no longer exists, so nothing tracked lives under an ignored `build/` |
| AUD-023 | Low | **Fixed** | v1.0.0 report corrected to six validators plus the composite |

## Summary

| Status | Count |
|---|---|
| Fixed | 20 |
| Partially fixed — needs a credential with repository admin | 1 (AUD-019) |
| Open — blocked on an environment with Unity | 1 (AUD-011) |
| Deferred by design to the next major | 1 (AUD-012) |

## Notes on what "fixed" means here

- **Verified by a test.** Most rows have a regression test named after the finding in
  `tests/DungeonForge.Generation.Tests/AuditRegressionTests.cs`, `tests/DungeonForge.Integration.Tests/`, or
  `tests/DungeonForge.Unity.Compatibility.Tests/`. Those tests fail if the behaviour regresses.
- **Verified by a structural check.** AUD-001, AUD-002, and AUD-003 are enforced by `AssemblyDefinitionValidator`,
  `StandaloneCompiler`, and `UnityPackageBuildTests` rather than by behaviour tests, because the failure they guard
  against is structural.
- **Not verified.** Nothing in this table was checked in a Unity Editor. AUD-011 stays open until it is, and the
  README continues to say Unity runtime compatibility is not verified.
