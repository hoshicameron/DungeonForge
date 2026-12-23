using System;
using System.Linq;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Rooms;
using DungeonForge.Generation;
using DungeonForge.Unity.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace DungeonForge.Unity.Compatibility.Tests;

/// <summary>
/// Behavioural tests for the Unity runtime adapter, compiled against the stubs in <c>Stubs/</c>.
/// </summary>
/// <remarks>
/// These prove the adapter's logic — settings mapping, generation, logging, strategy selection — is correct against the
/// Unity API contract it uses. They are not an Editor integration test; see <c>docs/guides/unity-verification.md</c>.
/// </remarks>
[TestFixture]
public sealed class DungeonGeneratorBehaviourTests
{
    [SetUp]
    public void SetUp()
    {
        Debug.Clear();
        UnityEngine.Object.Instantiated.Clear();
    }

    [Test]
    public void Settings_MapToLibraryConfiguration()
    {
        var settings = UnityAdapterTestAccess.CreateSettings(seed: -1);

        var generation = settings.ToGenerationSettings();
        var rasterization = settings.ToRasterizationSettings();

        TestAssert.Multiple(() =>
        {
            Assert.That(settings.Seed, Is.EqualTo(ulong.MaxValue), "A negative inspector seed maps to the upper half.");
            Assert.That(generation.Seed, Is.EqualTo(ulong.MaxValue));
            Assert.That(generation.Bounds, Is.EqualTo(new GridRect(0, 0, 64, 48)));
            Assert.That(generation.RoomCount, Is.EqualTo(new IntRange(6, 8)));
            Assert.That(generation.RoomWidth, Is.EqualTo(new IntRange(4, 7)));
            Assert.That(generation.RoomHeight, Is.EqualTo(new IntRange(4, 7)));
            Assert.That(generation.MinimumRoomSpacing, Is.EqualTo(1));
            Assert.That(rasterization.WallThickness, Is.EqualTo(1));
            Assert.That(rasterization.CorridorWidth, Is.EqualTo(1));
            Assert.That(rasterization.CarveCorridors, Is.True);
            Assert.That(rasterization.AddDoors, Is.True);
        });
    }

    [Test]
    public void Generate_WithoutSettings_FailsAndLogsAnError()
    {
        var behaviour = new DungeonGeneratorBehaviour();

        var generated = behaviour.Generate();

        TestAssert.Multiple(() =>
        {
            Assert.That(generated, Is.False);
            Assert.That(behaviour.Dungeon, Is.Null);
            Assert.That(Debug.Messages, Has.Some.StartsWith("error:"));
        });
    }

    [Test]
    public void Generate_ProducesADungeonGridAndPlan()
    {
        var behaviour = UnityAdapterTestAccess.CreateBehaviour(UnityAdapterTestAccess.CreateSettings(1234));

        var generated = behaviour.Generate();

        TestAssert.Multiple(() =>
        {
            Assert.That(generated, Is.True);
            Assert.That(behaviour.Dungeon, Is.Not.Null);
            Assert.That(behaviour.Grid, Is.Not.Null);
            Assert.That(behaviour.Plan, Is.Not.Null);
            Assert.That(behaviour.Plan!.Rooms, Has.Count.EqualTo(behaviour.Dungeon!.Rooms.Count));
            Assert.That(behaviour.Plan.Start, Is.Not.Null, "Every generated dungeon has a start room.");
            Assert.That(behaviour.Plan.Exit, Is.Not.Null, "Every generated dungeon has an exit room.");
        });
    }

    [Test]
    public void Generate_IsDeterministicForTheSameSeed()
    {
        var first = UnityAdapterTestAccess.CreateBehaviour(UnityAdapterTestAccess.CreateSettings(99));
        var second = UnityAdapterTestAccess.CreateBehaviour(UnityAdapterTestAccess.CreateSettings(99));

        Assert.That(first.Generate(), Is.True);
        Assert.That(second.Generate(), Is.True);

        Assert.That(second.Grid!.ToAscii(), Is.EqualTo(first.Grid!.ToAscii()));
    }

    [Test]
    public void Generate_WithOverrideSeed_MatchesTheLibrary()
    {
        var behaviour = UnityAdapterTestAccess.CreateBehaviour(UnityAdapterTestAccess.CreateSettings(7));
        var expected = DungeonGenerator
            .CreateBsp(behaviour.Settings!.ToGenerationSettings().WithSeed(4242UL))
            .Generate();

        var generated = behaviour.Generate(4242UL);

        TestAssert.Multiple(() =>
        {
            Assert.That(generated, Is.True);
            Assert.That(behaviour.Dungeon!.Rooms.Select(room => room.Bounds), Is.EqualTo(expected.Dungeon!.Rooms.Select(room => room.Bounds)));
        });
    }

