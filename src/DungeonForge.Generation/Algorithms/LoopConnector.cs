using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Randomness;
using DungeonForge.Core.Rooms;

namespace DungeonForge.Generation.Algorithms
{
    /// <summary>
    /// Parameters of <see cref="LoopConnector"/>.
    /// </summary>
    public sealed record LoopSettings
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="LoopSettings"/> class.
        /// </summary>
        /// <param name="extraLinkPercent">
        /// Extra links to add, as a percentage of the links the inner connector produced. 25 adds one extra link per four
        /// tree links.
        /// </param>
        /// <param name="maximumExtraLinkLength">
        /// Longest extra link, in cells of Manhattan distance between room centres. Longer links cost more corridor and
        /// are skipped.
        /// </param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when a value is negative.</exception>
        public LoopSettings(int extraLinkPercent = 25, int maximumExtraLinkLength = 24)
        {
            if (extraLinkPercent < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(extraLinkPercent), extraLinkPercent, "Extra link percentage must not be negative.");
            }

            if (maximumExtraLinkLength < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumExtraLinkLength), maximumExtraLinkLength, "Maximum link length must not be negative.");
            }

            ExtraLinkPercent = extraLinkPercent;
            MaximumExtraLinkLength = maximumExtraLinkLength;
        }

        /// <summary>
        /// Gets the extra links to add, as a percentage of the inner link count.
        /// </summary>
        public int ExtraLinkPercent { get; }

        /// <summary>
        /// Gets the longest extra link, in cells of Manhattan distance between room centres.
        /// </summary>
        public int MaximumExtraLinkLength { get; }
    }

    /// <summary>
    /// Adds redundant links on top of another connector, turning a tree into a graph with loops.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A spanning tree makes every room reachable but makes navigation fragile: one blocked corridor disconnects a whole
    /// branch, and every leaf of the tree is a dead end. Extra links create loops, which give the player a choice of
    /// route and let a designer remove a corridor without breaking reachability.
    /// </para>
    /// <para>
    /// Links are chosen deterministically: dead ends first (each degree-one room is linked to its nearest room it is not
    /// already connected to), then the shortest remaining non-adjacent pairs, until the requested count is reached or no
    /// pair is short enough. No randomness is consumed, so the connector never perturbs another stage's stream.
    /// </para>
    /// </remarks>
    public sealed class LoopConnector : IRoomConnector
    {
        private readonly IRoomConnector _inner;
        private readonly LoopSettings _settings;

        /// <summary>
        /// Initializes a new instance of the <see cref="LoopConnector"/> class.
        /// </summary>
        /// <param name="inner">Connector that produces the base topology.</param>
        /// <param name="settings">Loop parameters; defaults are used when <see langword="null"/>.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="inner"/> is <see langword="null"/>.</exception>
        public LoopConnector(IRoomConnector inner, LoopSettings? settings = null)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
            _settings = settings ?? new LoopSettings();
        }

        /// <inheritdoc />
        public string Id => _inner.Id + "+loops";

        /// <summary>
        /// Gets the connector this one extends.
        /// </summary>
        public IRoomConnector Inner => _inner;

        /// <inheritdoc />
        public IReadOnlyList<RoomLink> Connect(IReadOnlyList<Room> rooms, IRandomSource random)
        {
            if (rooms is null)
            {
                throw new ArgumentNullException(nameof(rooms));
            }

            if (random is null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            var links = new List<RoomLink>(_inner.Connect(rooms, random));
            if (rooms.Count < 3)
            {
                return new ReadOnlyCollection<RoomLink>(links);
            }

            var linked = new HashSet<(int Low, int High)>();
            var degree = new Dictionary<int, int>();
            foreach (var room in rooms)
            {
                degree[room.Id.Value] = 0;
            }

            foreach (var link in links)
            {
                linked.Add(Canonical(link.First.Value, link.Second.Value));
                degree[link.First.Value]++;
                degree[link.Second.Value]++;
            }

            var target = links.Count * _settings.ExtraLinkPercent / 100;
            if (target == 0 && _settings.ExtraLinkPercent > 0)
            {
                target = 1;
            }

            var candidates = CandidateLinks(rooms, linked);
            var added = 0;

            foreach (var candidate in candidates)
            {
                if (added >= target)
                {
                    break;
                }

                if (degree[candidate.First.Value] > 1 && degree[candidate.Second.Value] > 1)
                {
                    continue;
                }

                links.Add(candidate);
                linked.Add(Canonical(candidate.First.Value, candidate.Second.Value));
                degree[candidate.First.Value]++;
                degree[candidate.Second.Value]++;
                added++;
            }

            foreach (var candidate in candidates)
            {
                if (added >= target)
                {
                    break;
                }

                if (linked.Contains(Canonical(candidate.First.Value, candidate.Second.Value)))
                {
                    continue;
                }

                links.Add(candidate);
                linked.Add(Canonical(candidate.First.Value, candidate.Second.Value));
                added++;
            }

            return new ReadOnlyCollection<RoomLink>(links);
        }

        private List<RoomLink> CandidateLinks(IReadOnlyList<Room> rooms, HashSet<(int Low, int High)> linked)
        {
            var candidates = new List<(int Distance, int Low, int High, RoomLink Link)>();
            for (var first = 0; first < rooms.Count; first++)
            {
                for (var second = first + 1; second < rooms.Count; second++)
                {
                    var low = Math.Min(rooms[first].Id.Value, rooms[second].Id.Value);
                    var high = Math.Max(rooms[first].Id.Value, rooms[second].Id.Value);
                    if (linked.Contains((low, high)))
                    {
                        continue;
                    }

                    var distance = Manhattan(rooms[first].Bounds.Center, rooms[second].Bounds.Center);
                    if (distance > _settings.MaximumExtraLinkLength)
                    {
                        continue;
                    }

                    candidates.Add((distance, low, high, new RoomLink(rooms[first].Id, rooms[second].Id)));
                }
            }

            candidates.Sort(static (left, right) =>
            {
                var byDistance = left.Distance.CompareTo(right.Distance);
                if (byDistance != 0)
                {
                    return byDistance;
                }

                var byLow = left.Low.CompareTo(right.Low);
                return byLow != 0 ? byLow : left.High.CompareTo(right.High);
            });

            var result = new List<RoomLink>(candidates.Count);
            foreach (var candidate in candidates)
            {
                result.Add(candidate.Link);
            }

            return result;
        }

        private static (int Low, int High) Canonical(int first, int second) =>
            first <= second ? (first, second) : (second, first);

        private static int Manhattan(GridPoint first, GridPoint second) =>
            Math.Abs(first.X - second.X) + Math.Abs(first.Y - second.Y);
    }
}
