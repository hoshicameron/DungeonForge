# ADR-0024: Distribution and Packaging

| Field | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-23 |
| Decision scope | Packaging, versioning, and delivery of the framework |
| Related | ADR-0009 (repository structure), ADR-0023 (stub-compiled verification), AUD-003 |

## Context

The v1.0.0 audit found that DungeonForge had no distribution mechanism at all (AUD-003). The Unity sources existed as a
folder of `.cs` files with no `package.json`, no assembly definitions for the engine-independent libraries, and no way
to install the framework other than copying files by hand. A framework that cannot be installed is not a framework.

Two constraints shape the decision:

1. **The Unity adapter is the product.** The engine-independent core is valuable on its own, but the reason to use
   DungeonForge is run-time dungeon generation in a Unity project.
2. **No Unity Editor in this environment.** Any packaging scheme whose correctness can only be seen inside Unity cannot
   be verified here, so the scheme has to be checkable from the command line.

## Problem

How should DungeonForge be packaged, versioned, and delivered so that a Unity project can install a known version and
so that the released artifact can be shown to match the tested source?

## Alternatives considered

**A. NuGet packages only.** Publish `DungeonForge.Core`, `.Generation`, `.Serialization` as NuGet packages and let users
copy the Unity adapter by hand.
*Rejected.* Unity does not consume NuGet natively, and the adapter — the part users actually need — would still be
manual. It also creates a second version pipeline to keep in sync.

**B. `.unitypackage` export.** Ship the classic Unity asset package.
*Rejected.* It cannot be produced without an Editor, and it copies loose files into `Assets/`, so upgrades overwrite
user modifications and there is no package identity or version for Unity to reason about.

**C. Unity Package Manager (UPM) package, published to a registry.** The conventional route for a Unity library.
*Rejected as the only route.* Publishing to a scoped registry (OpenUPM or a private npm registry) adds an external
dependency and an account that this project does not control. It can be added later without changing the package.

**D. UPM package built from `src/`, installable from git, and shipped as a reproducible archive.** *(chosen)*

## Decision

DungeonForge ships as a single UPM package named `com.dungeonforge.runtime`, whose root is the repository's `src/`
folder.

1. **One layout, two install routes.** `src/package.json` makes `https://github.com/hoshicameron/DungeonForge.git?path=src#<tag>`
   a valid UPM source. The release archive contains exactly the same layout, so both routes produce the same six
   assemblies.
2. **One version.** `<Version>` in `Directory.Build.props` is authoritative; `src/package.json` must match it. The
   packager refuses to build when they disagree, and a test enforces the match.
3. **The package is assembled by a tool, not by hand** (`tools/DungeonForge.Package`). The tool:
   - validates every `.asmdef` reference against a real assembly definition (AUD-001);
   - assembles the layout from the same files CI builds, so there is no second copy to drift;
   - compiles each engine-independent library in a temporary directory **outside** the repository, where
     `Directory.Build.props` cannot apply — the exact situation Unity is in (AUD-002);
   - writes a per-file hash manifest and a zip whose entries are sorted and timestamped 1980-01-01, so the same input
     yields the same SHA-256.
4. **Serialization stays optional.** `DungeonForge.Serialization` and `DungeonForge.Unity.Editor.Json` carry a
   `DUNGEONFORGE_SERIALIZATION` define constraint, because Unity does not ship `System.Text.Json`. Users who do not need
   JSON persistence never see those assemblies.
5. **No NuGet publication in 1.x.** The libraries remain `IsPackable=false`. If non-Unity consumers appear, publishing
   them is additive: the assemblies, targets, and version already exist.

## Advantages

- Installation is one URL, and the version is pinned by a git tag.
- The released artifact is reproducible and hash-checkable, so "this zip matches this commit" is verifiable rather than
  asserted.
- The standalone compilation step catches the failure mode that a Unity user would otherwise hit first and understand
  least.
- No external registry, account, or publishing credential is required to ship.

## Disadvantages

- Git-URL installs require Unity to fetch the whole repository; `?path=src` limits what is imported but not what is
  downloaded.
- Tags are the version pin, so a mistyped tag installs an older package silently. Mitigated by documenting the tag and
  by the changelog.
- The package still cannot be validated inside Unity here. Structural validation is necessary but not sufficient; the
  manual checklist in `docs/guides/unity-verification.md` remains outstanding.

## Known limitations

- The package has not been opened in a Unity Editor. Structural validation is necessary but not sufficient
  (`DUNGEONFORGE_SPEC.md` §11.2); the manual checklist remains outstanding.
- No Unity sample scene ships: scenes are binary-ish YAML with `.meta` GUIDs, and hand-authoring one without an Editor
  would produce an asset nobody verified. The setup guide is the substitute.
- NuGet publication is out of scope for 1.x, so non-Unity C# consumers must build from source.
- A git-URL install downloads the whole repository even though only `src/` is imported.

## Consequences

- `src/` is both a build input and a package root: adding a library means adding it to the packager's folder table.
- `src/package.json` must be bumped with every release. A test fails if it lags behind `<Version>`.
- The generator version (`GeneratorVersion`) and the package version move independently: the former describes output
  compatibility, the latter describes the release.
- Release steps are documented in `docs/guides/release-checklist.md`.

## Status

Accepted. Implemented in 1.1.0: `src/package.json`, `tools/DungeonForge.Package`, the CI job `unity-package`, and
`UnityPackageBuildTests`. Unity Editor verification is outstanding.
