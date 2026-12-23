using System;
using System.Linq;
using DungeonForge.Core.Diagnostics;
using NUnit.Framework;

namespace DungeonForge.Core.Tests.Diagnostics;

[TestFixture]
public sealed class DiagnosticTests
{
    [Test]
    public void Constructor_RejectsMissingText()
    {
        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentNullException>(() => new Diagnostic(null!, DiagnosticSeverity.Error, "dungeon", "message"));
            TestAssert.Throws<ArgumentNullException>(() => new Diagnostic("id", DiagnosticSeverity.Error, null!, "message"));
            TestAssert.Throws<ArgumentNullException>(() => new Diagnostic("id", DiagnosticSeverity.Error, "dungeon", null!));
            TestAssert.Throws<ArgumentException>(() => new Diagnostic(string.Empty, DiagnosticSeverity.Error, "dungeon", "message"));
            TestAssert.Throws<ArgumentException>(() => new Diagnostic("id", DiagnosticSeverity.Error, string.Empty, "message"));
            TestAssert.Throws<ArgumentException>(() => new Diagnostic("id", DiagnosticSeverity.Error, "dungeon", string.Empty));
        });
    }

    [Test]
    public void Equality_ComparesAllFields()
    {
        var diagnostic = new Diagnostic("validation.overlap", DiagnosticSeverity.Error, "room:1", "Rooms overlap.");

        TestAssert.Multiple(() =>
        {
            Assert.That(
                diagnostic,
                Is.EqualTo(new Diagnostic("validation.overlap", DiagnosticSeverity.Error, "room:1", "Rooms overlap.")));
            Assert.That(
                diagnostic,
                Is.Not.EqualTo(new Diagnostic("validation.overlap", DiagnosticSeverity.Warning, "room:1", "Rooms overlap.")));
        });
    }

    [Test]
    public void ToString_IsOneLineAndCultureIndependent()
    {
        var diagnostic = new Diagnostic("validation.overlap", DiagnosticSeverity.Error, "room:1", "Rooms overlap.");

        Assert.That(diagnostic.ToString(), Is.EqualTo("Error validation.overlap [room:1]: Rooms overlap."));
    }
}

[TestFixture]
public sealed class DiagnosticBagTests
{
    [Test]
    public void Add_PreservesInsertionOrder()
    {
        var bag = new DiagnosticBag();
        bag.Add("a", DiagnosticSeverity.Info, "dungeon", "first");
        bag.Add("b", DiagnosticSeverity.Warning, "dungeon", "second");
        bag.Add("c", DiagnosticSeverity.Error, "dungeon", "third");

        TestAssert.Multiple(() =>
        {
            Assert.That(bag.Count, Is.EqualTo(3));
            Assert.That(bag.Select(item => item.Id), Is.EqualTo(new[] { "a", "b", "c" }));
        });
    }

    [Test]
    public void HasErrors_OnlyForErrorSeverity()
    {
        var warnings = new DiagnosticBag();
        warnings.Add("w", DiagnosticSeverity.Warning, "dungeon", "warning");
        warnings.Add("i", DiagnosticSeverity.Info, "dungeon", "info");

        var errors = new DiagnosticBag();
        errors.Add("e", DiagnosticSeverity.Error, "dungeon", "error");

        TestAssert.Multiple(() =>
        {
            Assert.That(warnings.HasErrors, Is.False);
            Assert.That(errors.HasErrors, Is.True);
            Assert.That(new DiagnosticBag().HasErrors, Is.False);
        });
    }

    [Test]
    public void Add_RejectsNullDiagnostic()
    {
        var bag = new DiagnosticBag();

        TestAssert.Throws<ArgumentNullException>(() => bag.Add(null!));
    }

    [Test]
    public void Items_IsASnapshotOfTheCurrentState()
    {
        var bag = new DiagnosticBag();
        bag.Add("a", DiagnosticSeverity.Info, "dungeon", "first");

        var snapshot = bag.Items;
        bag.Add("b", DiagnosticSeverity.Info, "dungeon", "second");

        TestAssert.Multiple(() =>
        {
            Assert.That(snapshot, Has.Count.EqualTo(1));
            Assert.That(bag.Items, Has.Count.EqualTo(2));
        });
    }
}
