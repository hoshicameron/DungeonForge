using System;
using System.Collections.Generic;
using DungeonForge.Core;
using DungeonForge.Core.Rooms;
using DungeonForge.Generation.Pipeline;

namespace DungeonForge.Generation.Stages
{
    /// <summary>
    /// Parameters of <see cref="RoleAssignmentStage"/>.
    /// </summary>
    public sealed record RoleAssignmentSettings
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="RoleAssignmentSettings"/> class.
        /// </summary>
        /// <param name="treasureCount">Treasure rooms to assign, preferring dead ends.</param>
        /// <param name="shopCount">Shop rooms to assign.</param>
        /// <param name="challengeCount">Challenge rooms to assign.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when a count is negative.</exception>
        public RoleAssignmentSettings(int treasureCount = 2, int shopCount = 1, int challengeCount = 0)
        {
            if (treasureCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(treasureCount), treasureCount, "Treasure count must not be negative.");
            }

            if (shopCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(shopCount), shopCount, "Shop count must not be negative.");
            }

            if (challengeCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(challengeCount), challengeCount, "Challenge count must not be negative.");
            }

            TreasureCount = treasureCount;
            ShopCount = shopCount;
            ChallengeCount = challengeCount;
        }

        /// <summary>
        /// Gets the number of treasure rooms to assign.
        /// </summary>
        public int TreasureCount { get; }

        /// <summary>
        /// Gets the number of shop rooms to assign.
        /// </summary>
        public int ShopCount { get; }

        /// <summary>
        /// Gets the number of challenge rooms to assign.
        /// </summary>
        public int ChallengeCount { get; }
    }

    /// <summary>
    /// Assigns semantic roles to rooms based on their position in the graph.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Roles are assigned after topology exists and before validation, because "the exit is the room farthest from the
    /// start" is a statement about the graph, not about geometry or placement. Keeping it a separate stage is what lets a
    /// placer stay ignorant of roles (<c>DUNGEONFORGE_SPEC.md</c> §7.2).
    /// </para>
    /// <para>
    /// The rules are deliberately simple and documented, not clever:
    /// </para>
    /// <list type="number">
    /// <item><b>Start</b> is the lowest room identifier, so it is stable and easy to find while debugging.</item>
    /// <item><b>Exit</b> is the room farthest from the start in graph hops, ties broken by lowest identifier. Distance in
    /// hops, not in cells, because a long detour is what makes an exit feel distant.</item>
    /// <item><b>Boss</b> is the room farthest from the exit, assigned only when the dungeon has at least four rooms.</item>
    /// <item><b>Treasure</b> rooms are dead ends first — a dead end is a reward the player has to walk to — then the
    /// remaining rooms farthest from the start.</item>
    /// <item><b>Shop</b> and <b>Challenge</b> rooms are drawn from what is left using the stage's own random stream, so
    /// they vary with the seed but not with anything upstream.</item>
    /// </list>
    /// <para>
    /// A room keeps at most one role. When there are too few rooms to satisfy every role, the higher-priority roles win
    /// (start, exit, boss, treasure, shop, challenge) and validation reports whatever is missing.
    /// </para>
    /// </remarks>
    public sealed class RoleAssignmentStage : IPipelineStage<LogicalDungeon, LogicalDungeon>
    {
        private readonly RoleAssignmentSettings _settings;

        /// <summary>
        /// Initializes a new instance of the <see cref="RoleAssignmentStage"/> class.
        /// </summary>
        /// <param name="settings">Assignment parameters; defaults are used when <see langword="null"/>.</param>
        public RoleAssignmentStage(RoleAssignmentSettings? settings = null)
        {
            _settings = settings ?? new RoleAssignmentSettings();
        }

        /// <inheritdoc />
        public string Id => "roles.assignment";

        /// <summary>
        /// Gets the assignment parameters.
        /// </summary>
        public RoleAssignmentSettings Settings => _settings;

        /// <inheritdoc />
        public LogicalDungeon Execute(LogicalDungeon input, StageContext context)
        {
            if (input is null)
            {
                throw new ArgumentNullException(nameof(input));
            }

            if (context is null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            if (input.Rooms.Count == 0)
            {
                return input;
            }

            var roles = new Dictionary<int, RoomRole>();
            var start = input.Rooms[0];
            roles[start.Id.Value] = RoomRole.Start;

            var fromStart = Distances(input, start.Id);
            var exit = FarthestRoom(input, fromStart, roles);
            if (exit is not null)
            {
                roles[exit.Id.Value] = RoomRole.Exit;
            }

            if (input.Rooms.Count >= 4 && exit is not null)
            {
                var fromExit = Distances(input, exit.Id);
                var boss = FarthestRoom(input, fromExit, roles);
                if (boss is not null)
                {
                    roles[boss.Id.Value] = RoomRole.Boss;
                }
            }

            AssignTreasure(input, fromStart, roles);
            AssignRandom(input, roles, RoomRole.Shop, _settings.ShopCount, context);
            AssignRandom(input, roles, RoomRole.Challenge, _settings.ChallengeCount, context);

            var builder = new LogicalDungeonBuilder(input.Bounds);
            foreach (var room in input.Rooms)
            {
                builder.AddRoom(roles.TryGetValue(room.Id.Value, out var role) ? room.WithRole(role) : room);
            }

            foreach (var connection in input.Connections)
            {
                builder.Connect(connection.From, connection.To);
            }

            return builder.Build();
        }

        private void AssignTreasure(LogicalDungeon dungeon, IReadOnlyDictionary<int, int> distances, Dictionary<int, RoomRole> roles)
        {
            if (_settings.TreasureCount == 0)
            {
                return;
            }

            var deadEnds = new List<Room>();
            foreach (var room in dungeon.Rooms)
            {
                if (!roles.ContainsKey(room.Id.Value) && dungeon.Graph.GetDegree(room.Id) == 1)
                {
                    deadEnds.Add(room);
                }
            }

            deadEnds.Sort(static (left, right) => left.Id.Value.CompareTo(right.Id.Value));
            var assigned = 0;
            foreach (var room in deadEnds)
            {
                if (assigned >= _settings.TreasureCount)
                {
                    return;
                }

                roles[room.Id.Value] = RoomRole.Treasure;
                assigned++;
            }

            foreach (var room in ByDescendingDistance(dungeon, distances))
            {
                if (assigned >= _settings.TreasureCount)
                {
                    return;
                }

                if (roles.ContainsKey(room.Id.Value))
                {
                    continue;
                }

                roles[room.Id.Value] = RoomRole.Treasure;
                assigned++;
            }
        }

        private static void AssignRandom(
            LogicalDungeon dungeon,
            Dictionary<int, RoomRole> roles,
            RoomRole role,
            int count,
            StageContext context)
        {
            if (count == 0)
            {
                return;
            }

            var available = new List<Room>();
            foreach (var room in dungeon.Rooms)
            {
                if (!roles.ContainsKey(room.Id.Value))
                {
                    available.Add(room);
                }
            }

            for (var assigned = 0; assigned < count && available.Count > 0; assigned++)
            {
                var index = context.Random.NextInt(0, available.Count);
                roles[available[index].Id.Value] = role;
                available.RemoveAt(index);
            }
        }

        private static List<Room> ByDescendingDistance(LogicalDungeon dungeon, IReadOnlyDictionary<int, int> distances)
        {
            var rooms = new List<Room>(dungeon.Rooms);
            rooms.Sort((left, right) =>
            {
                var leftDistance = DistanceOf(distances, left.Id);
                var rightDistance = DistanceOf(distances, right.Id);
                var byDistance = rightDistance.CompareTo(leftDistance);
                return byDistance != 0 ? byDistance : left.Id.Value.CompareTo(right.Id.Value);
            });
            return rooms;
        }

        private static int DistanceOf(IReadOnlyDictionary<int, int> distances, RoomId room) =>
            distances.TryGetValue(room.Value, out var distance) ? distance : -1;

        private static Room? FarthestRoom(LogicalDungeon dungeon, IReadOnlyDictionary<int, int> distances, Dictionary<int, RoomRole> roles)
        {
            Room? farthest = null;
            var farthestDistance = -1;
            foreach (var room in dungeon.Rooms)
            {
                if (roles.ContainsKey(room.Id.Value))
                {
                    continue;
                }

                var distance = DistanceOf(distances, room.Id);
                if (distance > farthestDistance)
                {
                    farthest = room;
                    farthestDistance = distance;
                }
            }

            return farthest;
        }

        private static Dictionary<int, int> Distances(LogicalDungeon dungeon, RoomId origin)
        {
            var distances = new Dictionary<int, int>(dungeon.Rooms.Count);
            if (!dungeon.Graph.ContainsRoom(origin))
            {
                return distances;
            }

            distances[origin.Value] = 0;
            var queue = new Queue<RoomId>();
            queue.Enqueue(origin);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach (var neighbour in dungeon.Graph.GetNeighbors(current))
                {
                    if (distances.ContainsKey(neighbour.Value))
                    {
                        continue;
                    }

                    distances[neighbour.Value] = distances[current.Value] + 1;
                    queue.Enqueue(neighbour);
                }
            }

            return distances;
        }
    }
}
