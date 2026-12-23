using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using DungeonForge.Core.Diagnostics;
using DungeonForge.Core.Randomness;

namespace DungeonForge.Generation.Pipeline
{
    /// <summary>
    /// An ordered composition of stages that turns configuration into a <see cref="GenerationResult"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The pipeline threads a typed value through its stages. It knows nothing about what the stages do, only their
    /// identifiers and their input/output types, so replacing or reordering stages is an ordinary code change at the
    /// composition site (ADR-0008).
    /// </para>
    /// <para>
    /// Each stage gets a random stream derived from the master seed and the stage identifier. Two runs of the same
    /// pipeline therefore produce identical results, and a stage's stream is unaffected by unrelated composition changes.
    /// </para>
    /// </remarks>
    public sealed class GenerationPipeline
    {
        private readonly IReadOnlyList<PipelineStep> _steps;

        internal GenerationPipeline(GenerationSettings settings, GeneratorVersion version, IReadOnlyList<PipelineStep> steps)
        {
            Settings = settings;
            Version = version;
            _steps = steps;

            var ids = new List<string>(steps.Count);
            foreach (PipelineStep step in steps)
            {
                ids.Add(step.Id);
            }

            StageIds = new ReadOnlyCollection<string>(ids);
        }

        /// <summary>
        /// Gets the configuration the pipeline runs with.
        /// </summary>
        public GenerationSettings Settings { get; }

        /// <summary>
        /// Gets the generator version reported on results.
        /// </summary>
        public GeneratorVersion Version { get; }

        /// <summary>
        /// Gets the identifiers of the composed stages, in execution order.
        /// </summary>
        public IReadOnlyList<string> StageIds { get; }

        /// <summary>
        /// Creates a pipeline builder for the supplied settings.
        /// </summary>
        /// <param name="settings">Configuration of the run.</param>
        /// <param name="version">Generator version; defaults to <see cref="GeneratorVersion.Current"/>.</param>
        /// <returns>A builder whose next stage consumes the settings.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="settings"/> is <see langword="null"/>.</exception>
        public static GenerationPipelineBuilder<GenerationSettings> Create(
            GenerationSettings settings,
            GeneratorVersion? version = null)
        {
            if (settings is null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            return new GenerationPipelineBuilder<GenerationSettings>(settings, version ?? GeneratorVersion.Current, new List<PipelineStep>());
        }

        /// <summary>
        /// Runs every stage in order.
        /// </summary>
        /// <returns>The generation result produced by the final stage.</returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when a stage returns <see langword="null"/> or when the final stage does not produce a
        /// <see cref="GenerationResult"/>.
        /// </exception>
        public GenerationResult Execute()
        {
            var diagnostics = new DiagnosticBag();
            object state = Settings;

            foreach (PipelineStep step in _steps)
            {
                IRandomSource random = new Pcg32Random(SeedDerivation.Derive(Settings.Seed, step.Id));
                var context = new StageContext(step.Id, Settings, Version, random, diagnostics);
                state = step.Invoke(state, context);
            }

            if (state is GenerationResult result)
            {
                return result;
            }

            throw new InvalidOperationException(
                FormattableString.Invariant(
                    $"The pipeline must end with a stage producing {nameof(GenerationResult)}, but it produced {state.GetType().Name}."));
        }
    }
}
