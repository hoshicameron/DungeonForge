using System;
using DungeonForge.Core.Geometry;

namespace DungeonForge.Generation
{
    /// <summary>
    /// Everything a generation run needs besides the algorithms themselves: the seed, the dungeon extent, and the
    /// designer-facing layout parameters.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Configuration is immutable and compared by value, which makes it usable as part of a reproducibility contract:
    /// the same settings plus the same seed plus the same generator version must reproduce the same dungeon.
    /// </para>
    /// <para>
    /// Algorithm-specific parameters live in their own settings types owned by the algorithms (for example BSP depth
    /// limits), so this type stays the common denominator rather than a grab bag.
    /// </para>
    /// </remarks>
    public sealed record GenerationSettings
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="GenerationSettings"/> class.
        /// </summary>
        /// <param name="seed">Seed for deterministic generation.</param>
        /// <param name="bounds">Intended extent of the dungeon.</param>
        /// <param name="roomCount">Permitted number of rooms, inclusive.</param>
        /// <param name="roomWidth">Permitted room width in cells, inclusive.</param>
        /// <param name="roomHeight">Permitted room height in cells, inclusive.</param>
        /// <param name="minimumRoomSpacing">Minimum empty cells between two room footprints.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="bounds"/> is empty.</exception>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when a range admits a non-positive value or when <paramref name="minimumRoomSpacing"/> is negative.
        /// </exception>
        public GenerationSettings(
            ulong seed,
            GridRect bounds,
            IntRange roomCount,
            IntRange roomWidth,
            IntRange roomHeight,
            int minimumRoomSpacing = 1)
        {
            if (bounds.IsEmpty)
            {
                throw new ArgumentException("Dungeon bounds must have a positive width and height.", nameof(bounds));
            }

            if (roomCount.Min < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(roomCount), roomCount, "A dungeon must allow at least one room.");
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
                throw new ArgumentOutOfRangeException(
                    nameof(minimumRoomSpacing),
                    minimumRoomSpacing,
                    "Room spacing must not be negative.");
            }

            Seed = seed;
            Bounds = bounds;
            RoomCount = roomCount;
            RoomWidth = roomWidth;
            RoomHeight = roomHeight;
            MinimumRoomSpacing = minimumRoomSpacing;
        }

        /// <summary>
        /// Returns the same configuration with a different seed.
        /// </summary>
        /// <param name="seed">Seed for the new configuration.</param>
        /// <returns>A new configuration identical to this one except for the seed.</returns>
        /// <remarks>
        /// Used by the retry loop: a rejected attempt is rerun with a derived seed rather than by mutating configuration.
        /// </remarks>
        public GenerationSettings WithSeed(ulong seed) =>
            new(seed, Bounds, RoomCount, RoomWidth, RoomHeight, MinimumRoomSpacing);

        /// <summary>
        /// Gets the seed for deterministic generation.
        /// </summary>
        public ulong Seed { get; }

        /// <summary>
        /// Gets the intended extent of the dungeon.
        /// </summary>
        public GridRect Bounds { get; }

        /// <summary>
        /// Gets the permitted number of rooms.
        /// </summary>
        public IntRange RoomCount { get; }

        /// <summary>
        /// Gets the permitted room width in cells.
        /// </summary>
        public IntRange RoomWidth { get; }

        /// <summary>
        /// Gets the permitted room height in cells.
        /// </summary>
        public IntRange RoomHeight { get; }

        /// <summary>
        /// Gets the minimum number of empty cells between two room footprints.
        /// </summary>
        public int MinimumRoomSpacing { get; }

        /// <summary>
        /// Creates settings with layout values that suit a typical small dungeon.
        /// </summary>
        /// <param name="seed">Seed for deterministic generation.</param>
        /// <param name="bounds">Intended extent of the dungeon.</param>
        /// <returns>Settings with a room count of 6–12 and rooms of 4–10 cells per side.</returns>
        public static GenerationSettings CreateDefault(ulong seed, GridRect bounds) =>
            new GenerationSettings(
                seed,
                bounds,
                new IntRange(6, 12),
                new IntRange(4, 10),
                new IntRange(4, 10));

        /// <summary>
        /// Returns a culture-independent summary of the settings.
        /// </summary>
        /// <returns>The formatted summary.</returns>
        public override string ToString() => FormattableString.Invariant(
            $"seed={Seed} bounds={Bounds} rooms={RoomCount} width={RoomWidth} height={RoomHeight} spacing={MinimumRoomSpacing}");
    }
}
