using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Randomness;
using DungeonForge.Core.Rooms;

namespace DungeonForge.Generation.Algorithms
{
    /// <summary>
    /// Connects rooms with a minimum spanning tree over room-centre distance.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Prim's algorithm over the complete graph of rooms, weighted by Manhattan distance between room centres. A
    /// spanning tree is the cheapest topology that makes every room reachable, and its branches are what give a dungeon
    /// its structure: corridors follow the tree, and side branches become dead ends.
    /// </para>
    /// <para>
    /// The algorithm consumes no randomness. Ties are broken by distance, then by the lower endpoint identifier, then by
    /// the higher one, so the tree is fully determined by the room positions and identifiers. Determinism that does not
    /// depend on a random stream is stronger than determinism that does, and it means adding a loop connector or
    /// changing the room count does not perturb other streams.
    /// </para>
    /// <para>
    /// Manhattan distance is used because corridors on a grid are rectilinear: the distance a corridor must cover is
    /// the sum of the axis gaps, not the diagonal.
    /// </para>
    /// </remarks>
    public sealed class MinimumSpanningTreeConnector : IRoomConnector
    {
        /// <inheritdoc />
        public string Id => "graph.mst";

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

            var links = new List<RoomLink>(rooms.Count == 0 ? 0 : rooms.Count - 1);
            if (rooms.Count < 2)
            {
                return new ReadOnlyCollection<RoomLink>(links);
            }

            var inTree = new bool[rooms.Count];
            var bestDistance = new int[rooms.Count];
            var bestSource = new int[rooms.Count];
            for (var index = 0; index < rooms.Count; index++)
            {
                bestDistance[index] = int.MaxValue;
                bestSource[index] = -1;
            }

            var root = IndexOfLowestIdentifier(rooms);
            inTree[root] = true;
            UpdateFrontier(rooms, root, inTree, bestDistance, bestSource);

            for (var added = 1; added < rooms.Count; added++)
            {
                var next = SelectNearest(rooms, inTree, bestDistance, bestSource);
                if (next < 0)
                {
                    break;
                }

                inTree[next] = true;
                links.Add(new RoomLink(rooms[bestSource[next]].Id, rooms[next].Id));
                UpdateFrontier(rooms, next, inTree, bestDistance, bestSource);
            }

            return new ReadOnlyCollection<RoomLink>(links);
        }

        private static int IndexOfLowestIdentifier(IReadOnlyList<Room> rooms)
        {
            var lowest = 0;
            for (var index = 1; index < rooms.Count; index++)
            {
                if (rooms[index].Id.Value < rooms[lowest].Id.Value)
                {
                    lowest = index;
                }
            }

            return lowest;
        }

        private static void UpdateFrontier(
            IReadOnlyList<Room> rooms,
            int source,
            bool[] inTree,
            int[] bestDistance,
            int[] bestSource)
        {
            for (var candidate = 0; candidate < rooms.Count; candidate++)
            {
                if (inTree[candidate])
                {
                    continue;
                }

                var distance = Manhattan(rooms[source].Bounds.Center, rooms[candidate].Bounds.Center);
                if (distance < bestDistance[candidate])
                {
                    bestDistance[candidate] = distance;
                    bestSource[candidate] = source;
                }
                else if (distance == bestDistance[candidate] && bestSource[candidate] >= 0)
                {
                    // Prefer the edge that names the lower identifiers, so equal-cost trees resolve identically
                    // regardless of the order rooms were supplied in.
                    if (IsLowerEdge(rooms[source].Id, rooms[candidate].Id, rooms[bestSource[candidate]].Id, rooms[candidate].Id))
                    {
                        bestSource[candidate] = source;
                    }
                }
            }
        }

        private static int SelectNearest(
            IReadOnlyList<Room> rooms,
            bool[] inTree,
            int[] bestDistance,
            int[] bestSource)
        {
            var best = -1;
            for (var candidate = 0; candidate < rooms.Count; candidate++)
            {
                if (inTree[candidate] || bestSource[candidate] < 0)
                {
                    continue;
                }

                if (best < 0)
                {
                    best = candidate;
                    continue;
                }

                var candidateDistance = bestDistance[candidate];
                var bestCandidateDistance = bestDistance[best];
                if (candidateDistance < bestCandidateDistance)
                {
                    best = candidate;
                }
                else if (candidateDistance == bestCandidateDistance)
                {
                    var candidateLow = Math.Min(rooms[bestSource[candidate]].Id.Value, rooms[candidate].Id.Value);
                    var candidateHigh = Math.Max(rooms[bestSource[candidate]].Id.Value, rooms[candidate].Id.Value);
                    var bestLow = Math.Min(rooms[bestSource[best]].Id.Value, rooms[best].Id.Value);
                    var bestHigh = Math.Max(rooms[bestSource[best]].Id.Value, rooms[best].Id.Value);
                    if (candidateLow < bestLow || (candidateLow == bestLow && candidateHigh < bestHigh))
                    {
                        best = candidate;
                    }
                }
            }

            return best;
        }

        private static bool IsLowerEdge(RoomId newSource, RoomId target, RoomId currentSource, RoomId currentTarget)
        {
            var newLow = Math.Min(newSource.Value, target.Value);
            var newHigh = Math.Max(newSource.Value, target.Value);
            var currentLow = Math.Min(currentSource.Value, currentTarget.Value);
            var currentHigh = Math.Max(currentSource.Value, currentTarget.Value);
            return newLow < currentLow || (newLow == currentLow && newHigh < currentHigh);
        }

        private static int Manhattan(GridPoint first, GridPoint second) =>
            Math.Abs(first.X - second.X) + Math.Abs(first.Y - second.Y);
    }
}
