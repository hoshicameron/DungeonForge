using System;
using System.Linq;
using DungeonForge.Core;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Rooms;
using DungeonForge.Generation.Presentation;
using DungeonForge.Generation.Rasterization;
using NUnit.Framework;

namespace DungeonForge.Generation.Tests.Presentation;

[TestFixture]
public sealed class DungeonRenderPlanTests
{
    private static readonly GridRect Bounds = new(0, 0, 24, 16);

    private static LogicalDungeon TwoRooms(RoomRole first, RoomRole second)
    {
        var builder = new LogicalDungeonBuilder(Bounds);
        builder.AddRoom(new GridRect(2, 2, 5, 4), first);
        builder.AddRoom(new GridRect(15, 9, 5, 4), second);
        builder.Connect(new RoomId(0), new RoomId(1));
        return builder.Build();
    }

    private static DungeonRenderPlan Plan(LogicalDungeon dungeon) =>
        DungeonRenderPlan.Create(dungeon, new CorridorRasterizer().Rasterize(dungeon, new RasterizationSettings()));

    [Test]
    public void Create_ListsEveryNonVoidTile()
    {
        var dungeon = TwoRooms(RoomRole.Start, RoomRole.Exit);
        var grid = new CorridorRasterizer().Rasterize(dungeon, new RasterizationSettings());

        var plan = DungeonRenderPlan.Create(dungeon, grid);

        Assert.That(plan.Tiles.Count, Is.EqualTo(grid.Width * grid.Height - grid.CountOf(TileKind.Void)));
    }

    [Test]
    public void Create_OrdersTilesRowByRow()
    {
        var plan = Plan(TwoRooms(RoomRole.Start, RoomRole.Exit));

        var previous = plan.Tiles[0];
        for (var index = 1; index < plan.Tiles.Count; index++)
        {
            var current = plan.Tiles[index];
            var ordered = current.Y > previous.Y || (current.Y == previous.Y && current.X > previous.X);
            Assert.That(ordered, Is.True, $"Tile {index} ({current.Position}) is out of row-major order.");
            previous = current;
        }
    }

    [Test]
    public void Create_DescribesEveryRoomInIdentifierOrder()
    {
        var dungeon = TwoRooms(RoomRole.Start, RoomRole.Exit);

        var plan = Plan(dungeon);

        Assert.That(plan.Rooms.Select(room => room.Id), Is.EqualTo(dungeon.Rooms.Select(room => room.Id)));
        Assert.That(plan.Rooms[0].Role, Is.EqualTo(RoomRole.Start));
        Assert.That(plan.Rooms[0].Center, Is.EqualTo(dungeon.Rooms[0].Bounds.Center));
        Assert.That(plan.Rooms[1].Bounds, Is.EqualTo(dungeon.Rooms[1].Bounds));
    }

    [Test]
    public void Create_ResolvesStartAndExit()
    {
        var plan = Plan(TwoRooms(RoomRole.Start, RoomRole.Exit));

        Assert.That(plan.Start, Is.Not.Null);
        Assert.That(plan.Start!.Id, Is.EqualTo(new RoomId(0)));
        Assert.That(plan.Exit, Is.Not.Null);
        Assert.That(plan.Exit!.Id, Is.EqualTo(new RoomId(1)));
    }

    [Test]
    public void Create_LeavesStartAndExitNullWhenRolesAreMissing()
    {
        var plan = Plan(TwoRooms(RoomRole.Normal, RoomRole.Normal));

        Assert.That(plan.Start, Is.Null);
        Assert.That(plan.Exit, Is.Null);
    }

    [Test]
    public void Create_IsDeterministic()
    {
        var dungeon = TwoRooms(RoomRole.Start, RoomRole.Exit);

        var first = Plan(dungeon);
        var second = Plan(dungeon);

        Assert.That(second.Tiles, Is.EqualTo(first.Tiles));
        Assert.That(second.Rooms, Is.EqualTo(first.Rooms));
    }

    [Test]
    public void Create_RejectsAGridThatDoesNotCoverTheDungeon()
    {
        var dungeon = TwoRooms(RoomRole.Start, RoomRole.Exit);
        var wrongGrid = new TileGrid(new GridRect(0, 0, 8, 8));

        var exception = TestAssert.Throws<ArgumentException>(() => DungeonRenderPlan.Create(dungeon, wrongGrid));

        Assert.That(exception.Message, Does.Contain("rasterize"));
    }

    [Test]
    public void Create_RejectsNullArguments()
    {
        var dungeon = TwoRooms(RoomRole.Start, RoomRole.Exit);
        var grid = new CorridorRasterizer().Rasterize(dungeon, new RasterizationSettings());

        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentNullException>(() => DungeonRenderPlan.Create(null!, grid));
            TestAssert.Throws<ArgumentNullException>(() => DungeonRenderPlan.Create(dungeon, null!));
        });
    }
}
