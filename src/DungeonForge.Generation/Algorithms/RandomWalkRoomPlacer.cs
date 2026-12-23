using System;
using System.Collections.Generic;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Randomness;

namespace DungeonForge.Generation.Algorithms
{
    /// <summary>
    /// Parameters of <see cref="RandomWalkRoomPlacer"/>.
    /// </summary>
    public sealed record RandomWalkSettings
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="RandomWalkRoomPlacer"/> class parameters.
        /// </summary>
        /// <param name="stepsPerRoom">Walk steps taken between two placement attempts.</param>
        /// <param name="attemptsPerRoom">Placement attempts made at each stop before moving on.</param>
        /// <param name="stepBudget">Maximum number of walk steps, which bounds the work in a crowded space.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when a value is less than one.</exception>
        public RandomWalkSettings(int stepsPerRoom = 6, int attemptsPerRoom = 12, int stepBudget = 4000)
        {
            if (stepsPerRoom < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(stepsPerRoom), stepsPerRoom, "At least one step per room is required.");
            }

            if (attemptsPerRoom < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(attemptsPerRoom), attemptsPerRoom, "At least one attempt per room is required.");
            }

            if (stepBudget < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(stepBudget), stepBudget, "The step budget must be positive.");
            }

            StepsPerRoom = stepsPerRoom;
            AttemptsPerRoom = attemptsPerRoom;
            StepBudget = stepBudget;
        }

        /// <summary>
        /// Gets the walk steps taken between two placement attempts.
        /// </summary>
        public int StepsPerRoom { get; }

        /// <summary>
        /// Gets the placement attempts made at each stop.
        /// </summary>
        public int AttemptsPerRoom { get; }

        /// <summary>
        /// Gets the maximum number of walk steps.
        /// </summary>
        public int StepBudget { get; }
    }

    /// <summary>
    /// Places rooms along a random walk across the space.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The walker starts at a random cell and repeatedly steps to a neighbouring cell, reflecting off the bounds. Every
    /// <see cref="RandomWalkSettings.StepsPerRoom"/> steps it tries to place a room where it stands, so rooms follow a
    /// connected, meandering path rather than being scattered or partitioned. The result tends to look like a route
    /// through a cave system, which is the useful middle ground between random placement and BSP.
    /// </para>
    /// <para>
    /// Because the walk is local, the walker can wander into a corner and stall. The step budget bounds that: when it is
    /// exhausted the placer returns what it has and the stage reports the shortfall.
    /// </para>
    /// </remarks>
    public sealed class RandomWalkRoomPlacer : IRoomPlacer
    {
        private static readonly (int Dx, int Dy)[] Directions =
        {
            (1, 0),
            (-1, 0),
            (0, 1),
            (0, -1),
        };

        private readonly RandomWalkSettings _settings;

        /// <summary>
        /// Initializes a new instance of the <see cref="RandomWalkRoomPlacer"/> class.
        /// </summary>
        /// <param name="settings">Walker parameters; defaults are used when <see langword="null"/>.</param>
        public RandomWalkRoomPlacer(RandomWalkSettings? settings = null)
        {
            _settings = settings ?? new RandomWalkSettings();
        }

        /// <inheritdoc />
        public string Id => "placement.random-walk";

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
            var x = random.NextInt(bounds.X, bounds.Right);
            var y = random.NextInt(bounds.Y, bounds.Bottom);

            for (var step = 0; step < _settings.StepBudget && rooms.Count < target; step++)
            {
                if (step > 0)
                {
                    var direction = Directions[random.NextInt(0, Directions.Length)];
                    var nextX = x + direction.Dx;
                    var nextY = y + direction.Dy;
                    x = nextX < bounds.X || nextX >= bounds.Right ? x : nextX;
                    y = nextY < bounds.Y || nextY >= bounds.Bottom ? y : nextY;
                }

                if (step % _settings.StepsPerRoom != 0)
                {
                    continue;
                }

                for (var attempt = 0; attempt < _settings.AttemptsPerRoom && rooms.Count < target; attempt++)
                {
                    var width = random.NextIntInclusive(request.RoomWidth.Min, maxWidth);
                    var height = random.NextIntInclusive(request.RoomHeight.Min, maxHeight);
                    var roomX = Clamp(x - (width / 2), bounds.X, bounds.Right - width);
                    var roomY = Clamp(y - (height / 2), bounds.Y, bounds.Bottom - height);
                    var candidate = new GridRect(roomX, roomY, width, height);

                    if (Fits(candidate, rooms, request.MinimumRoomSpacing))
                    {
                        rooms.Add(candidate);
                        break;
                    }
                }
            }

            return rooms;
        }

        private static int Clamp(int value, int minimum, int maximum)
        {
            if (maximum < minimum)
            {
                return minimum;
            }

            if (value < minimum)
            {
                return minimum;
            }

            return value > maximum ? maximum : value;
        }

        private static bool Fits(GridRect candidate, List<GridRect> placed, int spacing)
        {
            foreach (var room in placed)
            {
                if (Separation(candidate, room) < spacing)
                {
                    return false;
                }
            }

            return true;
        }

        private static int Separation(GridRect first, GridRect second)
        {
            var horizontal = Math.Max(second.X - first.Right, first.X - second.Right);
            var vertical = Math.Max(second.Y - first.Bottom, first.Y - second.Bottom);
            return Math.Max(horizontal, vertical);
        }
    }
}
