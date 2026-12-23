# Installing DungeonForge in Unity

DungeonForge is distributed as a Unity package (`com.dungeonforge.runtime`). It contains the engine-independent
libraries, the Unity runtime adapter, and the editor tools. You do not need to copy `.cs` files into your project.

| Requirement | Value |
|---|---|
| Unity | 2022.3 LTS or Unity 6 |
| Scripting backend | Any; API compatibility level **.NET Standard 2.1** |
| Serialization (optional) | `System.Text.Json` 8.x and the `DUNGEONFORGE_SERIALIZATION` define |

Generation itself has no dependencies beyond the .NET Standard 2.1 profile that Unity ships with. JSON persistence is
opt-in (see [Serialization](#serialization-is-optional)).

## Install

Pick one route. All three produce the same six assemblies.

### 1. From git (recommended)

Window > Package Manager > **+** > *Add package from git URL*:

```text
https://github.com/hoshicameron/DungeonForge.git?path=src#v1.1.0
```

Add the `#v1.1.0` tag to pin a release. Without it you track `main`, which may contain unreleased changes. Unity caches
the package per URL, so bumping the tag is what triggers an update.

If you use `Packages/manifest.json` directly:

```json
{
  "dependencies": {
    "com.dungeonforge.runtime": "https://github.com/hoshicameron/DungeonForge.git?path=src#v1.1.0"
  }
}
```

### 2. From a release archive

Download `DungeonForge-<version>.zip` from the GitHub releases page and either:

- Window > Package Manager > **+** > *Add package from disk*, then select the `package.json` inside the extracted folder;
  or
- extract the archive into `Assets/`, which gives you `Assets/DungeonForge/...` — the same layout, imported as project
  assets instead of as an immutable package.

Adding it as a package (first option) is preferable: Unity keeps it read-only, so local edits cannot silently diverge
from the released code.

### 3. Build it yourself

The release archive is produced by a tool in this repository, not by hand:

```bash
dotnet run --project tools/DungeonForge.Package -- --output artifacts
```

It checks the assembly-definition graph, assembles the layout, compiles each engine-independent library with no
repository build infrastructure in scope (the Unity situation), and writes `artifacts/DungeonForge/` plus a zip with a
SHA-256 you can compare against the release notes. See [ADR-0024](../adr/ADR-0024-distribution-and-packaging.md).

## What you get

| Assembly | Where | Purpose |
|---|---|---|
| `DungeonForge.Core` | runtime | Domain model: dungeons, rooms, connections, grid geometry, diagnostics |
| `DungeonForge.Generation` | runtime | RNG, pipeline, placement algorithms, constraints, validation, rasterization, render plan |
| `DungeonForge.Serialization` | runtime | Versioned JSON (requires `System.Text.Json`) |
| `DungeonForge.Unity.Runtime` | runtime | `DungeonGeneratorBehaviour`, `DungeonGenerationSettings`, `DungeonTilemapPainter`, `DungeonRoomSpawner` |
| `DungeonForge.Unity.Editor` | editor | `Tools > DungeonForge > Dungeon Preview` window |
| `DungeonForge.Unity.Editor.Json` | editor | JSON export for the preview window |

The three engine-independent assemblies declare `noEngineReferences: true`, so they compile without `UnityEngine` at
all. That is enforced in CI, not just documented.

## First dungeon

1. Create an empty GameObject, add **Dungeon Generator** (`DungeonGeneratorBehaviour`).
2. In its *Settings* field, create a `DungeonGenerationSettings` asset (Assets > Create > DungeonForge > Generation
   Settings) and set a seed, bounds, and room counts.
3. Add a **Dungeon Tilemap Painter** to the same GameObject and assign a target `Tilemap` plus floor, wall, and
   door tiles.
4. Press Play. The behaviour generates on `Start`, logs structured diagnostics if generation fails, and exposes the
   result as `Plan` (tiles and room spawns) for the painter and spawner.

A full walkthrough, including a bootstrap script and coordinate mapping, is in
[unity-integration.md](unity-integration.md). That file also ships inside the package as
`Documentation~/unity-integration.md`.

## Serialization is optional

`DungeonForge.Serialization` needs `System.Text.Json`, which Unity does not ship. If you do not need JSON persistence,
ignore it: nothing else references it.

To enable it:

1. Add `System.Text.Json` (and its dependencies) to `Assets/Plugins/`, for example with NuGetForUnity.
2. Add `DUNGEONFORGE_SERIALIZATION` to *Project Settings > Player > Scripting Define Symbols*.

Both `DungeonForge.Serialization` and `DungeonForge.Unity.Editor.Json` are gated on that define, so without it they are
skipped instead of failing to compile.

## Verify the install

1. The Console shows no compile errors and no `asmdef` errors.
2. *Tools > DungeonForge > Dungeon Preview* opens a window that generates an ASCII dungeon from the current settings.
3. Press Play: the tilemap fills with floor and wall tiles.

If something is wrong, see [Troubleshooting](#troubleshooting).

## Troubleshooting

| Symptom | Cause | Fix |
|---|---|---|
| `The type or namespace name 'DungeonForge' could not be found` | Only part of the package was copied into `Assets/` | Install the whole package folder, not selected subfolders |
| `Assembly ... will not be compiled, because it has no scripts` | An empty folder was imported (Unity ignores folders with no scripts) | Harmless; remove the empty folder |
| `The type or namespace name 'JsonSerializer' could not be found` | `DUNGEONFORGE_SERIALIZATION` defined without `System.Text.Json` present | Add the package, or remove the define |
| Generation fails with `role:exit` | You asked for a single-room dungeon with the default validator set | Expected: an exit needs two rooms. Raise `roomCount` |
| `DungeonGeneratorBehaviour` logs `generation failed` with diagnostics | Constraints or validation rejected every attempt | Read the diagnostics; they name the failing validator and value |

## Versioning

The package version tracks the repository's `Directory.Build.props` `<Version>`. The generation algorithm has its own
`GeneratorVersion` (`1.1.0`), recorded on every result: the same seed and settings reproduce the same dungeon for a
given generator version, and a version change is called out in the [changelog](../../CHANGELOG.md).
