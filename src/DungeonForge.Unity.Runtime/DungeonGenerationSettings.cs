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
        /// Builds generation settings from the inspector values.
        /// </summary>
        /// <returns>Generation settings.</returns>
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
        public RasterizationSettings ToRasterizationSettings() =>
            new(wallThickness, corridorWidth, carveCorridors, addDoors);
    }
}
