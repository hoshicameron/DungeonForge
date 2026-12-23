using System;

namespace DungeonForge.Generation
{
    /// <summary>
    /// An inclusive integer interval used for configuration values such as room counts and dimensions.
    /// </summary>
    /// <remarks>
    /// A single value is expressed as a range whose bounds are equal, so callers never need to special-case
    /// "fixed or random" configuration.
    /// </remarks>
    public readonly record struct IntRange
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="IntRange"/> struct.
        /// </summary>
        /// <param name="min">Inclusive lower bound.</param>
        /// <param name="max">Inclusive upper bound; must not be less than <paramref name="min"/>.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="max"/> is less than <paramref name="min"/>.
        /// </exception>
        public IntRange(int min, int max)
        {
            if (max < min)
            {
                throw new ArgumentOutOfRangeException(nameof(max), max, "The upper bound must not be less than the lower bound.");
            }

            Min = min;
            Max = max;
        }

        /// <summary>
        /// Gets the inclusive lower bound.
        /// </summary>
        public int Min { get; }

        /// <summary>
        /// Gets the inclusive upper bound.
        /// </summary>
        public int Max { get; }

        /// <summary>
        /// Gets the number of values in the interval.
        /// </summary>
        public long Length => (long)Max - Min + 1;

        /// <summary>
        /// Creates a range that admits a single value.
        /// </summary>
        /// <param name="value">The only value in the range.</param>
        /// <returns>A range whose bounds both equal <paramref name="value"/>.</returns>
        public static IntRange Exactly(int value) => new(value, value);

        /// <summary>
        /// Determines whether the interval contains a value.
        /// </summary>
        /// <param name="value">Value to test.</param>
        /// <returns><see langword="true"/> when the value lies inside the inclusive bounds.</returns>
        public bool Contains(int value) => value >= Min && value <= Max;

        /// <summary>
        /// Returns a culture-independent representation of the form <c>[min, max]</c>.
        /// </summary>
        /// <returns>The formatted interval.</returns>
        public override string ToString() => FormattableString.Invariant($"[{Min}, {Max}]");
    }
}
