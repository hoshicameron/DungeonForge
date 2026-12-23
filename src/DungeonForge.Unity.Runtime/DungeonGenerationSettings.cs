using System;
using System.Collections.Generic;
using DungeonForge.Core.Diagnostics;
using DungeonForge.Core.Geometry;
using DungeonForge.Generation;
using DungeonForge.Generation.Rasterization;
using UnityEngine;

namespace DungeonForge.Unity.Runtime
{
    /// <summary>
    /// Layout strategies a designer can pick in the inspector.
    /// </summary>
    public enum DungeonPlacerKind
    {
        /// <summary>Rooms scattered without a global structure.</summary>
        Random = 0,

        /// <summary>Rooms from recursive splitting; regular and roomy.</summary>
        Bsp = 1,

        /// <summary>Rooms from a cellular automaton; cave-like.</summary>
        CellularAutomata = 2,

        /// <summary>Rooms grown by a random walk; winding.</summary>
        RandomWalk = 3,
    }

    /// <summary>
    /// Designer-editable configuration for runtime generation.
    /// </summary>
    /// <remarks>
    /// <para>
    /// An asset rather than fields on a component, because a project usually has a handful of configurations shared by
    /// several scenes, and an asset can be diffed and version-controlled.
    /// </para>
    /// <para>
    /// The seed is stored as a signed 64-bit value because that is what Unity's inspector edits comfortably; the
    /// generator uses its unsigned bit pattern, so every <see cref="ulong"/> seed is reachable (a negative inspector value
    /// maps to the upper half of the range) and nothing is rounded.
    /// </para>
    /// </remarks>
    [CreateAssetMenu(menuName = "DungeonForge/Generation Settings", fileName = "DungeonGenerationSettings")]
    public sealed class DungeonGenerationSettings : ScriptableObject
    {
        [Header("Generation")]
        [Tooltip("Same seed and settings always produce the same dungeon. Negative values are valid seeds.")]
        [SerializeField]
        private long seed = 20240601L;

        [Tooltip("Layout strategy.")]
        [SerializeField]
        private DungeonPlacerKind placer = DungeonPlacerKind.Bsp;

        [Header("Dungeon bounds")]
        [Min(8)]
        [SerializeField]
        private int width = 72;

        [Min(8)]
        [SerializeField]
        private int height = 40;

        [Header("Rooms")]
        [Min(1)]
        [SerializeField]
        private int minimumRooms = 8;

        [Min(1)]
        [SerializeField]
        private int maximumRooms = 10;

        [Min(2)]
        [SerializeField]
        private int minimumRoomWidth = 5;

        [Min(2)]
        [SerializeField]
        private int maximumRoomWidth = 8;

        [Min(2)]
        [SerializeField]
        private int minimumRoomHeight = 4;

        [Min(2)]
        [SerializeField]
        private int maximumRoomHeight = 7;

        [Min(0)]
        [SerializeField]
        private int minimumRoomSpacing = 1;

        [Header("Rasterization")]
        [Range(0, 4)]
        [SerializeField]
        private int wallThickness = 1;

        [Range(1, 3)]
        [SerializeField]
        private int corridorWidth = 1;

        [SerializeField]
        private bool carveCorridors = true;

        [SerializeField]
        private bool addDoors = true;

        /// <summary>
        /// Gets the seed exactly as the generator sees it.
        /// </summary>
        public ulong Seed => unchecked((ulong)seed);

        /// <summary>
        /// Gets the layout strategy.
        /// </summary>
        public DungeonPlacerKind Placer => placer;

        /// <summary>
        /// Diagnostic identifier for an inspector value the library cannot use.
        /// </summary>
        public const string InvalidSettingDiagnosticId = "adapter.settings.invalid";

