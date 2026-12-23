using System;
using System.Collections.Generic;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Randomness;
using DungeonForge.Core.Rooms;
using DungeonForge.Generation.Algorithms;
using NUnit.Framework;

namespace DungeonForge.Generation.Tests.Algorithms;

[TestFixture]
public sealed class MinimumSpanningTreeConnectorTests
{
    private static IReadOnlyList<Room> Rooms(params (int X, int Y)[] centres)
    {
        var rooms = new List<Room>();
        for (var index = 0; index < centres.Length; index++)
        {
            rooms.Add(new Room(new RoomId(index), new GridRect(centres[index].X, centres[index].Y, 4, 4), RoomRole.Normal));
        }

        return rooms;
    }

    private static IReadOnlyList<RoomLink> Connect(IReadOnlyList<Room> rooms) =>
        new MinimumSpanningTreeConnector().Connect(rooms, new Pcg32Random(1UL));

    [Test]
    public void Connect_SpanningTreeHasOneLinkFewerThanRooms()
    {
        var rooms = Rooms((0, 0), (20, 0), (0, 20), (20, 20), (10, 10));

        Assert.That(Connect(rooms), Has.Count.EqualTo(rooms.Count - 1));
    }

    [Test]
    public void Connect_ProducesATreeWithoutCyclesOrDuplicates()
    {
        var rooms = Rooms((0, 0), (10, 0), (20, 0), (0, 10), (10, 10), (20, 10));
        var links = Connect(rooms);

        var parent = new Dictionary<int, int>();
        foreach (var room in rooms)
        {
            parent[room.Id.Value] = room.Id.Value;
        }

        foreach (var link in links)
        {
            var first = Find(parent, link.First.Value);
            var second = Find(parent, link.Second.Value);
            Assert.That(first, Is.Not.EqualTo(second), $"{link} closes a cycle.");
            parent[first] = second;
        }

        TestAssert.Multiple(() =>
        {
            Assert.That(links, Has.Count.EqualTo(rooms.Count - 1));
            Assert.That(DistinctPairs(links), Has.Count.EqualTo(links.Count), "A link was produced twice.");
        });
    }

    [Test]
    public void Connect_ChoosesTheCheapestTree()
    {
        // Four rooms in a row: the cheapest tree is the chain of three short links, not the two long ones.
        var rooms = Rooms((0, 0), (10, 0), (20, 0), (30, 0));
        var links = Connect(rooms);

        var weight = 0;
        foreach (var link in links)
        {
            weight += Distance(rooms[link.First.Value], rooms[link.Second.Value]);
        }

        Assert.That(weight, Is.EqualTo(30), "Prim's tree must minimise total link length.");
    }

    [Test]
    public void Connect_MatchesAReferenceKruskalTreeOnManyLayouts()
    {
        var random = new Pcg32Random(4242UL);
        for (var attempt = 0; attempt < 25; attempt++)
        {
            var count = random.NextInt(3, 9);
            var centres = new List<(int, int)>();
            for (var index = 0; index < count; index++)
            {
                centres.Add((random.NextInt(0, 60), random.NextInt(0, 60)));
            }

            var rooms = Rooms(centres.ToArray());
            var actual = Weight(rooms, Connect(rooms));
            var expected = Weight(rooms, ReferenceKruskal(rooms));

            Assert.That(actual, Is.EqualTo(expected), $"Attempt {attempt}: {actual} vs {expected}.");
        }
    }

    [Test]
    public void Connect_DoesNotDependOnInputOrder()
    {
        var rooms = Rooms((0, 0), (12, 5), (25, 30), (40, 10), (7, 44));
        var reversed = new List<Room>(rooms);
        reversed.Reverse();

        var first = DistinctPairs(Connect(rooms));
        var second = DistinctPairs(Connect(reversed));

        Assert.That(second, Is.EqualTo(first));
    }

    [Test]
    public void Connect_ConsumesNoRandomness()
    {
        var rooms = Rooms((0, 0), (5, 5), (10, 2));
        var first = new Pcg32Random(77UL);
        var second = new Pcg32Random(77UL);

        new MinimumSpanningTreeConnector().Connect(rooms, first);

        Assert.That(first.NextUInt32(), Is.EqualTo(second.NextUInt32()));
    }

    [Test]
    public void Connect_HandlesZeroAndOneRoom()
    {
        var connector = new MinimumSpanningTreeConnector();
        var random = new Pcg32Random(2UL);

        TestAssert.Multiple(() =>
        {
            Assert.That(connector.Connect(Rooms(), random), Is.Empty);
            Assert.That(connector.Connect(Rooms((0, 0)), random), Is.Empty);
            Assert.That(connector.Id, Is.EqualTo("graph.mst"));
        });
    }

    [Test]
    public void Connect_RejectsNullArguments()
    {
        var connector = new MinimumSpanningTreeConnector();

        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentNullException>(() => connector.Connect(null!, new Pcg32Random(1UL)));
            TestAssert.Throws<ArgumentNullException>(() => connector.Connect(Rooms((0, 0), (1, 1)), null!));
        });
    }

    private static HashSet<(int, int)> DistinctPairs(IReadOnlyList<RoomLink> links)
    {
        var pairs = new HashSet<(int, int)>();
        foreach (var link in links)
        {
            var low = Math.Min(link.First.Value, link.Second.Value);
            var high = Math.Max(link.First.Value, link.Second.Value);
            pairs.Add((low, high));
        }

        return pairs;
    }

    private static int Weight(IReadOnlyList<Room> rooms, IReadOnlyList<RoomLink> links)
    {
        var total = 0;
        foreach (var link in links)
        {
            total += Distance(rooms[link.First.Value], rooms[link.Second.Value]);
        }

        return total;
    }

    private static int Distance(Room first, Room second)
    {
        var a = first.Bounds.Center;
        var b = second.Bounds.Center;
        return Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);
    }

    private static List<RoomLink> ReferenceKruskal(IReadOnlyList<Room> rooms)
    {
        var edges = new List<(int Distance, int First, int Second)>();
        for (var first = 0; first < rooms.Count; first++)
        {
            for (var second = first + 1; second < rooms.Count; second++)
            {
                edges.Add((Distance(rooms[first], rooms[second]), first, second));
            }
        }

        edges.Sort();
        var parent = new int[rooms.Count];
        for (var index = 0; index < parent.Length; index++)
        {
            parent[index] = index;
        }

        var links = new List<RoomLink>();
        foreach (var edge in edges)
        {
            var first = Find(parent, edge.First);
            var second = Find(parent, edge.Second);
            if (first == second)
            {
                continue;
            }

            parent[first] = second;
            links.Add(new RoomLink(rooms[edge.First].Id, rooms[edge.Second].Id));
        }

        return links;
    }

    private static int Find(Dictionary<int, int> parent, int node)
    {
        while (parent[node] != node)
        {
            node = parent[node];
        }

        return node;
    }

    private static int Find(int[] parent, int node)
    {
        while (parent[node] != node)
        {
            node = parent[node];
        }

        return node;
    }
}
