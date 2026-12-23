using System;
using System.Linq;
using DungeonForge.Generation.Presentation;
using DungeonForge.Generation.Rasterization;
using DungeonForge.Unity.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace DungeonForge.Unity.Compatibility.Tests;

/// <summary>
/// Behavioural tests for the tilemap painter and room spawner adapters.
/// </summary>
[TestFixture]
public sealed class AdapterPaintingTests
{
    private static DungeonRenderPlan Plan()
    {
        var behaviour = UnityAdapterTestAccess.CreateBehaviour(UnityAdapterTestAccess.CreateSettings(4242));
        Assert.That(behaviour.Generate(), Is.True);
        return behaviour.Plan!;
    }

    private static DungeonRolePrefab Binding(string role, GameObject prefab)
    {
        object boxed = new DungeonRolePrefab();
        UnityAdapterTestAccess.SetField(boxed, "role", role);
        UnityAdapterTestAccess.SetField(boxed, "prefab", prefab);
        return (DungeonRolePrefab)boxed;
    }

    private static (DungeonTilemapPainter Painter, Tilemap Tilemap, TileBase Floor, TileBase Wall, TileBase Door) Painter()
    {
        var tilemap = new Tilemap();
        var floor = new TileBase { name = "floor" };
        var wall = new TileBase { name = "wall" };
        var door = new TileBase { name = "door" };

        var painter = new DungeonTilemapPainter { Target = tilemap };
        UnityAdapterTestAccess.SetField(painter, "floorTile", floor);
        UnityAdapterTestAccess.SetField(painter, "wallTile", wall);
        UnityAdapterTestAccess.SetField(painter, "doorTile", door);
        return (painter, tilemap, floor, wall, door);
    }

    [SetUp]
    public void SetUp()
    {
        Debug.Clear();
        UnityEngine.Object.Instantiated.Clear();
    }

    [Test]
    public void Paint_PaintsEveryPlannedTile()
    {
        var plan = Plan();
        var (painter, tilemap, _, _, _) = Painter();

        var painted = painter.Paint(plan);

        Assert.That(painted, Is.EqualTo(plan.Tiles.Count));
        Assert.That(tilemap.Tiles, Has.Count.EqualTo(plan.Tiles.Count));
    }

    [Test]
    public void Paint_MapsEachKindToItsAsset()
    {
        var plan = Plan();
        var (painter, tilemap, floor, wall, door) = Painter();

        painter.Paint(plan);

        foreach (var placement in plan.Tiles)
        {
            var expected = placement.Kind switch
            {
                TileKind.Floor => floor,
                TileKind.Wall => wall,
                TileKind.Door => door,
                _ => null,
            };

            Assert.That(
                tilemap.GetTile(new Vector3Int(placement.X, placement.Y, 0)),
                Is.SameAs(expected),
                $"Cell ({placement.X}, {placement.Y}) holds the wrong asset for {placement.Kind}.");
        }
    }

    [Test]
    public void Paint_UsesTheFloorTileForDoorsWhenNoDoorTileIsSet()
    {
        var plan = Plan();
        var (painter, tilemap, floor, _, _) = Painter();
        UnityAdapterTestAccess.SetField(painter, "doorTile", null);

        painter.Paint(plan);

        var doors = plan.Tiles.Where(tile => tile.Kind == TileKind.Door).ToArray();
        Assert.That(doors, Is.Not.Empty, "The fixture needs at least one door.");
        foreach (var doorPlacement in doors)
        {
            Assert.That(tilemap.GetTile(new Vector3Int(doorPlacement.X, doorPlacement.Y, 0)), Is.SameAs(floor));
        }
    }

    [Test]
    public void Paint_WithoutATarget_LogsAnErrorAndPaintsNothing()
    {
        var painter = new DungeonTilemapPainter();

        var painted = painter.Paint(Plan());

        TestAssert.Multiple(() =>
        {
            Assert.That(painted, Is.EqualTo(0));
            Assert.That(Debug.Messages, Has.Some.StartsWith("error:"));
        });
    }

    [Test]
    public void Paint_WithoutAPlan_LogsAnError()
    {
        var (painter, _, _, _, _) = Painter();

        var painted = painter.Paint(null!);

        TestAssert.Multiple(() =>
        {
            Assert.That(painted, Is.EqualTo(0));
            Assert.That(Debug.Messages, Has.Some.StartsWith("error:"));
        });
    }

    [Test]
    public void Clear_RemovesEveryPaintedTile()
    {
        var (painter, tilemap, _, _, _) = Painter();
        painter.Paint(Plan());

        painter.Clear();

        Assert.That(tilemap.Tiles, Is.Empty);
    }

    [Test]
    public void TileFor_ReturnsNullForVoid()
    {
        var (painter, _, _, _, _) = Painter();

        Assert.That(painter.TileFor(TileKind.Void), Is.Null);
    }

    [Test]
    public void Spawn_InstantiatesOneObjectPerBoundRole()
    {
        var plan = Plan();
        var startPrefab = new GameObject { name = "StartMarker" };
        var spawner = new DungeonRoomSpawner
        {
            Prefabs = new[] { Binding("start", startPrefab) },
        };

        var spawned = spawner.Spawn(plan);

        TestAssert.Multiple(() =>
        {
            Assert.That(spawned, Is.EqualTo(1), "Only the start room is bound.");
            Assert.That(UnityEngine.Object.Instantiated, Has.Count.EqualTo(1));
        });

        var record = UnityEngine.Object.LastSpawn;
        var start = plan.Start!;
        TestAssert.Multiple(() =>
        {
            Assert.That(record.Position, Is.EqualTo(new Vector3(start.Center.X + 0.5f, 0f, start.Center.Y + 0.5f)));
            Assert.That(record.Parent, Is.SameAs(spawner.transform), "Without an explicit parent the spawner's own transform is used.");
            Assert.That(record.Instance.name, Does.StartWith("StartMarker"));
        });
    }

    [Test]
    public void Spawn_WithNoBindings_SpawnsNothing()
    {
        var spawner = new DungeonRoomSpawner();

        Assert.That(spawner.Spawn(Plan()), Is.EqualTo(0));
        Assert.That(UnityEngine.Object.Instantiated, Is.Empty);
    }

    [Test]
    public void PrefabFor_MatchesRoleKeysCaseSensitively()
    {
        var prefab = new GameObject { name = "ExitMarker" };
        var spawner = new DungeonRoomSpawner
        {
            Prefabs = new[] { Binding("exit", prefab) },
        };

        TestAssert.Multiple(() =>
        {
            Assert.That(spawner.PrefabFor(DungeonForge.Core.Rooms.RoomRole.Exit), Is.SameAs(prefab));
            Assert.That(spawner.PrefabFor(DungeonForge.Core.Rooms.RoomRole.Boss), Is.Null);
            Assert.That(spawner.PrefabFor(DungeonForge.Core.Rooms.RoomRole.Create("EXIT")), Is.Null);
        });
    }

    [Test]
    public void Spawn_WithoutAPlan_LogsAnError()
    {
        var spawner = new DungeonRoomSpawner();

        Assert.That(spawner.Spawn(null!), Is.EqualTo(0));
        Assert.That(Debug.Messages, Has.Some.StartsWith("error:"));
    }

    [Test]
    public void Prefabs_SetterRejectsNull()
    {
        var spawner = new DungeonRoomSpawner { Prefabs = null! };

        Assert.That(spawner.Prefabs, Is.Empty);
    }
}
