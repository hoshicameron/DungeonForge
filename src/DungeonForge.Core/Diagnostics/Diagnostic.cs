using System;

namespace DungeonForge.Core.Diagnostics
{
    /// <summary>
    /// A structured record of a problem found while generating or validating a dungeon.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Diagnostics are data, not exceptions: the pipeline accumulates them and reports them on the result
    /// (<c>DUNGEONFORGE_SPEC.md</c> §8.3). A message alone is insufficient — callers need a stable identifier to branch
    /// on, a severity to decide whether to proceed, and a subject to locate the problem.
    /// </para>
    /// <para>
    /// <see cref="Id"/> is a stable, dotted code such as <c>validation.room-outside-bounds</c>. Changing the meaning of a
    /// code is a breaking change for callers that switch on it.
    /// </para>
    /// </remarks>
    public sealed record Diagnostic
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Diagnostic"/> class.
        /// </summary>
        /// <param name="id">Stable machine-readable code.</param>
        /// <param name="severity">Severity of the problem.</param>
        /// <param name="subject">What the problem concerns, such as <c>room:3</c> or <c>dungeon</c>.</param>
        /// <param name="message">Human-readable description.</param>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="id"/>, <paramref name="subject"/>, or <paramref name="message"/> is empty.
        /// </exception>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="id"/>, <paramref name="subject"/>, or <paramref name="message"/> is
        /// <see langword="null"/>.
        /// </exception>
        public Diagnostic(string id, DiagnosticSeverity severity, string subject, string message)
        {
            Id = RequireText(id, nameof(id));
            Severity = severity;
            Subject = RequireText(subject, nameof(subject));
            Message = RequireText(message, nameof(message));
        }

        /// <summary>
        /// Gets the stable machine-readable code.
        /// </summary>
        public string Id { get; }

        /// <summary>
        /// Gets the severity.
        /// </summary>
        public DiagnosticSeverity Severity { get; }

        /// <summary>
        /// Gets what the diagnostic concerns.
        /// </summary>
        public string Subject { get; }

        /// <summary>
        /// Gets the human-readable description.
        /// </summary>
        public string Message { get; }

        /// <summary>
        /// Returns a culture-independent one-line representation.
        /// </summary>
        /// <returns>The formatted diagnostic.</returns>
        public override string ToString() => FormattableString.Invariant($"{Severity} {Id} [{Subject}]: {Message}");

        private static string RequireText(string value, string parameterName)
        {
            if (value is null)
            {
                throw new ArgumentNullException(parameterName);
            }

            if (value.Length == 0)
            {
                throw new ArgumentException("Diagnostic text must not be empty.", parameterName);
            }

            return value;
        }
    }
}
