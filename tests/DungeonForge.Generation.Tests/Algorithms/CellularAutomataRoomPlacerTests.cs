using System;
using System.Collections.Generic;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Randomness;
using DungeonForge.Generation.Algorithms;
using NUnit.Framework;

namespace DungeonForge.Generation.Tests.Algorithms;

[TestFixture]
public sealed class CellularAutomataRoomPlacerTests
{
    private static readonly GridRect Bounds = new(0, 0, 80, 60);

    private static PlacementRequest Request(
        GridRect? bounds = null,
        int minRooms = 4,
        int maxRooms = 8,
        int minSide = 4,
        int maxSide = 8,
        int spacing = 1) =>
        new(bounds ?? Bounds, new IntRange(minRooms, maxRooms), new IntRange(minSide, maxSide), new IntRange(minSide, maxSide), spacing);

    [Test]
    public void Place_SatisfiesTheContractAcrossSeeds()
    {
        var placer = new CellularAutomataRoomPlacer();

        for (var seed = 0UL; seed < 10; seed++)
        {
            PlacementInvariants.AssertContract(placer, Request(), seed);
        }
    }

    [Test]
    public void Place_ProducesRoomsInMostConfigurations()
    {
        var placer = new CellularAutomataRoomPlacer();
        var produced = 0;

        for (var seed = 0UL; seed < 10; seed++)
        {
            if (placer.Place(Request(), new Pcg32Random(seed)).Count > 0)
            {
                produced++;
            }
        }

        Assert.That(produced, Is.GreaterThanOrEqualTo(7), "The automaton should find open space for most seeds.");
    }

    [Test]
    public void Place_DependsOnTheSeed()
    {
        PlacementInvariants.AssertSeedSensitivity(new CellularAutomataRoomPlacer(), Request(), 1UL, 2UL);
    }

    [Test]
    public void Place_ReturnsNothingWhenTheSpaceCannotHoldARoom()
    {
        var rooms = new CellularAutomataRoomPlacer().Place(
            Request(new GridRect(0, 0, 4, 4), minRooms: 1, maxRooms: 1, minSide: 12, maxSide: 12),
            new Pcg32Random(3UL));

        Assert.That(rooms, Is.Empty);
    }

    [Test]
    public void Place_KeepsRoomsInsideNonOriginBounds()
    {
        var request = Request(new GridRect(-40, -30, 60, 50));
        var rooms = new CellularAutomataRoomPlacer().Place(request, new Pcg32Random(4UL));

        foreach (var room in rooms)
        {
            Assert.That(request.Bounds.Contains(room), Is.True, $"{room} escapes {request.Bounds}.");
        }
    }

    [Test]
    public void Settings_RejectInvalidValues()
    {
        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentOutOfRangeException>(() => new CellularAutomataSettings(fillPercent: 0));
            TestAssert.Throws<ArgumentOutOfRangeException>(() => new CellularAutomataSettings(fillPercent: 100));
            TestAssert.Throws<ArgumentOutOfRangeException>(() => new CellularAutomataSettings(iterations: 0));
            TestAssert.Throws<ArgumentOutOfRangeException>(() => new CellularAutomataSettings(minimumRegionArea: 0));
        });
    }

    [Test]
    public void Place_MeetsTheRequestedMinimumInTightBounds()
    {
        // One automaton mask yields one room per open region, so a 72x40 grid with 8-10 rooms of 4x7 regularly fell short
        // before the placer retried with a fresh mask. This pins that fix.
        var placer = new CellularAutomataRoomPlacer();
        var request = Request(new GridRect(0, 0, 72, 40), minRooms: 8, maxRooms: 10, minSide: 4, maxSide: 7);

        for (var seed = 0UL; seed < 20; seed++)
        {
            var rooms = placer.Place(request, new Pcg32Random(seed));

            Assert.That(
                rooms.Count,
                Is.InRange(8, 10),
                $"Seed {seed} produced {rooms.Count} rooms where 8 to 10 were requested.");
        }
    }

    [Test]
    public void Place_RejectsNullArguments()
    {
        var placer = new CellularAutomataRoomPlacer();

        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentNullException>(() => placer.Place(null!, new Pcg32Random(1UL)));
            TestAssert.Throws<ArgumentNullException>(() => placer.Place(Request(), null!));
            Assert.That(placer.Id, Is.EqualTo("placement.cellular-automata"));
        });
    }
}
