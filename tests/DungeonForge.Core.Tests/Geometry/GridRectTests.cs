using System;
using DungeonForge.Core.Geometry;
using NUnit.Framework;

namespace DungeonForge.Core.Tests.Geometry;

[TestFixture]
public sealed class GridRectTests
{
    [Test]
    public void Constructor_RejectsNonPositiveDimensions()
    {
        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentOutOfRangeException>(() => _ = new GridRect(0, 0, 0, 1));
            TestAssert.Throws<ArgumentOutOfRangeException>(() => _ = new GridRect(0, 0, 1, 0));
            TestAssert.Throws<ArgumentOutOfRangeException>(() => _ = new GridRect(0, 0, -2, 1));
            TestAssert.Throws<ArgumentOutOfRangeException>(() => _ = new GridRect(0, 0, 1, -2));
        });
    }

    [Test]
    public void FromEdges_RejectsDegenerateBounds()
    {
        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentOutOfRangeException>(() => GridRect.FromEdges(5, 0, 5, 4));
            TestAssert.Throws<ArgumentOutOfRangeException>(() => GridRect.FromEdges(0, 5, 4, 5));
        });
    }

    [Test]
    public void FromEdges_ProducesEquivalentRectangle()
    {
        Assert.That(GridRect.FromEdges(2, 3, 7, 9), Is.EqualTo(new GridRect(2, 3, 5, 6)));
    }

    [Test]
    public void DerivedValues_UseExclusiveEdges()
    {
        GridRect rect = new(2, 3, 5, 6);

        TestAssert.Multiple(() =>
        {
            Assert.That(rect.Right, Is.EqualTo(7));
            Assert.That(rect.Bottom, Is.EqualTo(9));
            Assert.That(rect.Area, Is.EqualTo(30));
            Assert.That(rect.IsEmpty, Is.False);
        });
    }

    [Test]
    public void Center_RoundsDownForEvenAndOddSizes()
    {
        TestAssert.Multiple(() =>
        {
            Assert.That(new GridRect(0, 0, 4, 4).Center, Is.EqualTo(new GridPoint(2, 2)));
            Assert.That(new GridRect(0, 0, 5, 5).Center, Is.EqualTo(new GridPoint(2, 2)));
            Assert.That(new GridRect(10, 20, 1, 1).Center, Is.EqualTo(new GridPoint(10, 20)));
        });
    }

    [Test]
    public void ContainsPoint_TreatsRightAndBottomAsExclusive()
    {
        GridRect rect = new(1, 1, 3, 3);

        TestAssert.Multiple(() =>
        {
            Assert.That(rect.Contains(new GridPoint(1, 1)), Is.True);
            Assert.That(rect.Contains(new GridPoint(3, 3)), Is.True);
            Assert.That(rect.Contains(new GridPoint(4, 3)), Is.False);
            Assert.That(rect.Contains(new GridPoint(3, 4)), Is.False);
            Assert.That(rect.Contains(new GridPoint(0, 1)), Is.False);
        });
    }

    [Test]
    public void ContainsRect_RequiresFullContainment()
    {
        GridRect outer = new(0, 0, 10, 10);

        TestAssert.Multiple(() =>
        {
            Assert.That(outer.Contains(new GridRect(0, 0, 10, 10)), Is.True);
            Assert.That(outer.Contains(new GridRect(2, 2, 3, 3)), Is.True);
            Assert.That(outer.Contains(new GridRect(9, 9, 2, 2)), Is.False);
            Assert.That(outer.Contains(new GridRect(-1, 0, 2, 2)), Is.False);
        });
    }

    [Test]
    public void Intersects_RequiresSharedCells()
    {
        GridRect rect = new(0, 0, 4, 4);

        TestAssert.Multiple(() =>
        {
            Assert.That(rect.Intersects(new GridRect(3, 3, 2, 2)), Is.True);
            Assert.That(rect.Intersects(new GridRect(4, 0, 2, 2)), Is.False, "Edge-adjacent rectangles do not overlap.");
            Assert.That(rect.Intersects(new GridRect(4, 4, 2, 2)), Is.False, "Corner-adjacent rectangles do not overlap.");
            Assert.That(rect.Intersects(new GridRect(1, 1, 1, 1)), Is.True);
            Assert.That(rect.Intersects(new GridRect(-5, -5, 2, 2)), Is.False);
        });
    }

    [Test]
    public void Intersection_ReturnsSharedRegion()
    {
        GridRect rect = new(0, 0, 4, 4);

        TestAssert.Multiple(() =>
        {
            Assert.That(rect.Intersection(new GridRect(3, 3, 2, 2)), Is.EqualTo(new GridRect(3, 3, 1, 1)));
            Assert.That(rect.Intersection(new GridRect(1, 1, 2, 2)), Is.EqualTo(new GridRect(1, 1, 2, 2)));
            Assert.That(rect.Intersection(new GridRect(9, 9, 1, 1)), Is.Null);
        });
    }

    [Test]
    public void Default_IsEmpty()
    {
        GridRect empty = default;

        TestAssert.Multiple(() =>
        {
            Assert.That(empty.IsEmpty, Is.True);
            Assert.That(empty.Area, Is.Zero);
            Assert.That(empty.Contains(new GridPoint(0, 0)), Is.False);
            Assert.That(empty.Intersects(new GridRect(0, 0, 1, 1)), Is.False);
        });
    }

    [Test]
    public void Equality_ComparesAllComponents()
    {
        TestAssert.Multiple(() =>
        {
            Assert.That(new GridRect(1, 2, 3, 4), Is.EqualTo(new GridRect(1, 2, 3, 4)));
            Assert.That(new GridRect(1, 2, 3, 4), Is.Not.EqualTo(new GridRect(1, 2, 3, 5)));
        });
    }

    [Test]
    public void ToString_IsCultureIndependent()
    {
        Assert.That(new GridRect(1, 2, 3, 4).ToString(), Is.EqualTo("[1, 2, 3x4]"));
    }
}
