using System;

namespace DungeonForge.Core.Topology
{
    /// <summary>
    /// Identifies a connection within a single dungeon.
    /// </summary>
    /// <remarks>
    /// The identifier is a value type rather than a bare <see cref="int"/> so that connection identifiers
    /// cannot be confused with room identifiers or arbitrary indices.
    /// </remarks>
    public readonly record struct ConnectionId
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ConnectionId"/> struct.
        /// </summary>
        /// <param name="value">Non-negative identifier value.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="value"/> is negative.
        /// </exception>
        public ConnectionId(int value)
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "Connection identifiers must be non-negative.");
            }

            Value = value;
        }

        /// <summary>
        /// Gets the underlying identifier value.
        /// </summary>
        public int Value { get; }

        /// <summary>
        /// Returns a culture-independent representation of the form <c>connection:3</c>.
        /// </summary>
        /// <returns>The formatted identifier.</returns>
        public override string ToString() => FormattableString.Invariant($"connection:{Value}");
    }
}
