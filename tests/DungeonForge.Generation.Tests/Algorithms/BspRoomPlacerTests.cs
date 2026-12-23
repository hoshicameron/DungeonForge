using System;
using System.Collections.Generic;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Randomness;
using DungeonForge.Generation.Algorithms;
using NUnit.Framework;

namespace DungeonForge.Generation.Tests.Algorithms;

[TestFixture]
public sealed class BspRoomPlacerTests
{
    private static readonly GridRect Bounds = new(0, 0, 96, 64);

    private static PlacementRequest Request(
        GridRect? bounds = null,
        int minRooms = 8,
        int maxRooms = 12,
        int minSide = 4,
        int maxSide = 8,
        int spacing = 1) =>
        new(bounds ?? Bounds, new IntRange(minRooms, maxRooms), new IntRange(minSide, maxSide), new IntRange(minSide, maxSide), spacing);

    private static IReadOnlyList<GridRect> Place(PlacementRequest request, ulong seed) =>
        new BspRoomPlacer().Place(request, new Pcg32Random(seed));

    [Test]
    public void Place_ReachesTheMinimumRoomCountWhenTheSpaceAllows()
    {
        var request = Request();

        foreach (var seed in new ulong[] { 1, 2, 3, 4, 5 })
        {
            var rooms = Place(request, seed);
            Assert.That(
                rooms.Count,
                Is.GreaterThanOrEqualTo(request.RoomCount.Min),
                $"Seed {seed} produced only {rooms.Count} rooms in {request.Bounds}.");
            Assert.That(rooms.Count, Is.LessThanOrEqualTo(request.RoomCount.Max));
        }
    }

    [Test]
    public void Place_KeepsRoomsInsideBoundsWithValidSizes()
    {
        var request = Request();
        var rooms = Place(request, 11UL);

        foreach (var room in rooms)
        {
            TestAssert.Multiple(() =>
            {
                Assert.That(request.Bounds.Contains(room), Is.True, $"{room} escapes {request.Bounds}.");
                Assert.That(room.Width, Is.InRange(request.RoomWidth.Min, request.RoomWidth.Max));
                Assert.That(room.Height, Is.InRange(request.RoomHeight.Min, request.RoomHeight.Max));
            });
        }
    }

    [Test]
    public void Place_KeepsRoomsApart()
    {
        var request = Request(spacing: 2);
        var rooms = Place(request, 12UL);

        for (var i = 0; i < rooms.Count; i++)
        {
            for (var j = i + 1; j < rooms.Count; j++)
            {
                Assert.That(
                    Separation(rooms[i], rooms[j]),
                    Is.GreaterThanOrEqualTo(request.MinimumRoomSpacing),
                    $"{rooms[i]} and {rooms[j]} are too close.");
            }
        }
    }

    [Test]
    public void Place_OrdersRoomsByPosition()
    {
        var rooms = Place(Request(), 13UL);

        for (var i = 1; i < rooms.Count; i++)
        {
            var previous = rooms[i - 1];
            var current = rooms[i];
            Assert.That(
                current.Y > previous.Y || (current.Y == previous.Y && current.X >= previous.X),
                Is.True,
                "Rooms must be ordered top-to-bottom, then left-to-right, so identifiers are stable and readable.");
        }
    }

    [Test]
    public void Place_IsDeterministic()
    {
        Assert.That(Place(Request(), 14UL), Is.EqualTo(Place(Request(), 14UL)));
    }

    [Test]
    public void Place_DifferentSeedsProduceDifferentLayouts()
    {
        Assert.That(Place(Request(), 15UL), Is.Not.EqualTo(Place(Request(), 16UL)));
    }

    [Test]
    public void Place_ReturnsFewerRoomsInATightSpace()
    {
        var rooms = Place(Request(new GridRect(0, 0, 20, 20), minRooms: 10, maxRooms: 12, minSide: 4, maxSide: 6), 17UL);

        Assert.That(rooms.Count, Is.LessThan(10), "A 20x20 space cannot hold ten separated rooms.");
        Assert.That(rooms, Is.Not.Empty);
    }

    [Test]
    public void Place_HonoursSpacingInATightSpace()
    {
        var request = Request(new GridRect(0, 0, 20, 20), minRooms: 10, maxRooms: 12, minSide: 4, maxSide: 6, spacing: 3);
        var rooms = Place(request, 18UL);

        for (var i = 0; i < rooms.Count; i++)
        {
            for (var j = i + 1; j < rooms.Count; j++)
            {
                Assert.That(Separation(rooms[i], rooms[j]), Is.GreaterThanOrEqualTo(3));
            }
        }
    }

    [Test]
    public void Settings_RejectInvalidValues()
    {
        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentOutOfRangeException>(() => new BspPlacementSettings(maxDepth: 0));
            TestAssert.Throws<ArgumentOutOfRangeException>(() => new BspPlacementSettings(minimumLeafSize: 1));
            TestAssert.Throws<ArgumentOutOfRangeException>(() => new BspPlacementSettings(minimumSplitPercent: 60, maximumSplitPercent: 40));
            TestAssert.Throws<ArgumentOutOfRangeException>(() => new BspPlacementSettings(minimumSplitPercent: 0));
            TestAssert.Throws<ArgumentOutOfRangeException>(() => new BspPlacementSettings(maximumSplitPercent: 100));
        });
    }

    [Test]
    public void Place_RejectsNullArguments()
    {
        var placer = new BspRoomPlacer();

        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentNullException>(() => placer.Place(null!, new Pcg32Random(1UL)));
            TestAssert.Throws<ArgumentNullException>(() => placer.Place(Request(), null!));
            Assert.That(placer.Id, Is.EqualTo("placement.bsp"));
        });
    }

    private static int Separation(GridRect first, GridRect second)
    {
        var horizontal = Math.Max(second.X - first.Right, first.X - second.Right);
        var vertical = Math.Max(second.Y - first.Bottom, first.Y - second.Bottom);
        return Math.Max(horizontal, vertical);
    }
}
