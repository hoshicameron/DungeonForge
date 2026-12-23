using System;
using DungeonForge.Core.Geometry;

namespace DungeonForge.Generation.Algorithms
{
    /// <summary>
    /// Everything a room placer needs: the space to fill and the permitted room sizes and count.
    /// </summary>
    /// <remarks>
    /// Placers take this instead of <see cref="GenerationSettings"/> so an algorithm can be used and tested on its own,
    /// with no pipeline, no diagnostics, and no generator version in scope.
    /// </remarks>
    public sealed record PlacementRequest
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PlacementRequest"/> class.
        /// </summary>
        /// <param name="bounds">Space to place rooms in.</param>
        /// <param name="roomCount">Permitted number of rooms, inclusive.</param>
        /// <param name="roomWidth">Permitted room width in cells, inclusive.</param>
        /// <param name="roomHeight">Permitted room height in cells, inclusive.</param>
        /// <param name="minimumRoomSpacing">Minimum empty cells between two room footprints.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="bounds"/> is empty.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when a range admits a non-positive value.</exception>
        public PlacementRequest(
            GridRect bounds,
            IntRange roomCount,
            IntRange roomWidth,
            IntRange roomHeight,
            int minimumRoomSpacing)
        {
            if (bounds.IsEmpty)
            {
                throw new ArgumentException("Placement bounds must have a positive width and height.", nameof(bounds));
            }

            if (roomCount.Min < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(roomCount), roomCount, "At least one room must be requested.");
            }

            if (roomWidth.Min < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(roomWidth), roomWidth, "Room width must be at least one cell.");
            }

            if (roomHeight.Min < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(roomHeight), roomHeight, "Room height must be at least one cell.");
            }

            if (minimumRoomSpacing < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(minimumRoomSpacing), minimumRoomSpacing, "Room spacing must not be negative.");
            }

            Bounds = bounds;
            RoomCount = roomCount;
            RoomWidth = roomWidth;
            RoomHeight = roomHeight;
            MinimumRoomSpacing = minimumRoomSpacing;
        }

        /// <summary>
        /// Gets the space to place rooms in.
        /// </summary>
        public GridRect Bounds { get; }

        /// <summary>
        /// Gets the permitted number of rooms.
        /// </summary>
        public IntRange RoomCount { get; }

        /// <summary>
        /// Gets the permitted room width.
        /// </summary>
        public IntRange RoomWidth { get; }

        /// <summary>
        /// Gets the permitted room height.
        /// </summary>
        public IntRange RoomHeight { get; }

        /// <summary>
        /// Gets the minimum number of empty cells between two room footprints.
        /// </summary>
        public int MinimumRoomSpacing { get; }

        /// <summary>
        /// Builds a request from run configuration.
        /// </summary>
        /// <param name="settings">Configuration of the run.</param>
        /// <returns>The equivalent placement request.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="settings"/> is <see langword="null"/>.</exception>
        public static PlacementRequest FromSettings(GenerationSettings settings)
        {
            if (settings is null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            return new PlacementRequest(
                settings.Bounds,
                settings.RoomCount,
                settings.RoomWidth,
                settings.RoomHeight,
                settings.MinimumRoomSpacing);
        }
    }
}
