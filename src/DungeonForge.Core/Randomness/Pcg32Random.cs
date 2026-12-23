using System;

namespace DungeonForge.Core.Randomness
{
    /// <summary>
    /// A PCG32 (XSH-RR) pseudo-random number generator.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The algorithm is fixed and part of the compatibility surface: the same seed produces the same sequence on every
    /// supported runtime and in every process (ADR-0007). Changing the algorithm, the multiplier, or the increment
    /// changes generated dungeons and therefore requires a generator version bump.
    /// </para>
    /// <para>
    /// This generator is not cryptographically secure. It exists to make procedural generation reproducible.
    /// </para>
    /// </remarks>
    public sealed class Pcg32Random : IRandomSource
    {
        private const ulong Multiplier = 6364136223846793005UL;
        private const ulong Increment = 1442695040888963407UL;

        private ulong _state;

        /// <summary>
        /// Initializes a new instance of the <see cref="Pcg32Random"/> class.
        /// </summary>
        /// <param name="seed">Seed for the stream.</param>
        public Pcg32Random(ulong seed)
        {
            _state = 0UL;
            Advance();
            unchecked
            {
                _state += seed;
            }

            Advance();
        }

        /// <inheritdoc />
        public uint NextUInt32()
        {
            ulong previous = _state;
            Advance();

            unchecked
            {
                uint xorshifted = (uint)(((previous >> 18) ^ previous) >> 27);
                int rotation = (int)(previous >> 59);
                return (xorshifted >> rotation) | (xorshifted << ((-rotation) & 31));
            }
        }

        /// <inheritdoc />
        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxExclusive),
                    maxExclusive,
                    "The exclusive upper bound must be greater than the inclusive lower bound.");
            }

            ulong span = (ulong)((long)maxExclusive - minInclusive);

            // Values below this threshold would make the modulo result non-uniform, so they are discarded.
            uint threshold = (uint)((0x100000000UL - span) % span);

            uint sample;
            do
            {
                sample = NextUInt32();
            }
            while (sample < threshold);

            return (int)(minInclusive + (long)(sample % span));
        }

        /// <inheritdoc />
        public double NextDouble() => NextUInt32() * (1.0 / 4294967296.0);

        /// <inheritdoc />
        public bool NextBool() => (NextUInt32() & 1U) == 0U;

        private void Advance()
        {
            unchecked
            {
                _state = (_state * Multiplier) + Increment;
            }
        }
    }
}
