using System;
using System.Collections.Generic;
using System.Linq;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Randomness;
using DungeonForge.Core.Rooms;
using DungeonForge.Generation.Algorithms;
using NUnit.Framework;

namespace DungeonForge.Generation.Tests.Algorithms;

[TestFixture]
public sealed class LoopConnectorTests
{
    private static IReadOnlyList<Room> Grid(int columns, int rows, int step)
    {
        var rooms = new List<Room>();
        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                rooms.Add(new Room(
                    new RoomId((row * columns) + column),
                    new GridRect(column * step, row * step, 4, 4),
                    RoomRole.Normal));
            }
        }

        return rooms;
    }

    private static IReadOnlyList<RoomLink> Connect(IReadOnlyList<Room> rooms, LoopSettings? settings = null) =>
        new LoopConnector(new MinimumSpanningTreeConnector(), settings).Connect(rooms, new Pcg32Random(1UL));

    [Test]
    public void Connect_KeepsTheInnerTopology()
    {
        var rooms = Grid(4, 4, 10);
        var inner = new MinimumSpanningTreeConnector().Connect(rooms, new Pcg32Random(1UL));
        var withLoops = Connect(rooms);

        foreach (var link in inner)
        {
            Assert.That(withLoops, Does.Contain(link), "A loop connector must not drop links.");
        }
    }

    [Test]
    public void Connect_AddsTheRequestedNumberOfExtraLinks()
    {
        var rooms = Grid(4, 4, 10);
        var inner = new MinimumSpanningTreeConnector().Connect(rooms, new Pcg32Random(1UL));
        var withLoops = Connect(rooms, new LoopSettings(extraLinkPercent: 50));

        Assert.That(withLoops, Has.Count.EqualTo(inner.Count + (inner.Count * 50 / 100)));
    }

    [Test]
    public void Connect_CreatesCyclesAndNeverDuplicatesLinks()
    {
        var rooms = Grid(3, 3, 8);
        var links = Connect(rooms);

        var pairs = new HashSet<(int, int)>();
        foreach (var link in links)
        {
            var low = Math.Min(link.First.Value, link.Second.Value);
            var high = Math.Max(link.First.Value, link.Second.Value);
            Assert.That(pairs.Add((low, high)), Is.True, $"{link} was produced twice.");
        }

        Assert.That(links.Count - rooms.Count + 1, Is.GreaterThan(0), "The graph must contain at least one cycle.");
    }

    [Test]
    public void Connect_ReducesDeadEnds()
    {
        var rooms = Grid(4, 4, 10);
        var inner = new MinimumSpanningTreeConnector().Connect(rooms, new Pcg32Random(1UL));
        var withLoops = Connect(rooms, new LoopSettings(extraLinkPercent: 60));

        Assert.That(CountDeadEnds(rooms, withLoops), Is.LessThan(CountDeadEnds(rooms, inner)));
    }

    [Test]
    public void Connect_RespectsTheMaximumLinkLength()
    {
        var rooms = Grid(6, 6, 20);
        var links = Connect(rooms, new LoopSettings(extraLinkPercent: 100, maximumExtraLinkLength: 5));

        var inner = new MinimumSpanningTreeConnector().Connect(rooms, new Pcg32Random(1UL));
        foreach (var link in links)
        {
            if (inner.Contains(link))
            {
                continue;
            }

            var distance = Distance(rooms[link.First.Value], rooms[link.Second.Value]);
            Assert.That(distance, Is.LessThanOrEqualTo(5), $"{link} is {distance} cells long.");
        }
    }

    [Test]
    public void Connect_IsDeterministic()
    {
        var rooms = Grid(4, 3, 9);

        Assert.That(Connect(rooms), Is.EqualTo(Connect(rooms)));
    }

    [Test]
    public void Connect_AddsNothingToTinyDungeons()
    {
        var connector = new LoopConnector(new SequentialConnector());
        var random = new Pcg32Random(5UL);

        TestAssert.Multiple(() =>
        {
            Assert.That(connector.Connect(Grid(1, 1, 10), random), Is.Empty);
            Assert.That(connector.Connect(Grid(2, 1, 10), random), Has.Count.EqualTo(1));
            Assert.That(connector.Id, Is.EqualTo("graph.sequential+loops"));
        });
    }

    [Test]
    public void Settings_RejectNegativeValues()
    {
        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentOutOfRangeException>(() => new LoopSettings(extraLinkPercent: -1));
            TestAssert.Throws<ArgumentOutOfRangeException>(() => new LoopSettings(maximumExtraLinkLength: -1));
        });
    }

    [Test]
    public void Connect_RejectsNullArguments()
    {
        var rooms = Grid(2, 2, 8);

        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentNullException>(() => new LoopConnector(null!));
            TestAssert.Throws<ArgumentNullException>(() => Connect(null!));
            TestAssert.Throws<ArgumentNullException>(
                () => new LoopConnector(new SequentialConnector()).Connect(rooms, null!));
        });
    }

    private static int CountDeadEnds(IReadOnlyList<Room> rooms, IReadOnlyList<RoomLink> links)
    {
        var degree = new Dictionary<int, int>();
        foreach (var room in rooms)
        {
            degree[room.Id.Value] = 0;
        }

        foreach (var link in links)
        {
            degree[link.First.Value]++;
            degree[link.Second.Value]++;
        }

        var deadEnds = 0;
        foreach (var value in degree.Values)
        {
            if (value <= 1)
            {
                deadEnds++;
            }
        }

        return deadEnds;
    }

    private static int Distance(Room first, Room second)
    {
        var a = first.Bounds.Center;
        var b = second.Bounds.Center;
        return Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);
    }
}
