# Release checklist

The steps that produce a release, in order. Everything except the Unity Editor checks runs here; those are marked.

## 1. Version

- [ ] `<Version>` in `Directory.Build.props` is the release version.
- [ ] `src/package.json` declares the same version. A mismatch fails `PackagePlanFactory.Create` and
      `UnityPackageBuildTests.PackagePlan_ManifestCarriesTheRepositoryVersion`.
- [ ] `CHANGELOG.md` has a dated section for the version; the `[Unreleased]` section is empty afterwards.
- [ ] If generation output changed, `GeneratorVersion.CurrentValue` was bumped and the change is stated in the
      changelog (ADR-0007). Package version and generator version are independent.

## 2. Verification

```bash
dotnet build --configuration Release -warnaserror
dotnet test  --configuration Release
dotnet run --project samples/DungeonForge.Sample -c Release -- --seed 7
dotnet run --project tools/DungeonForge.Package -- --output artifacts
```

- [ ] Build: zero warnings, zero errors.
- [ ] Tests: all pass, including determinism fingerprints.
- [ ] Sample: prints a fingerprint and reports `Reload produced an identical dungeon and grid.`
- [ ] Package: `Package verified.`, standalone compilation `ok`.

## 3. Benchmarks

```bash
dotnet run --project tests/DungeonForge.Performance.Tests -c Release -- --filter '*' --job short
```

- [ ] Run, and record the numbers in the release report. Do not invent or carry over numbers from a previous run
      (`DUNGEONFORGE_SPEC.md` §15.5).

## 4. Artifact

- [ ] `artifacts/DungeonForge-<version>.zip` exists and its SHA-256 is recorded in the release notes.
- [ ] The archive is reproducible: rebuild and compare the hash. A difference means the build is not deterministic.
- [ ] `artifacts/DungeonForge/PACKAGE-MANIFEST.txt` is attached or quoted so a user can verify a download.

## 5. Tag and publish

- [ ] Merge to `main`.
- [ ] Tag `v<version>` on the merge commit and push the tag. The tag is the version pin users install with
      `?path=src#v<version>`.
- [ ] Create the GitHub release with the zip, the manifest, and the SHA-256.
- [ ] Confirm the CI `unity-package` job produced the same artifact.

## 6. Unity Editor verification (manual, cannot be done here)

- [ ] Execute `docs/guides/unity-verification.md` for Unity 2022.3 LTS and Unity 6.
- [ ] Record the result in that file's table.
- [ ] Only then may the README describe Unity compatibility as verified. Until then it stays
      **not verified** (`DUNGEONFORGE_SPEC.md` §11.2).

## 7. After release

- [ ] Open `[Unreleased]` in `CHANGELOG.md`.
- [ ] Bump `<Version>` and `src/package.json` to the next development version, or leave them at the release version
      until the next release is cut.
- [ ] Update the audit remediation table if the release closed findings.
