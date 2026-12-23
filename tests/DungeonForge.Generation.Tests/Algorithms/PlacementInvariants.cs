using System;
using System.Collections.Generic;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Randomness;
using DungeonForge.Generation.Algorithms;
using NUnit.Framework;

namespace DungeonForge.Generation.Tests.Algorithms;

/// <summary>
/// The <see cref="IRoomPlacer"/> contract, expressed once so every placer is held to the same standard.
/// </summary>
internal static class PlacementInvariants
{
    /// <summary>
    /// Asserts the full contract for a placer and a seed, and returns the produced rooms.
    /// </summary>
    internal static IReadOnlyList<GridRect> AssertContract(IRoomPlacer placer, PlacementRequest request, ulong seed)
    {
        var rooms = placer.Place(request, new Pcg32Random(seed));

        Assert.That(
            rooms.Count,
            Is.LessThanOrEqualTo(request.RoomCount.Max),
            $"{placer.Id} exceeded the maximum room count.");

        foreach (var room in rooms)
        {
            Assert.That(request.Bounds.Contains(room), Is.True, $"{placer.Id} placed {room} outside {request.Bounds}.");
            Assert.That(room.Width, Is.InRange(request.RoomWidth.Min, request.RoomWidth.Max), $"{placer.Id} width out of range.");
            Assert.That(room.Height, Is.InRange(request.RoomHeight.Min, request.RoomHeight.Max), $"{placer.Id} height out of range.");
        }

        for (var first = 0; first < rooms.Count; first++)
        {
            for (var second = first + 1; second < rooms.Count; second++)
            {
                Assert.That(
                    Separation(rooms[first], rooms[second]),
                    Is.GreaterThanOrEqualTo(request.MinimumRoomSpacing),
                    $"{placer.Id} placed {rooms[first]} and {rooms[second]} too close.");
            }
        }

        Assert.That(
            placer.Place(request, new Pcg32Random(seed)),
            Is.EqualTo(rooms),
            $"{placer.Id} is not deterministic for seed {seed}.");

        return rooms;
    }

    /// <summary>
    /// Asserts that a placer produces different layouts for different seeds.
    /// </summary>
    internal static void AssertSeedSensitivity(IRoomPlacer placer, PlacementRequest request, ulong first, ulong second)
    {
        var one = placer.Place(request, new Pcg32Random(first));
        var other = placer.Place(request, new Pcg32Random(second));

        Assert.That(one, Is.Not.EqualTo(other), $"{placer.Id} ignored the seed.");
    }

    internal static int Separation(GridRect first, GridRect second)
    {
        var horizontal = Math.Max(second.X - first.Right, first.X - second.Right);
        var vertical = Math.Max(second.Y - first.Bottom, first.Y - second.Bottom);
        return Math.Max(horizontal, vertical);
    }
}
