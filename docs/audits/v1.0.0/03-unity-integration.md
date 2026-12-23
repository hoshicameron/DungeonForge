# Audit Report 03 — Unity Integration

**Role:** Unity Integration Engineer
**Scope:** the `DungeonForge.Unity.Runtime` and `DungeonForge.Unity.Editor` assemblies, the library-side seam that feeds
them (`DungeonRenderPlan`), the packaging and assembly-definition story, and what the verification tiers can and cannot
prove.
**Verdict:** the adapter *design* is the strongest part of this repository — thin, testable, and correctly separated
from the core. The adapter *distribution* is not usable as documented: three High findings block a Unity import, and
none of them can be caught by the existing tests.

---

## 1. What exists

| Type | Assembly | Assessment |
|---|---|---|
| `DungeonGenerationSettings` | Runtime | `ScriptableObject`; seed as `long` (bit pattern reinterpreted as `ulong`), placer choice, bounds, room ranges, spacing, rasterization settings. Good inspector grouping and tooltips. |
| `DungeonGeneratorBehaviour` | Runtime | Generates on `Start` or on demand; exposes `Result`, `Dungeon`, `Grid`, `Plan`; logs every diagnostic with its severity. |
| `DungeonTilemapPainter` | Runtime | Maps `TileKind` → `TileBase`, door falls back to floor, returns the number of tiles painted. |
| `DungeonRoomSpawner` | Runtime | Role → prefab table; instantiates at room centres with the documented world mapping `(x + 0.5, 0, y + 0.5)`. |
| `DungeonPreviewWindow` | Editor | ASCII preview, summary line, JSON export to `Assets/dungeon.json`. |
| `DungeonRenderPlan` | **Generation (library)** | The seam: ordered tile placements + room spawns + start/exit. |

Putting the render plan in the library rather than the adapter (ADR-0022) is the right call: everything that requires
judgement is testable without an engine, and the adapter is a `foreach`. The audit found no engine-specific logic that
leaked the other way.

## 2. Distribution — where it breaks

This is the part that matters for adoption, and it is where all three High findings live.

### 2.1 Assembly definitions reference assemblies that do not exist (AUD-001)

`src/DungeonForge.Unity.Runtime/DungeonForge.Unity.Runtime.asmdef` declares:

```json
"references": ["DungeonForge.Core", "DungeonForge.Generation", "DungeonForge.Serialization"]
```

The repository contains exactly two `.asmdef` files, both belonging to the Unity adapter projects. The three library
projects are `.csproj` only. Copying `src/DungeonForge.*` into `Assets/` or `Packages/` as the guide instructs
produces three library assemblies that do not exist under those names, so the adapter's references cannot resolve and
the adapter does not compile.

The structural test suite does not notice, because `UnityPackageStructureTests` validates that the adapter asmdefs
parse, are platform-separated, and do not name Unity assemblies — never that a referenced assembly exists. This is a
textbook case of a test that measures the artefact it was given instead of the contract it stands for.

### 2.2 The `IsExternalInit` shim is not in the copied tree (AUD-002)

The libraries use positional `record`s throughout. `netstandard2.1` does not ship
`System.Runtime.CompilerServices.IsExternalInit`, so the repository supplies `build/IsExternalInit.cs` and includes it
through `Directory.Build.props` when the target framework is `netstandard2.1`. Unity ignores MSBuild props and compiles
only the `.cs` files it is handed; `build/` is outside `src/`. A Unity project that copies the documented folders gets
`CS0518` on the first record.

The two defects compound: even a user who guesses that asmdefs are needed will still hit the shim error.

### 2.3 There is no package (AUD-003, AUD-020)

No `package.json`, no `.meta` files, no `samples~`, no `Documentation~` — so this is not a UPM package and cannot be
added by Git URL. The runtime asmdef additionally references `DungeonForge.Serialization`, which no runtime type uses,
which drags `System.Text.Json` into every consumer (it is not part of the Unity API profile and ADR-0021 flags the
risk). Only the Editor assembly needs serialization.

**What a working distribution would look like** (recommendation, not implemented):

```text
package.json                     name com.hoshicameron.dungeonforge, unity 2022.3
Runtime/Core/*.asmdef            DungeonForge.Core          noEngineReferences: true
Runtime/Generation/*.asmdef      DungeonForge.Generation
Runtime/Serialization/*.asmdef   DungeonForge.Serialization  (System.Text.Json supplied via DLL or NuGetForUnity)
Runtime/Unity/*.asmdef           DungeonForge.Unity.Runtime  (no Serialization reference)
Editor/*.asmdef                  DungeonForge.Unity.Editor   (Editor only)
Samples~/BasicDungeon/           the bootstrap scene from the guide
Compatibility/IsExternalInit.cs  inside the Core source set
```

