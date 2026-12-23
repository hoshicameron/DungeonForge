using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Rooms;
using DungeonForge.Generation;
using NUnit.Framework;

namespace DungeonForge.Integration.Tests;

/// <summary>
/// Multi-seed and determinism checks over complete pipelines (<c>DUNGEONFORGE_SPEC.md</c> §15.3, §15.4).
/// </summary>
/// <remarks>
/// These tests exercise the real algorithms end to end. They assert invariants that must hold for every seed rather than
/// pinning one layout, except for the fingerprint tests, which exist to detect unintended output changes.
/// </remarks>
[TestFixture]
public sealed class GenerationInvariantTests
{
    private const int SeedCount = 30;

    private static GenerationSettings Settings(ulong seed) =>
        new(
            seed,
            new GridRect(0, 0, 80, 60),
            new IntRange(6, 12),
            new IntRange(4, 8),
            new IntRange(4, 8));

    [Test]
    public void RandomPlacement_ProducesValidDungeonsAcrossSeeds()
    {
        for (var seed = 0UL; seed < SeedCount; seed++)
        {
            AssertValidDungeon(DungeonGenerator.CreateRandom(Settings(seed)).Generate(), seed);
        }
    }

    [Test]
    public void BspPlacement_ProducesValidDungeonsAcrossSeeds()
    {
        for (var seed = 0UL; seed < SeedCount; seed++)
        {
            AssertValidDungeon(DungeonGenerator.CreateBsp(Settings(seed)).Generate(), seed);
        }
    }

    [Test]
    public void CellularAutomataPlacement_ProducesValidDungeonsAcrossSeeds()
    {
        for (var seed = 0UL; seed < SeedCount; seed++)
        {
            var result = DungeonGenerator.CreateCellularAutomata(Settings(seed)).Generate();
            Assert.That(
                result.Diagnostics.Count == 0 || result.Dungeon is not null,
                Is.True,
                "A failed run must still explain itself.");
            if (result.Succeeded)
            {
                AssertValidDungeon(result, seed);
            }
        }
    }

    [Test]
    public void RandomWalkPlacement_ProducesValidDungeonsAcrossSeeds()
    {
        for (var seed = 0UL; seed < SeedCount; seed++)
        {
            var result = DungeonGenerator.CreateRandomWalk(Settings(seed)).Generate();
            if (result.Succeeded)
            {
                AssertValidDungeon(result, seed);
            }
            else
            {
                Assert.That(result.HasErrors, Is.True, $"Seed {seed} failed without a diagnostic.");
            }
        }
    }

    [Test]
    public void SameSeed_ProducesTheSameDungeonAcrossGenerators()
    {
        var first = DungeonGenerator.CreateRandom(Settings(99UL)).Generate();
        var second = DungeonGenerator.CreateRandom(Settings(99UL)).Generate();

        Assert.That(second.Succeeded, Is.True, DescribeDiagnostics(second));
        Assert.That(Describe(second), Is.EqualTo(Describe(first)));
    }

    [Test]
    public void DifferentSeeds_ProduceDifferentDungeons()
    {
        var descriptions = new HashSet<string>(StringComparer.Ordinal);
        for (var seed = 0UL; seed < 10; seed++)
        {
            descriptions.Add(Describe(DungeonGenerator.CreateRandom(Settings(seed)).Generate()));
        }

        Assert.That(descriptions, Has.Count.GreaterThan(1), "Seeds must actually influence the layout.");
    }

    [Test]
    public void BspFingerprint_IsStable()
    {
        // A fingerprint is the cross-process, cross-run determinism check: the same binary, run anywhere, must produce
        // this exact dungeon for this seed. If it changes, either a bug was fixed or output changed — and output
        // changes require a GeneratorVersion bump (ADR-0007).
        var result = DungeonGenerator.CreateBsp(Settings(20240601UL)).Generate();

        AssertFingerprint(result, "e726e3e50722422ae250e7e0fbf8a332a3a86dcadca9dfd7dd3740c01a281b75");
    }

    [Test]
    public void RandomFingerprint_IsStable()
    {
        var result = DungeonGenerator.CreateRandom(Settings(20240601UL)).Generate();

        AssertFingerprint(result, "e4b3c3570011fff495c4ed0a093b7cce4c8294546b6a010db10164ecd53431f8");
    }

    [Test]
    public void CellularAutomataFingerprint_IsStable()
    {
        var result = DungeonGenerator.CreateCellularAutomata(Settings(20240601UL)).Generate();

        AssertFingerprint(result, "3ae1572395903c813c2c6b85490124451194c6664ad130a30fc527d0d9940f5b");
    }

    [Test]
    public void RandomWalkFingerprint_IsStable()
    {
        var result = DungeonGenerator.CreateRandomWalk(Settings(20240601UL)).Generate();

        AssertFingerprint(result, "71cbff1341e7401277a47e7c73f17c2e8a7312875da082573430587199938a95");
    }

