using System;
using System.Linq;
using DungeonForge.Generation.Presentation;
using DungeonForge.Unity.Editor;
using DungeonForge.Unity.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace DungeonForge.Unity.Compatibility.Tests;

/// <summary>
/// Regression tests for the defects the v1.0.0 audit found in the Unity adapter.
/// </summary>
/// <remarks>
/// Each test names the finding it closes (AUD-004, AUD-005, AUD-006, AUD-015, AUD-021) so a future reader can trace the
/// behaviour back to the report in <c>docs/audits/v1.0.0/</c>.
/// </remarks>
[TestFixture]
public sealed class AdapterRobustnessTests
{
    [SetUp]
    public void SetUp()
    {
        Debug.Clear();
        UnityEngine.Object.Instantiated.Clear();
        UnityEngine.Object.Destroyed.Clear();
    }

    // AUD-004: invalid inspector values must produce diagnostics, not exceptions.

    [Test]
    public void Validate_AcceptsTheDefaultConfiguration()
    {
        var settings = UnityAdapterTestAccess.CreateSettings(seed: 1);

        Assert.That(settings.Validate(), Is.Empty);
    }

    [Test]
    public void Validate_ReportsMaximumRoomsBelowMinimum()
    {
        var settings = UnityAdapterTestAccess.CreateSettings(seed: 1);
        UnityAdapterTestAccess.SetField(settings, "minimumRooms", 10);
        UnityAdapterTestAccess.SetField(settings, "maximumRooms", 5);

        var problems = settings.Validate();

        Assert.That(problems, Has.Count.EqualTo(1));
        Assert.That(problems[0].Id, Is.EqualTo(DungeonGenerationSettings.InvalidSettingDiagnosticId));
        Assert.That(problems[0].Subject, Is.EqualTo("maximumRooms"));
        Assert.That(problems[0].Message, Does.Contain("Maximum rooms (5)"));
    }

    [Test]
    public void Validate_ReportsNonPositiveBounds()
    {
        var settings = UnityAdapterTestAccess.CreateSettings(seed: 1);
        UnityAdapterTestAccess.SetField(settings, "width", 0);
        UnityAdapterTestAccess.SetField(settings, "height", -4);

        var subjects = settings.Validate().Select(problem => problem.Subject).ToArray();

        Assert.That(subjects, Is.EquivalentTo(new[] { "width", "height" }));
    }

    [Test]
    public void Validate_ReportsOutOfRangeRasterization()
    {
        var settings = UnityAdapterTestAccess.CreateSettings(seed: 1);
        UnityAdapterTestAccess.SetField(settings, "wallThickness", 9);
        UnityAdapterTestAccess.SetField(settings, "corridorWidth", 0);

        var subjects = settings.Validate().Select(problem => problem.Subject).ToArray();

        Assert.That(subjects, Is.EquivalentTo(new[] { "wallThickness", "corridorWidth" }));
    }

    [Test]
    public void Validate_ReportsInvertedRoomRanges()
    {
        var settings = UnityAdapterTestAccess.CreateSettings(seed: 1);
        UnityAdapterTestAccess.SetField(settings, "minimumRoomWidth", 9);
        UnityAdapterTestAccess.SetField(settings, "maximumRoomWidth", 3);

        var problems = settings.Validate();

        Assert.That(problems.Select(problem => problem.Subject), Does.Contain("maximumRoomWidth"));
    }

    [Test]
    public void Generate_WithMaximumRoomsBelowMinimum_FailsWithoutThrowing()
    {
        var settings = UnityAdapterTestAccess.CreateSettings(seed: 1);
        UnityAdapterTestAccess.SetField(settings, "minimumRooms", 10);
        UnityAdapterTestAccess.SetField(settings, "maximumRooms", 5);
        var behaviour = UnityAdapterTestAccess.CreateBehaviour(settings);

        var generated = behaviour.Generate();

        TestAssert.Multiple(() =>
        {
            Assert.That(generated, Is.False);
            Assert.That(behaviour.Plan, Is.Null);
            Assert.That(behaviour.Grid, Is.Null);
            Assert.That(Debug.Messages, Has.Some.Contains(DungeonGenerationSettings.InvalidSettingDiagnosticId));
        });
    }

    [Test]
    public void Generate_WithZeroWidth_FailsWithoutThrowing()
    {
        var settings = UnityAdapterTestAccess.CreateSettings(seed: 1);
        UnityAdapterTestAccess.SetField(settings, "width", 0);
        var behaviour = UnityAdapterTestAccess.CreateBehaviour(settings);

        Assert.That(behaviour.Generate(), Is.False);
        Assert.That(Debug.Messages, Has.Some.StartsWith("error:"));
    }

