using System;
using System.Collections.Generic;
using DungeonForge.Core.Diagnostics;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Rooms;
using DungeonForge.Generation.Validation;
using NUnit.Framework;

namespace DungeonForge.Generation.Tests.Validation;

[TestFixture]
public sealed class TopologyAndRoleValidatorTests
{
    private static readonly GridRect Bounds = new(0, 0, 60, 40);

    private static List<Diagnostic> Run(IDungeonValidator validator, Core.LogicalDungeon dungeon)
    {
        var bag = new DiagnosticBag();
        validator.Validate(dungeon, DungeonFixtures.Settings(), bag);
        return new List<Diagnostic>(bag.Items);
    }

    [Test]
    public void Connectivity_AcceptsAConnectedDungeon()
    {
        Assert.That(Run(new ConnectivityValidator(), DungeonFixtures.Line(Bounds, 3)), Is.Empty);
    }

    [Test]
    public void Connectivity_ReportsDisconnectedComponents()
    {
        var dungeon = DungeonFixtures.Build(
            Bounds,
            new[] { DungeonFixtures.Room(0, 2, 2), DungeonFixtures.Room(1, 8, 2), DungeonFixtures.Room(2, 20, 2) },
            (0, 1));

        var diagnostics = Run(new ConnectivityValidator(), dungeon);

        Assert.That(diagnostics, Has.Count.EqualTo(1));
        TestAssert.Multiple(() =>
        {
            Assert.That(diagnostics[0].Id, Is.EqualTo(ConnectivityValidator.DiagnosticId));
            Assert.That(diagnostics[0].Message, Does.Contain("2 disconnected components"));
        });
    }

    [Test]
    public void RoomCount_AcceptsCountsInsideTheRange()
    {
        var settings = DungeonFixtures.Settings();

        Assert.That(Run(new RoomCountValidator(), DungeonFixtures.Line(Bounds, settings.RoomCount.Min)), Is.Empty);
    }

    [Test]
    public void RoomCount_ReportsCountsOutsideTheRange()
    {
        var settings = DungeonFixtures.Settings();
        var bag = new DiagnosticBag();

        new RoomCountValidator().Validate(DungeonFixtures.Line(Bounds, settings.RoomCount.Max + 1), settings, bag);

        Assert.That(new List<Diagnostic>(bag.Items), Has.Count.EqualTo(1));
        Assert.That(new List<Diagnostic>(bag.Items)[0].Id, Is.EqualTo(RoomCountValidator.DiagnosticId));
    }

    [Test]
    public void RequiredRoles_ReportsMissingRoles()
    {
        var dungeon = DungeonFixtures.Build(
            Bounds,
            new[] { DungeonFixtures.Room(0, 2, 2, role: RoomRole.Start), DungeonFixtures.Room(1, 10, 2) },
            (0, 1));

        var diagnostics = Run(new RequiredRolesValidator(RoomRole.Start, RoomRole.Exit), dungeon);

        Assert.That(diagnostics, Has.Count.EqualTo(1));
        TestAssert.Multiple(() =>
        {
            Assert.That(diagnostics[0].Id, Is.EqualTo(RequiredRolesValidator.DiagnosticId));
            Assert.That(diagnostics[0].Subject, Is.EqualTo("role:exit"));
        });
    }

    [Test]
    public void RequiredRoles_AcceptsADungeonWithEveryRole()
    {
        var dungeon = DungeonFixtures.Build(
            Bounds,
            new[]
            {
                DungeonFixtures.Room(0, 2, 2, role: RoomRole.Start),
                DungeonFixtures.Room(1, 10, 2, role: RoomRole.Exit),
            },
            (0, 1));

        Assert.That(Run(new RequiredRolesValidator(RoomRole.Start, RoomRole.Exit), dungeon), Is.Empty);
    }

    [Test]
    public void RoleUniqueness_ReportsDuplicates()
    {
        var dungeon = DungeonFixtures.Build(
            Bounds,
            new[]
            {
                DungeonFixtures.Room(0, 2, 2, role: RoomRole.Start),
                DungeonFixtures.Room(1, 10, 2, role: RoomRole.Start),
            },
            (0, 1));

        var diagnostics = Run(new RoleUniquenessValidator(RoomRole.Start), dungeon);

        Assert.That(diagnostics, Has.Count.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo(RoleUniquenessValidator.DiagnosticId));
    }

    [Test]
    public void Composite_RunsEveryValidator()
    {
        var dungeon = DungeonFixtures.Build(
            Bounds,
            new[] { DungeonFixtures.Room(0, 2, 2), DungeonFixtures.Room(1, 60, 2) },
            (0, 1));

        var diagnostics = Run(new DungeonValidator(new RoomBoundsValidator(), new RequiredRolesValidator(RoomRole.Start)), dungeon);

        Assert.That(diagnostics, Has.Count.EqualTo(2));
    }

    [Test]
    public void DefaultSet_CoversTheDocumentedRules()
    {
        var validators = DungeonValidator.Default();

        var ids = new List<string>();
        foreach (var validator in validators)
        {
            ids.Add(validator.Id);
        }

        Assert.That(
            ids,
            Is.EqualTo(new[]
            {
                "validation.room-bounds",
                "validation.room-spacing",
                "validation.connectivity",
                "validation.room-count",
                "validation.required-roles",
                "validation.role-uniqueness",
            }));
    }

    [Test]
    public void Validators_RejectNullArguments()
    {
        var dungeon = DungeonFixtures.Line(Bounds, 3);
        var bag = new DiagnosticBag();

        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentNullException>(() => new RequiredRolesValidator(null!));
            TestAssert.Throws<ArgumentNullException>(() => new RoleUniquenessValidator(null!));
            TestAssert.Throws<ArgumentNullException>(() => new DungeonValidator(null!));
            TestAssert.Throws<ArgumentNullException>(() => new ConnectivityValidator().Validate(null!, DungeonFixtures.Settings(), bag));
            TestAssert.Throws<ArgumentNullException>(() => new RoomCountValidator().Validate(dungeon, null!, bag));
            Assert.That(new DungeonValidator().Id, Is.EqualTo("validation.composite"));
        });
    }
}
