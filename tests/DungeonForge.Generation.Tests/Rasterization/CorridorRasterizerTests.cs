using System;
using System.Collections.Generic;
using DungeonForge.Core;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Rooms;
using DungeonForge.Generation.Rasterization;
using NUnit.Framework;

namespace DungeonForge.Generation.Tests.Rasterization;

[TestFixture]
public sealed class CorridorRasterizerTests
{
    private static readonly GridRect Bounds = new(0, 0, 24, 16);

    private static readonly CorridorRasterizer Rasterizer = new();

    private static LogicalDungeon TwoRooms(int firstX, int firstY, int secondX, int secondY) =>
        DungeonFixtures.Build(
            Bounds,
            new[] { DungeonFixtures.Room(0, firstX, firstY), DungeonFixtures.Room(1, secondX, secondY) },
            (0, 1));

    private static int WalkableRegion(TileGrid grid, int startX, int startY)
    {
        var seen = new HashSet<(int, int)>();
        var queue = new Queue<(int, int)>();
        queue.Enqueue((startX, startY));
        seen.Add((startX, startY));

        while (queue.Count > 0)
        {
            var (x, y) = queue.Dequeue();
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                var next = (x + dx, y + dy);
                if (seen.Contains(next) || !grid.IsWalkable(next.Item1, next.Item2))
                {
                    continue;
                }

                seen.Add(next);
                queue.Enqueue(next);
            }
        }