    [Test]
    public void Generate_WithInvalidSettings_ClearsThePreviousResult()
    {
        var settings = UnityAdapterTestAccess.CreateSettings(seed: 7);
        var behaviour = UnityAdapterTestAccess.CreateBehaviour(settings);
        Assert.That(behaviour.Generate(), Is.True);
        Assert.That(behaviour.Plan, Is.Not.Null);

        UnityAdapterTestAccess.SetField(settings, "corridorWidth", 12);
        Assert.That(behaviour.Generate(), Is.False);

        TestAssert.Multiple(() =>
        {
            Assert.That(behaviour.Plan, Is.Null, "A failed regeneration must not leave a stale plan.");
            Assert.That(behaviour.Grid, Is.Null);
            Assert.That(behaviour.Result, Is.Null);
        });
    }

    [Test]
    public void GenerateWithSeed_WithInvalidSettings_FailsWithoutThrowing()
    {
        var settings = UnityAdapterTestAccess.CreateSettings(seed: 1);
        UnityAdapterTestAccess.SetField(settings, "minimumRoomHeight", 12);
        UnityAdapterTestAccess.SetField(settings, "maximumRoomHeight", 4);
        var behaviour = UnityAdapterTestAccess.CreateBehaviour(settings);

        Assert.That(behaviour.Generate(99UL), Is.False);
    }

    // AUD-005: regenerating must not accumulate prefab instances.

    [Test]
    public void Spawn_CalledTwice_ReplacesThePreviousObjects()
    {
        var plan = Plan();
        var spawner = Spawner(("treasure", "Chest"));

        var first = spawner.Spawn(plan);
        var second = spawner.Spawn(plan);

        TestAssert.Multiple(() =>
        {
            Assert.That(first, Is.GreaterThan(0));
            Assert.That(second, Is.EqualTo(first), "Regenerating must produce the same number of objects, not twice as many.");
            Assert.That(spawner.Spawned, Has.Count.EqualTo(second));
            Assert.That(UnityEngine.Object.Instantiated, Has.Count.EqualTo(first + second));
            Assert.That(UnityEngine.Object.Destroyed, Has.Count.EqualTo(first), "The first set must be destroyed.");
        });
    }

    [Test]
    public void Clear_DestroysOnlyObjectsThisSpawnerCreated()
    {
        var plan = Plan();
        var spawner = Spawner(("treasure", "Chest"));
        var foreign = new GameObject { name = "Hand-placed" };
        spawner.Spawn(plan);
        var created = spawner.Spawned.Count;

        var destroyed = spawner.Clear();

        TestAssert.Multiple(() =>
        {
            Assert.That(destroyed, Is.EqualTo(created));
            Assert.That(UnityEngine.Object.Destroyed, Does.Not.Contain(foreign));
            Assert.That(spawner.Spawned, Is.Empty);
        });
    }

    [Test]
    public void Spawn_WithoutAPlan_KeepsWhatItAlreadySpawned()
    {
        var plan = Plan();
        var spawner = Spawner(("treasure", "Chest"));
        spawner.Spawn(plan);
        var created = spawner.Spawned.Count;

        var spawned = spawner.Spawn(null!);

        TestAssert.Multiple(() =>
        {
            Assert.That(spawned, Is.Zero);
            Assert.That(spawner.Spawned, Has.Count.EqualTo(created));
            Assert.That(Debug.Messages, Has.Some.StartsWith("error:"));
        });
    }

    [Test]
    public void Spawn_WithAnUnboundRole_SpawnsNothing()
    {
        var plan = Plan();
        var spawner = Spawner(("no-such-role", "Chest"));

        Assert.That(spawner.Spawn(plan), Is.Zero);
    }

    // AUD-006: role bindings must be constructible from code.

    [Test]
    public void RolePrefab_Constructor_IsUsableFromCode()
    {
        var prefab = new GameObject { name = "Chest" };
        var binding = new DungeonRolePrefab("treasure", prefab);
        var spawner = new DungeonRoomSpawner { Prefabs = new[] { binding } };

        TestAssert.Multiple(() =>
        {
            Assert.That(binding.Role, Is.EqualTo("treasure"));
            Assert.That(binding.Prefab, Is.SameAs(prefab));
            Assert.That(spawner.PrefabFor(DungeonForge.Core.Rooms.RoomRole.Treasure), Is.SameAs(prefab));
        });
    }

    [Test]
    public void RolePrefab_Constructor_RejectsANullRole()
    {
        Assert.Throws<ArgumentNullException>((Action)(() => new DungeonRolePrefab(null!, new GameObject())));
    }

    // AUD-015: clearing must not wipe tiles the painter did not place.

    [Test]
    public void Clear_RemovesOnlyPaintedTiles()
    {
        var (painter, tilemap, _, _, _) = Painter();
        var foreignCell = new Vector3Int(999, 999, 0);
        var foreignTile = new TileBase { name = "hand-authored" };
        tilemap.SetTile(foreignCell, foreignTile);

        painter.Paint(Plan());
        var paintedCells = tilemap.Tiles.Count;
        painter.Clear();

        TestAssert.Multiple(() =>
        {
            Assert.That(paintedCells, Is.GreaterThan(1));
            Assert.That(tilemap.Tiles, Has.Count.EqualTo(1), "Only the foreign tile should remain.");
            Assert.That(tilemap.GetTile(foreignCell), Is.SameAs(foreignTile));
        });
    }

