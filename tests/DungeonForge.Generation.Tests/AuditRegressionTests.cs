using System;
using System.Collections.Generic;
using DungeonForge.Core;
using DungeonForge.Core.Diagnostics;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Randomness;
using DungeonForge.Core.Rooms;
using DungeonForge.Generation;
using DungeonForge.Generation.Algorithms;
using DungeonForge.Generation.Constraints;
using DungeonForge.Generation.Pipeline;
using DungeonForge.Generation.Presentation;
using DungeonForge.Generation.Rasterization;
using DungeonForge.Generation.Validation;
using NUnit.Framework;

namespace DungeonForge.Generation.Tests;

/// <summary>
/// Regression tests for the defects the v1.0.0 audit found in the generation library.
/// </summary>
/// <remarks>
/// Each test names the finding it closes (AUD-007, AUD-008, AUD-013, AUD-014, AUD-016, AUD-017) so the behaviour can be
/// traced back to <c>docs/audits/v1.0.0/</c>.
/// </remarks>
[TestFixture]
public sealed class AuditRegressionTests
{
    private static GenerationSettings SingleRoomSettings(ulong seed) =>
        new(
            seed,
            new GridRect(0, 0, 40, 30),
            new IntRange(1, 1),
            new IntRange(6, 8),
            new IntRange(6, 8));

    // AUD-007: a one-room dungeon must be able to succeed, and the diagnostic must not blame roles for a room-count
    // problem.

    [Test]
    public void SingleRoomDungeon_SucceedsWithAStartAndNoExit()
    {
        var result = DungeonGenerator.CreateBsp(SingleRoomSettings(5UL)).Generate();

        Assert.That(result.Succeeded, Is.True, string.Join(Environment.NewLine, result.Diagnostics));
        Assert.That(result.Dungeon!.Rooms, Has.Count.EqualTo(1));
        Assert.That(result.Dungeon.Rooms[0].Role, Is.EqualTo(RoomRole.Start));
        Assert.That(result.HasErrors, Is.False);
    }

    [TestCase("bsp")]
    [TestCase("random")]
    [TestCase("cellular")]
    [TestCase("walk")]
    public void SingleRoomDungeon_WorksForEveryPlacer(string placer)
    {
        var settings = SingleRoomSettings(11UL);
        var generator = placer switch
        {
            "random" => DungeonGenerator.CreateRandom(settings),
            "cellular" => DungeonGenerator.CreateCellularAutomata(settings),
            "walk" => DungeonGenerator.CreateRandomWalk(settings),
            _ => DungeonGenerator.CreateBsp(settings),
        };

        var result = generator.Generate();

        Assert.That(result.Succeeded, Is.True, string.Join(Environment.NewLine, result.Diagnostics));
        Assert.That(result.Dungeon!.Rooms, Has.Count.EqualTo(1));
    }

    [Test]
    public void Validator_SkipsARoleTheDungeonIsTooSmallToHold()
    {
        var dungeon = DungeonFixtures.Build(
            new GridRect(0, 0, 40, 30),
            new[] { DungeonFixtures.Room(0, 2, 2, role: RoomRole.Start) });

        var diagnostics = Validate(DefaultRoleValidator(), dungeon);

        Assert.That(diagnostics, Is.Empty);
    }

    [Test]
    public void Validator_StillReportsAMissingExitOnceThereAreTwoRooms()
    {
        var dungeon = DungeonFixtures.Build(
            new GridRect(0, 0, 40, 30),
            new[]
            {
                DungeonFixtures.Room(0, 2, 2, role: RoomRole.Start),
                DungeonFixtures.Room(1, 12, 2),
            },
            (0, 1));

        var diagnostics = Validate(DefaultRoleValidator(), dungeon);

        Assert.That(diagnostics, Has.Count.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo(RequiredRolesValidator.DiagnosticId));
        Assert.That(diagnostics[0].Subject, Is.EqualTo("role:exit"));
    }

    [Test]
    public void RequiredRole_RejectsANonPositiveRoomThreshold()
    {
        Assert.Throws<ArgumentOutOfRangeException>((Action)(() => new RequiredRole(RoomRole.Exit, 0)));
    }

    // AUD-008: the room count must not be capped at 2^MaxDepth.

    [Test]
    public void Bsp_HonoursARoomCountAboveTheConfiguredDepth()
    {
        // Depth 3 can only hold 8 leaves, so this request was silently capped at 8 rooms before the fix.
        var placer = new BspRoomPlacer(new BspPlacementSettings(maxDepth: 3));
        var request = new PlacementRequest(
            new GridRect(0, 0, 240, 200),
            new IntRange(30, 30),
            new IntRange(4, 6),
            new IntRange(4, 6),
            1);

        var rooms = placer.Place(request, new Pcg32Random(3UL));

        Assert.That(rooms, Has.Count.EqualTo(30));
    }

    [Test]
    public void Bsp_StillStopsAtTheSpaceAvailable()
    {
        // A request larger than the space can hold must produce what fits, not fail or loop.
        var placer = new BspRoomPlacer(new BspPlacementSettings(maxDepth: 3));
        var request = new PlacementRequest(
            new GridRect(0, 0, 40, 30),
            new IntRange(60, 60),
            new IntRange(4, 6),
            new IntRange(4, 6),
            1);

        var rooms = placer.Place(request, new Pcg32Random(3UL));

        Assert.That(rooms, Has.Count.GreaterThan(0));
        Assert.That(rooms, Has.Count.LessThan(60));
    }

    // AUD-013: corridor width documentation and validation.

