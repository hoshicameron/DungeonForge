using System;

namespace DungeonForge.Generation.Pipeline
{
    /// <summary>
    /// A single entry in a pipeline: an identifier, the type it produces, and the invocation to run it.
    /// </summary>
    /// <remarks>
    /// The pipeline erases stage types into <see cref="object"/> because a composed sequence is heterogeneous. The
    /// builder restores type safety at composition time, so the cast inside <see cref="Invoke"/> cannot fail for a
    /// pipeline the builder produced.
    /// </remarks>
    internal sealed class PipelineStep
    {
        private readonly Func<object, StageContext, object> _invoke;

        internal PipelineStep(string id, Type outputType, Func<object, StageContext, object> invoke)
        {
            Id = id;
            OutputType = outputType;
            _invoke = invoke;
        }

        internal string Id { get; }

        internal Type OutputType { get; }

        internal object Invoke(object input, StageContext context) => _invoke(input, context);
    }
}