    [TestCase(DungeonPlacerKind.Random)]
    [TestCase(DungeonPlacerKind.Bsp)]
    [TestCase(DungeonPlacerKind.CellularAutomata)]
    [TestCase(DungeonPlacerKind.RandomWalk)]
    public void Generate_SupportsEveryPlacer(DungeonPlacerKind placer)
    {
        var behaviour = UnityAdapterTestAccess.CreateBehaviour(
            UnityAdapterTestAccess.CreateSettings(2024, placer));

        var generated = behaviour.Generate();

        Assert.That(generated, Is.True, $"{placer} should generate a dungeon.");
        Assert.That(behaviour.Dungeon!.Rooms.Count, Is.InRange(6, 8));
    }

    [Test]
    public void CreateGenerator_DefaultsToBspForUnknownValues()
    {
        var settings = UnityAdapterTestAccess.CreateSettings(5).ToGenerationSettings();

        var generator = DungeonGeneratorBehaviour.CreateGenerator(settings, (DungeonPlacerKind)99);

        Assert.That(generator.Generate().Succeeded, Is.True);
    }

    [Test]
    public void Generate_ThatFails_ClearsThePreviousResult()
    {
        var settings = UnityAdapterTestAccess.CreateSettings(3);
        var behaviour = UnityAdapterTestAccess.CreateBehaviour(settings);
        Assert.That(behaviour.Generate(), Is.True);

        UnityAdapterTestAccess.SetField(settings, "width", 12);
        UnityAdapterTestAccess.SetField(settings, "height", 12);
        UnityAdapterTestAccess.SetField(settings, "minimumRooms", 20);
        UnityAdapterTestAccess.SetField(settings, "maximumRooms", 20);

        var generated = behaviour.Generate();

        TestAssert.Multiple(() =>
        {
            Assert.That(generated, Is.False, "20 rooms cannot fit in a 12x12 grid.");
            Assert.That(behaviour.Plan, Is.Null);
            Assert.That(behaviour.Grid, Is.Null);
            Assert.That(behaviour.Dungeon, Is.Null);
            Assert.That(behaviour.Result, Is.Not.Null);
            Assert.That(behaviour.Result!.Succeeded, Is.False);
            Assert.That(behaviour.Result.Diagnostics, Is.Not.Empty);
            Assert.That(Debug.Messages, Has.Some.StartsWith("error:"));
        });
    }

    [Test]
    public void Clear_DropsTheLastResult()
    {
        var behaviour = UnityAdapterTestAccess.CreateBehaviour(UnityAdapterTestAccess.CreateSettings(31));
        Assert.That(behaviour.Generate(), Is.True);

        behaviour.Clear();

        TestAssert.Multiple(() =>
        {
            Assert.That(behaviour.Result, Is.Null);
            Assert.That(behaviour.Dungeon, Is.Null);
            Assert.That(behaviour.Grid, Is.Null);
            Assert.That(behaviour.Plan, Is.Null);
        });
    }

    [Test]
    public void GeneratedDungeon_RasterizesEveryRoomOntoWalkableTiles()
    {
        var behaviour = UnityAdapterTestAccess.CreateBehaviour(UnityAdapterTestAccess.CreateSettings(808));

        Assert.That(behaviour.Generate(), Is.True);

        foreach (var room in behaviour.Dungeon!.Rooms)
        {
            var centre = room.Bounds.Center;
            Assert.That(
                behaviour.Grid!.IsWalkable(centre.X, centre.Y),
                Is.True,
                $"Room {room.Id} centre should be walkable.");
        }
    }

    [Test]
    public void Plan_ExposesRoomRolesForSpawning()
    {
        var behaviour = UnityAdapterTestAccess.CreateBehaviour(UnityAdapterTestAccess.CreateSettings(606));

        Assert.That(behaviour.Generate(), Is.True);

        var start = behaviour.Plan!.Start;
        Assert.That(start!.Role, Is.EqualTo(RoomRole.Start));
        Assert.That(behaviour.Plan.Exit!.Role, Is.EqualTo(RoomRole.Exit));
        Assert.That(start.Center, Is.EqualTo(start.Bounds.Center));
    }
}
