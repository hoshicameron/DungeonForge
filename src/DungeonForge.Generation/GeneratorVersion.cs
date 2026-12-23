using System;

namespace DungeonForge.Generation
{
    /// <summary>
    /// Identifies the algorithm version that produced a result.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Reproducibility is promised for an identical seed, configuration, and generator version (<c>DUNGEONFORGE_SPEC.md</c>
    /// §9.2). Any change that can alter generated output — algorithm behaviour, RNG constants, stage ordering defaults —
    /// must bump <see cref="CurrentValue"/>, which lets callers detect that stored seeds may no longer reproduce their
    /// dungeon.
    /// </para>
    /// <para>
    /// The value is a free-form string so consumers can adopt their own versioning scheme when they replace stages.
    /// </para>
    /// </remarks>
    public readonly record struct GeneratorVersion
    {
        /// <summary>
        /// The version reported by the built-in pipeline.
        /// </summary>
        public const string CurrentValue = "1.0.0";

        /// <summary>
        /// Initializes a new instance of the <see cref="GeneratorVersion"/> struct.
        /// </summary>
        /// <param name="value">Non-empty version identifier.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="value"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="value"/> is empty.</exception>
        public GeneratorVersion(string value)
        {
            if (value is null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            if (value.Length == 0)
            {
                throw new ArgumentException("A generator version must not be empty.", nameof(value));
            }

            Value = value;
        }

        /// <summary>
        /// Gets the version reported by the built-in pipeline.
        /// </summary>
        public static GeneratorVersion Current => new GeneratorVersion(CurrentValue);

        /// <summary>
        /// Gets the version identifier.
        /// </summary>
        public string Value { get; }

        /// <summary>
        /// Returns the version identifier.
        /// </summary>
        /// <returns>The version identifier.</returns>
        public override string ToString() => Value;
    }
}