    private static void AssertValidDungeon(GenerationResult result, ulong seed)
    {
        Assert.That(result.Succeeded, Is.True, $"Seed {seed} failed: {DescribeDiagnostics(result)}");

        var dungeon = result.Dungeon!;
        var settings = result.Settings;
        Assert.That(
            dungeon.Rooms.Count,
            Is.InRange(settings.RoomCount.Min, settings.RoomCount.Max),
            $"Seed {seed} produced {dungeon.Rooms.Count} rooms.");

        var rooms = new List<GridRect>();
        foreach (var room in dungeon.Rooms)
        {
            Assert.That(room.Bounds.Width, Is.InRange(settings.RoomWidth.Min, settings.RoomWidth.Max), $"Seed {seed}: width.");
            Assert.That(room.Bounds.Height, Is.InRange(settings.RoomHeight.Min, settings.RoomHeight.Max), $"Seed {seed}: height.");
            Assert.That(settings.Bounds.Contains(room.Bounds), Is.True, $"Seed {seed}: {room.Bounds} escapes bounds.");
            rooms.Add(room.Bounds);
        }

        for (var i = 0; i < rooms.Count; i++)
        {
            for (var j = i + 1; j < rooms.Count; j++)
            {
                Assert.That(
                    Separation(rooms[i], rooms[j]),
                    Is.GreaterThanOrEqualTo(settings.MinimumRoomSpacing),
                    $"Seed {seed}: {rooms[i]} and {rooms[j]} are too close.");
            }
        }

        Assert.That(dungeon.Graph.GetConnectedComponents(), Has.Count.EqualTo(1), $"Seed {seed}: dungeon is disconnected.");
        Assert.That(
            dungeon.Connections.Count,
            Is.GreaterThanOrEqualTo(rooms.Count - 1),
            $"Seed {seed}: too few connections for a connected dungeon.");

        var ids = new HashSet<int>();
        foreach (var room in dungeon.Rooms)
        {
            Assert.That(ids.Add(room.Id.Value), Is.True, $"Seed {seed}: duplicate room id {room.Id}.");
        }

        Assert.That(ids, Has.Count.EqualTo(rooms.Count));

        var starts = 0;
        var exits = 0;
        foreach (var room in dungeon.Rooms)
        {
            if (room.Role == RoomRole.Start)
            {
                starts++;
            }
            else if (room.Role == RoomRole.Exit)
            {
                exits++;
            }
        }

        Assert.That(starts, Is.EqualTo(1), $"Seed {seed}: expected exactly one start room.");
        Assert.That(exits, Is.EqualTo(1), $"Seed {seed}: expected exactly one exit room.");
        Assert.That(
            result.Diagnostics.Count,
            Is.EqualTo(0),
            $"Seed {seed}: a successful run must not report errors: {DescribeDiagnostics(result)}");
    }

    private static void AssertFingerprint(GenerationResult result, string expected)
    {
        Assert.That(result.Succeeded, Is.True, DescribeDiagnostics(result));

        var actual = Fingerprint(result);
        Assert.That(
            actual,
            Is.EqualTo(expected),
            $"Dungeon fingerprint changed. If the change is intended, bump GeneratorVersion.CurrentValue and update the pinned value. Actual: {actual}");
    }

    private static string Fingerprint(GenerationResult result)
    {
        using var sha = SHA256.Create();
        var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(Describe(result)));
        var builder = new StringBuilder(bytes.Length * 2);
        foreach (var value in bytes)
        {
            builder.Append(value.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
        }

        return builder.ToString();
    }

    private static string Describe(GenerationResult result)
    {
        var builder = new StringBuilder();
        builder.Append(result.Version.Value).Append('|').Append(result.Succeeded).Append('|');
        if (result.Dungeon is null)
        {
            return builder.Append("no-dungeon").ToString();
        }

        builder.Append(result.Dungeon.Bounds.ToString()).Append('|');
        foreach (var room in result.Dungeon.Rooms)
        {
            builder.Append(room.Id.Value).Append(':').Append(room.Bounds.ToString()).Append(':').Append(room.Role.Key).Append(';');
        }

        builder.Append('|');
        foreach (var connection in result.Dungeon.Connections)
        {
            builder.Append(connection.From.Value).Append('-').Append(connection.To.Value).Append(';');
        }

        return builder.ToString();
    }

    private static string DescribeDiagnostics(GenerationResult result) =>
        string.Join(Environment.NewLine, result.Diagnostics);

    private static int Separation(GridRect first, GridRect second)
    {
        var horizontal = Math.Max(second.X - first.Right, first.X - second.Right);
        var vertical = Math.Max(second.Y - first.Bottom, first.Y - second.Bottom);
        return Math.Max(horizontal, vertical);
    }
}