        /// <summary>
        /// Checks the inspector values against the library's own rules.
        /// </summary>
        /// <returns>One diagnostic per problem; empty when the configuration can be used.</returns>
        /// <remarks>
        /// The inspector's <c>[Min]</c> and <c>[Range]</c> attributes are hints to the editor, not guards: a value can
        /// arrive from a hand-edited asset, a merge conflict, an undo, or a script. This method turns such a value into a
        /// diagnostic, which is what keeps <c>Generate()</c> from throwing (AUD-004).
        /// </remarks>
        public IReadOnlyList<Diagnostic> Validate()
        {
            var problems = new List<Diagnostic>();

            void Require(bool condition, string field, string message)
            {
                if (!condition)
                {
                    problems.Add(new Diagnostic(InvalidSettingDiagnosticId, DiagnosticSeverity.Error, field, message));
                }
            }

            Require(width >= 1, "width", FormattableString.Invariant($"Width must be positive but is {width}."));
            Require(height >= 1, "height", FormattableString.Invariant($"Height must be positive but is {height}."));
            Require(
                minimumRooms >= 1,
                "minimumRooms",
                FormattableString.Invariant($"Minimum rooms must be at least 1 but is {minimumRooms}."));
            Require(
                maximumRooms >= minimumRooms,
                "maximumRooms",
                FormattableString.Invariant(
                    $"Maximum rooms ({maximumRooms}) must not be less than minimum rooms ({minimumRooms})."));
            RequireRange(problems, "minimumRoomWidth", "maximumRoomWidth", "Room width", minimumRoomWidth, maximumRoomWidth);
            RequireRange(problems, "minimumRoomHeight", "maximumRoomHeight", "Room height", minimumRoomHeight, maximumRoomHeight);
            Require(
                minimumRoomSpacing >= 0,
                "minimumRoomSpacing",
                FormattableString.Invariant($"Room spacing must not be negative but is {minimumRoomSpacing}."));
            Require(
                wallThickness is >= 0 and <= 4,
                "wallThickness",
                FormattableString.Invariant($"Wall thickness must be between 0 and 4 but is {wallThickness}."));
            Require(
                corridorWidth is >= 1 and <= 3,
                "corridorWidth",
                FormattableString.Invariant($"Corridor width must be between 1 and 3 but is {corridorWidth}."));

            return problems;
        }

        /// <summary>
        /// Builds generation settings, reporting configuration problems instead of throwing.
        /// </summary>
        /// <param name="generationSettings">The settings, or <see langword="null"/> when validation failed.</param>
        /// <param name="rasterizationSettings">The rasterization settings, or <see langword="null"/> when validation failed.</param>
        /// <param name="problems">Diagnostics for the problems found, empty when the configuration is valid.</param>
        /// <returns><see langword="true"/> when the configuration is valid.</returns>
        public bool TryCreateSettings(
            out GenerationSettings? generationSettings,
            out RasterizationSettings? rasterizationSettings,
            out IReadOnlyList<Diagnostic> problems)
        {
            problems = Validate();
            if (problems.Count > 0)
            {
                generationSettings = null;
                rasterizationSettings = null;
                return false;
            }

            generationSettings = ToGenerationSettings();
            rasterizationSettings = ToRasterizationSettings();
            return true;
        }

        /// <summary>
        /// Builds generation settings from the inspector values.
        /// </summary>
        /// <returns>Generation settings.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the values are invalid; validate first.</exception>
        public GenerationSettings ToGenerationSettings() =>
            new(
                Seed,
                new GridRect(0, 0, width, height),
                new IntRange(minimumRooms, maximumRooms),
                new IntRange(minimumRoomWidth, maximumRoomWidth),
                new IntRange(minimumRoomHeight, maximumRoomHeight),
                minimumRoomSpacing);

        /// <summary>
        /// Builds rasterization settings from the inspector values.
        /// </summary>
        /// <returns>Rasterization settings.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the values are invalid; validate first.</exception>
        public RasterizationSettings ToRasterizationSettings() =>
            new(wallThickness, corridorWidth, carveCorridors, addDoors);

        private static void RequireRange(
            List<Diagnostic> problems,
            string minimumField,
            string maximumField,
            string name,
            int minimum,
            int maximum)
        {
            if (minimum < 1)
            {
                problems.Add(new Diagnostic(
                    InvalidSettingDiagnosticId,
                    DiagnosticSeverity.Error,
                    minimumField,
                    FormattableString.Invariant($"{name} minimum must be at least 1 but is {minimum}.")));
            }

            if (maximum < minimum)
            {
                problems.Add(new Diagnostic(
                    InvalidSettingDiagnosticId,
                    DiagnosticSeverity.Error,
                    maximumField,
                    FormattableString.Invariant(
                        $"{name} maximum ({maximum}) must not be less than its minimum ({minimum}).")));
            }
        }
    }
}
