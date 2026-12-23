using System;
using System.Collections.Generic;

namespace DungeonForge.Generation.Pipeline
{
    /// <summary>
    /// Builds a pipeline by appending stages, tracking the type each stage produces.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Composition is plain code (ADR-0008): replacing a stage means passing a different implementation, reordering means
    /// changing the order of <c>Then</c> calls, and extending means inserting a stage whose types line up. There is no
    /// discovery, no registration, and no configuration switch.
    /// </para>
    /// <para>
    /// Example:
    /// <code>
    /// GenerationPipeline pipeline = GenerationPipeline
    ///     .Create(settings)
    ///     .Then(placementStage)     // GenerationSettings -> IReadOnlyList&lt;Room&gt;
    ///     .Then(connectivityStage)  // IReadOnlyList&lt;Room&gt; -> LogicalDungeon
    ///     .Then(resultStage)        // LogicalDungeon -> GenerationResult
    ///     .Build();
    /// </code>
    /// </para>
    /// </remarks>
    /// <typeparam name="TState">Type produced by the stage appended most recently.</typeparam>
    public sealed class GenerationPipelineBuilder<TState>
    {
        private readonly GenerationSettings _settings;
        private readonly GeneratorVersion _version;
        private readonly List<PipelineStep> _steps;

        internal GenerationPipelineBuilder(GenerationSettings settings, GeneratorVersion version, List<PipelineStep> steps)
        {
            _settings = settings;
            _version = version;
            _steps = steps;
        }

        /// <summary>
        /// Gets the configuration of the run.
        /// </summary>
        public GenerationSettings Settings => _settings;

        /// <summary>
        /// Appends a stage.
        /// </summary>
        /// <typeparam name="TNext">Type the stage produces.</typeparam>
        /// <param name="stage">Stage to append.</param>
        /// <returns>A builder whose next stage consumes <typeparamref name="TNext"/>.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="stage"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Thrown when the stage has an empty identifier.</exception>
        public GenerationPipelineBuilder<TNext> Then<TNext>(IPipelineStage<TState, TNext> stage)
        {
            if (stage is null)
            {
                throw new ArgumentNullException(nameof(stage));
            }

            if (string.IsNullOrEmpty(stage.Id))
            {
                throw new ArgumentException("A stage must have a non-empty identifier.", nameof(stage));
            }

            string id = stage.Id;
            return Then<TNext>(id, (input, context) => stage.Execute(input, context));
        }

        /// <summary>
        /// Appends a stage defined inline.
        /// </summary>
        /// <typeparam name="TNext">Type the stage produces.</typeparam>
        /// <param name="id">Stable identifier; it seeds the stage's random stream.</param>
        /// <param name="step">Work to perform.</param>
        /// <returns>A builder whose next stage consumes <typeparamref name="TNext"/>.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="id"/> or <paramref name="step"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="id"/> is empty.</exception>
        public GenerationPipelineBuilder<TNext> Then<TNext>(string id, Func<TState, StageContext, TNext> step)
        {
            if (id is null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            if (id.Length == 0)
            {
                throw new ArgumentException("A stage must have a non-empty identifier.", nameof(id));
            }

            if (step is null)
            {
                throw new ArgumentNullException(nameof(step));
            }

            var steps = new List<PipelineStep>(_steps.Count + 1);
            steps.AddRange(_steps);
            steps.Add(new PipelineStep(id, typeof(TNext), (input, context) =>
            {
                TNext output = step((TState)input, context);
                return output is null
                    ? throw new InvalidOperationException(FormattableString.Invariant($"Stage '{id}' returned null."))
                    : (object)output;
            }));

            return new GenerationPipelineBuilder<TNext>(_settings, _version, steps);
        }

        /// <summary>
        /// Freezes the composition into a runnable pipeline.
        /// </summary>
        /// <returns>The pipeline.</returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when no stage was added, when two stages share an identifier, or when the last stage does not produce a
        /// <see cref="GenerationResult"/>.
        /// </exception>
        public GenerationPipeline Build()
        {
            if (_steps.Count == 0)
            {
                throw new InvalidOperationException("A pipeline must contain at least one stage.");
            }

            var identifiers = new HashSet<string>(StringComparer.Ordinal);
            foreach (var step in _steps)
            {
                if (!identifiers.Add(step.Id))
                {
                    throw new InvalidOperationException(
                        FormattableString.Invariant(
                            $"Two stages use the identifier '{step.Id}'. Identifiers seed each stage's random stream, so duplicates would make two stages share one stream (AUD-016)."));
                }
            }

            if (_steps[_steps.Count - 1].OutputType != typeof(GenerationResult))
            {
                throw new InvalidOperationException(
                    FormattableString.Invariant(
                        $"The last stage must produce {nameof(GenerationResult)} so the run yields a result, but '{_steps[_steps.Count - 1].Id}' produces {_steps[_steps.Count - 1].OutputType.Name}."));
            }

            return new GenerationPipeline(_settings, _version, _steps);
        }
    }
}
