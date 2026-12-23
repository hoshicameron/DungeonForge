namespace DungeonForge.Core.Randomness
{
    /// <summary>
    /// A deterministic source of pseudo-random numbers.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Every generation stage receives its own instance (ADR-0007). Implementations must be fully deterministic for a
    /// given seed and must not consult ambient state, so identical seeds reproduce identical output.
    /// </para>
    /// <para>
    /// The abstraction exists so generation code never touches <c>System.Random</c>, <c>UnityEngine.Random</c>, or any
    /// global random state.
    /// </para>
    /// </remarks>
    public interface IRandomSource
    {
        /// <summary>
        /// Returns the next 32-bit value with uniform probability over the full range.
        /// </summary>
        /// <returns>A pseudo-random 32-bit value.</returns>
        uint NextUInt32();

        /// <summary>
        /// Returns a value uniformly distributed in the half-open interval
        /// [<paramref name="minInclusive"/>, <paramref name="maxExclusive"/>).
        /// </summary>
        /// <param name="minInclusive">Smallest value that may be returned.</param>
        /// <param name="maxExclusive">Exclusive upper bound; must be greater than <paramref name="minInclusive"/>.</param>
        /// <returns>A pseudo-random value inside the interval.</returns>
        /// <exception cref="System.ArgumentOutOfRangeException">
        /// Thrown when <paramref name="maxExclusive"/> is not greater than <paramref name="minInclusive"/>.
        /// </exception>
        int NextInt(int minInclusive, int maxExclusive);

        /// <summary>
        /// Returns a value uniformly distributed in the interval [0, 1).
        /// </summary>
        /// <returns>A pseudo-random double.</returns>
        double NextDouble();

        /// <summary>
        /// Returns a value that is true with probability one half.
        /// </summary>
        /// <returns>A pseudo-random boolean.</returns>
        bool NextBool();
    }
}
