using System;

namespace DungeonForge.Core.Geometry
{
    /// <summary>
    /// An integer coordinate on the dungeon grid.
    /// </summary>
    /// <remarks>
    /// Coordinates are absolute grid positions, not room-relative offsets. Negative values are legal;
    /// the dungeon origin is defined by the owning <see cref="GridRect"/> bounds, not by this type.
    /// </remarks>
    public readonly record struct GridPoint(int X, int Y)
    {
        /// <summary>
        /// Gets the origin point <c>(0, 0)</c>.
        /// </summary>
        public static GridPoint Origin => default;

        /// <summary>
        /// Returns the point shifted by the supplied deltas.
        /// </summary>
        /// <param name="dx">Horizontal delta.</param>
        /// <param name="dy">Vertical delta.</param>
        /// <returns>The shifted point.</returns>
        public GridPoint Offset(int dx, int dy) => new(X + dx, Y + dy);

        /// <summary>
        /// Adds two points component-wise.
        /// </summary>
        /// <param name="left">Left operand.</param>
        /// <param name="right">Right operand.</param>
        /// <returns>The component-wise sum.</returns>
        public static GridPoint operator +(GridPoint left, GridPoint right) => new(left.X + right.X, left.Y + right.Y);

        /// <summary>
        /// Subtracts two points component-wise.
        /// </summary>
        /// <param name="left">Left operand.</param>
        /// <param name="right">Right operand.</param>
        /// <returns>The component-wise difference.</returns>
        public static GridPoint operator -(GridPoint left, GridPoint right) => new(left.X - right.X, left.Y - right.Y);

        /// <summary>
        /// Returns a culture-independent representation of the form <c>(x, y)</c>.
        /// </summary>
        /// <returns>The formatted point.</returns>
        public override string ToString() => FormattableString.Invariant($"({X}, {Y})");
    }
}
