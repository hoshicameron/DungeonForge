using System;
using DungeonForge.Core;
using DungeonForge.Generation.Pipeline;

namespace DungeonForge.Generation.Stages
{
    /// <summary>
    /// Builds the final <see cref="GenerationResult"/> from the dungeon and everything the run reported.
    /// </summary>
    /// <remarks>
    /// The stage snapshots the diagnostic bag, so the result cannot change after it is returned. Success is not decided
    /// here: <see cref="GenerationResult.Succeeded"/> is derived from the dungeon and the diagnostics (ADR-0013).
    /// </remarks>
    public sealed class GenerationResultStage : IPipelineStage<LogicalDungeon, GenerationResult>
    {
        /// <inheritdoc />
        public string Id => "result";

        /// <inheritdoc />
        public GenerationResult Execute(LogicalDungeon input, StageContext context)
        {
            if (context is null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            return new GenerationResult(context.Version, context.Settings, input, context.Diagnostics.Items);
        }
    }
}
