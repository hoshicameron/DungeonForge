using System;

namespace DungeonForge.Generation.Rasterization
{
    /// <summary>
    /// Parameters of rasterization.
    /// </summary>
    /// <remarks>
    /// These are presentation choices, not generation choices: changing them re-rasterizes the same logical dungeon and
    /// never changes the rooms or the topology.
    /// </remarks>
    public sealed record RasterizationSettings
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="RasterizationSettings"/> class.
        /// </summary>
        /// <param name="wallThickness">Thickness of the wall ring around floor, in cells; 0 disables walls.</param>
        /// <param name="corridorWidth">
        /// Width of carved corridors, in cells, from 1 to 3. The carved band is <c>2 * (width / 2) + 1</c> cells, so an
        /// even value behaves like the odd value above it: widths 2 and 3 both carve three cells.
        /// </param>
        /// <param name="carveCorridors">Whether connections are carved as corridors.</param>
        /// <param name="addDoors">Whether corridor cells touching a room become doors.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when a value is outside its permitted range.</exception>
        public RasterizationSettings(
            int wallThickness = 1,
            int corridorWidth = 1,
            bool carveCorridors = true,
            bool addDoors = true)
        {
            if (wallThickness < 0 || wallThickness > 4)
            {
                throw new ArgumentOutOfRangeException(nameof(wallThickness), wallThickness, "Wall thickness must be between 0 and 4 cells.");
            }

            if (corridorWidth < 1 || corridorWidth > 3)
            {
                throw new ArgumentOutOfRangeException(nameof(corridorWidth), corridorWidth, "Corridor width must be between 1 and 3 cells.");
            }

            WallThickness = wallThickness;
            CorridorWidth = corridorWidth;
            CarveCorridors = carveCorridors;
            AddDoors = addDoors;
        }

        /// <summary>
        /// Gets the thickness of the wall ring around floor, in cells.
        /// </summary>
        public int WallThickness { get; }

        /// <summary>
        /// Gets the width of carved corridors, in cells.
        /// </summary>
        public int CorridorWidth { get; }

        /// <summary>
        /// Gets a value indicating whether connections are carved as corridors.
        /// </summary>
        public bool CarveCorridors { get; }

        /// <summary>
        /// Gets a value indicating whether corridor cells touching a room become doors.
        /// </summary>
        public bool AddDoors { get; }
    }
}
