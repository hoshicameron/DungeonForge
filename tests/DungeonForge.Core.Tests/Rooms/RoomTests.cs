using System;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Rooms;
using NUnit.Framework;

namespace DungeonForge.Core.Tests.Rooms;

[TestFixture]
public sealed class RoomTests
{
    private static readonly RoomId Id = new(1);
    private static readonly GridRect Bounds = new(2, 3, 4, 5);

    [Test]
    public void Constructor_RejectsEmptyBounds()
    {
        TestAssert.Throws<ArgumentException>(() => _ = new Room(Id, default, RoomRole.Normal));
    }

    [Test]
    public void Constructor_ExposesSuppliedValues()
    {
        Room room = new(Id, Bounds, RoomRole.Boss);

        TestAssert.Multiple(() =>
        {
            Assert.That(room.Id, Is.EqualTo(Id));
            Assert.That(room.Bounds, Is.EqualTo(Bounds));
            Assert.That(room.Role, Is.EqualTo(RoomRole.Boss));
        });
    }

    [Test]
    public void WithRole_ReturnsNewInstanceAndLeavesOriginalUnchanged()
    {
        Room original = new(Id, Bounds, RoomRole.Normal);

        Room promoted = original.WithRole(RoomRole.Treasure);

        TestAssert.Multiple(() =>
        {
            Assert.That(promoted, Is.Not.SameAs(original));
            Assert.That(promoted.Id, Is.EqualTo(original.Id));
            Assert.That(promoted.Bounds, Is.EqualTo(original.Bounds));
            Assert.That(promoted.Role, Is.EqualTo(RoomRole.Treasure));
            Assert.That(original.Role, Is.EqualTo(RoomRole.Normal));
        });
    }

    [Test]
    public void Equality_ComparesIdentityBoundsAndRole()
    {
        Room room = new(Id, Bounds, RoomRole.Normal);

        TestAssert.Multiple(() =>
        {
            Assert.That(room, Is.EqualTo(new Room(Id, Bounds, RoomRole.Normal)));
            Assert.That(room, Is.Not.EqualTo(new Room(new RoomId(2), Bounds, RoomRole.Normal)));
            Assert.That(room, Is.Not.EqualTo(new Room(Id, new GridRect(2, 3, 4, 6), RoomRole.Normal)));
            Assert.That(room, Is.Not.EqualTo(new Room(Id, Bounds, RoomRole.Boss)));
        });
    }

    [Test]
    public void ToString_IncludesIdentifierBoundsAndRole()
    {
        Room room = new(Id, Bounds, RoomRole.Boss);

        Assert.That(room.ToString(), Does.Contain("room:1").And.Contain("[2, 3, 4x5]").And.Contain("boss"));
    }

    [Test]
    public void RoleAssignment_DoesNotAffectGeometry()
    {
        Room room = new(Id, Bounds, RoomRole.Normal);

        Room reassigned = room.WithRole(RoomRole.Create("arena"));

        Assert.That(reassigned.Bounds, Is.EqualTo(room.Bounds), "Roles must not influence spatial representation.");
    }
}
