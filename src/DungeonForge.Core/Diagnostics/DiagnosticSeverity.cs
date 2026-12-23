namespace DungeonForge.Core.Diagnostics
{
    /// <summary>
    /// How severe a diagnostic is.
    /// </summary>
    public enum DiagnosticSeverity
    {
        /// <summary>
        /// Informational; the dungeon is usable and the message is advisory.
        /// </summary>
        Info,

        /// <summary>
        /// The dungeon is usable but a quality expectation was not met.
        /// </summary>
        Warning,

        /// <summary>
        /// The dungeon violates a requirement and must not be reported as a successful generation.
        /// </summary>
        Error,
    }
}
