using System;
using System.Collections.Generic;
using DungeonForge.Core;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Rooms;
using DungeonForge.Generation.Rasterization;

namespace DungeonForge.Generation.Presentation
{
    /// <summary>
    /// One tile to place, in dungeon coordinates.
    /// </summary>
    /// <param name="X">Cell column.</param>
    /// <param name="Y">Cell row.</param>
    /// <param name="Kind">Tile kind.</param>
    public readonly record struct TilePlacement(int X, int Y, TileKind Kind)
    {
        /// <summary>
        /// Gets the cell position.
        /// </summary>
        public GridPoint Position => new(X, Y);
    }

    /// <summary>
    /// One room a host can spawn something into.
    /// </summary>
    /// <param name="Id">Room identifier.</param>
    /// <param name="Bounds">Room footprint.</param>
    /// <param name="Role">Room role.</param>
    public sealed record RoomSpawn(RoomId Id, GridRect Bounds, RoomRole Role)
    {
        /// <summary>
        /// Gets the cell a host should place an object on, such as a player or a chest.
        /// </summary>
        public GridPoint Center => Bounds.Center;
    }

    /// <summary>
    /// An engine-agnostic description of what a host should draw and spawn for a dungeon.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This is the seam between the library and a game engine. Everything that requires judgement — which tiles exist,
    /// in what order, which room is the start — is decided here and tested without an engine. An adapter is then a loop:
    /// place each <see cref="TilePlacement"/>, spawn each <see cref="RoomSpawn"/>. That is deliberate: adapter code that
    /// cannot be compiled or tested in CI should be as thin as possible.
    /// </para>
    /// <para>
    /// The plan is immutable and ordered. Tiles are listed row by row, top row first, left to right; rooms are listed by
    /// identifier. Two plans built from the same dungeon and grid are therefore identical, which is what lets an adapter
    /// be deterministic without trying to be.
    /// </para>
    /// </remarks>
    public sealed class DungeonRenderPlan
    {
        private readonly TilePlacement[] _tiles;
        private readonly RoomSpawn[] _rooms;
        private readonly IReadOnlyList<TilePlacement> _tileView;
        private readonly IReadOnlyList<RoomSpawn> _roomView;

        private DungeonRenderPlan(
            GridRect bounds,
            TilePlacement[] tiles,
            RoomSpawn[] rooms,
            RoomSpawn? start,
            RoomSpawn? exit)
        {
            Bounds = bounds;
            _tiles = tiles;
            _rooms = rooms;
            _tileView = Array.AsReadOnly(tiles);
            _roomView = Array.AsReadOnly(rooms);
            Start = start;
            Exit = exit;
        }

        /// <summary>
        /// Gets the area the plan covers.
        /// </summary>
        public GridRect Bounds { get; }

        /// <summary>
        /// Gets every non-void tile, row by row.
        /// </summary>
        public IReadOnlyList<TilePlacement> Tiles => _tileView;

        /// <summary>
        /// Gets every room, by identifier.
        /// </summary>
        public IReadOnlyList<RoomSpawn> Rooms => _roomView;

        /// <summary>
        /// Gets the start room, when the dungeon has one.
        /// </summary>
        public RoomSpawn? Start { get; }

        /// <summary>
        /// Gets the exit room, when the dungeon has one.
        /// </summary>
        public RoomSpawn? Exit { get; }

        /// <summary>
        /// Builds a plan for a dungeon and its rasterized grid.
        /// </summary>
        /// <param name="dungeon">Logical dungeon.</param>
        /// <param name="grid">Grid rasterized from <paramref name="dungeon"/>.</param>
        /// <returns>The plan.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Thrown when the grid does not cover the dungeon bounds.</exception>
        public static DungeonRenderPlan Create(LogicalDungeon dungeon, TileGrid grid)
        {
            if (dungeon is null)
            {
                throw new ArgumentNullException(nameof(dungeon));
            }

            if (grid is null)
            {
                throw new ArgumentNullException(nameof(grid));
            }

            if (grid.Bounds != dungeon.Bounds)
            {
                throw new ArgumentException(
                    FormattableString.Invariant(
                        $"The grid covers {grid.Bounds} but the dungeon covers {dungeon.Bounds}; rasterize the dungeon to plan it."),
                    nameof(grid));
            }

            var tiles = new List<TilePlacement>();
            for (var y = grid.Bounds.Y; y < grid.Bounds.Bottom; y++)
            {
                for (var x = grid.Bounds.X; x < grid.Bounds.Right; x++)
                {
                    var kind = grid[x, y];
                    if (kind != TileKind.Void)
                    {
                        tiles.Add(new TilePlacement(x, y, kind));
                    }
                }
            }

            var rooms = new RoomSpawn[dungeon.Rooms.Count];
            RoomSpawn? start = null;
            RoomSpawn? exit = null;
            for (var index = 0; index < dungeon.Rooms.Count; index++)
            {
                var room = dungeon.Rooms[index];
                var spawn = new RoomSpawn(room.Id, room.Bounds, room.Role);
                rooms[index] = spawn;

                if (start is null && room.Role == RoomRole.Start)
                {
                    start = spawn;
                }

                if (exit is null && room.Role == RoomRole.Exit)
                {
                    exit = spawn;
                }
            }

            return new DungeonRenderPlan(dungeon.Bounds, tiles.ToArray(), rooms, start, exit);
        }
    }
}