        return seen.Count;
    }

    [Test]
    public void Rasterize_CoversTheDungeonBounds()
    {
        var grid = Rasterizer.Rasterize(TwoRooms(2, 2, 16, 10), new RasterizationSettings());

        Assert.That(grid.Bounds, Is.EqualTo(Bounds));
    }

    [Test]
    public void Rasterize_FillsRoomInteriorsWithFloor()
    {
        var dungeon = DungeonFixtures.Build(Bounds, new[] { DungeonFixtures.Room(0, 2, 2, 5, 4) });
        var grid = Rasterizer.Rasterize(dungeon, new RasterizationSettings());

        for (var y = 2; y < 6; y++)
        {
            for (var x = 2; x < 7; x++)
            {
                Assert.That(grid[x, y], Is.EqualTo(TileKind.Floor), $"Cell ({x}, {y}) is not floor.");
            }
        }
    }

    [Test]
    public void Rasterize_JoinsConnectedRoomsWithWalkableTiles()
    {
        var dungeon = TwoRooms(2, 2, 16, 10);
        var grid = Rasterizer.Rasterize(dungeon, new RasterizationSettings());

        var region = WalkableRegion(grid, 4, 4);

        Assert.That(region, Is.GreaterThan(40), "The corridor should join both rooms into one walkable region.");
    }

    [Test]
    public void Rasterize_LeavesRoomsIsolatedWhenCorridorsAreDisabled()
    {
        var dungeon = TwoRooms(2, 2, 16, 10);
        var grid = Rasterizer.Rasterize(dungeon, new RasterizationSettings(carveCorridors: false));

        TestAssert.Multiple(() =>
        {
            Assert.That(grid.CountOf(TileKind.Door), Is.EqualTo(0));
            Assert.That(WalkableRegion(grid, 4, 4), Is.EqualTo(16), "Only the first room should be reachable.");
        });
    }

    [Test]
    public void Rasterize_MarksWhereCorridorsMeetRoomsAsDoors()
    {
        var dungeon = TwoRooms(2, 2, 16, 10);
        var grid = Rasterizer.Rasterize(dungeon, new RasterizationSettings());

        Assert.That(grid.CountOf(TileKind.Door), Is.EqualTo(2), "One door per room entrance.");
    }

    [Test]
    public void Rasterize_CanOmitDoors()
    {
        var grid = Rasterizer.Rasterize(TwoRooms(2, 2, 16, 10), new RasterizationSettings(addDoors: false));

        Assert.That(grid.CountOf(TileKind.Door), Is.EqualTo(0));
    }

    [Test]
    public void Rasterize_LeavesNoVoidCellTouchingFloor()
    {
        var grid = Rasterizer.Rasterize(TwoRooms(2, 2, 16, 10), new RasterizationSettings());

        for (var y = grid.Bounds.Y; y < grid.Bounds.Bottom; y++)
        {
            for (var x = grid.Bounds.X; x < grid.Bounds.Right; x++)
            {
                if (grid[x, y] != TileKind.Void)
                {
                    continue;
                }

                for (var dy = -1; dy <= 1; dy++)
                {
                    for (var dx = -1; dx <= 1; dx++)
                    {
                        Assert.That(
                            grid.IsWalkable(x + dx, y + dy),
                            Is.False,
                            $"Void cell ({x}, {y}) touches walkable ({x + dx}, {y + dy}).");
                    }
                }
            }
        }
    }

    [Test]
    public void Rasterize_WithoutWallsProducesNoWallTiles()
    {
        var grid = Rasterizer.Rasterize(TwoRooms(2, 2, 16, 10), new RasterizationSettings(wallThickness: 0));

        Assert.That(grid.CountOf(TileKind.Wall), Is.EqualTo(0));
    }

    [Test]
    public void Rasterize_DoesNotCarveThroughRoomInteriors()
    {
        // Room 1 sits directly between rooms 0 and 2, so the L-shaped corridor from 0 to 2 must not put doors inside it.
        var dungeon = DungeonFixtures.Build(
            Bounds,
            new[]
            {
                DungeonFixtures.Room(0, 1, 6, 4, 4),
                DungeonFixtures.Room(1, 9, 6, 6, 4),
                DungeonFixtures.Room(2, 19, 6, 4, 4),
            },
            (0, 2));

        var grid = Rasterizer.Rasterize(dungeon, new RasterizationSettings());

        for (var y = 6; y < 10; y++)
        {
            for (var x = 9; x < 15; x++)
            {
                Assert.That(grid[x, y], Is.EqualTo(TileKind.Floor), $"Corridor overwrote room cell ({x}, {y}).");
            }
        }
    }

    [Test]
    public void Rasterize_WidensCorridors()
    {
        var narrow = Rasterizer.Rasterize(TwoRooms(2, 2, 16, 10), new RasterizationSettings(corridorWidth: 1));
        var wide = Rasterizer.Rasterize(TwoRooms(2, 2, 16, 10), new RasterizationSettings(corridorWidth: 3));

        Assert.That(wide.CountOf(TileKind.Floor), Is.GreaterThan(narrow.CountOf(TileKind.Floor)));
    }

    [Test]
    public void Rasterize_IsDeterministic()
    {
        var dungeon = TwoRooms(2, 2, 16, 10);

        Assert.That(
            Rasterizer.Rasterize(dungeon, new RasterizationSettings()).ToAscii(),
            Is.EqualTo(Rasterizer.Rasterize(dungeon, new RasterizationSettings()).ToAscii()));
    }

    [Test]
    public void Rasterize_RejectsNullArguments()
    {
        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentNullException>(() => Rasterizer.Rasterize(null!, new RasterizationSettings()));
            TestAssert.Throws<ArgumentNullException>(() => Rasterizer.Rasterize(TwoRooms(2, 2, 16, 10), null!));
            Assert.That(Rasterizer.Id, Is.EqualTo("rasterizer.corridors"));
        });
    }

    [Test]
    public void Settings_RejectOutOfRangeValues()
    {
        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentOutOfRangeException>(() => new RasterizationSettings(wallThickness: -1));
            TestAssert.Throws<ArgumentOutOfRangeException>(() => new RasterizationSettings(wallThickness: 5));
            TestAssert.Throws<ArgumentOutOfRangeException>(() => new RasterizationSettings(corridorWidth: 0));
            TestAssert.Throws<ArgumentOutOfRangeException>(() => new RasterizationSettings(corridorWidth: 4));
        });
    }
}
