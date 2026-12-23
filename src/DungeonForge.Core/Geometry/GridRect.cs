using System;

namespace DungeonForge.Core.Geometry
{
    /// <summary>
    /// An axis-aligned integer rectangle using half-open bounds: <see cref="X"/> and <see cref="Y"/> are
    /// inclusive, <see cref="Right"/> and <see cref="Bottom"/> are exclusive.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Half-open bounds are used because they make adjacency unambiguous: two rooms that share an edge do
    /// not overlap, and tile counts equal <see cref="Area"/> exactly.
    /// </para>
    /// <para>
    /// A constructed instance always has a positive width and height. <c>default(GridRect)</c> is the one
    /// exception — it bypasses the constructor and represents an empty rectangle. Check
    /// <see cref="IsEmpty"/> before relying on an instance of unknown origin.
    /// </para>
    /// </remarks>
    public readonly record struct GridRect
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="GridRect"/> struct.
        /// </summary>
        /// <param name="x">Inclusive left edge.</param>
        /// <param name="y">Inclusive top edge.</param>
        /// <param name="width">Width in cells; must be positive.</param>
        /// <param name="height">Height in cells; must be positive.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="width"/> or <paramref name="height"/> is not positive.
        /// </exception>
        public GridRect(int x, int y, int width, int height)
        {
            if (width <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(width), width, "Width must be positive.");
            }

            if (height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(height), height, "Height must be positive.");
            }

            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        /// <summary>
        /// Gets the inclusive left edge.
        /// </summary>
        public int X { get; }

        /// <summary>
        /// Gets the inclusive top edge.
        /// </summary>
        public int Y { get; }

        /// <summary>
        /// Gets the width in cells.
        /// </summary>
        public int Width { get; }

        /// <summary>
        /// Gets the height in cells.
        /// </summary>
        public int Height { get; }

        /// <summary>
        /// Gets the exclusive right edge.
        /// </summary>
        public int Right => X + Width;

        /// <summary>
        /// Gets the exclusive bottom edge.
        /// </summary>
        public int Bottom => Y + Height;

        /// <summary>
        /// Gets the number of cells covered by the rectangle.
        /// </summary>
        public int Area => Width > 0 && Height > 0 ? Width * Height : 0;

        /// <summary>
        /// Gets a value indicating whether the rectangle has no extent, which only happens for
        /// <c>default(GridRect)</c>.
        /// </summary>
        public bool IsEmpty => Width <= 0 || Height <= 0;

        /// <summary>
        /// Gets the cell nearest the geometric centre. For even widths and heights the result is the cell
        /// on the lower-right side of the exact centre.
        /// </summary>
        public GridPoint Center => new(X + (Width / 2), Y + (Height / 2));

        /// <summary>
        /// Creates a rectangle from its exclusive edges.
        /// </summary>
        /// <param name="left">Inclusive left edge.</param>
        /// <param name="top">Inclusive top edge.</param>
        /// <param name="right">Exclusive right edge; must be greater than <paramref name="left"/>.</param>
        /// <param name="bottom">Exclusive bottom edge; must be greater than <paramref name="top"/>.</param>
        /// <returns>The rectangle covering the supplied edges.</returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="right"/> is not greater than <paramref name="left"/> or
        /// <paramref name="bottom"/> is not greater than <paramref name="top"/>.
        /// </exception>
        public static GridRect FromEdges(int left, int top, int right, int bottom)
        {
            if (right <= left)
            {
                throw new ArgumentOutOfRangeException(nameof(right), right, "Right edge must be greater than the left edge.");
            }

            if (bottom <= top)
            {
                throw new ArgumentOutOfRangeException(nameof(bottom), bottom, "Bottom edge must be greater than the top edge.");
            }

            return new GridRect(left, top, right - left, bottom - top);
        }

        /// <summary>
        /// Determines whether the rectangle contains the supplied cell.
        /// </summary>
        /// <param name="point">Cell to test.</param>
        /// <returns><see langword="true"/> when the cell lies inside the half-open bounds.</returns>
        public bool Contains(GridPoint point) =>
            !IsEmpty &&
            point.X >= X &&
            point.X < Right &&
            point.Y >= Y &&
            point.Y < Bottom;

        /// <summary>
        /// Determines whether the rectangle fully contains another rectangle.
        /// </summary>
        /// <param name="other">Rectangle to test.</param>
        /// <returns><see langword="true"/> when <paramref name="other"/> lies entirely inside this rectangle.</returns>
        public bool Contains(GridRect other) =>
            !IsEmpty &&
            !other.IsEmpty &&
            other.X >= X &&
            other.Right <= Right &&
            other.Y >= Y &&
            other.Bottom <= Bottom;

        /// <summary>
        /// Determines whether the rectangle shares at least one cell with another rectangle.
        /// </summary>
        /// <param name="other">Rectangle to test.</param>
        /// <returns>
        /// <see langword="true"/> when the rectangles overlap. Rectangles that only share an edge or a
        /// corner do not overlap under half-open bounds.
        /// </returns>
        public bool Intersects(GridRect other) =>
            !IsEmpty &&
            !other.IsEmpty &&
            X < other.Right &&
            other.X < Right &&
            Y < other.Bottom &&
            other.Y < Bottom;

        /// <summary>
        /// Computes the overlapping region of two rectangles.
        /// </summary>
        /// <param name="other">Rectangle to intersect with.</param>
        /// <returns>The shared region, or <see langword="null"/> when the rectangles do not overlap.</returns>
        public GridRect? Intersection(GridRect other)
        {
            if (!Intersects(other))
            {
                return null;
            }

            int left = Math.Max(X, other.X);
            int top = Math.Max(Y, other.Y);
            int right = Math.Min(Right, other.Right);
            int bottom = Math.Min(Bottom, other.Bottom);

            return GridRect.FromEdges(left, top, right, bottom);
        }

        /// <summary>
        /// Returns a culture-independent representation of the form <c>[x, y, w×h]</c>.
        /// </summary>
        /// <returns>The formatted rectangle.</returns>
        public override string ToString() => FormattableString.Invariant($"[{X}, {Y}, {Width}x{Height}]");
    }
}
