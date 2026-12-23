# Unity Verification Checklist

**Current status: Unity runtime compatibility is NOT verified.**

Unity Editor is not available in the development environment. Everything below that CI can do is
**structurally validated**; anything requiring an Editor is **not tested** until a human executes this checklist and
records the result here.

## Verification tiers

| Tier | What it proves | Where |
|---|---|---|
| Structural validation | Assembly definitions, layering, no Unity types in libraries | CI (ADR-0005) |
| Stub-compiled adapter tests | The adapter compiles against the Unity API surface it uses and behaves correctly against it | CI (ADR-0023) |
| Editor verification | The adapter works in a real Unity Editor and player build | Manual, below |

The middle tier is new in M7. It is real evidence about adapter logic and no evidence at all about Unity itself.

## What CI already covers (structurally validated)

| Check | Test |
|---|---|
| Library assemblies reference no `UnityEngine`/`UnityEditor` assembly | `DungeonForge.Core.Tests.EngineIndependenceTests` |
| Core sources contain no Unity API usage | `DungeonForge.Core.Tests.EngineIndependenceTests` |
| Library layering (Core ← Generation ← Serialization) | `DungeonForge.Generation.Tests.DependencyBoundaryTests` |
| `.asmdef` files are valid JSON with `name` and `rootNamespace` | `DungeonForge.Integration.Tests.UnityPackageStructureTests` |
| Editor assembly is Editor-only and references the runtime assembly | `DungeonForge.Integration.Tests.UnityPackageStructureTests` |
| Runtime assembly is not restricted to the Editor platform | `DungeonForge.Integration.Tests.UnityPackageStructureTests` |
| Package layout, manifest version, and asmdef graph of the shipped artifact | `DungeonForge.Integration.Tests.UnityPackageBuildTests` |
| Each engine-independent library compiles with no repository build infrastructure in scope | `tools/DungeonForge.Package` (CI job `unity-package`) |

## What CI covers (compiled against stubs)

`DungeonForge.Unity.Compatibility.Tests` compiles `src/DungeonForge.Unity.Runtime` and `src/DungeonForge.Unity.Editor`
against stubs in that project's `Stubs/` folder and asserts behaviour:

| Check | Test |
|---|---|
| Settings asset maps to library settings, including the signed/unsigned seed mapping | `DungeonGeneratorBehaviourTests.Settings_MapToLibraryConfiguration` |
| Generation fails with a logged error when no settings asset is assigned | `DungeonGeneratorBehaviourTests.Generate_WithoutSettings_FailsAndLogsAnError` |
| Generation is deterministic per seed and supports every placer | `DungeonGeneratorBehaviourTests` |
| Every planned tile is painted with the asset for its kind; doors fall back to floor | `AdapterPaintingTests` |
| Prefabs spawn once per bound role at the room centre | `AdapterPaintingTests.Spawn_InstantiatesOneObjectPerBoundRole` |
| The editor window previews deterministically and writes readable JSON | `DungeonPreviewWindowTests` |

None of the above is an Editor integration test. The stubs model the API contract, not Unity's implementation, and
drift between the two is invisible to them.

## Manual checklist (required before any compatibility claim)

Execute for **both** Unity 2022.3 LTS and Unity 6.

### 1. Import

- [ ] Create a new empty 2D (URP or Built-in) project.
- [ ] Add the DungeonForge package: git URL `...DungeonForge.git?path=src#<tag>`, *Add package from disk* on the
      extracted archive, or the archive extracted into `Assets/` (see [installation.md](installation.md)).
- [ ] No compile errors in the Console; no asmdef resolution warnings.
- [ ] Without `DUNGEONFORGE_SERIALIZATION`, `DungeonForge.Serialization` and `DungeonForge.Unity.Editor.Json` are skipped
      rather than failing.
- [ ] With the define and `System.Text.Json` present, both compile.

### 2. Assembly separation

- [ ] `DungeonForge.Unity.Editor` is not present in a player build (verify via a build log or
      `BuildReport`/`Assembly-CSharp` inspection).
- [ ] Runtime scripts are available to player scripts; editor scripts are not.

### 3. Runtime generation

- [ ] A sample scene generates a dungeon at runtime from a fixed seed.
- [ ] The same seed produces the same dungeon across two runs of the same build.
- [ ] A different seed produces a different dungeon.

### 4. Tilemap integration

- [ ] Generated tiles appear on the expected `Tilemap` layer(s).
- [ ] Grid alignment matches the configured tile size (no off-by-one offsets).
- [ ] Collision (if used) matches the visual layout.

### 5. Editor tooling

- [ ] **Tools ▸ DungeonForge ▸ Dungeon Preview** opens without exceptions and shows a map.
- [ ] The preview's seed produces the same dungeon as a runtime generation with that seed.
- [ ] **Save JSON to Assets/dungeon.json** writes a file that reloads through `DungeonJsonSerializer`.
- [ ] An invalid configuration shows its diagnostics in the window instead of throwing.
- [ ] Configuration round-trips through a serialized settings asset without data loss, including a negative seed.
- [ ] Changing a value in the inspector takes effect on the next generation (no stale cached settings).

### 5a. Adapter components

- [ ] `DungeonGeneratorBehaviour` with no settings asset logs an error and does not throw.
- [ ] A successful generation paints the expected cells on the `Tilemap` (spot-check a room corner and a corridor).
- [ ] Dungeon cell `(x, y)` appears at Tilemap cell `(x, y, 0)`; nothing is offset or mirrored.
- [ ] `DungeonRoomSpawner` places prefabs at room centres, one per bound role, parented to the spawner or its configured
      parent.
- [ ] A failing configuration (for example a 16×16 grid with 20 rooms) logs `layout.room-shortfall`, leaves `Plan`,
      `Grid`, and `Dungeon` null, and does not throw.
- [ ] A one-room dungeon (`roomCount` 1-1) succeeds and carries the start role.
- [ ] Generating twice with different seeds replaces the painted tiles instead of layering on top of them.

### 6. Player build

- [ ] IL2CPP build succeeds (Mono and IL2CPP if both are targeted).
- [ ] Runtime generation works in the player, not only in the Editor.
- [ ] No AOT/reflection exceptions from serialization.

## Recording results

Append a row per verified run:

| Date | Unity version | Platform | Result | Notes |
|---|---|---|---|---|
| — | — | — | not tested | Awaiting an environment with Unity Editor |
