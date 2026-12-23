# AGENTS.md

Repository-specific knowledge for agents working on DungeonForge. Read `OPENHANDS_INSTRUCTIONS.md` for governance and
`DUNGEONFORGE_SPEC.md` for the product baseline; this file only records what is easy to get wrong.

## Environment

```bash
export DOTNET_ROOT=/usr/local/dotnet
export PATH=$DOTNET_ROOT:$PATH
export DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1
export SatelliteResourceLanguages=en
```

`global.json` pins SDK 10.0.405; SDK 8.0.428 is also installed for the `netstandard2.1` compatibility build. Without
`DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1` the ICU-less container breaks `dotnet test`.

## Commands

| Task | Command |
|---|---|
| Build (warnings are errors) | `dotnet build -c Release -warnaserror` |
| Test | `dotnet test -c Release` |
| Sample smoke test | `dotnet run --project samples/DungeonForge.Sample -c Release -- --seed 7` |
| Benchmarks (3 iterations, noisy) | `dotnet run --project tests/DungeonForge.Performance.Tests -c Release -- --filter '*' --job short` |
| Build + verify the Unity package | `dotnet run --project tools/DungeonForge.Package -c Release -- --output artifacts` |

The benchmark run takes several minutes; start it in the background and poll the log rather than blocking a command.

## Things that bite

- **`Directory.Build.props` applies to every project in the tree**, including the Unity libraries. That is why
  `IsExternalInit` lives in `src/DungeonForge.Core/Compatibility/` and why `StandaloneCompiler` compiles the libraries
  in a temporary directory *outside* the repository. A file that only builds because of repository infrastructure is a
  bug that Unity users find first.
- **The Unity projects are not in the solution.** `src/DungeonForge.Unity.*` are compiled by Unity, and in CI by
  `tests/DungeonForge.Unity.Compatibility.Tests` against stubs. Adding a Unity type to a library project breaks
  `EngineIndependenceTests`.
- **Version lives in two places.** `<Version>` in `Directory.Build.props` and `version` in `src/package.json` must match;
  `PackagePlanFactory.Create` throws and `UnityPackageBuildTests` fails when they do not.
- **`GeneratorVersion` is separate from the package version.** Bump it only when generation output changes (ADR-0007),
  and say so in the changelog.
- **Documentation quoting a diagnostic identifier is tested.** `DiagnosticIdentifierDocumentationTests` fails if
  `README.md` or `docs/guides/` name an identifier the source does not define. The changelog is exempt, because it
  records identifiers that were removed.
- **Never `git reset --hard` with uncommitted work.** Untracked files survive; modifications to tracked files do not.

## Layout

```text
src/                  UPM package root (package.json) and the six assemblies
tools/DungeonForge.Package/   package builder and verifier
tests/                Core, Generation, Serialization, Integration, Unity.Compatibility, Performance
docs/{adr,architecture,guides,reports,audits}
```

## Conventions

- Public members need XML docs; the build fails otherwise (`GenerateDocumentationFile` + `TreatWarningsAsErrors`).
- New architectural decisions get an ADR from `docs/adr/README.md`, including the template sections
  `AdrDocumentationTests` enforces.
- Claims in docs are labelled **Verified**, **Structurally validated**, **Assumed**, or **Not tested**. Unity Editor
  behaviour is **not verified** in this environment; do not describe it otherwise.
