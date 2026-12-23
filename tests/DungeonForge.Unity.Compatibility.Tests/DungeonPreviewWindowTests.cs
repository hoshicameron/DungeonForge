using System;
using System.IO;
using System.Linq;
using System.Reflection;
using DungeonForge.Serialization;
using DungeonForge.Unity.Editor;
using DungeonForge.Unity.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DungeonForge.Unity.Compatibility.Tests;

/// <summary>
/// Tests for the Editor preview window, compiled against the stubs in <c>Stubs/</c>.
/// </summary>
/// <remarks>
/// The window is driven through its public members, which exist so tooling can automate it. Nothing here proves the
/// window renders correctly inside a real Editor; that is on the manual checklist.
/// </remarks>
[TestFixture]
public sealed class DungeonPreviewWindowTests
{
    [SetUp]
    public void SetUp()
    {
        Debug.Clear();
    }

    [Test]
    public void Open_CreatesAWindowWithTheExpectedTitle()
    {
        DungeonPreviewWindow.Open();

        var window = EditorWindow.Opened;

        TestAssert.Multiple(() =>
        {
            Assert.That(window, Is.Not.Null);
            Assert.That(window!.title, Is.EqualTo("DungeonForge"));
        });
    }

    [Test]
    public void Open_IsExposedAsAMenuItem()
    {
        var method = typeof(DungeonPreviewWindow).GetMethod(nameof(DungeonPreviewWindow.Open), BindingFlags.Public | BindingFlags.Static);
        var attribute = method!.GetCustomAttribute<MenuItem>();

        Assert.That(attribute, Is.Not.Null);
        Assert.That(attribute!.ItemName, Is.EqualTo("Tools/DungeonForge/Dungeon Preview"));
    }

    [Test]
    public void GeneratePreview_ProducesAnAsciiMapAndSummary()
    {
        var window = new DungeonPreviewWindow { Seed = 4242 };

        window.GeneratePreview();

        TestAssert.Multiple(() =>
        {
            Assert.That(window.PreviewText, Is.Not.Empty);
            Assert.That(window.PreviewText, Does.Contain("#"), "The map should contain walls.");
            Assert.That(window.Summary, Does.Contain("Seed 4242"));
            Assert.That(window.Summary, Does.Contain("rooms"));
        });
    }

    [Test]
    public void GeneratePreview_IsDeterministicForTheSameSeed()
    {
        var first = new DungeonPreviewWindow { Seed = 77 };
        var second = new DungeonPreviewWindow { Seed = 77 };

        first.GeneratePreview();
        second.GeneratePreview();

        Assert.That(second.PreviewText, Is.EqualTo(first.PreviewText));
    }

    [Test]
    public void GeneratePreview_SupportsEveryPlacer()
    {
        foreach (var placer in Enum.GetValues<DungeonPlacerKind>())
        {
            var window = new DungeonPreviewWindow { Seed = 12, Placer = placer };

            window.GeneratePreview();

            Assert.That(window.PreviewText, Is.Not.Empty, $"{placer} should produce a preview.");
        }
    }

    [Test]
    public void GeneratePreview_WithNegativeSeedUsesTheUnsignedPattern()
    {
        var negative = new DungeonPreviewWindow { Seed = -1 };
        var unsigned = new DungeonPreviewWindow { Seed = unchecked((long)ulong.MaxValue) };

        negative.GeneratePreview();
        unsigned.GeneratePreview();

        Assert.That(negative.PreviewText, Is.EqualTo(unsigned.PreviewText));
    }

    [Test]
    public void SaveToAssets_WithoutAPreviewDoesNothing()
    {
        var window = new DungeonPreviewWindow();

        Assert.That(window.SaveToAssets(), Is.Null);
    }

    [Test]
    public void SaveToAssets_WritesAReadableDocument()
    {
        var window = new DungeonPreviewWindow { Seed = 5 };
        window.GeneratePreview();

        var path = window.SaveToAssets();

        try
        {
            Assert.That(path, Is.Not.Null);
            Assert.That(File.Exists(path!), Is.True);

            var document = new DungeonJsonSerializer().Deserialize(File.ReadAllText(path!));
            Assert.That(document.Dungeon.Rooms, Is.Not.Empty);
            Assert.That(document.Settings.Seed, Is.EqualTo(5UL));
            Assert.That(AssetDatabase.Refreshes, Is.GreaterThan(0), "The asset database must be refreshed after writing.");
        }
        finally
        {
            if (path != null && File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
