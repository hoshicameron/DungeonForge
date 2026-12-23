# Unity Verification Checklist

**Current status: Unity runtime compatibility is NOT verified.**

Unity Editor is not available in the development environment. Everything below that CI can do is
**structurally validated**; anything requiring an Editor is **not tested** until a human executes this checklist and
records the result here.

## What CI already covers (structurally validated)

| Check | Test |
|---|---|
| Library assemblies reference no `UnityEngine`/`UnityEditor` assembly | `DungeonForge.Core.Tests.EngineIndependenceTests` |
| Core sources contain no Unity API usage | `DungeonForge.Core.Tests.EngineIndependenceTests` |
| Library layering (Core ← Generation ← Serialization) | `DungeonForge.Generation.Tests.DependencyBoundaryTests` |
| `.asmdef` files are valid JSON with `name` and `rootNamespace` | `DungeonForge.Integration.Tests.UnityPackageStructureTests` |
| Editor assembly is Editor-only and references the runtime assembly | `DungeonForge.Integration.Tests.UnityPackageStructureTests` |
| Runtime assembly is not restricted to the Editor platform | `DungeonForge.Integration.Tests.UnityPackageStructureTests` |

None of the above is an Editor integration test.

## Manual checklist (required before any compatibility claim)

Execute for **both** Unity 2022.3 LTS and Unity 6.

### 1. Import

- [ ] Create a new empty 2D (URP or Built-in) project.
- [ ] Add the DungeonForge package (local path or tarball).
- [ ] No compile errors in the Console; no asmdef resolution warnings.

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

- [ ] Inspector/editor window opens without exceptions.
- [ ] Configuration round-trips through a serialized asset without data loss.
- [ ] Regenerating from the editor produces the same result as runtime for the same seed and configuration.

### 6. Player build

- [ ] IL2CPP build succeeds (Mono and IL2CPP if both are targeted).
- [ ] Runtime generation works in the player, not only in the Editor.
- [ ] No AOT/reflection exceptions from serialization.

## Recording results

Append a row per verified run:

| Date | Unity version | Platform | Result | Notes |
|---|---|---|---|---|
| — | — | — | not tested | Awaiting an environment with Unity Editor |
