using System.Collections.Generic;
using DungeonForge.Core.Diagnostics;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Rooms;
using DungeonForge.Generation.Validation;
using NUnit.Framework;

namespace DungeonForge.Generation.Tests.Validation;

[TestFixture]
public sealed class GeometryValidatorTests
{
    private static readonly GridRect Bounds = new(0, 0, 40, 30);

    private static List<Diagnostic> Run(IDungeonValidator validator, Core.LogicalDungeon dungeon)
    {
        var bag = new DiagnosticBag();
        validator.Validate(dungeon, DungeonFixtures.Settings(), bag);
        return new List<Diagnostic>(bag.Items);
    }

    [Test]
    public void RoomBounds_AcceptsRoomsInsideTheBounds()
    {
        var dungeon = DungeonFixtures.Build(Bounds, new[] { DungeonFixtures.Room(0, 2, 2), DungeonFixtures.Room(1, 10, 10) }, (0, 1));

        Assert.That(Run(new RoomBoundsValidator(), dungeon), Is.Empty);
    }

    [Test]
    public void RoomBounds_ReportsARoomOutsideTheBounds()
    {
        var dungeon = DungeonFixtures.Build(Bounds, new[] { DungeonFixtures.Room(0, 2, 2), DungeonFixtures.Room(1, 38, 10) }, (0, 1));

        var diagnostics = Run(new RoomBoundsValidator(), dungeon);

        Assert.That(diagnostics, Has.Count.EqualTo(1));
        TestAssert.Multiple(() =>
        {
            Assert.That(diagnostics[0].Id, Is.EqualTo(RoomBoundsValidator.DiagnosticId));
            Assert.That(diagnostics[0].Severity, Is.EqualTo(DiagnosticSeverity.Error));
            Assert.That(diagnostics[0].Subject, Is.EqualTo("room:1"));
        });
    }

    [Test]
    public void RoomSpacing_AcceptsSeparatedRooms()
    {
        var dungeon = DungeonFixtures.Build(Bounds, new[] { DungeonFixtures.Room(0, 2, 2), DungeonFixtures.Room(1, 8, 2) }, (0, 1));

        Assert.That(Run(new RoomSpacingValidator(), dungeon), Is.Empty);
    }

    [Test]
    public void RoomSpacing_ReportsOverlap()
    {
        var dungeon = DungeonFixtures.Build(Bounds, new[] { DungeonFixtures.Room(0, 2, 2), DungeonFixtures.Room(1, 4, 3) }, (0, 1));

        var diagnostics = Run(new RoomSpacingValidator(), dungeon);

        Assert.That(diagnostics, Has.Count.EqualTo(1));
        TestAssert.Multiple(() =>
        {
            Assert.That(diagnostics[0].Id, Is.EqualTo(RoomSpacingValidator.DiagnosticId));
            Assert.That(diagnostics[0].Message, Does.Contain("overlap"));
            Assert.That(diagnostics[0].Subject, Is.EqualTo("room:0,room:1"));
        });
    }

    [Test]
    public void RoomSpacing_ReportsInsufficientSpacing()
    {
        // Rooms touching edge to edge: separation 0, but one empty cell is required.
        var dungeon = DungeonFixtures.Build(Bounds, new[] { DungeonFixtures.Room(0, 2, 2), DungeonFixtures.Room(1, 6, 2) }, (0, 1));

        var diagnostics = Run(new RoomSpacingValidator(), dungeon);

        Assert.That(diagnostics, Has.Count.EqualTo(1));
        Assert.That(diagnostics[0].Message, Does.Contain("cell(s) apart"));
    }

    [Test]
    public void Validators_RejectNullArguments()
    {
        var dungeon = DungeonFixtures.Line(Bounds, 2);
        var bag = new DiagnosticBag();

        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<System.ArgumentNullException>(() => new RoomBoundsValidator().Validate(null!, DungeonFixtures.Settings(), bag));
            TestAssert.Throws<System.ArgumentNullException>(() => new RoomBoundsValidator().Validate(dungeon, DungeonFixtures.Settings(), null!));
            TestAssert.Throws<System.ArgumentNullException>(() => new RoomSpacingValidator().Validate(dungeon, null!, bag));
            Assert.That(new RoomBoundsValidator().Id, Is.EqualTo("validation.room-bounds"));
            Assert.That(new RoomSpacingValidator().Id, Is.EqualTo("validation.room-spacing"));
        });
    }
}
