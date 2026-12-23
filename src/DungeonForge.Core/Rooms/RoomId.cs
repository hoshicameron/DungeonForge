using System;

namespace DungeonForge.Core.Rooms
{
    /// <summary>
    /// Identifies a room within a single dungeon.
    /// </summary>
    /// <remarks>
    /// The identifier is a value type rather than a bare <see cref="int"/> so that room identifiers cannot be
    /// confused with connection identifiers or arbitrary indices. Identifiers are only unique within the
    /// dungeon that issued them.
    /// </remarks>
    public readonly record struct RoomId
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="RoomId"/> struct.
        /// </summary>
        /// <param name="value">Non-negative identifier value.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="value"/> is negative.
        /// </exception>
        public RoomId(int value)
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "Room identifiers must be non-negative.");
            }

            Value = value;
        }

        /// <summary>
        /// Gets the underlying identifier value.
        /// </summary>
        public int Value { get; }

        /// <summary>
        /// Returns a culture-independent representation of the form <c>room:3</c>.
        /// </summary>
        /// <returns>The formatted identifier.</returns>
        public override string ToString() => FormattableString.Invariant($"room:{Value}");
    }
}
