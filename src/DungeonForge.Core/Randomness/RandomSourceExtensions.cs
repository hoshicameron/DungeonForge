using System;

namespace DungeonForge.Core.Randomness
{
    /// <summary>
    /// Convenience sampling helpers built on <see cref="IRandomSource"/>.
    /// </summary>
    public static class RandomSourceExtensions
    {
        /// <summary>
        /// Returns a value uniformly distributed in the inclusive interval
        /// [<paramref name="minInclusive"/>, <paramref name="maxInclusive"/>].
        /// </summary>
        /// <param name="random">Source to sample from.</param>
        /// <param name="minInclusive">Smallest value that may be returned.</param>
        /// <param name="maxInclusive">Largest value that may be returned.</param>
        /// <returns>A pseudo-random value inside the interval.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="random"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="maxInclusive"/> is less than <paramref name="minInclusive"/>.
        /// </exception>
        public static int NextIntInclusive(this IRandomSource random, int minInclusive, int maxInclusive)
        {
            if (random is null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            if (maxInclusive < minInclusive)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxInclusive),
                    maxInclusive,
                    "The inclusive upper bound must not be less than the inclusive lower bound.");
            }

            if (maxInclusive == int.MaxValue)
            {
                return minInclusive == int.MaxValue ? minInclusive : random.NextInt(minInclusive, int.MaxValue);
            }

            return random.NextInt(minInclusive, maxInclusive + 1);
        }
    }
}
