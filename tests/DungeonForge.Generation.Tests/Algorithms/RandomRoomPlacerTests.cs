using System;
using System.Collections.Generic;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Randomness;
using DungeonForge.Generation.Algorithms;
using NUnit.Framework;

namespace DungeonForge.Generation.Tests.Algorithms;

[TestFixture]
public sealed class RandomRoomPlacerTests
{
    private static readonly GridRect Bounds = new(0, 0, 80, 60);

    private static PlacementRequest Request(
        GridRect? bounds = null,
        int minRooms = 6,
        int maxRooms = 12,
        int minSide = 4,
        int maxSide = 10,
        int spacing = 1) =>
        new(bounds ?? Bounds, new IntRange(minRooms, maxRooms), new IntRange(minSide, maxSide), new IntRange(minSide, maxSide), spacing);

    private static IReadOnlyList<GridRect> Place(PlacementRequest request, ulong seed) =>
        new RandomRoomPlacer().Place(request, new Pcg32Random(seed));

    [Test]
    public void Place_KeepsRoomsInsideBounds()
    {
        var request = Request();
        var rooms = Place(request, 1UL);

        Assert.That(rooms, Is.Not.Empty);
        foreach (var room in rooms)
        {
            Assert.That(request.Bounds.Contains(room), Is.True, $"{room} escapes {request.Bounds}.");
        }
    }

    [Test]
    public void Place_HonoursSizeAndCountRanges()
    {
        var request = Request();
        var rooms = Place(request, 2UL);

        TestAssert.Multiple(() =>
        {
            Assert.That(rooms.Count, Is.InRange(request.RoomCount.Min, request.RoomCount.Max));
            foreach (var room in rooms)
            {
                Assert.That(room.Width, Is.InRange(request.RoomWidth.Min, request.RoomWidth.Max));
                Assert.That(room.Height, Is.InRange(request.RoomHeight.Min, request.RoomHeight.Max));
            }
        });
    }

    [Test]
    public void Place_KeepsTheRequestedSpacing()
    {
        var request = Request(spacing: 2);
        var rooms = Place(request, 3UL);

        Assert.That(rooms.Count, Is.GreaterThan(1));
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
    public void Place_IsDeterministic()
    {
        TestAssert.Multiple(() =>
        {
            Assert.That(Place(Request(), 4UL), Is.EqualTo(Place(Request(), 4UL)));
        });
    }

    [Test]
    public void Place_DifferentSeedsProduceDifferentLayouts()
    {
        Assert.That(Place(Request(), 5UL), Is.Not.EqualTo(Place(Request(), 6UL)));
    }

    [Test]
    public void Place_ReturnsNothingWhenNoRoomFits()
    {
        var rooms = Place(Request(new GridRect(0, 0, 3, 3), minRooms: 1, maxRooms: 1, minSide: 5, maxSide: 5), 7UL);

        Assert.That(rooms, Is.Empty);
    }

    [Test]
    public void Place_NeverExceedsTheMaximumInACrowdedSpace()
    {
        var rooms = Place(Request(new GridRect(0, 0, 12, 12), minRooms: 1, maxRooms: 20, minSide: 5, maxSide: 5, spacing: 1), 8UL);

        Assert.That(rooms.Count, Is.LessThanOrEqualTo(20));
    }

    [Test]
    public void Settings_RejectNonPositiveAttempts()
    {
        TestAssert.Throws<ArgumentOutOfRangeException>(() => new RandomPlacementSettings(0));
    }

    [Test]
    public void Place_RejectsNullArguments()
    {
        var placer = new RandomRoomPlacer();

        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentNullException>(() => placer.Place(null!, new Pcg32Random(1UL)));
            TestAssert.Throws<ArgumentNullException>(() => placer.Place(Request(), null!));
            Assert.That(placer.Id, Is.EqualTo("placement.random"));
        });
    }

    private static int Separation(GridRect first, GridRect second)
    {
        var horizontal = Math.Max(second.X - first.Right, first.X - second.Right);
        var vertical = Math.Max(second.Y - first.Bottom, first.Y - second.Bottom);
        return Math.Max(horizontal, vertical);
    }
}
