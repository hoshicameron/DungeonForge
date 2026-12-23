using System;
using System.Collections.Generic;
using DungeonForge.Core;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Randomness;
using DungeonForge.Core.Rooms;
using DungeonForge.Generation;
using DungeonForge.Generation.Pipeline;
using DungeonForge.Generation.Stages;
using NUnit.Framework;

namespace DungeonForge.Generation.Tests;

[TestFixture]
public sealed class RoleAssignmentStageTests
{
    private static readonly GridRect Bounds = new(0, 0, 60, 40);

    private static LogicalDungeon Assign(LogicalDungeon dungeon, RoleAssignmentSettings? settings = null, ulong seed = 1UL) =>
        new RoleAssignmentStage(settings).Execute(dungeon, Context(seed));

    private static StageContext Context(ulong seed)
    {
        var generationSettings = DungeonFixtures.Settings(seed);
        var bag = new Core.Diagnostics.DiagnosticBag();
        return new StageContext("roles.assignment", generationSettings, GeneratorVersion.Current, new Pcg32Random(seed), bag);
    }

    private static Dictionary<string, int> CountRoles(LogicalDungeon dungeon)
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var room in dungeon.Rooms)
        {
            counts.TryGetValue(room.Role.Key, out var count);
            counts[room.Role.Key] = count + 1;
        }

        return counts;
    }

    [Test]
    public void Assign_StartsAtTheLowestIdentifier()
    {
        var dungeon = Assign(DungeonFixtures.Line(Bounds, 5));

        Assert.That(dungeon.Rooms[0].Role, Is.EqualTo(RoomRole.Start));
    }

    [Test]
    public void Assign_PutsTheExitFarthestFromTheStart()
    {
        var dungeon = Assign(DungeonFixtures.Line(Bounds, 5));

        Assert.That(dungeon.Rooms[4].Role, Is.EqualTo(RoomRole.Exit));
    }

    [Test]
    public void Assign_PutsTheBossFarthestFromTheExit()
    {
        // A star: room 0 in the middle, 1..4 around it. Exit is room 1 (lowest identifier at distance one), so the boss
        // is the next farthest room, which is any of 2..4; the tie goes to the lowest identifier.
        var dungeon = DungeonFixtures.Build(
            Bounds,
            new[]
            {
                DungeonFixtures.Room(0, 20, 15),
                DungeonFixtures.Room(1, 20, 5),
                DungeonFixtures.Room(2, 20, 25),
                DungeonFixtures.Room(3, 10, 15),
                DungeonFixtures.Room(4, 30, 15),
            },
            (0, 1),
            (0, 2),
            (0, 3),
            (0, 4));

        var assigned = Assign(dungeon);

        TestAssert.Multiple(() =>
        {
            Assert.That(assigned.Rooms[0].Role, Is.EqualTo(RoomRole.Start));
            Assert.That(assigned.Rooms[1].Role, Is.EqualTo(RoomRole.Exit));
            Assert.That(assigned.Rooms[2].Role, Is.EqualTo(RoomRole.Boss));
        });
    }

    [Test]
    public void Assign_PrefersDeadEndsForTreasure()
    {
        // A T: 0-1-2 with 3 and 4 hanging off 1. The start is 0, the exit is 2, the boss is 3, so the only unassigned
        // dead end is 4 — which is where the first treasure must go.
        var dungeon = DungeonFixtures.Build(
            Bounds,
            new[]
            {
                DungeonFixtures.Room(0, 2, 2),
                DungeonFixtures.Room(1, 10, 2),
                DungeonFixtures.Room(2, 18, 2),
                DungeonFixtures.Room(3, 10, 10),
                DungeonFixtures.Room(4, 10, 18),
            },
            (0, 1),
            (1, 2),
            (1, 3),
            (1, 4));

        var assigned = Assign(dungeon, new RoleAssignmentSettings(treasureCount: 1, shopCount: 0, challengeCount: 0));

        var treasureRooms = new List<int>();
        foreach (var room in assigned.Rooms)
        {
            if (room.Role == RoomRole.Treasure)
            {
                treasureRooms.Add(room.Id.Value);
            }
        }

        TestAssert.Multiple(() =>
        {
            Assert.That(treasureRooms, Has.Count.EqualTo(1));
            Assert.That(assigned.Graph.GetDegree(new RoomId(treasureRooms[0])), Is.EqualTo(1));
        });
    }

    [Test]
    public void Assign_GivesEveryRoomAtMostOneRole()
    {
        var dungeon = Assign(DungeonFixtures.Line(Bounds, 8), new RoleAssignmentSettings(treasureCount: 3, shopCount: 2, challengeCount: 2));

        var counts = CountRoles(dungeon);
        var total = 0;
        foreach (var count in counts.Values)
        {
            total += count;
        }

        TestAssert.Multiple(() =>
        {
            Assert.That(total, Is.EqualTo(dungeon.Rooms.Count));
            Assert.That(CountOf(counts, "start"), Is.EqualTo(1));
            Assert.That(CountOf(counts, "exit"), Is.EqualTo(1));
            Assert.That(CountOf(counts, "boss"), Is.EqualTo(1));
            Assert.That(CountOf(counts, "treasure"), Is.LessThanOrEqualTo(3));
            Assert.That(CountOf(counts, "shop"), Is.LessThanOrEqualTo(2));
            Assert.That(CountOf(counts, "challenge"), Is.LessThanOrEqualTo(2));
        });
    }

    [Test]
    public void Assign_PreservesIdentifiersAndConnections()
    {
        var original = DungeonFixtures.Line(Bounds, 6);
        var assigned = Assign(original);

        TestAssert.Multiple(() =>
        {
            Assert.That(assigned.Rooms.Count, Is.EqualTo(original.Rooms.Count));
            Assert.That(assigned.Connections.Count, Is.EqualTo(original.Connections.Count));
            for (var index = 0; index < original.Rooms.Count; index++)
            {
                Assert.That(assigned.Rooms[index].Id, Is.EqualTo(original.Rooms[index].Id));
                Assert.That(assigned.Rooms[index].Bounds, Is.EqualTo(original.Rooms[index].Bounds));
            }
        });
    }

    [Test]
    public void Assign_IsDeterministicForTheSameSeed()
    {
        var dungeon = DungeonFixtures.Line(Bounds, 8);
        var settings = new RoleAssignmentSettings(treasureCount: 2, shopCount: 2, challengeCount: 2);

        Assert.That(Roles(Assign(dungeon, settings, 4UL)), Is.EqualTo(Roles(Assign(dungeon, settings, 4UL))));
    }

    [Test]
    public void Assign_HandlesEmptyAndSingleRoomDungeons()
    {
        var empty = DungeonFixtures.Build(Bounds, Array.Empty<Room>());
        var single = DungeonFixtures.Build(Bounds, new[] { DungeonFixtures.Room(0, 5, 5) });

        TestAssert.Multiple(() =>
        {
            Assert.That(Assign(empty).Rooms, Is.Empty);
            Assert.That(Assign(single).Rooms[0].Role, Is.EqualTo(RoomRole.Start));
        });
    }

    [Test]
    public void Settings_RejectNegativeCounts()
    {
        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentOutOfRangeException>(() => new RoleAssignmentSettings(treasureCount: -1));
            TestAssert.Throws<ArgumentOutOfRangeException>(() => new RoleAssignmentSettings(shopCount: -1));
            TestAssert.Throws<ArgumentOutOfRangeException>(() => new RoleAssignmentSettings(challengeCount: -1));
        });
    }

    [Test]
    public void Execute_RejectsNullArguments()
    {
        var stage = new RoleAssignmentStage();

        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentNullException>(() => stage.Execute(null!, Context(1UL)));
            TestAssert.Throws<ArgumentNullException>(() => stage.Execute(DungeonFixtures.Line(Bounds, 2), null!));
            Assert.That(stage.Id, Is.EqualTo("roles.assignment"));
        });
    }

    private static int CountOf(Dictionary<string, int> counts, string role) =>
        counts.TryGetValue(role, out var count) ? count : 0;

    private static string Roles(LogicalDungeon dungeon)
    {
        var builder = new System.Text.StringBuilder();
        foreach (var room in dungeon.Rooms)
        {
            builder.Append(room.Id.Value).Append(':').Append(room.Role.Key).Append(';');
        }

        return builder.ToString();
    }
}
