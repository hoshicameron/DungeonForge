using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using DungeonForge.Core;
using DungeonForge.Core.Diagnostics;

namespace DungeonForge.Generation
{
    /// <summary>
    /// The outcome of a generation run: the dungeon, the diagnostics explaining it, and the provenance needed to
    /// reproduce it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A result carrying an error diagnostic is a failure even when it still exposes the dungeon, so callers can inspect
    /// what went wrong. <see cref="Succeeded"/> is the only correct success check
    /// (<c>DUNGEONFORGE_SPEC.md</c> §8.3).
    /// </para>
    /// <para>
    /// <see cref="Version"/>, <see cref="Settings"/>, and <see cref="GenerationResult"/> together form the reproducibility
    /// contract: the same three inputs must reproduce the same dungeon.
    /// </para>
    /// </remarks>
    public sealed record GenerationResult
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="GenerationResult"/> class.
        /// </summary>
        /// <param name="version">Generator version that produced the result.</param>
        /// <param name="settings">Configuration of the run.</param>
        /// <param name="dungeon">Produced dungeon, or <see langword="null"/> when generation failed before one existed.</param>
        /// <param name="diagnostics">Diagnostics collected during the run.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="settings"/> or <paramref name="diagnostics"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="dungeon"/> is <see langword="null"/> and no error diagnostic explains why.
        /// </exception>
        public GenerationResult(
            GeneratorVersion version,
            GenerationSettings settings,
            LogicalDungeon? dungeon,
            IReadOnlyList<Diagnostic> diagnostics)
        {
            if (settings is null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            if (diagnostics is null)
            {
                throw new ArgumentNullException(nameof(diagnostics));
            }

            var copy = new List<Diagnostic>(diagnostics);
            bool hasErrors = false;
            foreach (Diagnostic diagnostic in copy)
            {
                if (diagnostic is null)
                {
                    throw new ArgumentException("Diagnostics must not contain null entries.", nameof(diagnostics));
                }

                hasErrors |= diagnostic.Severity == DiagnosticSeverity.Error;
            }

            if (dungeon is null && !hasErrors)
            {
                throw new ArgumentException(
                    "A result without a dungeon must report at least one error diagnostic.",
                    nameof(diagnostics));
            }

            Version = version;
            Settings = settings;
            Dungeon = dungeon;
            Diagnostics = new ReadOnlyCollection<Diagnostic>(copy);
            HasErrors = hasErrors;
        }

        /// <summary>
        /// Gets the generator version that produced the result.
        /// </summary>
        public GeneratorVersion Version { get; }

        /// <summary>
        /// Gets the configuration of the run.
        /// </summary>
        public GenerationSettings Settings { get; }

        /// <summary>
        /// Gets the produced dungeon, or <see langword="null"/> when generation failed before one existed.
        /// </summary>
        /// <remarks>
        /// A failed result can still carry a dungeon: when a constraint rejected every attempt, the last rejected
        /// dungeon is kept so the caller can inspect it (ADR-0013). Check <see cref="Succeeded"/> before treating this
        /// as a valid level - a rejected dungeon never passed validation (AUD-012).
        /// </remarks>
        public LogicalDungeon? Dungeon { get; }

        /// <summary>
        /// Gets the diagnostics collected during the run, in the order they were reported.
        /// </summary>
        public IReadOnlyList<Diagnostic> Diagnostics { get; }

        /// <summary>
        /// Gets a value indicating whether at least one error diagnostic was reported.
        /// </summary>
        public bool HasErrors { get; }

        /// <summary>
        /// Gets a value indicating whether the run produced a dungeon without errors.
        /// </summary>
        public bool Succeeded => Dungeon is not null && !HasErrors;

        /// <summary>
        /// Returns a culture-independent summary of the result.
        /// </summary>
        /// <returns>The formatted summary.</returns>
        public override string ToString() => FormattableString.Invariant(
            $"generation v{Version} seed={Settings.Seed} succeeded={Succeeded} diagnostics={Diagnostics.Count}");
    }
}
