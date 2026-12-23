using System;
using DungeonForge.Core.Rooms;
using DungeonForge.Core.Topology;
using NUnit.Framework;

namespace DungeonForge.Core.Tests.Topology;

[TestFixture]
public sealed class ConnectionTests
{
    private static readonly RoomId First = new(1);
    private static readonly RoomId Second = new(4);
    private static readonly ConnectionId Id = new(0);

    [Test]
    public void Constructor_RejectsSelfConnection()
    {
        TestAssert.Throws<ArgumentException>(() => _ = new Connection(Id, First, First));
    }

    [Test]
    public void Constructor_OrdersEndpointsByRoomId()
    {
        Connection forward = new(Id, First, Second);
        Connection reversed = new(Id, Second, First);

        TestAssert.Multiple(() =>
        {
            Assert.That(forward.From, Is.EqualTo(First));
            Assert.That(forward.To, Is.EqualTo(Second));
            Assert.That(reversed.From, Is.EqualTo(First));
            Assert.That(reversed.To, Is.EqualTo(Second));
            Assert.That(reversed, Is.EqualTo(forward), "Endpoint order must not affect equality.");
        });
    }

    [Test]
    public void Touches_DetectsBothEndpoints()
    {
        Connection connection = new(Id, First, Second);

        TestAssert.Multiple(() =>
        {
            Assert.That(connection.Touches(First), Is.True);
            Assert.That(connection.Touches(Second), Is.True);
            Assert.That(connection.Touches(new RoomId(3)), Is.False);
        });
    }

    [Test]
    public void Other_ReturnsOppositeEndpoint()
    {
        Connection connection = new(Id, First, Second);

        TestAssert.Multiple(() =>
        {
            Assert.That(connection.Other(First), Is.EqualTo(Second));
            Assert.That(connection.Other(Second), Is.EqualTo(First));
        });
    }

    [Test]
    public void Other_RejectsRoomThatIsNotAnEndpoint()
    {
        Connection connection = new(Id, First, Second);

        TestAssert.Throws<ArgumentException>(() => _ = connection.Other(new RoomId(9)));
    }

    [Test]
    public void ToString_IsCultureIndependent()
    {
        Connection connection = new(Id, First, Second);

        Assert.That(connection.ToString(), Is.EqualTo("connection:0 room:1->room:4"));
    }
}
