using System;
using DungeonForge.Core.Diagnostics;
using DungeonForge.Core.Randomness;

namespace DungeonForge.Generation.Pipeline
{
    /// <summary>
    /// The run-scoped services a stage may use: configuration, its own random stream, and the shared diagnostic sink.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A context is created per stage by the pipeline. <see cref="Random"/> is seeded from the master seed and the stage
    /// identifier, so a stage's random stream does not change when other stages are added, removed, or reordered
    /// (ADR-0007).
    /// </para>
    /// <para>
    /// Stages must not cache a context beyond their own execution: the diagnostics bag is shared, the random stream is
    /// not.
    /// </para>
    /// </remarks>
    public sealed class StageContext
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="StageContext"/> class.
        /// </summary>
        /// <param name="stageId">Identifier of the stage this context belongs to.</param>
        /// <param name="settings">Configuration of the run.</param>
        /// <param name="version">Generator version of the run.</param>
        /// <param name="random">Random stream derived for this stage.</param>
        /// <param name="diagnostics">Sink shared by every stage in the run.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
        public StageContext(
            string stageId,
            GenerationSettings settings,
            GeneratorVersion version,
            IRandomSource random,
            DiagnosticBag diagnostics)
        {
            if (stageId is null)
            {
                throw new ArgumentNullException(nameof(stageId));
            }

            StageId = stageId;
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Version = version;
            Random = random ?? throw new ArgumentNullException(nameof(random));
            Diagnostics = diagnostics ?? throw new ArgumentNullException(nameof(diagnostics));
        }

        /// <summary>
        /// Gets the identifier of the stage this context belongs to.
        /// </summary>
        public string StageId { get; }

        /// <summary>
        /// Gets the configuration of the run.
        /// </summary>
        public GenerationSettings Settings { get; }

        /// <summary>
        /// Gets the generator version of the run.
        /// </summary>
        public GeneratorVersion Version { get; }

        /// <summary>
        /// Gets the random stream derived for this stage.
        /// </summary>
        public IRandomSource Random { get; }

        /// <summary>
        /// Gets the sink shared by every stage in the run.
        /// </summary>
        public DiagnosticBag Diagnostics { get; }
    }
}
