using System;
using System.Linq;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Rooms;
using DungeonForge.Core.Topology;
using NUnit.Framework;

namespace DungeonForge.Core.Tests;

[TestFixture]
public sealed class LogicalDungeonBuilderTests
{
    private static readonly GridRect Bounds = new(0, 0, 40, 30);

    [Test]
    public void Constructor_RejectsEmptyBounds()
    {
        TestAssert.Throws<ArgumentException>(() => _ = new LogicalDungeonBuilder(default));
    }

    [Test]
    public void AddRoom_AssignsSequentialIdentifiers()
    {
        LogicalDungeonBuilder builder = new(Bounds);

        RoomId first = builder.AddRoom(new GridRect(1, 1, 3, 3));
        RoomId second = builder.AddRoom(new GridRect(6, 1, 3, 3));

        TestAssert.Multiple(() =>
        {
            Assert.That(first.Value, Is.Zero);
            Assert.That(second.Value, Is.EqualTo(1));
            Assert.That(builder.RoomCount, Is.EqualTo(2));
        });
    }

    [Test]
    public void AddRoom_DefaultsToNormalRole()
    {
        LogicalDungeonBuilder builder = new(Bounds);
        RoomId id = builder.AddRoom(new GridRect(1, 1, 3, 3));

        LogicalDungeon dungeon = builder.Build();

        Assert.That(dungeon.Graph.GetRoom(id).Role, Is.EqualTo(RoomRole.Normal));
    }

    [Test]
    public void AddRoom_WithExplicitRoomAdvancesIdentifierAllocation()
    {
        LogicalDungeonBuilder builder = new(Bounds);
        builder.AddRoom(new Room(new RoomId(7), new GridRect(1, 1, 2, 2), RoomRole.Boss));

        RoomId next = builder.AddRoom(new GridRect(5, 5, 2, 2));

        Assert.That(next.Value, Is.EqualTo(8), "Automatic identifiers must not collide with explicit ones.");
    }

    [Test]
    public void AddRoom_RejectsDuplicateExplicitIdentifier()
    {
        LogicalDungeonBuilder builder = new(Bounds);
        builder.AddRoom(new Room(new RoomId(1), new GridRect(1, 1, 2, 2), RoomRole.Normal));

        TestAssert.Throws<ArgumentException>(
            () => builder.AddRoom(new Room(new RoomId(1), new GridRect(5, 5, 2, 2), RoomRole.Normal)));
    }

    [Test]
    public void Connect_AssignsSequentialIdentifiers()
    {
        LogicalDungeonBuilder builder = new(Bounds);
        RoomId a = builder.AddRoom(new GridRect(1, 1, 2, 2));
        RoomId b = builder.AddRoom(new GridRect(5, 1, 2, 2));
        RoomId c = builder.AddRoom(new GridRect(9, 1, 2, 2));

        ConnectionId first = builder.Connect(a, b);
        ConnectionId second = builder.Connect(b, c);

        TestAssert.Multiple(() =>
        {
            Assert.That(first.Value, Is.Zero);
            Assert.That(second.Value, Is.EqualTo(1));
            Assert.That(builder.ConnectionCount, Is.EqualTo(2));
        });
    }

    [Test]
    public void Connect_RejectsUnknownRoomsSelfConnectionsAndDuplicates()
    {
        LogicalDungeonBuilder builder = new(Bounds);
        RoomId a = builder.AddRoom(new GridRect(1, 1, 2, 2));
        RoomId b = builder.AddRoom(new GridRect(5, 1, 2, 2));
        builder.Connect(a, b);

        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentException>(() => builder.Connect(a, new RoomId(9)));
            TestAssert.Throws<ArgumentException>(() => builder.Connect(new RoomId(9), a));
            TestAssert.Throws<ArgumentException>(() => builder.Connect(a, a));
            TestAssert.Throws<ArgumentException>(() => builder.Connect(a, b));
            TestAssert.Throws<ArgumentException>(() => builder.Connect(b, a));
        });
    }

    [Test]
    public void Build_ReturnsSnapshotUnaffectedByLaterCalls()
    {
        LogicalDungeonBuilder builder = new(Bounds);
        RoomId a = builder.AddRoom(new GridRect(1, 1, 2, 2));
        LogicalDungeon first = builder.Build();

        builder.AddRoom(new GridRect(5, 1, 2, 2));

        TestAssert.Multiple(() =>
        {
            Assert.That(first.Rooms, Has.Count.EqualTo(1));
            Assert.That(first.Graph.ContainsRoom(a), Is.True);
            Assert.That(builder.RoomCount, Is.EqualTo(2));
        });
    }

    [Test]
    public void IdenticalCallSequences_ProduceEqualDungeons()
    {
        static LogicalDungeon Build()
        {
            LogicalDungeonBuilder builder = new(Bounds);
            RoomId a = builder.AddRoom(new GridRect(1, 1, 4, 4), RoomRole.Start);
            RoomId b = builder.AddRoom(new GridRect(10, 1, 4, 4), RoomRole.Boss);
            builder.Connect(a, b);
            return builder.Build();
        }

        LogicalDungeon first = Build();
        LogicalDungeon second = Build();

        TestAssert.Multiple(() =>
        {
            Assert.That(second.Rooms, Is.EqualTo(first.Rooms));
            Assert.That(second.Connections, Is.EqualTo(first.Connections));
            Assert.That(second.Bounds, Is.EqualTo(first.Bounds));
        });
    }
}

