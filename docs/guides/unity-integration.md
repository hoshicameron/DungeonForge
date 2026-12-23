# Unity Integration

**Status of these instructions: compiled and behaviourally tested against a stub of the Unity API.**
Not verified in a real Editor. Execute [the verification checklist](unity-verification.md) before relying on them in a
shipped project.

This guide covers the adapter in `DungeonForge.Unity.Runtime` and `DungeonForge.Unity.Editor`. The libraries themselves
do not know Unity exists; everything here is glue (ADR-0022).

## What the adapter gives you

| Type | Assembly | Role |
|---|---|---|
| `DungeonGenerationSettings` | Runtime | `ScriptableObject` holding seed, bounds, room ranges, spacing, wall thickness, corridor width |
| `DungeonGeneratorBehaviour` | Runtime | Generates on `Start` (or on demand), rasterizes, builds a render plan, exposes all three |
| `DungeonTilemapPainter` | Runtime | Paints a plan onto a `Tilemap` using one tile asset per `TileKind` |
| `DungeonRoomSpawner` | Runtime | Instantiates a prefab per room role at the room centre |
| `DungeonPreviewWindow` | Editor | Generates and previews a dungeon as ASCII, can save it to JSON |

The seam is `DungeonRenderPlan`: a flat, ordered list of `TilePlacement` values plus a `RoomSpawn` per room. If the
adapter does not fit your project, write your own loop over `TileGrid` and `LogicalDungeon` — nothing in the library
depends on the adapter.

## Setup

1. Install the package - see [installation.md](installation.md). Do not copy individual folders: the assembly
   definitions reference each other by name, and a partial copy fails to compile.
2. Create a settings asset: **Assets ▸ Create ▸ DungeonForge ▸ Generation Settings**.
3. Add a `Grid` and a `Tilemap` (2D Tilemap Extras is not required) to the scene.
4. Add `DungeonForge ▸ Dungeon Generator`, `DungeonForge ▸ Dungeon Tilemap Painter`, and optionally
   `DungeonForge ▸ Dungeon Room Spawner` to a GameObject.
5. Assign the settings asset to the generator, the `Tilemap` and tile assets to the painter, and prefabs by role to the
   spawner.

Order does not matter: the components do not talk to each other. Drive them from one script:

```csharp
using DungeonForge.Unity.Runtime;
using UnityEngine;

public sealed class DungeonBootstrap : MonoBehaviour
{
    [SerializeField] private DungeonGeneratorBehaviour generator;
    [SerializeField] private DungeonTilemapPainter painter;
    [SerializeField] private DungeonRoomSpawner spawner;

    private void Start()
    {
        if (!generator.Generate())
        {
            return; // Diagnostics were logged; the scene keeps whatever it had.
        }

        painter.Clear();
        painter.Paint(generator.Plan!);
        spawner.Spawn(generator.Plan!);

        var start = generator.Plan!.Start; // null when no room carries the start role
        if (start is not null)
        {
            Debug.Log($"Player spawns at cell {start.Center}.");
        }
    }
}
```

Disable `GenerateOnStart` on the generator if you want to drive generation yourself, for example after a loading screen
or from a menu:

```csharp
generator.Generate();          // seed from the settings asset
generator.Generate(12345UL);   // same settings, different seed
```

## Seeds

The inspector stores the seed as a signed 64-bit value and the generator uses its unsigned bit pattern, so every
`ulong` seed is reachable and nothing is rounded. `-1` is `ulong.MaxValue`; that is not a bug.

## Coordinates

Dungeon coordinates map one to one to Tilemap cells and to world positions:

| Dungeon | Tilemap | World (1 unit per tile) |
|---|---|---|
| cell `(x, y)` | cell `(x, y, 0)` | `(x + 0.5, 0, y + 0.5)` |

DungeonForge does not offset or scale anything. Move the `Tilemap` and the spawner's parent transform to place the
dungeon in your scene.

## Failure behaviour

`Generate()` returns `false` and logs an error when generation fails. It never throws and never leaves a half-built
dungeon: `Plan`, `Grid`, and `Dungeon` become `null`. `Result` holds the diagnostics and may still carry the dungeon
that was rejected, for inspection. A failed regeneration therefore clears the previous result instead of leaving stale
data that looks current; if a game must keep its level, check the return value before calling `Generate()` again.

Warnings and errors come from the library's structured diagnostics, so the Console message names the rule that failed
(for example `validation.room-count`).

Common causes, all reported by the validator:

| Message | Cause |
|---|---|
| `layout.room-shortfall` | The bounds are too small for the requested room count and sizes |
| `validation.room-count` | The placer produced fewer rooms than the configuration allows |
| `validation.room-overlap` | Rooms are closer than `minimumRoomSpacing` |
| `validation.disconnected` | Part of the dungeon is unreachable |
| `validation.missing-role` | A required role was not assigned to any room |

Cave-style placers (`CellularAutomata`, `RandomWalk`) need more space than `Bsp` for the same room count. If you see
`layout.room-shortfall`, raise the bounds or lower the minimum room count.

## Editor preview

**Tools ▸ DungeonForge ▸ Dungeon Preview** generates with the same library code the runtime uses, shows an ASCII map,
and can write the result to `Assets/dungeon.json` for inspection or to hand to a tool.

## What the adapter deliberately does not do

- No autotiling, variants, or decoration. One asset per tile kind; anything richer belongs in project code.
- No pooling or incremental painting. A dungeon is generated once, not per frame.
- No scene saving, no undo integration. Generation is a runtime concern (ADR-0002).
- No camera, lighting, or navigation setup.
