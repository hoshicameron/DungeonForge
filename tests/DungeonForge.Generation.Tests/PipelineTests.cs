using System;
using System.Collections.Generic;
using DungeonForge.Core;
using DungeonForge.Core.Diagnostics;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Randomness;
using DungeonForge.Core.Rooms;
using DungeonForge.Generation;
using DungeonForge.Generation.Pipeline;
using NUnit.Framework;

namespace DungeonForge.Generation.Tests;

[TestFixture]
public sealed class PipelineTests
{
    private static readonly GridRect DungeonBounds = new(0, 0, 48, 32);

    private static GenerationSettings SettingsFor(ulong seed) =>
        GenerationSettings.CreateDefault(seed, DungeonBounds);

    private static GenerationResult CreateResult(LogicalDungeon dungeon, StageContext context) =>
        new(context.Version, context.Settings, dungeon, context.Diagnostics.Items);

    private static IReadOnlyList<GridRect> PlaceRooms(StageContext context)
    {
        var bounds = context.Settings.Bounds;
        var rooms = new List<GridRect>();
        var count = context.Random.NextIntInclusive(context.Settings.RoomCount.Min, context.Settings.RoomCount.Max);

        for (var i = 0; i < count; i++)
        {
            var width = context.Random.NextIntInclusive(context.Settings.RoomWidth.Min, context.Settings.RoomWidth.Max);
            var height = context.Random.NextIntInclusive(context.Settings.RoomHeight.Min, context.Settings.RoomHeight.Max);
            var x = context.Random.NextInt(bounds.X, bounds.Right - width);
            var y = context.Random.NextInt(bounds.Y, bounds.Bottom - height);
            rooms.Add(new GridRect(x, y, width, height));
        }

        return rooms;
    }

    private static LogicalDungeon ConnectRooms(IReadOnlyList<GridRect> rooms, StageContext context)
    {
        var builder = new LogicalDungeonBuilder(context.Settings.Bounds);
        var previous = default(RoomId);
        for (var i = 0; i < rooms.Count; i++)
        {
            var id = builder.AddRoom(rooms[i], i == 0 ? RoomRole.Start : RoomRole.Normal);
            if (i > 0)
            {
                builder.Connect(previous, id);
            }

            previous = id;
        }

        return builder.Build();
    }

    private static GenerationPipeline CreatePlacementPipeline(ulong seed) =>
        GenerationPipeline
            .Create(SettingsFor(seed))
            .Then<IReadOnlyList<GridRect>>("layout.placement", (_, context) => PlaceRooms(context))
            .Then<LogicalDungeon>("layout.topology", (rooms, context) => ConnectRooms(rooms, context))
            .Then<GenerationResult>("result", (dungeon, context) => CreateResult(dungeon, context))
            .Build();

    [Test]
    public void Build_RejectsAnEmptyPipeline()
    {
        var builder = GenerationPipeline.Create(SettingsFor(1UL));

        TestAssert.Throws<InvalidOperationException>(() => builder.Build());
    }

    [Test]
    public void Build_RejectsAPipelineThatDoesNotEndInAResult()
    {
        var builder = GenerationPipeline
            .Create(SettingsFor(1UL))
            .Then<IReadOnlyList<GridRect>>("layout.placement", (_, context) => PlaceRooms(context));

        TestAssert.Throws<InvalidOperationException>(() => builder.Build());
    }