[TestFixture]
public sealed class LogicalDungeonTests
{
    private static LogicalDungeon CreateDungeon(out RoomId start, out RoomId boss)
    {
        LogicalDungeonBuilder builder = new(new GridRect(0, 0, 40, 30));
        start = builder.AddRoom(new GridRect(1, 1, 4, 4), RoomRole.Start);
        boss = builder.AddRoom(new GridRect(20, 10, 6, 6), RoomRole.Boss);
        builder.Connect(start, boss);
        return builder.Build();
    }

    [Test]
    public void Constructor_RejectsEmptyBounds()
    {
        TestAssert.Throws<ArgumentException>(
            () => _ = new LogicalDungeon(default, Array.Empty<Room>(), Array.Empty<Connection>()));
    }

    [Test]
    public void Constructor_PropagatesStructuralViolations()
    {
        Room room = new(new RoomId(0), new GridRect(1, 1, 2, 2), RoomRole.Normal);
        Connection dangling = new(new ConnectionId(0), new RoomId(0), new RoomId(5));

        TestAssert.Throws<ArgumentException>(
            () => _ = new LogicalDungeon(new GridRect(0, 0, 10, 10), new[] { room }, new[] { dangling }));
    }

    [Test]
    public void Dungeon_ExposesBoundsRoomsAndTopology()
    {
        LogicalDungeon dungeon = CreateDungeon(out RoomId start, out RoomId boss);

        TestAssert.Multiple(() =>
        {
            Assert.That(dungeon.Bounds, Is.EqualTo(new GridRect(0, 0, 40, 30)));
            Assert.That(dungeon.Rooms, Has.Count.EqualTo(2));
            Assert.That(dungeon.Connections, Has.Count.EqualTo(1));
            Assert.That(dungeon.Graph.AreConnected(start, boss), Is.True);
            Assert.That(dungeon.Graph.GetRoom(start).Role, Is.EqualTo(RoomRole.Start));
            Assert.That(dungeon.Graph.GetRoom(boss).Role, Is.EqualTo(RoomRole.Boss));
        });
    }

    [Test]
    public void Rooms_AreOrderedByIdentifier()
    {
        LogicalDungeon dungeon = CreateDungeon(out _, out _);

        Assert.That(dungeon.Rooms.Select(room => room.Id.Value), Is.EqualTo(new[] { 0, 1 }));
    }

    [Test]
    public void ToString_SummarisesTheDungeon()
    {
        LogicalDungeon dungeon = CreateDungeon(out _, out _);

        Assert.That(dungeon.ToString(), Is.EqualTo("dungeon [0, 0, 40x30] rooms=2 connections=1"));
    }

    [Test]
    public void Rooms_MayLieOutsideBoundsOrOverlapUntilValidationRuns()
    {
        LogicalDungeonBuilder builder = new(new GridRect(0, 0, 4, 4));
        builder.AddRoom(new GridRect(0, 0, 4, 4));
        builder.AddRoom(new GridRect(0, 0, 4, 4));
        builder.AddRoom(new GridRect(50, 50, 2, 2));

        LogicalDungeon dungeon = builder.Build();

        Assert.That(dungeon.Rooms, Has.Count.EqualTo(3), "Layout quality is a validation concern, not a model constraint.");
    }
}
