using DungeonForge.Core;
using DungeonForge.Core.Diagnostics;

namespace DungeonForge.Generation.Validation
{
    /// <summary>
    /// A rule that a finished dungeon must satisfy before it may be reported as a success.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Validation runs after generation and judges what was produced. It never changes the dungeon, never retries, and
    /// never throws for a bad dungeon: it reports. That separation is required by <c>DUNGEONFORGE_SPEC.md</c> §8 — a
    /// constraint may influence generation, a validator may only describe its outcome.
    /// </para>
    /// <para>
    /// Implementations must be deterministic and side-effect free apart from the diagnostics they add, so a validator can
    /// run on any dungeon in any order without affecting the result.
    /// </para>
    /// </remarks>
    public interface IDungeonValidator
    {
        /// <summary>
        /// Gets the stable identifier of the validator.
        /// </summary>
        string Id { get; }

        /// <summary>
        /// Checks a dungeon, adding one diagnostic per violation.
        /// </summary>
        /// <param name="dungeon">Dungeon to check.</param>
        /// <param name="settings">Configuration the dungeon was generated from.</param>
        /// <param name="diagnostics">Bag that receives violations.</param>
        void Validate(LogicalDungeon dungeon, GenerationSettings settings, DiagnosticBag diagnostics);
    }
}
