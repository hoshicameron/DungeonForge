using System;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Randomness;
using DungeonForge.Generation.Algorithms;
using NUnit.Framework;

namespace DungeonForge.Generation.Tests.Algorithms;

[TestFixture]
public sealed class RandomWalkRoomPlacerTests
{
    private static readonly GridRect Bounds = new(0, 0, 80, 60);

    private static PlacementRequest Request(
        GridRect? bounds = null,
        int minRooms = 6,
        int maxRooms = 10,
        int minSide = 4,
        int maxSide = 8,
        int spacing = 1) =>
        new(bounds ?? Bounds, new IntRange(minRooms, maxRooms), new IntRange(minSide, maxSide), new IntRange(minSide, maxSide), spacing);

    [Test]
    public void Place_SatisfiesTheContractAcrossSeeds()
    {
        var placer = new RandomWalkRoomPlacer();

        for (var seed = 0UL; seed < 10; seed++)
        {
            PlacementInvariants.AssertContract(placer, Request(), seed);
        }
    }

    [Test]
    public void Place_ReachesTheMinimumRoomCountInASpaciousRoom()
    {
        var placer = new RandomWalkRoomPlacer();
        var request = Request(new GridRect(0, 0, 100, 80));

        for (var seed = 0UL; seed < 5; seed++)
        {
            var rooms = placer.Place(request, new Pcg32Random(seed));
            Assert.That(rooms.Count, Is.GreaterThanOrEqualTo(request.RoomCount.Min), $"Seed {seed} produced {rooms.Count} rooms.");
        }
    }

    [Test]
    public void Place_DependsOnTheSeed()
    {
        PlacementInvariants.AssertSeedSensitivity(new RandomWalkRoomPlacer(), Request(), 1UL, 2UL);
    }

    [Test]
    public void Place_StopsAtTheStepBudgetInACrowdedSpace()
    {
        var placer = new RandomWalkRoomPlacer(new RandomWalkSettings(stepBudget: 40));
        var rooms = placer.Place(Request(new GridRect(0, 0, 200, 200), minRooms: 20, maxRooms: 30), new Pcg32Random(6UL));

        Assert.That(rooms.Count, Is.LessThan(20), "A small step budget cannot fill a large space.");
    }

    [Test]
    public void Place_ReturnsNothingWhenNoRoomFits()
    {
        var rooms = new RandomWalkRoomPlacer().Place(
            Request(new GridRect(0, 0, 3, 3), minRooms: 1, maxRooms: 1, minSide: 6, maxSide: 6),
            new Pcg32Random(7UL));

        Assert.That(rooms, Is.Empty);
    }

    [Test]
    public void Settings_RejectInvalidValues()
    {
        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentOutOfRangeException>(() => new RandomWalkSettings(stepsPerRoom: 0));
            TestAssert.Throws<ArgumentOutOfRangeException>(() => new RandomWalkSettings(attemptsPerRoom: 0));
            TestAssert.Throws<ArgumentOutOfRangeException>(() => new RandomWalkSettings(stepBudget: 0));
        });
    }

    [Test]
    public void Place_RejectsNullArguments()
    {
        var placer = new RandomWalkRoomPlacer();

        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentNullException>(() => placer.Place(null!, new Pcg32Random(1UL)));
            TestAssert.Throws<ArgumentNullException>(() => placer.Place(Request(), null!));
            Assert.That(placer.Id, Is.EqualTo("placement.random-walk"));
        });
    }
}
