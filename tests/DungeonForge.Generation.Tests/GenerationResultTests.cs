using System;
using DungeonForge.Core;
using DungeonForge.Core.Diagnostics;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Rooms;
using DungeonForge.Generation;
using NUnit.Framework;

namespace DungeonForge.Generation.Tests;

[TestFixture]
public sealed class GenerationResultTests
{
    private static readonly GenerationSettings Settings =
        GenerationSettings.CreateDefault(5UL, new GridRect(0, 0, 40, 30));

    private static LogicalDungeon CreateDungeon()
    {
        var builder = new LogicalDungeonBuilder(new GridRect(0, 0, 40, 30));
        var start = builder.AddRoom(new GridRect(1, 1, 5, 5), RoomRole.Start);
        var boss = builder.AddRoom(new GridRect(20, 10, 6, 6), RoomRole.Boss);
        builder.Connect(start, boss);
        return builder.Build();
    }

    private static Diagnostic Error() =>
        new("validation.disconnected", DiagnosticSeverity.Error, "dungeon", "The dungeon is disconnected.");

    [Test]
    public void Succeeded_RequiresADungeonAndNoErrors()
    {
        var success = new GenerationResult(GeneratorVersion.Current, Settings, CreateDungeon(), Array.Empty<Diagnostic>());
        var withWarning = new GenerationResult(
            GeneratorVersion.Current,
            Settings,
            CreateDungeon(),
            new[] { new Diagnostic("layout.sparse", DiagnosticSeverity.Warning, "dungeon", "Few rooms.") });
        var withError = new GenerationResult(GeneratorVersion.Current, Settings, CreateDungeon(), new[] { Error() });

        TestAssert.Multiple(() =>
        {
            Assert.That(success.Succeeded, Is.True);
            Assert.That(success.HasErrors, Is.False);
            Assert.That(withWarning.Succeeded, Is.True, "Warnings do not fail a run.");
            Assert.That(withError.Succeeded, Is.False, "A dungeon with errors must never count as a success.");
            Assert.That(withError.HasErrors, Is.True);
        });
    }

    [Test]
    public void Constructor_RequiresAnExplanationWhenThereIsNoDungeon()
    {
        TestAssert.Throws<ArgumentException>(
            () => new GenerationResult(GeneratorVersion.Current, Settings, null, Array.Empty<Diagnostic>()));
    }

    [Test]
    public void Constructor_AllowsAFailedResultThatStillCarriesTheDungeon()
    {
        var result = new GenerationResult(GeneratorVersion.Current, Settings, CreateDungeon(), new[] { Error() });

        TestAssert.Multiple(() =>
        {
            Assert.That(result.Dungeon, Is.Not.Null, "The invalid dungeon is kept so callers can inspect it.");
            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Diagnostics, Has.Count.EqualTo(1));
        });
    }

    [Test]
    public void Constructor_RejectsNullArguments()
    {
        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentNullException>(() => new GenerationResult(GeneratorVersion.Current, null!, null, Array.Empty<Diagnostic>()));
            TestAssert.Throws<ArgumentNullException>(() => new GenerationResult(GeneratorVersion.Current, Settings, CreateDungeon(), null!));
        });
    }

    [Test]
    public void Diagnostics_AreCopiedAndImmutable()
    {
        var diagnostics = new Diagnostic[] { Error() };
        var result = new GenerationResult(GeneratorVersion.Current, Settings, CreateDungeon(), diagnostics);
        diagnostics[0] = new Diagnostic("other", DiagnosticSeverity.Info, "dungeon", "Replaced.");

        TestAssert.Multiple(() =>
        {
            Assert.That(result.Diagnostics[0].Id, Is.EqualTo("validation.disconnected"));
            Assert.That(result.ToString(), Does.Contain("succeeded=False"));
            Assert.That(result.Version, Is.EqualTo(GeneratorVersion.Current));
            Assert.That(result.Settings, Is.EqualTo(Settings));
        });
    }
}
