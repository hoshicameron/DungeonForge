using System;
using System.Collections.Generic;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Randomness;

namespace DungeonForge.Generation.Algorithms
{
    /// <summary>
    /// Parameters of <see cref="CellularAutomataRoomPlacer"/>.
    /// </summary>
    public sealed record CellularAutomataSettings
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="CellularAutomataSettings"/> class.
        /// </summary>
        /// <param name="fillPercent">Percentage of cells that start as open floor.</param>
        /// <param name="iterations">Number of smoothing passes.</param>
        /// <param name="minimumRegionArea">Open regions smaller than this many cells are discarded.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when a value is outside its permitted range.</exception>
        public CellularAutomataSettings(int fillPercent = 45, int iterations = 5, int minimumRegionArea = 16)
        {
            if (fillPercent < 1 || fillPercent > 99)
            {
                throw new ArgumentOutOfRangeException(nameof(fillPercent), fillPercent, "Fill percentage must be between 1 and 99.");
            }

            if (iterations < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(iterations), iterations, "At least one smoothing pass is required.");
            }

            if (minimumRegionArea < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(minimumRegionArea), minimumRegionArea, "Minimum region area must be positive.");
            }

            FillPercent = fillPercent;
            Iterations = iterations;
            MinimumRegionArea = minimumRegionArea;
        }

        /// <summary>
        /// Gets the percentage of cells that start as open floor.
        /// </summary>
        public int FillPercent { get; }

        /// <summary>
        /// Gets the number of smoothing passes.
        /// </summary>
        public int Iterations { get; }

        /// <summary>
        /// Gets the smallest open region that may produce a room.
        /// </summary>
        public int MinimumRegionArea { get; }
    }

    /// <summary>
    /// Places rooms where a cellular automaton finds open space.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The automaton starts from random noise and smooths it: a cell becomes floor when it has more than four open
    /// neighbours, wall when it has fewer, and keeps its state at exactly four. That rule converges on cave-like open
    /// regions rather than the corridors and halls of a hand-built dungeon.
    /// </para>
    /// <para>
    /// Each surviving region contributes one room: the largest rectangle that fits inside its bounding box and inside the
    /// configured size limits, centred on the region. This is deliberately lossy — a cave is not a rectangle — and the
    /// limitation is recorded in ADR-0017. What the automaton contributes is spatial distribution: rooms appear where open
    /// space is plausible, in irregular clusters, instead of on a partition grid.
    /// </para>
    /// <para>
    /// Neighbour counting treats cells outside the bounds as floor, so regions stay attached to the edges instead of
    /// being walled in.
    /// </para>
    /// </remarks>
    public sealed class CellularAutomataRoomPlacer : IRoomPlacer
    {
        /// <summary>
        /// How many automaton masks are tried before giving up on the requested room count.
        /// </summary>
        /// <remarks>
        /// One mask yields one room per open region, so a small grid with large minimum room sizes can fall short. Trying
        /// again with a fresh mask is cheap and keeps the result deterministic, because the masks come from the same
        /// random stream in the same order.
        /// </remarks>
        private const int MaxMaskAttempts = 8;

        private readonly CellularAutomataSettings _settings;

        /// <summary>
        /// Initializes a new instance of the <see cref="CellularAutomataRoomPlacer"/> class.
        /// </summary>
        /// <param name="settings">Automaton parameters; defaults are used when <see langword="null"/>.</param>
        public CellularAutomataRoomPlacer(CellularAutomataSettings? settings = null)
        {
            _settings = settings ?? new CellularAutomataSettings();
        }

        /// <inheritdoc />
        public string Id => "placement.cellular-automata";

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
            var target = random.NextIntInclusive(request.RoomCount.Min, request.RoomCount.Max);

            for (var attempt = 0; attempt < MaxMaskAttempts && rooms.Count < target; attempt++)
            {
                var floor = GenerateMask(bounds, random);
                foreach (var region in FindRegions(floor, bounds))
                {
                    if (rooms.Count >= target)
                    {
                        break;
                    }

                    var room = RoomForRegion(region, request);
                    if (room is null)
                    {
                        continue;
                    }

                    var candidate = room.Value;
                    var collides = false;
                    foreach (var placed in rooms)
                    {
                        if (Separation(candidate, placed) < request.MinimumRoomSpacing)
                        {
                            collides = true;
                            break;
                        }
                    }

                    if (!collides)
                    {
                        rooms.Add(candidate);
                    }
                }
            }

            rooms.Sort(static (left, right) =>
            {
                var byTop = left.Y.CompareTo(right.Y);
                return byTop != 0 ? byTop : left.X.CompareTo(right.X);
            });

            return rooms;
        }

        private bool[] GenerateMask(GridRect bounds, IRandomSource random)
        {
            var width = bounds.Width;
            var height = bounds.Height;
            var floor = new bool[width * height];

            for (var index = 0; index < floor.Length; index++)
            {
                floor[index] = random.NextInt(0, 100) < _settings.FillPercent;
            }

            var next = new bool[floor.Length];
            for (var iteration = 0; iteration < _settings.Iterations; iteration++)
            {
                for (var y = 0; y < height; y++)
                {
                    for (var x = 0; x < width; x++)
                    {
                        var open = CountOpenNeighbours(floor, width, height, x, y);
                        next[(y * width) + x] = open > 4 || (open == 4 && floor[(y * width) + x]);
                    }
                }

                var swap = floor;
                floor = next;
                next = swap;
            }

            return floor;
        }

        private static int CountOpenNeighbours(bool[] floor, int width, int height, int x, int y)
        {
            var open = 0;
            for (var dy = -1; dy <= 1; dy++)
            {
                for (var dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0)
                    {
                        continue;
                    }

                    var nx = x + dx;
                    var ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= width || ny >= height || floor[(ny * width) + nx])
                    {
                        open++;
                    }
                }
            }

            return open;
        }

        /// <summary>
        /// Finds open regions, largest first, as bounding boxes in grid coordinates.
        /// </summary>
        private List<GridRect> FindRegions(bool[] floor, GridRect bounds)
        {
            var width = bounds.Width;
            var height = bounds.Height;
            var visited = new bool[floor.Length];
            var regions = new List<(int Area, GridRect Bounds)>();
            var stack = new Stack<int>();

            for (var start = 0; start < floor.Length; start++)
            {
                if (!floor[start] || visited[start])
                {
                    continue;
                }

                var area = 0;
                var minX = width;
                var minY = height;
                var maxX = -1;
                var maxY = -1;

                visited[start] = true;
                stack.Push(start);
                while (stack.Count > 0)
                {
                    var current = stack.Pop();
                    var x = current % width;
                    var y = current / width;
                    area++;

                    if (x < minX)
                    {
                        minX = x;
                    }

                    if (y < minY)
                    {
                        minY = y;
                    }

                    if (x > maxX)
                    {
                        maxX = x;
                    }

                    if (y > maxY)
                    {
                        maxY = y;
                    }

                    Push(floor, visited, stack, width, height, x - 1, y);
                    Push(floor, visited, stack, width, height, x + 1, y);
                    Push(floor, visited, stack, width, height, x, y - 1);
                    Push(floor, visited, stack, width, height, x, y + 1);
                }

                if (area < _settings.MinimumRegionArea)
                {
                    continue;
                }

                regions.Add((area, new GridRect(bounds.X + minX, bounds.Y + minY, maxX - minX + 1, maxY - minY + 1)));
            }

            regions.Sort(static (left, right) =>
            {
                var byArea = right.Area.CompareTo(left.Area);
                if (byArea != 0)
                {
                    return byArea;
                }

                var byTop = left.Bounds.Y.CompareTo(right.Bounds.Y);
                return byTop != 0 ? byTop : left.Bounds.X.CompareTo(right.Bounds.X);
            });

            var result = new List<GridRect>(regions.Count);
            foreach (var region in regions)
            {
                result.Add(region.Bounds);
            }

            return result;
        }

        private static void Push(bool[] floor, bool[] visited, Stack<int> stack, int width, int height, int x, int y)
        {
            if (x < 0 || y < 0 || x >= width || y >= height)
            {
                return;
            }

            var index = (y * width) + x;
            if (!floor[index] || visited[index])
            {
                return;
            }

            visited[index] = true;
            stack.Push(index);
        }

        private static GridRect? RoomForRegion(GridRect region, PlacementRequest request)
        {
            var width = Math.Min(region.Width, request.RoomWidth.Max);
            var height = Math.Min(region.Height, request.RoomHeight.Max);
            if (width < request.RoomWidth.Min || height < request.RoomHeight.Min)
            {
                return null;
            }

            var x = region.X + ((region.Width - width) / 2);
            var y = region.Y + ((region.Height - height) / 2);
            return new GridRect(x, y, width, height);
        }

        private static int Separation(GridRect first, GridRect second)
        {
            var horizontal = Math.Max(second.X - first.Right, first.X - second.Right);
            var vertical = Math.Max(second.Y - first.Bottom, first.Y - second.Bottom);
            return Math.Max(horizontal, vertical);
        }
    }
}
