namespace DungeonForge.Generation.Pipeline
{
    /// <summary>
    /// One unit of pipeline work with an explicit input and output type.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Stages are stateless with respect to generation: everything they may read or write is passed in, either as the
    /// typed input or through the <see cref="StageContext"/>. That keeps them replaceable and independently testable
    /// (ADR-0008).
    /// </para>
    /// <para>
    /// The interface is deliberately thin. Algorithms with fundamentally different responsibilities keep their own
    /// contracts; this interface only describes how a stage plugs into a pipeline (<c>DUNGEONFORGE_SPEC.md</c> §6.4).
    /// </para>
    /// </remarks>
    /// <typeparam name="TInput">Type produced by the previous stage.</typeparam>
    /// <typeparam name="TOutput">Type consumed by the next stage.</typeparam>
    public interface IPipelineStage<in TInput, out TOutput>
    {
        /// <summary>
        /// Gets the stable identifier of the stage.
        /// </summary>
        /// <remarks>
        /// The identifier seeds the stage's random stream, so renaming a stage changes generated output. Treat it as
        /// part of the generator version.
        /// </remarks>
        string Id { get; }

        /// <summary>
        /// Runs the stage.
        /// </summary>
        /// <param name="input">Output of the previous stage.</param>
        /// <param name="context">Run-scoped settings, random stream, and diagnostics.</param>
        /// <returns>The stage output.</returns>
        TOutput Execute(TInput input, StageContext context);
    }
}