    [Test]
    public void CorridorWidth_EvenValuesMatchTheNextOddValue()
    {
        var settings = new GenerationSettings(
            1UL,
            new GridRect(0, 0, 60, 40),
            new IntRange(6, 8),
            new IntRange(4, 6),
            new IntRange(4, 6));
        var dungeon = DungeonGenerator.CreateBsp(settings).Generate().Dungeon!;
        var wide = new CorridorRasterizer();

        var two = wide.Rasterize(dungeon, new RasterizationSettings(corridorWidth: 2)).ToAscii();
        var three = wide.Rasterize(dungeon, new RasterizationSettings(corridorWidth: 3)).ToAscii();
        var one = wide.Rasterize(dungeon, new RasterizationSettings(corridorWidth: 1)).ToAscii();

        Assert.That(two, Is.EqualTo(three), "An even width carves the same band as the next odd width.");
        Assert.That(one, Is.Not.EqualTo(two));
    }

    [TestCase(0)]
    [TestCase(4)]
    public void RasterizationSettings_RejectsAWidthOutOfRange(int corridorWidth)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            (Action)(() => new RasterizationSettings(corridorWidth: corridorWidth)));
    }

    // AUD-016: duplicate stage identifiers silently share a random stream.

    [Test]
    public void Build_RejectsDuplicateStageIdentifiers()
    {
        var builder = GenerationPipeline
            .Create(GenerationSettings.CreateDefault(1UL, new GridRect(0, 0, 40, 30)))
            .Then<IReadOnlyList<GridRect>>("layout.placement", (_, _) => Array.Empty<GridRect>())
            .Then<LogicalDungeon>("layout.placement", (_, context) => new LogicalDungeonBuilder(context.Settings.Bounds).Build())
            .Then<GenerationResult>("result", (dungeon, context) => new GenerationResult(context.Version, context.Settings, dungeon, context.Diagnostics.Items));

        var exception = Assert.Throws<InvalidOperationException>((Action)(() => builder.Build()));

        Assert.That(exception!.Message, Does.Contain("layout.placement"));
    }

    // AUD-017: a constraint that rejects without a diagnostic must not silently discard attempts.

    [Test]
    public void Constraint_ThatRejectsWithoutADiagnostic_Throws()
    {
        var settings = GenerationSettings.CreateDefault(1UL, new GridRect(0, 0, 60, 40));
        var generator = new DungeonGenerator(
            settings,
            new BspRoomPlacer(),
            constraints: new IGenerationConstraint[] { new SilentRejection() });

        var exception = Assert.Throws<InvalidOperationException>((Action)(() => generator.Generate()));

        Assert.That(exception!.Message, Does.Contain("silent"));
    }

    [Test]
    public void Generator_RejectsANullConstraint()
    {
        var settings = GenerationSettings.CreateDefault(1UL, new GridRect(0, 0, 60, 40));

        Assert.Throws<ArgumentNullException>(
            (Action)(() => new DungeonGenerator(settings, new BspRoomPlacer(), constraints: new IGenerationConstraint[] { null! })));
    }

    // AUD-014: the plan must not allocate a view on every property read.

    [Test]
    public void RenderPlan_ExposesStableViews()
    {
        var behaviourSettings = SingleRoomSettings(9UL);
        var result = DungeonGenerator.CreateBsp(behaviourSettings).Generate();
        var grid = new CorridorRasterizer().Rasterize(result.Dungeon!, new RasterizationSettings());
        var plan = DungeonRenderPlan.Create(result.Dungeon!, grid);

        Assert.That(plan.Tiles, Is.SameAs(plan.Tiles));
        Assert.That(plan.Rooms, Is.SameAs(plan.Rooms));
    }

    // AUD-012: edge cases that must not throw.

    [Test]
    public void SingleRoomDungeon_RasterizesAndPlansWithoutConnections()
    {
        var result = DungeonGenerator.CreateBsp(SingleRoomSettings(21UL)).Generate();
        Assert.That(result.Succeeded, Is.True);

        var grid = new CorridorRasterizer().Rasterize(result.Dungeon!, new RasterizationSettings());
        var plan = DungeonRenderPlan.Create(result.Dungeon!, grid);

        TestAssert.Multiple(() =>
        {
            Assert.That(result.Dungeon!.Connections, Is.Empty);
            Assert.That(grid.CountOf(TileKind.Floor), Is.GreaterThan(0));
            Assert.That(plan.Start, Is.Not.Null);
            Assert.That(plan.Exit, Is.Null);
        });
    }

    [Test]
    public void Rasterization_WithoutWallsStillProducesFloor()
    {
        var result = DungeonGenerator.CreateBsp(SingleRoomSettings(3UL)).Generate();
        var grid = new CorridorRasterizer().Rasterize(result.Dungeon!, new RasterizationSettings(wallThickness: 0));

        Assert.That(grid.CountOf(TileKind.Wall), Is.Zero);
        Assert.That(grid.CountOf(TileKind.Floor), Is.GreaterThan(0));
    }

    private static RequiredRolesValidator DefaultRoleValidator() =>
        RequiredRolesValidator.WithRoomThresholds(
            new RequiredRole(RoomRole.Start),
            new RequiredRole(RoomRole.Exit, minimumRoomCount: 2));

    private static List<Diagnostic> Validate(IDungeonValidator validator, LogicalDungeon dungeon)
    {
        var bag = new DiagnosticBag();
        validator.Validate(dungeon, DungeonFixtures.Settings(), bag);
        return new List<Diagnostic>(bag.Items);
    }

    private sealed class SilentRejection : IGenerationConstraint
    {
        public string Id => "constraint.silent";

        public bool IsSatisfied(LogicalDungeon dungeon, out Diagnostic? violation)
        {
            violation = null;
            return false;
        }
    }
}