    [Test]
    public void Then_RejectsInvalidStages()
    {
        var builder = GenerationPipeline.Create(SettingsFor(1UL));

        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentNullException>(() => builder.Then<string>(null!));
            TestAssert.Throws<ArgumentException>(() => builder.Then<string>(string.Empty, (_, _) => "value"));
            TestAssert.Throws<ArgumentNullException>(() => builder.Then<string>("stage", null!));
            TestAssert.Throws<InvalidOperationException>(
                () => builder.Then<string>("stage", (_, _) => (string)null!).Then("result", (_, _) => new object()).Build());
        });
    }

    [Test]
    public void StageIds_AreReportedInExecutionOrder()
    {
        var pipeline = CreatePlacementPipeline(3UL);

        Assert.That(pipeline.StageIds, Is.EqualTo(new[] { "layout.placement", "layout.topology", "result" }));
    }

    [Test]
    public void Execute_ThreadsValuesThroughStages()
    {
        var pipeline = CreatePlacementPipeline(11UL);

        var result = pipeline.Execute();

        TestAssert.Multiple(() =>
        {
            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.Dungeon, Is.Not.Null);
            Assert.That(result.Dungeon!.Rooms, Has.Count.InRange(pipeline.Settings.RoomCount.Min, pipeline.Settings.RoomCount.Max));
            Assert.That(result.Dungeon.Connections, Has.Count.EqualTo(result.Dungeon.Rooms.Count - 1));
            Assert.That(result.Version, Is.EqualTo(GeneratorVersion.Current));
            Assert.That(result.Settings, Is.EqualTo(pipeline.Settings));
        });
    }

    [Test]
    public void StageRandomStream_DoesNotDependOnStageOrder()
    {
        var forward = new Dictionary<string, uint>(StringComparer.Ordinal);
        var reversed = new Dictionary<string, uint>(StringComparer.Ordinal);

        GenerationPipeline
            .Create(SettingsFor(8UL))
            .Then<uint>("alpha", (_, context) => Record(forward, "alpha", context.Random.NextUInt32()))
            .Then<uint>("beta", (_, context) => Record(forward, "beta", context.Random.NextUInt32()))
            .Then<GenerationResult>("result", (_, context) => new GenerationResult(context.Version, context.Settings, null, new[] { Failure(context) }))
            .Build()
            .Execute();

        GenerationPipeline
            .Create(SettingsFor(8UL))
            .Then<uint>("beta", (_, context) => Record(reversed, "beta", context.Random.NextUInt32()))
            .Then<uint>("alpha", (_, context) => Record(reversed, "alpha", context.Random.NextUInt32()))
            .Then<GenerationResult>("result", (_, context) => new GenerationResult(context.Version, context.Settings, null, new[] { Failure(context) }))
            .Build()
            .Execute();

        TestAssert.Multiple(() =>
        {
            Assert.That(reversed["alpha"], Is.EqualTo(forward["alpha"]));
            Assert.That(reversed["beta"], Is.EqualTo(forward["beta"]));
        });
    }

    [Test]
    public void StageRandomStream_DependsOnTheSeed()
    {
        var first = new Dictionary<string, uint>(StringComparer.Ordinal);
        var second = new Dictionary<string, uint>(StringComparer.Ordinal);

        RunRecordingPipeline(1UL, first);
        RunRecordingPipeline(2UL, second);

        Assert.That(second["alpha"], Is.Not.EqualTo(first["alpha"]));
    }

    [Test]
    public void Diagnostics_AreSharedAcrossStages()
    {
        var observedByLastStage = 0;

        var result = GenerationPipeline
            .Create(SettingsFor(5UL))
            .Then<int>("report", (_, context) =>
            {
                context.Diagnostics.Add("test.problem", DiagnosticSeverity.Warning, "dungeon", "Reported by an early stage.");
                return 1;
            })
            .Then<GenerationResult>("result", (_, context) =>
            {
                observedByLastStage = context.Diagnostics.Count;
                context.Diagnostics.Add(Failure(context));
                return new GenerationResult(context.Version, context.Settings, null, context.Diagnostics.Items);
            })
            .Build()
            .Execute();

        TestAssert.Multiple(() =>
        {
            Assert.That(observedByLastStage, Is.EqualTo(1), "A later stage must see diagnostics reported earlier.");
            Assert.That(result.Diagnostics, Has.Count.EqualTo(2), "The result must keep every reported diagnostic.");
            Assert.That(result.Diagnostics[0].Id, Is.EqualTo("test.problem"));
        });
    }

    [Test]
    public void SameSeed_ProducesEquivalentResults()
    {
        var first = CreatePlacementPipeline(4242UL).Execute();
        var second = CreatePlacementPipeline(4242UL).Execute();

        TestAssert.Multiple(() =>
        {
            Assert.That(Rooms(second), Is.EqualTo(Rooms(first)));
            Assert.That(second.Diagnostics, Is.EqualTo(first.Diagnostics));
            Assert.That(second.Version, Is.EqualTo(first.Version));
        });
    }

    [Test]
    public void DifferentSeeds_ProduceDifferentLayouts()
    {
        var first = CreatePlacementPipeline(1UL).Execute();
        var second = CreatePlacementPipeline(2UL).Execute();

        Assert.That(Rooms(second), Is.Not.EqualTo(Rooms(first)));
    }

    [Test]
    public void ReplacingAStage_ChangesTheOutput()
    {
        var withPlacement = GenerationPipeline
            .Create(SettingsFor(77UL))
            .Then<IReadOnlyList<GridRect>>("layout.placement", (_, context) => PlaceRooms(context))
            .Then<LogicalDungeon>("layout.topology", (rooms, context) => ConnectRooms(rooms, context))
            .Then<GenerationResult>("result", (dungeon, context) => CreateResult(dungeon, context))
            .Build();

        var withFixedLayout = GenerationPipeline
            .Create(SettingsFor(77UL))
            .Then<IReadOnlyList<GridRect>>("layout.placement", (_, _) => new[] { new GridRect(2, 2, 6, 6), new GridRect(20, 20, 6, 6) })
            .Then<LogicalDungeon>("layout.topology", (rooms, context) => ConnectRooms(rooms, context))
            .Then<GenerationResult>("result", (dungeon, context) => CreateResult(dungeon, context))
            .Build();

        TestAssert.Multiple(() =>
        {
            Assert.That(withFixedLayout.Execute().Dungeon!.Rooms, Has.Count.EqualTo(2));
            Assert.That(withPlacement.Execute().Dungeon!.Rooms.Count, Is.GreaterThan(2));
        });
    }

    [Test]
    public void Context_ExposesRunMetadata()
    {
        string? stageId = null;
        var seed = 0UL;
        var version = default(GeneratorVersion);

        GenerationPipeline
            .Create(SettingsFor(13UL))
            .Then<GenerationResult>("only", (_, context) =>
            {
                stageId = context.StageId;
                seed = context.Settings.Seed;
                version = context.Version;
                return new GenerationResult(context.Version, context.Settings, null, new[] { Failure(context) });
            })
            .Build()
            .Execute();

        TestAssert.Multiple(() =>
        {
            Assert.That(stageId, Is.EqualTo("only"));
            Assert.That(seed, Is.EqualTo(13UL));
            Assert.That(version, Is.EqualTo(GeneratorVersion.Current));
        });
    }

    private static void RunRecordingPipeline(ulong seed, Dictionary<string, uint> sink) =>
        GenerationPipeline
            .Create(SettingsFor(seed))
            .Then<uint>("alpha", (_, context) => Record(sink, "alpha", context.Random.NextUInt32()))
            .Then<GenerationResult>("result", (_, context) => new GenerationResult(context.Version, context.Settings, null, new[] { Failure(context) }))
            .Build()
            .Execute();

    private static uint Record(Dictionary<string, uint> sink, string key, uint value)
    {
        sink[key] = value;
        return value;
    }

    private static Diagnostic Failure(StageContext context) =>
        new("test.failure", DiagnosticSeverity.Error, context.StageId, "The stage intentionally produced no dungeon.");

    private static List<GridRect> Rooms(GenerationResult result)
    {
        var rooms = new List<GridRect>();
        foreach (var room in result.Dungeon!.Rooms)
        {
            rooms.Add(room.Bounds);
        }

        return rooms;
    }
}
