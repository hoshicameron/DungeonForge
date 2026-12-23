using System;
using System.Text;
using DungeonForge.Core.Geometry;

namespace DungeonForge.Generation.Rasterization
{
    /// <summary>
    /// A tile-indexed view of a dungeon, derived from the logical model.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The grid is an artifact, not the authority (<c>DUNGEONFORGE_SPEC.md</c> §4.2). It is built from a
    /// <see cref="Core.LogicalDungeon"/> and never mutated by generation; a caller that needs a different raster
    /// re-rasterizes rather than editing tiles.
    /// </para>
    /// <para>
    /// Coordinates are dungeon coordinates: <see cref="Bounds"/> matches the logical dungeon's bounds, so a tile at
    /// <c>(x, y)</c> is the same cell a room footprint refers to. Nothing is offset, which keeps the mental model simple
    /// and makes cross-referencing rooms and tiles trivial.
    /// </para>
    /// </remarks>
    public sealed class TileGrid
    {
        private readonly TileKind[] _tiles;

        /// <summary>
        /// Initializes a new instance of the <see cref="TileGrid"/> class, filled with <see cref="TileKind.Void"/>.
        /// </summary>
        /// <param name="bounds">Area the grid covers; <see cref="GridRect"/> guarantees a positive size.</param>
        public TileGrid(GridRect bounds)
        {
            Bounds = bounds;
            _tiles = new TileKind[bounds.Width * bounds.Height];
        }

        /// <summary>
        /// Gets the area the grid covers.
        /// </summary>
        public GridRect Bounds { get; }

        /// <summary>
        /// Gets the grid width in cells.
        /// </summary>
        public int Width => Bounds.Width;

        /// <summary>
        /// Gets the grid height in cells.
        /// </summary>
        public int Height => Bounds.Height;

        /// <summary>
        /// Gets the tile at a cell inside the grid.
        /// </summary>
        /// <param name="x">Cell column.</param>
        /// <param name="y">Cell row.</param>
        /// <returns>The tile at that cell.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the cell is outside the grid.</exception>
        public TileKind this[int x, int y]
        {
            get
            {
                if (!Contains(x, y))
                {
                    throw new ArgumentOutOfRangeException(nameof(x), FormattableString.Invariant($"Cell ({x}, {y}) is outside {Bounds}."));
                }

                return _tiles[Index(x, y)];
            }
        }

        /// <summary>
        /// Determines whether a cell lies inside the grid.
        /// </summary>
        /// <param name="x">Cell column.</param>
        /// <param name="y">Cell row.</param>
        /// <returns><see langword="true"/> when the cell is inside the grid.</returns>
        public bool Contains(int x, int y) =>
            x >= Bounds.X && y >= Bounds.Y && x < Bounds.Right && y < Bounds.Bottom;

        /// <summary>
        /// Reads a cell, treating anything outside the grid as <see cref="TileKind.Void"/>.
        /// </summary>
        /// <param name="x">Cell column.</param>
        /// <param name="y">Cell row.</param>
        /// <returns>The tile, or <see cref="TileKind.Void"/> outside the grid.</returns>
        public TileKind Get(int x, int y) => Contains(x, y) ? _tiles[Index(x, y)] : TileKind.Void;

        /// <summary>
        /// Determines whether a cell can be walked on.
        /// </summary>
        /// <param name="x">Cell column.</param>
        /// <param name="y">Cell row.</param>
        /// <returns><see langword="true"/> for floor and doors.</returns>
        public bool IsWalkable(int x, int y)
        {
            var tile = Get(x, y);
            return tile == TileKind.Floor || tile == TileKind.Door;
        }

        /// <summary>
        /// Counts the cells holding a tile kind.
        /// </summary>
        /// <param name="kind">Tile kind to count.</param>
        /// <returns>Number of matching cells.</returns>
        public int CountOf(TileKind kind)
        {
            var count = 0;
            foreach (var tile in _tiles)
            {
                if (tile == kind)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// Writes a cell. Intended for rasterizers; the grid is not meant to be edited after rasterization.
        /// </summary>
        /// <param name="x">Cell column.</param>
        /// <param name="y">Cell row.</param>
        /// <param name="kind">Tile to write.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the cell is outside the grid.</exception>
        public void Set(int x, int y, TileKind kind)
        {
            if (!Contains(x, y))
            {
                throw new ArgumentOutOfRangeException(nameof(x), FormattableString.Invariant($"Cell ({x}, {y}) is outside {Bounds}."));
            }

            _tiles[Index(x, y)] = kind;
        }

        /// <summary>
        /// Renders the grid as text, one character per cell: <c>#</c> wall, <c>.</c> floor, <c>+</c> door, space for void.
        /// </summary>
        /// <returns>One line per row, top row first.</returns>
        /// <remarks>
        /// Used by tests, samples, and debugging. It is not a rendering format and makes no promise about layout.
        /// </remarks>
        public string ToAscii()
        {
            var builder = new StringBuilder((Width + 1) * Height);
            for (var y = Bounds.Y; y < Bounds.Bottom; y++)
            {
                for (var x = Bounds.X; x < Bounds.Right; x++)
                {
                    builder.Append(Symbol(this[x, y]));
                }

                builder.Append('\n');
            }

            return builder.ToString();
        }

        private static char Symbol(TileKind kind) => kind switch
        {
            TileKind.Floor => '.',
            TileKind.Wall => '#',
            TileKind.Door => '+',
            _ => ' ',
        };

        private int Index(int x, int y) => ((y - Bounds.Y) * Width) + (x - Bounds.X);
    }
}