## 3. Runtime behaviour (probed against the stub-compiled adapter)

The audit compiled the real adapter sources against the repository's Unity stubs and exercised the failure paths the
test suite does not cover.

| Probe | Result | Verdict |
|---|---|---|
| `Generate()` with no settings asset | returns `false`, logs an error, leaves `Plan` null | correct |
| `Generate()` with valid settings | returns `true`, 10 rooms, 781 planned tiles | correct |
| `minimumRooms = 10`, `maximumRooms = 5` | **throws** `ArgumentOutOfRangeException` | **AUD-004** |
| `width = 0` | **throws** `ArgumentOutOfRangeException` | **AUD-004** |
| generate again with valid settings | recovers, `true` | correct |
| `Spawn(plan)` called twice | 4 instances, 0 destroyed | **AUD-005** |
| `DungeonRolePrefab` populated from code | impossible without reflection | **AUD-006** |
| `Paint` with no tiles assigned | 0 painted, no exception | correct |
| `Clear()` with a foreign tile present | foreign tile deleted | **AUD-015** |

`docs/guides/unity-integration.md:93` states that `Generate()` "never throws". It does, for configuration that Unity
itself can produce (a hand-edited asset, a merge conflict, a script). The fix belongs in the adapter, not the library:
convert the constructor exceptions into a logged error and a `false` return, because from the adapter's perspective the
values come from data, not from code.

The spawner gap (**AUD-005**) is more serious than it looks: the guide's own bootstrap calls
`painter.Clear(); painter.Paint(...); spawner.Spawn(...)` on regeneration, which paints correctly but duplicates every
prefab. A `Clear()`/`Despawn()` on the spawner (or destroy-on-respawn) closes it.

## 4. Editor tooling

The preview window is deliberately small and does what it claims, with one design gap (**AUD-021**): it hard-codes
`72×40`, `8..10` rooms, `4..7` width, `4..6` height, so it previews *a* dungeon rather than *the project's* dungeon. The
verification checklist then asks the tester to confirm that the preview matches a runtime generation for the same seed —
which can only hold if the settings asset happens to equal those constants. Adding a settings-asset field to the window
makes both the tool and the checklist honest.

## 5. What the verification tiers actually prove

The repository labels its Unity claims carefully, which the audit respects. Stated precisely:

| Tier | Proves | Does not prove |
|---|---|---|
| Structural tests (`UnityPackageStructureTests`, `RepositoryStructureTests`) | asmdef files exist, parse, are platform-separated, and the adapter does not name Unity assemblies | that references resolve; that the package imports; anything about Unity itself |
| Stub compilation (`DungeonForge.Unity.Compatibility.Tests`, ADR-0023) | adapter source compiles against the Unity API surface it uses, and its logic behaves (34 tests) | asmdef wiring, shim availability, IL2CPP stripping, `System.Text.Json` presence, `Tilemap` performance, serialization of the settings asset |
| Manual checklist (`unity-verification.md`) | would prove the rest | not executed (**AUD-011**) |

Two of the three tiers were executed in this audit and both passed. The gap between "adapter logic is correct" and
"a developer can install this" is exactly AUD-001 and AUD-002, which no amount of stub compilation can reveal.

## 6. Recommendations, in order

1. Ship asmdefs for the three libraries and move the `IsExternalInit` shim into the library source set (AUD-001,
   AUD-002, AUD-022).
2. Make the structural tests assert that every `references` entry resolves, and that `src/` compiles as a source set
   without MSBuild (a simple test can compile the copied set with `csc`-equivalent settings, or at minimum assert the
   shim lives under `src/`).
3. Harden the adapter: configuration validation instead of exceptions (AUD-004), spawner lifecycle (AUD-005), a
   constructor for `DungeonRolePrefab` (AUD-006), drop the unused Serialization reference (AUD-020).
4. Publish a UPM package (or a `.unitypackage`) and run the manual checklist against a project built from it — not from
   a hand-assembled `Assets/` folder (AUD-003, AUD-011).

## 7. Conclusion

As an engineering artefact the Unity layer is well designed: the seam is in the library, the adapter is thin, the
failure paths are structured, and the claims are labelled. As a *product* it is not yet installable, and the two
defects that block installation are invisible to the current tests. Fixing them is a day of work; not fixing them
leaves the primary integration target of a 1.0 release unusable.
