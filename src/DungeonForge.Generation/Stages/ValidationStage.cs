using System;
using System.Collections.Generic;
using DungeonForge.Core;
using DungeonForge.Generation.Pipeline;
using DungeonForge.Generation.Validation;

namespace DungeonForge.Generation.Stages
{
    /// <summary>
    /// Runs the configured validators over the finished dungeon and passes it through unchanged.
    /// </summary>
    /// <remarks>
    /// The stage exists so validation cannot be forgotten: a generator that runs this pipeline always validates, and a
    /// result is only reported as a success when no validator reported an error (ADR-0013). The stage never repairs,
    /// never retries, and never throws for a bad dungeon — repair is a constraint's job, and constraints run outside the
    /// pipeline (ADR-0018).
    /// </remarks>
    public sealed class ValidationStage : IPipelineStage<LogicalDungeon, LogicalDungeon>
    {
        private readonly IReadOnlyList<IDungeonValidator> _validators;

        /// <summary>
        /// Initializes a new instance of the <see cref="ValidationStage"/> class.
        /// </summary>
        /// <param name="validators">Validators to run, in order.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="validators"/> is <see langword="null"/>.</exception>
        public ValidationStage(IReadOnlyList<IDungeonValidator> validators)
        {
            _validators = validators ?? throw new ArgumentNullException(nameof(validators));
        }

        /// <inheritdoc />
        public string Id => "validation";

        /// <summary>
        /// Gets the validators this stage runs.
        /// </summary>
        public IReadOnlyList<IDungeonValidator> Validators => _validators;

        /// <inheritdoc />
        public LogicalDungeon Execute(LogicalDungeon input, StageContext context)
        {
            if (input is null)
            {
                throw new ArgumentNullException(nameof(input));
            }

            if (context is null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            foreach (var validator in _validators)
            {
                validator.Validate(input, context.Settings, context.Diagnostics);
            }

            return input;
        }
    }
}
