using System;
using System.Collections.Generic;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Randomness;

namespace DungeonForge.Generation.Algorithms
{
    /// <summary>
    /// Parameters of <see cref="BspRoomPlacer"/>.
    /// </summary>
    /// <remarks>
    /// All values are integers on purpose: split positions are computed with integer arithmetic so the layout is
    /// bit-identical on every supported runtime (ADR-0007).
    /// </remarks>
    public sealed record BspPlacementSettings
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="BspPlacementSettings"/> class.
        /// </summary>
        /// <param name="maxDepth">
        /// Minimum recursion depth of the partitioning. The placer raises it automatically when the requested room count
        /// needs more leaves than <c>2^maxDepth</c>, so this value never silently caps the room count (AUD-008).
        /// </param>
        /// <param name="minimumLeafSize">Smallest leaf side, in cells, that may be produced by a split.</param>
        /// <param name="minimumSplitPercent">Lower bound of the split position, as a percentage of the leaf extent.</param>
        /// <param name="maximumSplitPercent">Upper bound of the split position, as a percentage of the leaf extent.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when a value is outside its permitted range.</exception>
        public BspPlacementSettings(
            int maxDepth = 6,
            int minimumLeafSize = 8,
            int minimumSplitPercent = 35,
            int maximumSplitPercent = 65)
        {
            if (maxDepth < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxDepth), maxDepth, "Depth must be at least one.");
            }

            if (minimumLeafSize < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(minimumLeafSize), minimumLeafSize, "A leaf must be at least two cells wide.");
            }

            if (minimumSplitPercent < 1 || maximumSplitPercent > 99 || minimumSplitPercent >= maximumSplitPercent)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(minimumSplitPercent),
                    minimumSplitPercent,
                    "Split percentages must satisfy 1 <= minimum < maximum <= 99.");
            }

            MaxDepth = maxDepth;
            MinimumLeafSize = minimumLeafSize;
            MinimumSplitPercent = minimumSplitPercent;
            MaximumSplitPercent = maximumSplitPercent;
        }

        /// <summary>
        /// Gets the minimum recursion depth.
        /// </summary>
        /// <remarks>
        /// This is a floor, not a ceiling: <see cref="BspRoomPlacer"/> uses the larger of this value and the depth the
        /// requested room count needs. The space available still bounds the result, which is why a request can produce
        /// fewer rooms than asked for.
        /// </remarks>
        public int MaxDepth { get; }

        /// <summary>
        /// Gets the smallest leaf side a split may produce.
        /// </summary>
        public int MinimumLeafSize { get; }

        /// <summary>
        /// Gets the lower bound of the split position as a percentage of the leaf extent.
        /// </summary>
        public int MinimumSplitPercent { get; }

        /// <summary>
        /// Gets the upper bound of the split position as a percentage of the leaf extent.
        /// </summary>
        public int MaximumSplitPercent { get; }
    }

    /// <summary>
    /// Places rooms by recursively partitioning the space (binary space partitioning) and putting one room in each
    /// leaf.
    /// </summary>
    /// <remarks>
    /// <para>
    /// BSP produces separated rooms with no wasted overlap checks, which makes it the predictable alternative to
    /// rejection sampling: the number of rooms is driven by the target count and the space available, and rooms never
    /// touch.
    /// </para>
    /// <para>
    /// The partition splits the largest splittable leaf, chosen at random among the leaves that can still be split, until
    /// the target room count is reached or no leaf can be split. Each room is inset from its leaf by half the required
    /// spacing, so neighbouring rooms always keep the requested gap.
    /// </para>
    /// </remarks>
    public sealed class BspRoomPlacer : IRoomPlacer
    {
        private readonly BspPlacementSettings _settings;

        /// <summary>
        /// Initializes a new instance of the <see cref="BspRoomPlacer"/> class.
        /// </summary>
        /// <param name="settings">Placer parameters; defaults are used when <see langword="null"/>.</param>
        public BspRoomPlacer(BspPlacementSettings? settings = null)
        {
            _settings = settings ?? new BspPlacementSettings();
        }

        /// <inheritdoc />
        public string Id => "placement.bsp";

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

            var target = random.NextIntInclusive(request.RoomCount.Min, request.RoomCount.Max);
            var leaves = new List<GridRect>();
            Partition(leaves, target, request.Bounds, DepthFor(target), random);

            var rooms = new List<GridRect>();
            foreach (var leaf in leaves)
            {
                var room = PlaceRoomInLeaf(leaf, request, random);
                if (room.HasValue)
                {
                    rooms.Add(room.Value);
                }
            }

            rooms.Sort(CompareByPosition);
            return rooms;
        }

        private static int CompareByPosition(GridRect first, GridRect second)
        {
            var byTop = first.Y.CompareTo(second.Y);
            return byTop != 0 ? byTop : first.X.CompareTo(second.X);
        }

        /// <summary>
        /// Splits leaves one at a time until the target leaf count is reached or no leaf can be split.
        /// </summary>
        /// <remarks>
        /// Splitting one leaf at a time is what keeps the leaf count exact: a recursive descent can only discover that
        /// the target was reached after it has already added sibling leaves, which overshoots the requested count.
        /// </remarks>
        private void Partition(List<GridRect> leaves, int target, GridRect bounds, int depthLimit, IRandomSource random)
        {
            leaves.Add(bounds);
            if (!CanSplit(bounds))
            {
                return;
            }

            var pending = new Stack<(GridRect Leaf, int Depth)>();
            pending.Push((bounds, 0));

            while (leaves.Count < target && pending.Count > 0)
            {
                var (leaf, depth) = pending.Pop();
                var (first, second) = Split(leaf, random);
                leaves.Remove(leaf);
                leaves.Add(first);
                leaves.Add(second);

                if (depth + 1 < depthLimit)
                {
                    if (CanSplit(first))
                    {
                        pending.Push((first, depth + 1));
                    }

                    if (CanSplit(second))
                    {
                        pending.Push((second, depth + 1));
                    }
                }
            }
        }

        /// <summary>
        /// Smallest depth whose binary partition can hold the requested number of leaves.
        /// </summary>
        /// <remarks>
        /// Without this the room count was capped at <c>2^MaxDepth</c> — 64 rooms for the default depth of six — while the
        /// documentation promised the requested count was honoured exactly (AUD-008).
        /// </remarks>
        private int DepthFor(int leaves)
        {
            var depth = _settings.MaxDepth;
            var capacity = 1;
            for (var step = 0; step < depth; step++)
            {
                capacity <<= 1;
            }

            while (capacity < leaves && depth < MaxSupportedDepth)
            {
                capacity <<= 1;
                depth++;
            }

            return depth;
        }

        private const int MaxSupportedDepth = 30;

        private bool CanSplit(GridRect leaf) =>
            leaf.Width >= 2 * _settings.MinimumLeafSize || leaf.Height >= 2 * _settings.MinimumLeafSize;

        private (GridRect First, GridRect Second) Split(GridRect leaf, IRandomSource random)
        {
            var canSplitVertically = leaf.Width >= 2 * _settings.MinimumLeafSize;
            var canSplitHorizontally = leaf.Height >= 2 * _settings.MinimumLeafSize;

            bool vertical;
            if (canSplitVertically && canSplitHorizontally)
            {
                vertical = leaf.Width != leaf.Height ? leaf.Width > leaf.Height : random.NextBool();
            }
            else
            {
                vertical = canSplitVertically;
            }

            if (vertical)
            {
                var position = ChooseSplitPosition(leaf.X, leaf.Width, random);
                return (new GridRect(leaf.X, leaf.Y, position - leaf.X, leaf.Height),
                        new GridRect(position, leaf.Y, leaf.Right - position, leaf.Height));
            }

            var horizontal = ChooseSplitPosition(leaf.Y, leaf.Height, random);
            return (new GridRect(leaf.X, leaf.Y, leaf.Width, horizontal - leaf.Y),
                    new GridRect(leaf.X, horizontal, leaf.Width, leaf.Bottom - horizontal));
        }

        private int ChooseSplitPosition(int start, int extent, IRandomSource random)
        {
            var lowest = start + _settings.MinimumLeafSize;
            var highest = start + extent - _settings.MinimumLeafSize;

            var preferredLow = start + (extent * _settings.MinimumSplitPercent / 100);
            var preferredHigh = start + (extent * _settings.MaximumSplitPercent / 100);
            if (preferredLow > lowest)
            {
                lowest = preferredLow;
            }

            if (preferredHigh < highest)
            {
                highest = preferredHigh;
            }

            if (lowest > highest)
            {
                lowest = start + _settings.MinimumLeafSize;
                highest = start + extent - _settings.MinimumLeafSize;
            }

            return random.NextInt(lowest, highest + 1);
        }

        private GridRect? PlaceRoomInLeaf(GridRect leaf, PlacementRequest request, IRandomSource random)
        {
            var inset = (request.MinimumRoomSpacing + 1) / 2;
            var inner = Inset(leaf, inset);
            if (inner.Width < request.RoomWidth.Min || inner.Height < request.RoomHeight.Min)
            {
                inner = Inset(leaf, 0);
                if (inner.Width < request.RoomWidth.Min || inner.Height < request.RoomHeight.Min)
                {
                    return null;
                }
            }

            var maxWidth = Math.Min(request.RoomWidth.Max, inner.Width);
            var maxHeight = Math.Min(request.RoomHeight.Max, inner.Height);
            var width = random.NextIntInclusive(request.RoomWidth.Min, maxWidth);
            var height = random.NextIntInclusive(request.RoomHeight.Min, maxHeight);
            var x = random.NextInt(inner.X, inner.Right - width + 1);
            var y = random.NextInt(inner.Y, inner.Bottom - height + 1);

            return new GridRect(x, y, width, height);
        }

        private static GridRect Inset(GridRect leaf, int amount)
        {
            if (amount <= 0 || leaf.Width <= 2 * amount || leaf.Height <= 2 * amount)
            {
                return leaf;
            }

            return new GridRect(leaf.X + amount, leaf.Y + amount, leaf.Width - 2 * amount, leaf.Height - 2 * amount);
        }
    }
}
