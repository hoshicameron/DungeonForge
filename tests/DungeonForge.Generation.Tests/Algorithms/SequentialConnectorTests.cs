using System;
using System.Collections.Generic;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Randomness;
using DungeonForge.Core.Rooms;
using DungeonForge.Generation.Algorithms;
using NUnit.Framework;

namespace DungeonForge.Generation.Tests.Algorithms;

[TestFixture]
public sealed class SequentialConnectorTests
{
    private static IReadOnlyList<Room> Rooms(int count)
    {
        var rooms = new List<Room>();
        for (var index = 0; index < count; index++)
        {
            rooms.Add(new Room(new RoomId(index), new GridRect(index * 10, 0, 4, 4), RoomRole.Normal));
        }

        return rooms;
    }

    [Test]
    public void Connect_LinksEveryRoomToItsPredecessor()
    {
        var links = new SequentialConnector().Connect(Rooms(4), new Pcg32Random(1UL));

        Assert.That(links, Has.Count.EqualTo(3));
        TestAssert.Multiple(() =>
        {
            Assert.That(links[0], Is.EqualTo(new RoomLink(new RoomId(0), new RoomId(1))));
            Assert.That(links[1], Is.EqualTo(new RoomLink(new RoomId(1), new RoomId(2))));
            Assert.That(links[2], Is.EqualTo(new RoomLink(new RoomId(2), new RoomId(3))));
        });
    }

    [Test]
    public void Connect_ProducesNoLinksForZeroOrOneRoom()
    {
        var connector = new SequentialConnector();
        var random = new Pcg32Random(2UL);

        TestAssert.Multiple(() =>
        {
            Assert.That(connector.Connect(Rooms(0), random), Is.Empty);
            Assert.That(connector.Connect(Rooms(1), random), Is.Empty);
        });
    }

    [Test]
    public void Connect_DoesNotConsumeRandomness()
    {
        var connector = new SequentialConnector();
        var first = new Pcg32Random(3UL);
        var second = new Pcg32Random(3UL);

        connector.Connect(Rooms(5), first);

        Assert.That(first.NextUInt32(), Is.EqualTo(second.NextUInt32()), "Geometry-free connectors must not disturb the stream.");
        Assert.That(connector.Id, Is.EqualTo("graph.sequential"));
    }

    [Test]
    public void Connect_RejectsNullArguments()
    {
        var connector = new SequentialConnector();

        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentNullException>(() => connector.Connect(null!, new Pcg32Random(1UL)));
            TestAssert.Throws<ArgumentNullException>(() => connector.Connect(Rooms(2), null!));
        });
    }
}
