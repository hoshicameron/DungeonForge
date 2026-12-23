using System;
using System.Collections.Generic;
using System.Linq;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Rooms;
using DungeonForge.Core.Topology;
using NUnit.Framework;

namespace DungeonForge.Core.Tests.Topology;

[TestFixture]
public sealed class DungeonGraphTests
{
    private static Room CreateRoom(int id) =>
        new(new RoomId(id), new GridRect(id * 10, 0, 4, 4), RoomRole.Normal);

    private static Connection CreateConnection(int id, int from, int to) =>
        new(new ConnectionId(id), new RoomId(from), new RoomId(to));

    private static DungeonGraph CreateChain(params int[] roomIds)
    {
        Room[] rooms = roomIds.Select(CreateRoom).ToArray();
        Connection[] connections = new Connection[Math.Max(0, roomIds.Length - 1)];
        for (int i = 0; i < connections.Length; i++)
        {
            connections[i] = CreateConnection(i, roomIds[i], roomIds[i + 1]);
        }

        return new DungeonGraph(rooms, connections);
    }

    [Test]
    public void Constructor_RejectsNullCollections()
    {
        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentNullException>(() => _ = new DungeonGraph(null!, Array.Empty<Connection>()));
            TestAssert.Throws<ArgumentNullException>(() => _ = new DungeonGraph(Array.Empty<Room>(), null!));
        });
    }

    [Test]
    public void Constructor_RejectsNullEntries()
    {
        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentException>(() => _ = new DungeonGraph(new Room[] { null! }, Array.Empty<Connection>()));
            TestAssert.Throws<ArgumentException>(
                () => _ = new DungeonGraph(new[] { CreateRoom(0) }, new Connection[] { null! }));
        });
    }

    [Test]
    public void Constructor_RejectsDuplicateRoomIdentifiers()
    {
        Room[] rooms = { CreateRoom(0), CreateRoom(0) };

        ArgumentException exception = TestAssert.Throws<ArgumentException>(
            () => _ = new DungeonGraph(rooms, Array.Empty<Connection>()))!;

        Assert.That(exception.Message, Does.Contain("room:0"));
    }

    [Test]
    public void Constructor_RejectsDuplicateConnectionIdentifiers()
    {
        Connection[] connections = { CreateConnection(0, 0, 1), CreateConnection(0, 1, 2) };

        TestAssert.Throws<ArgumentException>(
            () => _ = new DungeonGraph(new[] { CreateRoom(0), CreateRoom(1), CreateRoom(2) }, connections));
    }

    [Test]
    public void Constructor_RejectsDanglingEndpoints()
    {
        Connection[] connections = { CreateConnection(0, 0, 5) };

        ArgumentException exception = TestAssert.Throws<ArgumentException>(
            () => _ = new DungeonGraph(new[] { CreateRoom(0), CreateRoom(1) }, connections))!;

        Assert.That(exception.Message, Does.Contain("not part of this graph"));
    }

    [Test]
    public void Constructor_RejectsDuplicateEdges()
    {
        Connection[] connections = { CreateConnection(0, 0, 1), CreateConnection(1, 1, 0) };

        TestAssert.Throws<ArgumentException>(
            () => _ = new DungeonGraph(new[] { CreateRoom(0), CreateRoom(1) }, connections));
    }

    [Test]
    public void Rooms_AreOrderedByIdentifierRegardlessOfInputOrder()
    {
        DungeonGraph graph = new(
            new[] { CreateRoom(3), CreateRoom(0), CreateRoom(2), CreateRoom(1) },
            Array.Empty<Connection>());

        Assert.That(graph.Rooms.Select(room => room.Id.Value), Is.EqualTo(new[] { 0, 1, 2, 3 }));
    }

    [Test]
    public void Connections_AreOrderedByIdentifierRegardlessOfInputOrder()
    {
        DungeonGraph graph = new(
            new[] { CreateRoom(0), CreateRoom(1), CreateRoom(2) },
            new[] { CreateConnection(2, 1, 2), CreateConnection(0, 0, 1), CreateConnection(1, 0, 2) });

        Assert.That(graph.Connections.Select(connection => connection.Id.Value), Is.EqualTo(new[] { 0, 1, 2 }));
    }

    [Test]
    public void Neighbors_AreOrderedByIdentifier()
    {
        DungeonGraph graph = new(
            new[] { CreateRoom(0), CreateRoom(1), CreateRoom(2), CreateRoom(3) },
            new[] { CreateConnection(0, 0, 3), CreateConnection(1, 0, 1), CreateConnection(2, 0, 2) });

        Assert.That(graph.GetNeighbors(new RoomId(0)).Select(id => id.Value), Is.EqualTo(new[] { 1, 2, 3 }));
    }

    [Test]
    public void GetDegree_CountsIncidentConnections()
    {
        DungeonGraph graph = CreateChain(0, 1, 2);

        TestAssert.Multiple(() =>
        {
            Assert.That(graph.GetDegree(new RoomId(0)), Is.EqualTo(1));
            Assert.That(graph.GetDegree(new RoomId(1)), Is.EqualTo(2));
            Assert.That(graph.GetDegree(new RoomId(2)), Is.EqualTo(1));
        });
    }

    [Test]
    public void GetConnections_ReturnsIncidentConnectionsInIdentifierOrder()
    {
        DungeonGraph graph = CreateChain(0, 1, 2);

        Assert.That(graph.GetConnections(new RoomId(1)).Select(connection => connection.Id.Value), Is.EqualTo(new[] { 0, 1 }));
    }

    [Test]
    public void AreConnected_RequiresADirectConnection()
    {
        DungeonGraph graph = CreateChain(0, 1, 2);

        TestAssert.Multiple(() =>
        {
            Assert.That(graph.AreConnected(new RoomId(0), new RoomId(1)), Is.True);
            Assert.That(graph.AreConnected(new RoomId(0), new RoomId(2)), Is.False, "Reachability is not adjacency.");
        });
    }

    [Test]
    public void IsReachable_FollowsTransitivePaths()
    {
        DungeonGraph graph = CreateChain(0, 1, 2, 3);

        TestAssert.Multiple(() =>
        {
            Assert.That(graph.IsReachable(new RoomId(0), new RoomId(3)), Is.True);
            Assert.That(graph.IsReachable(new RoomId(3), new RoomId(0)), Is.True, "Connections are undirected.");
            Assert.That(graph.IsReachable(new RoomId(0), new RoomId(0)), Is.True);
        });
    }

    [Test]
    public void IsReachable_IsFalseAcrossDisconnectedRegions()
    {
        DungeonGraph graph = new(
            new[] { CreateRoom(0), CreateRoom(1), CreateRoom(2) },
            new[] { CreateConnection(0, 0, 1) });

        TestAssert.Multiple(() =>
        {
            Assert.That(graph.IsReachable(new RoomId(0), new RoomId(2)), Is.False);
            Assert.That(graph.IsReachable(new RoomId(2), new RoomId(2)), Is.True);
        });
    }

    [Test]
    public void GetReachableRooms_IncludesStartAndIsSorted()
    {
        DungeonGraph graph = new(
            new[] { CreateRoom(2), CreateRoom(0), CreateRoom(1), CreateRoom(9) },
            new[] { CreateConnection(0, 2, 1), CreateConnection(1, 1, 0) });

        Assert.That(
            graph.GetReachableRooms(new RoomId(2)).Select(id => id.Value),
            Is.EqualTo(new[] { 0, 1, 2 }));
    }

    [Test]
    public void GetConnectedComponents_GroupsAndOrdersDeterministically()
    {
        DungeonGraph graph = new(
            new[] { CreateRoom(0), CreateRoom(1), CreateRoom(2), CreateRoom(3), CreateRoom(4) },
            new[] { CreateConnection(0, 0, 1), CreateConnection(1, 2, 3) });

        IReadOnlyList<IReadOnlyList<RoomId>> components = graph.GetConnectedComponents();

        TestAssert.Multiple(() =>
        {
            Assert.That(components, Has.Count.EqualTo(3));
            Assert.That(components[0].Select(id => id.Value), Is.EqualTo(new[] { 0, 1 }));
            Assert.That(components[1].Select(id => id.Value), Is.EqualTo(new[] { 2, 3 }));
            Assert.That(components[2].Select(id => id.Value), Is.EqualTo(new[] { 4 }));
        });
    }

    [Test]
    public void EmptyGraph_IsValidAndHasNoComponents()
    {
        DungeonGraph graph = new(Array.Empty<Room>(), Array.Empty<Connection>());

        TestAssert.Multiple(() =>
        {
            Assert.That(graph.RoomCount, Is.Zero);
            Assert.That(graph.ConnectionCount, Is.Zero);
            Assert.That(graph.GetConnectedComponents(), Is.Empty);
        });
    }

    [Test]
    public void Lookup_ReportsMissingRooms()
    {
        DungeonGraph graph = CreateChain(0, 1);
        RoomId missing = new(9);

        TestAssert.Multiple(() =>
        {
            Assert.That(graph.ContainsRoom(new RoomId(0)), Is.True);
            Assert.That(graph.ContainsRoom(missing), Is.False);
            Assert.That(graph.TryGetRoom(new RoomId(0), out Room? found), Is.True);
            Assert.That(found!.Id.Value, Is.EqualTo(0));
            Assert.That(graph.TryGetRoom(missing, out Room? notFound), Is.False);
            Assert.That(notFound, Is.Null);
            Assert.That(graph.GetRoom(new RoomId(1)).Id.Value, Is.EqualTo(1));
        });
    }

    [Test]
    public void Queries_RejectUnknownRooms()
    {
        DungeonGraph graph = CreateChain(0, 1);
        RoomId missing = new(9);

        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentException>(() => graph.GetRoom(missing));
            TestAssert.Throws<ArgumentException>(() => graph.GetNeighbors(missing));
            TestAssert.Throws<ArgumentException>(() => graph.GetConnections(missing));
            TestAssert.Throws<ArgumentException>(() => graph.GetDegree(missing));
            TestAssert.Throws<ArgumentException>(() => graph.AreConnected(missing, new RoomId(0)));
            TestAssert.Throws<ArgumentException>(() => graph.AreConnected(new RoomId(0), missing));
            TestAssert.Throws<ArgumentException>(() => graph.IsReachable(missing, new RoomId(0)));
            TestAssert.Throws<ArgumentException>(() => graph.IsReachable(new RoomId(0), missing));
            TestAssert.Throws<ArgumentException>(() => graph.GetReachableRooms(missing));
        });
    }

    [Test]
    public void ReturnedCollections_CannotBeMutated()
    {
        DungeonGraph graph = CreateChain(0, 1);

        IList<Room> rooms = (IList<Room>)graph.Rooms;
        IList<Connection> connections = (IList<Connection>)graph.Connections;
        IList<RoomId> neighbors = (IList<RoomId>)graph.GetNeighbors(new RoomId(0));

        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<NotSupportedException>(() => rooms.Add(CreateRoom(9)));
            TestAssert.Throws<NotSupportedException>(() => connections.Clear());
            TestAssert.Throws<NotSupportedException>(() => neighbors.Add(new RoomId(9)));
        });
    }

    [Test]
    public void Construction_ProducesIdenticalTopologyForAnyInputOrder()
    {
        Room[] rooms = { CreateRoom(0), CreateRoom(1), CreateRoom(2) };
        Connection[] connections = { CreateConnection(0, 0, 1), CreateConnection(1, 1, 2) };

        DungeonGraph forward = new(rooms, connections);
        DungeonGraph reversed = new(rooms.Reverse().ToArray(), connections.Reverse().ToArray());

        TestAssert.Multiple(() =>
        {
            Assert.That(reversed.Rooms, Is.EqualTo(forward.Rooms));
            Assert.That(reversed.Connections, Is.EqualTo(forward.Connections));
            Assert.That(reversed.GetNeighbors(new RoomId(1)), Is.EqualTo(forward.GetNeighbors(new RoomId(1))));
            Assert.That(
                reversed.GetConnectedComponents().Select(component => component.ToArray()),
                Is.EqualTo(forward.GetConnectedComponents().Select(component => component.ToArray())));
        });
    }
}
