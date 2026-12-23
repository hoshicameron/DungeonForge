using System.Collections.Generic;
using DungeonForge.Core;
using DungeonForge.Core.Geometry;
using DungeonForge.Generation;
using DungeonForge.Generation.Rasterization;
using DungeonForge.Serialization;
using NUnit.Framework;

namespace DungeonForge.Integration.Tests;

/// <summary>
/// Rasterization and serialization over complete pipelines: the grid must match the logical dungeon, and a saved dungeon
/// must come back identical (<c>DUNGEONFORGE_SPEC.md</c> §15.2, §15.6).
/// </summary>
[TestFixture]
public sealed class RasterizationAndSerializationTests
{
    private const int SeedCount = 10;

    private static readonly CorridorRasterizer Rasterizer = new();

    private static readonly DungeonJsonSerializer Serializer = new();

    private static GenerationSettings Settings(ulong seed) =>
        new(
            seed,
            new GridRect(0, 0, 64, 48),
            new IntRange(6, 9),
            new IntRange(4, 7),
            new IntRange(4, 7));

    [Test]
    public void RasterizedDungeons_KeepEveryRoomReachable()
    {
        for (var seed = 0UL; seed < SeedCount; seed++)
        {
            var result = DungeonGenerator.CreateBsp(Settings(seed)).Generate();
            Assert.That(result.Succeeded, Is.True, $"Seed {seed}: generation failed.");

            var dungeon = result.Dungeon!;
            var grid = Rasterizer.Rasterize(dungeon, new RasterizationSettings());
            var reachable = WalkableRegion(grid, dungeon.Rooms[0].Bounds.Center);

            foreach (var room in dungeon.Rooms)
            {
                var centre = room.Bounds.Center;
                Assert.That(grid.IsWalkable(centre.X, centre.Y), Is.True, $"Seed {seed}: room {room.Id} centre is not walkable.");
                Assert.That(
                    reachable.Contains((centre.X, centre.Y)),
                    Is.True,
                    $"Seed {seed}: room {room.Id} is unreachable on the grid.");
            }
        }
    }

    [Test]
    public void RasterizedDungeons_SurroundFloorWithWalls()
    {
        for (var seed = 0UL; seed < SeedCount; seed++)
        {
            var dungeon = DungeonGenerator.CreateRandom(Settings(seed)).Generate().Dungeon!;
            var grid = Rasterizer.Rasterize(dungeon, new RasterizationSettings());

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
                                $"Seed {seed}: void cell ({x}, {y}) is not walled off.");
                        }
                    }
                }
            }
        }
    }

    [Test]
    public void SerializedDungeons_RoundTripWithoutLoss()
    {
        for (var seed = 0UL; seed < SeedCount; seed++)
        {
            var result = DungeonGenerator.CreateRandomWalk(Settings(seed)).Generate();
            Assert.That(result.Succeeded, Is.True, $"Seed {seed}: generation failed.");

            var document = new DungeonDocument(result.Version, result.Settings, result.Dungeon!);
            var copy = Serializer.Deserialize(Serializer.Serialize(document));

            Assert.That(copy.Settings.Seed, Is.EqualTo(result.Settings.Seed), $"Seed {seed}: seed changed.");
            Assert.That(copy.Dungeon.Rooms.Count, Is.EqualTo(document.Dungeon.Rooms.Count), $"Seed {seed}: room count changed.");

            for (var index = 0; index < document.Dungeon.Rooms.Count; index++)
            {
                Assert.That(copy.Dungeon.Rooms[index], Is.EqualTo(document.Dungeon.Rooms[index]), $"Seed {seed}: room {index} changed.");
            }

            for (var index = 0; index < document.Dungeon.Connections.Count; index++)
            {
                Assert.That(
                    copy.Dungeon.Connections[index],
                    Is.EqualTo(document.Dungeon.Connections[index]),
                    $"Seed {seed}: connection {index} changed.");
            }
        }
    }

    [Test]
    public void SerializedDungeons_RasterizeIdentically()
    {
        var dungeon = DungeonGenerator.CreateBsp(Settings(7UL)).Generate().Dungeon!;

        var original = Rasterizer.Rasterize(dungeon, new RasterizationSettings()).ToAscii();
        var restored = Rasterizer.Rasterize(
            Serializer.DeserializeDungeon(Serializer.SerializeDungeon(dungeon)),
            new RasterizationSettings()).ToAscii();

        Assert.That(restored, Is.EqualTo(original), "A round trip through JSON must not change the grid.");
    }

    [Test]
    public void SerializedDungeons_AreStableAcrossRuns()
    {
        var settings = Settings(11UL);

        var first = Serializer.Serialize(new DungeonDocument(
            GeneratorVersion.Current,
            settings,
            DungeonGenerator.CreateBsp(settings).Generate().Dungeon!));
        var second = Serializer.Serialize(new DungeonDocument(
            GeneratorVersion.Current,
            settings,
            DungeonGenerator.CreateBsp(settings).Generate().Dungeon!));

        Assert.That(second, Is.EqualTo(first), "The same seed must produce the same file, byte for byte.");
    }

    private static HashSet<(int, int)> WalkableRegion(TileGrid grid, GridPoint start)
    {
        var seen = new HashSet<(int, int)>();
        var queue = new Queue<(int, int)>();
        if (!grid.IsWalkable(start.X, start.Y))
        {
            return seen;
        }

        queue.Enqueue((start.X, start.Y));
        seen.Add((start.X, start.Y));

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

        return seen;
    }
}
