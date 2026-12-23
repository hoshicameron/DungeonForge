using System;
using DungeonForge.Core;
using DungeonForge.Generation;

namespace DungeonForge.Serialization
{
    /// <summary>
    /// A generated dungeon together with the configuration and versions that produced it.
    /// </summary>
    /// <remarks>
    /// Keeping the settings next to the dungeon is what makes a saved dungeon reproducible: the seed and the configuration
    /// are the recipe, the dungeon is the result, and a file that stores only the result cannot be regenerated or
    /// compared against a fresh run.
    /// </remarks>
    public sealed record DungeonDocument
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DungeonDocument"/> class.
        /// </summary>
        /// <param name="generatorVersion">Version of the generator that produced the dungeon.</param>
        /// <param name="settings">Configuration used to produce the dungeon.</param>
        /// <param name="dungeon">The generated dungeon.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
        public DungeonDocument(GeneratorVersion generatorVersion, GenerationSettings settings, LogicalDungeon dungeon)
        {
            GeneratorVersion = generatorVersion;
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Dungeon = dungeon ?? throw new ArgumentNullException(nameof(dungeon));
        }

        /// <summary>
        /// Gets the version of the generator that produced the dungeon.
        /// </summary>
        public GeneratorVersion GeneratorVersion { get; }

        /// <summary>
        /// Gets the configuration used to produce the dungeon.
        /// </summary>
        public GenerationSettings Settings { get; }

        /// <summary>
        /// Gets the generated dungeon.
        /// </summary>
        public LogicalDungeon Dungeon { get; }
    }
}
