using System;
using System.Text;

namespace DungeonForge.Core.Randomness
{
    /// <summary>
    /// Derives independent, reproducible seeds from a master seed and a stage identifier.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Each pipeline stage receives <c>Derive(masterSeed, stageId)</c>, so a stage's stream does not depend on execution
    /// order or on which other stages ran (ADR-0007, ADR-0008).
    /// </para>
    /// <para>
    /// The derivation is FNV-1a over the UTF-8 bytes of the identifier, seeded with the master seed, followed by a
    /// splitmix64 finalizer. It deliberately avoids <see cref="string.GetHashCode()"/>, which is randomized per process
    /// on modern .NET and would break reproducibility across processes.
    /// </para>
    /// </remarks>
    public static class SeedDerivation
    {
        private const ulong OffsetBasis = 14695981039346656037UL;
        private const ulong FnvPrime = 1099511628211UL;
        private const ulong FinalizerIncrement = 0x9E3779B97F4A7C15UL;
        private const ulong FinalizerMultiplier1 = 0xBF58476D1CE4E5B9UL;
        private const ulong FinalizerMultiplier2 = 0x94D049BB133111EBUL;

        /// <summary>
        /// Derives the seed for a stage stream.
        /// </summary>
        /// <param name="masterSeed">Seed supplied through configuration.</param>
        /// <param name="stageId">Stable identifier of the stage.</param>
        /// <returns>A seed that depends only on the two inputs.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="stageId"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="stageId"/> is empty.</exception>
        public static ulong Derive(ulong masterSeed, string stageId)
        {
            if (stageId is null)
            {
                throw new ArgumentNullException(nameof(stageId));
            }

            if (stageId.Length == 0)
            {
                throw new ArgumentException("Stage identifier must not be empty.", nameof(stageId));
            }

            ulong hash = OffsetBasis ^ masterSeed;
            byte[] bytes = Encoding.UTF8.GetBytes(stageId);

            unchecked
            {
                foreach (byte value in bytes)
                {
                    hash ^= value;
                    hash *= FnvPrime;
                }

                hash += FinalizerIncrement;
                hash = (hash ^ (hash >> 30)) * FinalizerMultiplier1;
                hash = (hash ^ (hash >> 27)) * FinalizerMultiplier2;
                return hash ^ (hash >> 31);
            }
        }
    }
}
