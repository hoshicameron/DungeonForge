using System;
using System.Collections.Generic;
using DungeonForge.Core.Geometry;
using DungeonForge.Generation;
using DungeonForge.Generation.Algorithms;
using DungeonForge.Generation.Stages;
using NUnit.Framework;

namespace DungeonForge.Generation.Tests;

[TestFixture]
public sealed class DungeonGeneratorTests
{
    private static GenerationSettings Settings(ulong seed, GridRect? bounds = null) =>
        new(
            seed,
            bounds ?? new GridRect(0, 0, 80, 60),
            new IntRange(6, 12),
            new IntRange(4, 8),
            new IntRange(4, 8));

    [Test]
    public void CreateRandom_BuildsTheExpectedPipeline()
    {
        var generator = DungeonGenerator.CreateRandom(Settings(1UL));

        TestAssert.Multiple(() =>
        {
            Assert.That(generator.Pipeline.StageIds, Is.EqualTo(new[] { "placement.random", "topology.assembly", "roles.assignment", "validation", "result" }));
            Assert.That(generator.Settings.Seed, Is.EqualTo(1UL));
        });
    }

    [Test]
    public void CreateBsp_BuildsTheExpectedPipeline()
    {
        var generator = DungeonGenerator.CreateBsp(Settings(1UL));

        Assert.That(generator.Pipeline.StageIds, Is.EqualTo(new[] { "placement.bsp", "topology.assembly", "roles.assignment", "validation", "result" }));
    }

    [Test]
    public void CreateCellularAutomata_BuildsTheExpectedPipeline()
    {
        var generator = DungeonGenerator.CreateCellularAutomata(Settings(9UL));

        Assert.That(
            generator.Pipeline.StageIds,
            Is.EqualTo(new[] { "placement.cellular-automata", "topology.assembly", "roles.assignment", "validation", "result" }));
    }

    [Test]
    public void CreateRandomWalk_BuildsTheExpectedPipeline()
    {
        var generator = DungeonGenerator.CreateRandomWalk(Settings(10UL));

        Assert.That(
            generator.Pipeline.StageIds,
            Is.EqualTo(new[] { "placement.random-walk", "topology.assembly", "roles.assignment", "validation", "result" }));
    }

    [Test]
    public void Generate_WithTheDefaultConnector_CreatesLoops()
    {
        var dense = new GenerationSettings(
            11UL,
            new GridRect(0, 0, 40, 40),
            new IntRange(9, 12),
            new IntRange(4, 6),
            new IntRange(4, 6));

        var result = DungeonGenerator.CreateBsp(dense).Generate();

        TestAssert.Multiple(() =>
        {
            Assert.That(result.Succeeded, Is.True, DescribeDiagnostics(result));
            Assert.That(
                result.Dungeon!.Connections.Count,
                Is.GreaterThan(result.Dungeon.Rooms.Count - 1),
                "A dense dungeon must contain at least one loop.");
        });
    }

    [Test]
    public void Generate_WithRandomPlacement_ProducesAConnectedDungeon()
    {
        var result = DungeonGenerator.CreateRandom(Settings(2UL)).Generate();

        AssertSuccess(result);
    }

    [Test]
    public void Generate_WithBsp_ProducesAConnectedDungeon()
    {
        var result = DungeonGenerator.CreateBsp(Settings(3UL)).Generate();

        AssertSuccess(result);
    }

    [Test]
    public void Generate_IsReproducibleForTheSameGenerator()
    {
        var generator = DungeonGenerator.CreateRandom(Settings(4UL));

        Assert.That(Describe(generator.Generate()), Is.EqualTo(Describe(generator.Generate())));
    }

    [Test]
    public void Generate_IsReproducibleAcrossGenerators()
    {
        Assert.That(
            Describe(DungeonGenerator.CreateBsp(Settings(5UL)).Generate()),
            Is.EqualTo(Describe(DungeonGenerator.CreateBsp(Settings(5UL)).Generate())));
    }

    [Test]
    public void Generate_WithAnImpossibleLayout_ReportsAShortfallAndFails()
    {
        // A 6x6 space cannot hold six rooms of at least 4x4 with the default spacing.
        var result = DungeonGenerator.CreateRandom(Settings(6UL, new GridRect(0, 0, 6, 6))).Generate();

        TestAssert.Multiple(() =>
        {
            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.HasErrors, Is.True);
            Assert.That(
                DiagnosticIds(result),
                Does.Contain(RoomPlacementStage.ShortfallDiagnosticId),
                "The shortfall must be reported as structured data, not thrown.");
        });
    }

    [Test]
    public void Create_RejectsMissingCollaborators()
    {
        var settings = Settings(7UL);

        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentNullException>(() => DungeonGenerator.Create(null!, new RandomRoomPlacer()));
            TestAssert.Throws<ArgumentNullException>(() => DungeonGenerator.Create(settings, null!));
            TestAssert.Throws<ArgumentNullException>(() => new DungeonGenerator(null!, new RandomRoomPlacer()));
            TestAssert.Throws<ArgumentOutOfRangeException>(() => new DungeonGenerator(settings, new RandomRoomPlacer(), maxAttempts: 0));
        });
    }

    [Test]
    public void Create_AcceptsACustomConnector()
    {
        var generator = DungeonGenerator.Create(Settings(8UL), new BspRoomPlacer(), new SequentialConnector());

        Assert.That(generator.Pipeline.StageIds, Does.Contain("placement.bsp"));
    }

    private static void AssertSuccess(GenerationResult result)
    {
        TestAssert.Multiple(() =>
        {
            Assert.That(result.Succeeded, Is.True, DescribeDiagnostics(result));
            Assert.That(result.Dungeon, Is.Not.Null);
            Assert.That(result.Dungeon!.Rooms, Is.Not.Empty);
            Assert.That(
                result.Dungeon.Rooms.Count,
                Is.InRange(result.Settings.RoomCount.Min, result.Settings.RoomCount.Max));
            Assert.That(result.Dungeon.Graph.GetConnectedComponents(), Has.Count.EqualTo(1));
            Assert.That(
                result.Dungeon.Connections.Count,
                Is.GreaterThanOrEqualTo(result.Dungeon.Rooms.Count - 1),
                "The default connector must at least span the rooms.");
            Assert.That(result.Version, Is.EqualTo(GeneratorVersion.Current));
        });
    }

    private static List<string> DiagnosticIds(GenerationResult result)
    {
        var ids = new List<string>();
        foreach (var diagnostic in result.Diagnostics)
        {
            ids.Add(diagnostic.Id);
        }

        return ids;
    }

    private static string DescribeDiagnostics(GenerationResult result) =>
        string.Join(Environment.NewLine, result.Diagnostics);

    private static string Describe(GenerationResult result)
    {
        var builder = new System.Text.StringBuilder();
        builder.Append(result.Succeeded).Append('|').Append(result.Dungeon?.Bounds.ToString()).Append('|');
        if (result.Dungeon is not null)
        {
            foreach (var room in result.Dungeon.Rooms)
            {
                builder.Append(room.Id).Append(':').Append(room.Bounds).Append(';');
            }

            builder.Append('#');
            foreach (var connection in result.Dungeon.Connections)
            {
                builder.Append(connection.From).Append('-').Append(connection.To).Append(';');
            }
        }

        return builder.ToString();
    }
}
