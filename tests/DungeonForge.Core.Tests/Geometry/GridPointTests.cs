using DungeonForge.Core.Geometry;
using NUnit.Framework;

namespace DungeonForge.Core.Tests.Geometry;

[TestFixture]
public sealed class GridPointTests
{
    [Test]
    public void Origin_IsZeroZero()
    {
        Assert.That(GridPoint.Origin, Is.EqualTo(new GridPoint(0, 0)));
    }

    [Test]
    public void Equality_ComparesBothComponents()
    {
        TestAssert.Multiple(() =>
        {
            Assert.That(new GridPoint(2, 3), Is.EqualTo(new GridPoint(2, 3)));
            Assert.That(new GridPoint(2, 3), Is.Not.EqualTo(new GridPoint(3, 2)));
            Assert.That(new GridPoint(2, 3).GetHashCode(), Is.EqualTo(new GridPoint(2, 3).GetHashCode()));
        });
    }

    [Test]
    public void Offset_ShiftsBothComponents()
    {
        Assert.That(new GridPoint(2, 3).Offset(-1, 4), Is.EqualTo(new GridPoint(1, 7)));
    }

    [Test]
    public void Operators_AddAndSubtractComponentWise()
    {
        GridPoint left = new(5, 6);
        GridPoint right = new(2, 3);

        TestAssert.Multiple(() =>
        {
            Assert.That(left + right, Is.EqualTo(new GridPoint(7, 9)));
            Assert.That(left - right, Is.EqualTo(new GridPoint(3, 3)));
        });
    }

    [Test]
    public void ToString_IsCultureIndependent()
    {
        Assert.That(new GridPoint(-4, 7).ToString(), Is.EqualTo("(-4, 7)"));
    }
}
