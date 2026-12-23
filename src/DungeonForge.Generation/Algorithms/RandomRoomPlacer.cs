using System;
using System.Collections.Generic;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Randomness;

namespace DungeonForge.Generation.Algorithms
{
    /// <summary>
    /// Parameters of <see cref="RandomRoomPlacer"/>.
    /// </summary>
    public sealed record RandomPlacementSettings
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="RandomPlacementSettings"/> class.
        /// </summary>
        /// <param name="attemptsPerRoom">
        /// How many candidate positions are tried per room before the placer gives up on it. Higher values fit more
        /// rooms into a crowded space at the cost of generation time.
        /// </param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="attemptsPerRoom"/> is less than one.
        /// </exception>
        public RandomPlacementSettings(int attemptsPerRoom = 96)
        {
            if (attemptsPerRoom < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(attemptsPerRoom), attemptsPerRoom, "At least one attempt per room is required.");
            }

            AttemptsPerRoom = attemptsPerRoom;
        }

        /// <summary>
        /// Gets how many candidate positions are tried per room.
        /// </summary>
        public int AttemptsPerRoom { get; }
    }

    /// <summary>
    /// Places rooms by rejection sampling: pick a random size and position, keep it if it does not collide.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The simplest placement strategy and the baseline for comparing the others. It produces irregular, organic
    /// spacing, and it degrades gracefully: in a tight space it returns fewer rooms rather than overlapping them.
    /// </para>
    /// <para>
    /// Complexity is <c>O(attempts × placed rooms)</c> for the collision checks, which is fine for the room counts a
    /// 1.0 dungeon uses. A spatial index would be premature (spec §10).
    /// </para>
    /// </remarks>
    public sealed class RandomRoomPlacer : IRoomPlacer
    {
        private readonly RandomPlacementSettings _settings;

        /// <summary>
        /// Initializes a new instance of the <see cref="RandomRoomPlacer"/> class.
        /// </summary>
        /// <param name="settings">Placer parameters; defaults are used when <see langword="null"/>.</param>
        public RandomRoomPlacer(RandomPlacementSettings? settings = null)
        {
            _settings = settings ?? new RandomPlacementSettings();
        }

        /// <inheritdoc />
        public string Id => "placement.random";

        /// <inheritdoc />
        public IReadOnlyList<GridRect> Place(PlacementRequest request, IRandomSource random)
        {
            if (request is null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            if (random is null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            var rooms = new List<GridRect>();
            var bounds = request.Bounds;

            var maxWidth = Math.Min(request.RoomWidth.Max, bounds.Width);
            var maxHeight = Math.Min(request.RoomHeight.Max, bounds.Height);
            if (maxWidth < request.RoomWidth.Min || maxHeight < request.RoomHeight.Min)
            {
                return rooms;
            }

            var target = random.NextIntInclusive(request.RoomCount.Min, request.RoomCount.Max);
            var attempts = target * _settings.AttemptsPerRoom;

            for (var attempt = 0; attempt < attempts && rooms.Count < target; attempt++)
            {
                var width = random.NextIntInclusive(request.RoomWidth.Min, maxWidth);
                var height = random.NextIntInclusive(request.RoomHeight.Min, maxHeight);
                var x = random.NextInt(bounds.X, bounds.Right - width + 1);
                var y = random.NextInt(bounds.Y, bounds.Bottom - height + 1);
                var candidate = new GridRect(x, y, width, height);

                if (Fits(candidate, rooms, request.MinimumRoomSpacing))
                {
                    rooms.Add(candidate);
                }
            }

            return rooms;
        }

        private static bool Fits(GridRect candidate, List<GridRect> placed, int spacing)
        {
            foreach (var room in placed)
            {
                if (IsTooClose(candidate, room, spacing))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsTooClose(GridRect first, GridRect second, int spacing) =>
            first.X - spacing < second.Right
            && second.X - spacing < first.Right
            && first.Y - spacing < second.Bottom
            && second.Y - spacing < first.Bottom;
    }
}
