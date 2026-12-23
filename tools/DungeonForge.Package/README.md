# DungeonForge.Package

Builds and verifies the distributable Unity package. See
[ADR-0024](../../docs/adr/ADR-0024-distribution-and-packaging.md) for why it exists.

```bash
dotnet run --project tools/DungeonForge.Package -- --output artifacts
```

Output:

```text
artifacts/
  DungeonForge/                  # the package, ready to add from disk
    package.json
    PACKAGE-MANIFEST.txt         # SHA-256 and size per file
    DungeonForge.Core/ ...
  DungeonForge-<version>.zip     # the same layout under a DungeonForge/ prefix
```

## What it checks

| Step | Failure it catches |
|---|---|
| Assembly-definition graph | A `.asmdef` referencing an assembly that does not exist, a name that does not match its file, an engine-independent library that does not declare `noEngineReferences`, an editor assembly that is not editor-only (AUD-001) |
| Layout assembly | A library folder with no sources, a missing `README`/`LICENSE`, a manifest version that disagrees with `Directory.Build.props` |
| Standalone compilation | A source file that only compiles because of repository build infrastructure Unity never sees — the `IsExternalInit` shim, for example (AUD-002) |
| Archive | Non-reproducible releases: entries are sorted and timestamped 1980-01-01, so the SHA-256 is stable |

The standalone compilation step builds each engine-independent library in a temporary directory outside the repository,
with `Directory.Build.props` out of scope. `DungeonForge.Serialization` is built with a `System.Text.Json` reference and
project references to the two libraries it uses, mirroring the package's assembly graph.

## Options

| Option | Effect |
|---|---|
| `--repository <path>` | Repository root. Defaults to walking up from the working directory to the folder holding `DungeonForge.sln`. |
| `--output <path>` | Output directory. Defaults to `artifacts`. |
| `--skip-compile` | Skips the standalone compilation step. Faster, and weaker: only use it when iterating on the layout. |
| `--help` | Usage. |

Exit code is 0 only when every step passes; every problem is printed as `error: ...`.

## Tests

`tests/DungeonForge.Integration.Tests/UnityPackageBuildTests.cs` runs the same code in CI: layout completeness, no build
output in the package, manifest version agreement, asmdef validation over the written package, reproducible archives,
and the engine-independence guard.

These are structural checks. They do not prove the package works in Unity — that still requires the manual checklist in
`docs/guides/unity-verification.md` (`DUNGEONFORGE_SPEC.md` §11.2).