    [Test]
    public void ClearAll_RemovesForeignTilesToo()
    {
        var (painter, tilemap, _, _, _) = Painter();
        tilemap.SetTile(new Vector3Int(999, 999, 0), new TileBase { name = "hand-authored" });
        painter.Paint(Plan());

        painter.ClearAll();

        Assert.That(tilemap.Tiles, Is.Empty);
    }

    [Test]
    public void Paint_Twice_DoesNotAccumulateTiles()
    {
        var (painter, tilemap, _, _, _) = Painter();
        var plan = Plan();

        var first = painter.Paint(plan);
        var afterFirst = tilemap.Tiles.Count;
        var second = painter.Paint(plan);

        TestAssert.Multiple(() =>
        {
            Assert.That(second, Is.EqualTo(first));
            Assert.That(tilemap.Tiles, Has.Count.EqualTo(afterFirst));
        });
    }

    // AUD-021: the preview must use the project's settings asset when one is assigned.

    [Test]
    public void GeneratePreview_WithoutAnAsset_UsesTheBuiltInConfiguration()
    {
        var window = new DungeonPreviewWindow { Seed = 4242 };

        window.GeneratePreview();

        TestAssert.Multiple(() =>
        {
            Assert.That(window.PreviewText.Split('\n').Length, Is.EqualTo(41), "72x40 plus a trailing newline.");
            Assert.That(window.Summary, Does.Contain("rooms"));
        });
    }

    [Test]
    public void GeneratePreview_WithAnAsset_UsesTheAssetConfiguration()
    {
        var settings = UnityAdapterTestAccess.CreateSettings(seed: 1);
        UnityAdapterTestAccess.SetField(settings, "width", 40);
        UnityAdapterTestAccess.SetField(settings, "height", 24);
        UnityAdapterTestAccess.SetField(settings, "minimumRooms", 4);
        UnityAdapterTestAccess.SetField(settings, "maximumRooms", 5);
        var window = new DungeonPreviewWindow { Seed = 11, Settings = settings };

        window.GeneratePreview();

        TestAssert.Multiple(() =>
        {
            Assert.That(window.PreviewText.Split('\n').Length, Is.EqualTo(25), "40x24 plus a trailing newline.");
            Assert.That(window.Summary, Does.StartWith("Seed 11:"));
            Assert.That(window.Summary, Does.Contain(" 4 rooms").Or.Contain(" 5 rooms"));
        });
    }

    [Test]
    public void GeneratePreview_WithAnInvalidAsset_ReportsTheProblem()
    {
        var settings = UnityAdapterTestAccess.CreateSettings(seed: 1);
        UnityAdapterTestAccess.SetField(settings, "minimumRooms", 10);
        UnityAdapterTestAccess.SetField(settings, "maximumRooms", 2);
        var window = new DungeonPreviewWindow { Settings = settings };

        window.GeneratePreview();

        TestAssert.Multiple(() =>
        {
            Assert.That(window.Summary, Does.StartWith("Settings asset is invalid:"));
            Assert.That(window.PreviewText, Is.Empty);
            Assert.That(window.CanSaveJson, Is.False);
        });
    }

    [Test]
    public void GeneratePreview_WithAnAsset_MatchesARuntimeGenerationForTheSameSeed()
    {
        var settings = UnityAdapterTestAccess.CreateSettings(seed: 1);
        var window = new DungeonPreviewWindow { Seed = 4242, Settings = settings };
        window.GeneratePreview();

        var behaviour = UnityAdapterTestAccess.CreateBehaviour(settings);
        Assert.That(behaviour.Generate(4242UL), Is.True);

        Assert.That(window.PreviewText, Is.EqualTo(behaviour.Grid!.ToAscii()));
    }

    private static DungeonRenderPlan Plan()
    {
        var behaviour = UnityAdapterTestAccess.CreateBehaviour(UnityAdapterTestAccess.CreateSettings(4242));
        Assert.That(behaviour.Generate(), Is.True, "Fixture generation failed.");
        return behaviour.Plan!;
    }

    private static DungeonRoomSpawner Spawner(params (string Role, string PrefabName)[] bindings)
    {
        var spawner = new DungeonRoomSpawner
        {
            Prefabs = bindings
                .Select(binding => new DungeonRolePrefab(binding.Role, new GameObject { name = binding.PrefabName }))
                .ToArray(),
        };

        return spawner;
    }

    private static (DungeonTilemapPainter Painter, Tilemap Tilemap, TileBase Floor, TileBase Wall, TileBase Door) Painter()
    {
        var tilemap = new Tilemap();
        var floor = new TileBase { name = "floor" };
        var wall = new TileBase { name = "wall" };
        var door = new TileBase { name = "door" };

        var painter = new DungeonTilemapPainter { Target = tilemap };
        UnityAdapterTestAccess.SetField(painter, "floorTile", floor);
        UnityAdapterTestAccess.SetField(painter, "wallTile", wall);
        UnityAdapterTestAccess.SetField(painter, "doorTile", door);
        return (painter, tilemap, floor, wall, door);
    }
}
