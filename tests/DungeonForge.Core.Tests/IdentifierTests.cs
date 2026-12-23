using System;
using DungeonForge.Core.Rooms;
using DungeonForge.Core.Topology;
using NUnit.Framework;

namespace DungeonForge.Core.Tests;

[TestFixture]
public sealed class RoomIdTests
{
    [Test]
    public void Constructor_RejectsNegativeValues()
    {
        TestAssert.Throws<ArgumentOutOfRangeException>(() => _ = new RoomId(-1));
    }

    [Test]
    public void Equality_ComparesValue()
    {
        TestAssert.Multiple(() =>
        {
            Assert.That(new RoomId(3), Is.EqualTo(new RoomId(3)));
            Assert.That(new RoomId(3), Is.Not.EqualTo(new RoomId(4)));
            Assert.That(new RoomId(3).Value, Is.EqualTo(3));
        });
    }

    [Test]
    public void ToString_IsCultureIndependent()
    {
        Assert.That(new RoomId(12).ToString(), Is.EqualTo("room:12"));
    }
}

[TestFixture]
public sealed class ConnectionIdTests
{
    [Test]
    public void Constructor_RejectsNegativeValues()
    {
        TestAssert.Throws<ArgumentOutOfRangeException>(() => _ = new ConnectionId(-1));
    }

    [Test]
    public void Equality_ComparesValue()
    {
        TestAssert.Multiple(() =>
        {
            Assert.That(new ConnectionId(3), Is.EqualTo(new ConnectionId(3)));
            Assert.That(new ConnectionId(3), Is.Not.EqualTo(new ConnectionId(4)));
            Assert.That(new ConnectionId(3).Value, Is.EqualTo(3));
        });
    }

    [Test]
    public void ToString_IsCultureIndependent()
    {
        Assert.That(new ConnectionId(7).ToString(), Is.EqualTo("connection:7"));
    }
}
