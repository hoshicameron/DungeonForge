using System;
using DungeonForge.Core.Geometry;
using DungeonForge.Generation;
using NUnit.Framework;

namespace DungeonForge.Generation.Tests;

[TestFixture]
public sealed class IntRangeTests
{
    [Test]
    public void Constructor_RejectsInvertedBounds()
    {
        TestAssert.Throws<ArgumentOutOfRangeException>(() => new IntRange(5, 4));
    }

    [Test]
    public void Bounds_AreInclusive()
    {
        var range = new IntRange(2, 5);

        TestAssert.Multiple(() =>
        {
            Assert.That(range.Contains(2), Is.True);
            Assert.That(range.Contains(5), Is.True);
            Assert.That(range.Contains(1), Is.False);
            Assert.That(range.Contains(6), Is.False);
            Assert.That(range.Length, Is.EqualTo(4));
        });
    }

    [Test]
    public void Exactly_ProducesSingleValueRange()
    {
        var range = IntRange.Exactly(7);

        TestAssert.Multiple(() =>
        {
            Assert.That(range.Min, Is.EqualTo(7));
            Assert.That(range.Max, Is.EqualTo(7));
            Assert.That(range.Length, Is.EqualTo(1));
            Assert.That(range.ToString(), Is.EqualTo("[7, 7]"));
        });
    }

    [Test]
    public void Length_HandlesTheFullIntegerRange()
    {
        Assert.That(new IntRange(int.MinValue, int.MaxValue).Length, Is.EqualTo(4294967296L));
    }

    [Test]
    public void Equality_ComparesBounds()
    {
        TestAssert.Multiple(() =>
        {
            Assert.That(new IntRange(1, 2), Is.EqualTo(new IntRange(1, 2)));
            Assert.That(new IntRange(1, 2), Is.Not.EqualTo(new IntRange(1, 3)));
        });
    }
}

[TestFixture]
public sealed class GenerationSettingsTests
{
    private static readonly GridRect Bounds = new(0, 0, 60, 40);

    private static GenerationSettings Create() =>
        new(1234UL, Bounds, new IntRange(5, 9), new IntRange(3, 6), new IntRange(3, 6), 2);

    [Test]
    public void Constructor_ExposesSuppliedValues()
    {
        var settings = Create();

        TestAssert.Multiple(() =>
        {
            Assert.That(settings.Seed, Is.EqualTo(1234UL));
            Assert.That(settings.Bounds, Is.EqualTo(Bounds));
            Assert.That(settings.RoomCount, Is.EqualTo(new IntRange(5, 9)));
            Assert.That(settings.RoomWidth, Is.EqualTo(new IntRange(3, 6)));
            Assert.That(settings.RoomHeight, Is.EqualTo(new IntRange(3, 6)));
            Assert.That(settings.MinimumRoomSpacing, Is.EqualTo(2));
        });
    }

    [Test]
    public void Constructor_RejectsInvalidConfiguration()
    {
        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentException>(() => new GenerationSettings(1UL, default, new IntRange(1, 2), new IntRange(1, 2), new IntRange(1, 2)));
            TestAssert.Throws<ArgumentOutOfRangeException>(() => new GenerationSettings(1UL, Bounds, new IntRange(0, 2), new IntRange(1, 2), new IntRange(1, 2)));
            TestAssert.Throws<ArgumentOutOfRangeException>(() => new GenerationSettings(1UL, Bounds, new IntRange(1, 2), new IntRange(0, 2), new IntRange(1, 2)));
            TestAssert.Throws<ArgumentOutOfRangeException>(() => new GenerationSettings(1UL, Bounds, new IntRange(1, 2), new IntRange(1, 2), new IntRange(0, 2)));
            TestAssert.Throws<ArgumentOutOfRangeException>(() => new GenerationSettings(1UL, Bounds, new IntRange(1, 2), new IntRange(1, 2), new IntRange(1, 2), -1));
        });
    }

    [Test]
    public void Equality_IsStructural()
    {
        TestAssert.Multiple(() =>
        {
            Assert.That(Create(), Is.EqualTo(Create()));
            Assert.That(Create(), Is.Not.EqualTo(new GenerationSettings(99UL, Bounds, new IntRange(5, 9), new IntRange(3, 6), new IntRange(3, 6), 2)));
        });
    }

    [Test]
    public void CreateDefault_ProducesUsableValues()
    {
        var settings = GenerationSettings.CreateDefault(1UL, Bounds);

        TestAssert.Multiple(() =>
        {
            Assert.That(settings.RoomCount.Min, Is.GreaterThanOrEqualTo(1));
            Assert.That(settings.RoomWidth.Min, Is.GreaterThanOrEqualTo(1));
            Assert.That(settings.RoomHeight.Min, Is.GreaterThanOrEqualTo(1));
            Assert.That(settings.ToString(), Does.Contain("seed=1"));
        });
    }
}

[TestFixture]
public sealed class GeneratorVersionTests
{
    [Test]
    public void Constructor_RejectsMissingValue()
    {
        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentNullException>(() => new GeneratorVersion(null!));
            TestAssert.Throws<ArgumentException>(() => new GeneratorVersion(string.Empty));
        });
    }

    [Test]
    public void Current_ReportsTheLibraryVersion()
    {
        TestAssert.Multiple(() =>
        {
            Assert.That(GeneratorVersion.Current.Value, Is.EqualTo(GeneratorVersion.CurrentValue));
            Assert.That(GeneratorVersion.Current.ToString(), Is.EqualTo(GeneratorVersion.CurrentValue));
            Assert.That(GeneratorVersion.Current, Is.EqualTo(new GeneratorVersion(GeneratorVersion.CurrentValue)));
        });
    }
}
