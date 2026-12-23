using System;
using System.Collections.Generic;
using DungeonForge.Core.Diagnostics;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Rooms;
using DungeonForge.Generation;
using DungeonForge.Generation.Algorithms;
using DungeonForge.Generation.Constraints;
using NUnit.Framework;

namespace DungeonForge.Generation.Tests.Constraints;

[TestFixture]
public sealed class ConstraintTests
{
    private static readonly GridRect Bounds = new(0, 0, 60, 40);

    [Test]
    public void RequiredRoles_IsSatisfiedWhenEveryRoleExists()
    {
        var dungeon = DungeonFixtures.Build(
            Bounds,
            new[]
            {
                DungeonFixtures.Room(0, 2, 2, role: RoomRole.Start),
                DungeonFixtures.Room(1, 10, 2, role: RoomRole.Exit),
            },
            (0, 1));

        Assert.That(new RequiredRolesConstraint(RoomRole.Start, RoomRole.Exit).IsSatisfied(dungeon, out var violation), Is.True);
        Assert.That(violation, Is.Null);
    }

    [Test]
    public void RequiredRoles_ExplainsAMissingRole()
    {
        var dungeon = DungeonFixtures.Line(Bounds, 3);

        Assert.That(new RequiredRolesConstraint(RoomRole.Boss).IsSatisfied(dungeon, out var violation), Is.False);
        TestAssert.Multiple(() =>
        {
            Assert.That(violation, Is.Not.Null);
            Assert.That(violation!.Id, Is.EqualTo("constraint.unsatisfied"));
            Assert.That(violation.Subject, Is.EqualTo("role:boss"));
        });
    }

    [Test]
    public void LoopConstraint_CountsIndependentCycles()
    {
        var tree = DungeonFixtures.Line(Bounds, 4);
        var withLoop = DungeonFixtures.Build(
            Bounds,
            new[]
            {
                DungeonFixtures.Room(0, 2, 2),
                DungeonFixtures.Room(1, 10, 2),
                DungeonFixtures.Room(2, 18, 2),
            },
            (0, 1),
            (1, 2),
            (0, 2));

        TestAssert.Multiple(() =>
        {
            Assert.That(new LoopConstraint(1).IsSatisfied(tree, out _), Is.False);
            Assert.That(new LoopConstraint(0).IsSatisfied(tree, out _), Is.True);
            Assert.That(new LoopConstraint(1).IsSatisfied(withLoop, out _), Is.True);
        });
    }

    [Test]
    public void LoopConstraint_ExplainsTheShortfall()
    {
        new LoopConstraint(2).IsSatisfied(DungeonFixtures.Line(Bounds, 3), out var violation);

        Assert.That(violation, Is.Not.Null);
        Assert.That(violation!.Message, Does.Contain("0 loop(s) but 2 are required"));
    }

    [Test]
    public void Constraints_RejectInvalidArguments()
    {
        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentNullException>(() => new RequiredRolesConstraint(null!));
            TestAssert.Throws<ArgumentOutOfRangeException>(() => new LoopConstraint(-1));
            TestAssert.Throws<ArgumentNullException>(() => new LoopConstraint(1).IsSatisfied(null!, out _));
        });
    }

    [Test]
    public void Generator_RetriesUntilAConstraintIsSatisfied()
    {
        // A dense layout with one loop required: some seeds produce a loop, others do not. The generator must keep
        // trying and report that it did.
        var settings = new GenerationSettings(
            3UL,
            new GridRect(0, 0, 40, 40),
            new IntRange(4, 6),
            new IntRange(4, 6),
            new IntRange(4, 6));

        var generator = new DungeonGenerator(
            settings,
            new RandomRoomPlacer(),
            constraints: new[] { new LoopConstraint(1) },
            maxAttempts: 8);

        var result = generator.Generate();

        TestAssert.Multiple(() =>
        {
            Assert.That(result.Succeeded, Is.True, Describe(result));
            Assert.That(DiagnosticWith(result, DungeonGenerator.ExhaustedDiagnosticId), Is.Null);
            Assert.That(new LoopConstraint(1).IsSatisfied(result.Dungeon!, out _), Is.True);
        });
    }

    [Test]
    public void Generator_ReportsExhaustedConstraints()
    {
        // Two loops in a two-room dungeon is impossible: the budget must run out and the result must say so.
        var settings = new GenerationSettings(
            5UL,
            new GridRect(0, 0, 30, 30),
            new IntRange(2, 2),
            new IntRange(4, 4),
            new IntRange(4, 4));

        var generator = new DungeonGenerator(
            settings,
            new BspRoomPlacer(),
            constraints: new[] { new LoopConstraint(2) },
            maxAttempts: 3);

        var result = generator.Generate();

        TestAssert.Multiple(() =>
        {
            Assert.That(result.Succeeded, Is.False);
            Assert.That(DiagnosticWith(result, DungeonGenerator.ExhaustedDiagnosticId), Is.Not.Null);
            Assert.That(result.Dungeon, Is.Not.Null, "The rejected dungeon is kept so the caller can inspect it.");
        });
    }

    [Test]
    public void Generator_RetriesDeterministically()
    {
        var settings = new GenerationSettings(
            7UL,
            new GridRect(0, 0, 40, 40),
            new IntRange(4, 6),
            new IntRange(4, 6),
            new IntRange(4, 6));

        DungeonGenerator Build() => new(
            settings,
            new RandomRoomPlacer(),
            constraints: new[] { new LoopConstraint(1) },
            maxAttempts: 8);

        var first = Build().Generate();
        var second = Build().Generate();

        TestAssert.Multiple(() =>
        {
            Assert.That(second.Succeeded, Is.EqualTo(first.Succeeded));
            Assert.That(second.Dungeon!.Rooms.Count, Is.EqualTo(first.Dungeon!.Rooms.Count));
            Assert.That(second.Diagnostics.Count, Is.EqualTo(first.Diagnostics.Count));
        });
    }

    private static Diagnostic? DiagnosticWith(GenerationResult result, string id)
    {
        foreach (var diagnostic in result.Diagnostics)
        {
            if (diagnostic.Id == id)
            {
                return diagnostic;
            }
        }

        return null;
    }

    private static string Describe(GenerationResult result) =>
        string.Join(Environment.NewLine, result.Diagnostics);
}
