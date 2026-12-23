using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace DungeonForge.Core.Diagnostics
{
    /// <summary>
    /// Collects diagnostics in the order they were reported.
    /// </summary>
    /// <remarks>
    /// The bag is the pipeline's mutable accumulator; it is created per generation run and never shared globally.
    /// Enumeration order is insertion order, which keeps reports reproducible for a given seed.
    /// </remarks>
    public sealed class DiagnosticBag : IReadOnlyCollection<Diagnostic>
    {
        private readonly List<Diagnostic> _items = new List<Diagnostic>();

        /// <summary>
        /// Gets the number of collected diagnostics.
        /// </summary>
        public int Count => _items.Count;

        /// <summary>
        /// Gets a value indicating whether at least one diagnostic has <see cref="DiagnosticSeverity.Error"/>.
        /// </summary>
        public bool HasErrors
        {
            get
            {
                foreach (Diagnostic item in _items)
                {
                    if (item.Severity == DiagnosticSeverity.Error)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>
        /// Gets a snapshot of the collected diagnostics in insertion order.
        /// </summary>
        /// <remarks>
        /// The bag keeps collecting after this call, so the snapshot is what a result should capture.
        /// </remarks>
        public IReadOnlyList<Diagnostic> Items => new ReadOnlyCollection<Diagnostic>(_items.ToArray());

        /// <summary>
        /// Adds a diagnostic.
        /// </summary>
        /// <param name="diagnostic">Diagnostic to add.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="diagnostic"/> is <see langword="null"/>.</exception>
        public void Add(Diagnostic diagnostic)
        {
            if (diagnostic is null)
            {
                throw new ArgumentNullException(nameof(diagnostic));
            }

            _items.Add(diagnostic);
        }

        /// <summary>
        /// Creates and adds a diagnostic.
        /// </summary>
        /// <param name="id">Stable machine-readable code.</param>
        /// <param name="severity">Severity of the problem.</param>
        /// <param name="subject">What the problem concerns.</param>
        /// <param name="message">Human-readable description.</param>
        public void Add(string id, DiagnosticSeverity severity, string subject, string message) =>
            _items.Add(new Diagnostic(id, severity, subject, message));

        /// <summary>
        /// Returns an enumerator over the collected diagnostics.
        /// </summary>
        /// <returns>The enumerator.</returns>
        public IEnumerator<Diagnostic> GetEnumerator() => _items.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
