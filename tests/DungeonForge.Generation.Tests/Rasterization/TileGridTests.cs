using System;
using DungeonForge.Core.Geometry;
using DungeonForge.Generation.Rasterization;
using NUnit.Framework;

namespace DungeonForge.Generation.Tests.Rasterization;

[TestFixture]
public sealed class TileGridTests
{
    private static readonly GridRect Bounds = new(-2, 3, 5, 4);

    [Test]
    public void NewGrid_IsAllVoid()
    {
        var grid = new TileGrid(Bounds);

        TestAssert.Multiple(() =>
        {
            Assert.That(grid.Width, Is.EqualTo(5));
            Assert.That(grid.Height, Is.EqualTo(4));
            Assert.That(grid.CountOf(TileKind.Void), Is.EqualTo(20));
            Assert.That(grid.CountOf(TileKind.Floor), Is.EqualTo(0));
        });
    }

    [Test]
    public void Get_ReturnsVoidOutsideTheGrid()
    {
        var grid = new TileGrid(Bounds);

        TestAssert.Multiple(() =>
        {
            Assert.That(grid.Get(-3, 3), Is.EqualTo(TileKind.Void));
            Assert.That(grid.Get(3, 7), Is.EqualTo(TileKind.Void));
            Assert.That(grid.Contains(-2, 3), Is.True);
            Assert.That(grid.Contains(-3, 3), Is.False);
        });
    }

    [Test]
    public void Set_AndIndexer_UseDungeonCoordinates()
    {
        var grid = new TileGrid(Bounds);
        grid.Set(-2, 3, TileKind.Floor);

        TestAssert.Multiple(() =>
        {
            Assert.That(grid[-2, 3], Is.EqualTo(TileKind.Floor));
            Assert.That(grid.IsWalkable(-2, 3), Is.True);
            Assert.That(grid.CountOf(TileKind.Floor), Is.EqualTo(1));
        });
    }

    [Test]
    public void Indexer_AndSet_RejectCellsOutsideTheGrid()
    {
        var grid = new TileGrid(Bounds);

        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentOutOfRangeException>(() => _ = grid[10, 10]);
            TestAssert.Throws<ArgumentOutOfRangeException>(() => grid.Set(10, 10, TileKind.Floor));
        });
    }

    [Test]
    public void Doors_AreWalkable()
    {
        var grid = new TileGrid(Bounds);
        grid.Set(0, 4, TileKind.Door);

        TestAssert.Multiple(() =>
        {
            Assert.That(grid.IsWalkable(0, 4), Is.True);
            Assert.That(grid.IsWalkable(1, 4), Is.False);
        });
    }

    [Test]
    public void ToAscii_RendersOneLinePerRow()
    {
        var grid = new TileGrid(new GridRect(0, 0, 3, 2));
        grid.Set(0, 0, TileKind.Floor);
        grid.Set(1, 0, TileKind.Wall);
        grid.Set(2, 0, TileKind.Door);

        Assert.That(grid.ToAscii(), Is.EqualTo(".#+\n   \n"));
    }
}
