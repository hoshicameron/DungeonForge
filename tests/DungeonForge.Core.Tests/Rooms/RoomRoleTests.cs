using System;
using DungeonForge.Core.Rooms;
using NUnit.Framework;

namespace DungeonForge.Core.Tests.Rooms;

[TestFixture]
public sealed class RoomRoleTests
{
    [Test]
    public void WellKnownRoles_HaveSpecifiedKeys()
    {
        TestAssert.Multiple(() =>
        {
            Assert.That(RoomRole.Normal.Key, Is.EqualTo("normal"));
            Assert.That(RoomRole.Start.Key, Is.EqualTo("start"));
            Assert.That(RoomRole.Exit.Key, Is.EqualTo("exit"));
            Assert.That(RoomRole.Treasure.Key, Is.EqualTo("treasure"));
            Assert.That(RoomRole.Boss.Key, Is.EqualTo("boss"));
            Assert.That(RoomRole.Shop.Key, Is.EqualTo("shop"));
            Assert.That(RoomRole.Challenge.Key, Is.EqualTo("challenge"));
        });
    }

    [Test]
    public void Create_AcceptsCustomRole()
    {
        RoomRole role = RoomRole.Create("arena");

        TestAssert.Multiple(() =>
        {
            Assert.That(role.Key, Is.EqualTo("arena"));
            Assert.That(role.IsEmpty, Is.False);
            Assert.That(role.ToString(), Is.EqualTo("arena"));
        });
    }

    [Test]
    public void Create_RejectsInvalidKeys()
    {
        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentNullException>(() => RoomRole.Create(null!));
            TestAssert.Throws<ArgumentException>(() => RoomRole.Create(string.Empty));
            TestAssert.Throws<ArgumentException>(() => RoomRole.Create("   "));
            TestAssert.Throws<ArgumentException>(() => RoomRole.Create(" boss "));
        });
    }

    [Test]
    public void TryCreate_ReportsValidityWithoutThrowing()
    {
        TestAssert.Multiple(() =>
        {
            Assert.That(RoomRole.TryCreate("arena", out RoomRole created), Is.True);
            Assert.That(created.Key, Is.EqualTo("arena"));

            Assert.That(RoomRole.TryCreate(null, out RoomRole missing), Is.False);
            Assert.That(missing.IsEmpty, Is.True);

            Assert.That(RoomRole.TryCreate(" ", out _), Is.False);
            Assert.That(RoomRole.TryCreate("boss ", out _), Is.False);
        });
    }

    [Test]
    public void Equality_IsOrdinalAndCaseSensitive()
    {
        TestAssert.Multiple(() =>
        {
            Assert.That(RoomRole.Create("Boss"), Is.EqualTo(RoomRole.Create("Boss")));
            Assert.That(RoomRole.Create("Boss"), Is.Not.EqualTo(RoomRole.Create("boss")));
            Assert.That(RoomRole.Create("boss"), Is.EqualTo(RoomRole.Boss));
            Assert.That(RoomRole.Create("boss").GetHashCode(), Is.EqualTo(RoomRole.Boss.GetHashCode()));
        });
    }

    [Test]
    public void CustomRole_DoesNotRequireLibraryChanges()
    {
        RoomRole custom = RoomRole.Create("library");

        TestAssert.Multiple(() =>
        {
            Assert.That(custom, Is.Not.EqualTo(RoomRole.Normal));
            Assert.That(custom == RoomRole.Create("library"), Is.True);
            Assert.That(custom != RoomRole.Normal, Is.True);
        });
    }

    [Test]
    public void Default_IsEmpty()
    {
        RoomRole unassigned = default;

        TestAssert.Multiple(() =>
        {
            Assert.That(unassigned.IsEmpty, Is.True);
            Assert.That(unassigned.Key, Is.Empty);
            Assert.That(unassigned.ToString(), Is.Empty);
            Assert.That(unassigned, Is.EqualTo(default(RoomRole)));
        });
    }
}
