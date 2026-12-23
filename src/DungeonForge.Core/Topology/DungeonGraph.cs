using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using DungeonForge.Core.Rooms;

namespace DungeonForge.Core.Topology
{
    /// <summary>
    /// The topology of a dungeon: its rooms and the undirected connections between them.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The graph enforces structural integrity on construction — unique identifiers, endpoints that exist, no
    /// self-connections, and no duplicate edges. It deliberately does not enforce layout quality: overlapping
    /// rooms, rooms outside the dungeon bounds, and disconnected regions are representable and are reported by
    /// validation instead.
    /// </para>
    /// <para>
    /// Every collection returned by this type is ordered deterministically. Rooms and connections are ordered by
    /// identifier, neighbours by room identifier, and connected components by their lowest room identifier. Callers
    /// can therefore rely on enumeration order for reproducible output and for stable test assertions.
    /// </para>
    /// </remarks>
    public sealed class DungeonGraph
    {
        private readonly ReadOnlyCollection<Room> _rooms;
        private readonly ReadOnlyCollection<Connection> _connections;
        private readonly Dictionary<RoomId, Room> _roomsById;
        private readonly Dictionary<RoomId, RoomId[]> _neighbors;
        private readonly Dictionary<RoomId, Connection[]> _incident;

        /// <summary>
        /// Initializes a new instance of the <see cref="DungeonGraph"/> class.
        /// </summary>
        /// <param name="rooms">Rooms of the dungeon. Order is irrelevant; the graph sorts them.</param>
        /// <param name="connections">Connections between the rooms. Order is irrelevant; the graph sorts them.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="rooms"/> or <paramref name="connections"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Thrown when a collection contains a null entry, a duplicate identifier, a connection whose endpoint
        /// is not one of <paramref name="rooms"/>, or two connections between the same pair of rooms.
        /// </exception>
        public DungeonGraph(IReadOnlyList<Room> rooms, IReadOnlyList<Connection> connections)
        {
            if (rooms is null)
            {
                throw new ArgumentNullException(nameof(rooms));
            }

            if (connections is null)
            {
                throw new ArgumentNullException(nameof(connections));
            }

            Room[] roomArray = new Room[rooms.Count];
            for (int i = 0; i < rooms.Count; i++)
            {
                Room? room = rooms[i];
                if (room is null)
                {
                    throw new ArgumentException("Rooms must not contain null entries.", nameof(rooms));
                }

                roomArray[i] = room;
            }

            Array.Sort(roomArray, static (left, right) => left.Id.Value.CompareTo(right.Id.Value));

            _roomsById = new Dictionary<RoomId, Room>(roomArray.Length);
            foreach (Room room in roomArray)
            {
                if (_roomsById.ContainsKey(room.Id))
                {
                    throw new ArgumentException(
                        FormattableString.Invariant($"Duplicate room identifier {room.Id}."),
                        nameof(rooms));
                }

                _roomsById.Add(room.Id, room);
            }

            Connection[] connectionArray = new Connection[connections.Count];
            HashSet<ConnectionId> connectionIds = new HashSet<ConnectionId>();
            HashSet<(RoomId First, RoomId Second)> edges = new HashSet<(RoomId First, RoomId Second)>();
            for (int i = 0; i < connections.Count; i++)
            {
                Connection? connection = connections[i];
                if (connection is null)
                {
                    throw new ArgumentException("Connections must not contain null entries.", nameof(connections));
                }

                if (!connectionIds.Add(connection.Id))
                {
                    throw new ArgumentException(
                        FormattableString.Invariant($"Duplicate connection identifier {connection.Id}."),
                        nameof(connections));
                }

                if (!_roomsById.ContainsKey(connection.From) || !_roomsById.ContainsKey(connection.To))
                {
                    throw new ArgumentException(
                        FormattableString.Invariant(
                            $"Connection {connection.Id} references a room that is not part of this graph."),
                        nameof(connections));
                }

                if (!edges.Add((connection.From, connection.To)))
                {
                    throw new ArgumentException(
                        FormattableString.Invariant(
                            $"Rooms {connection.From} and {connection.To} are already connected."),
                        nameof(connections));
                }

                connectionArray[i] = connection;
            }

            Array.Sort(connectionArray, static (left, right) => left.Id.Value.CompareTo(right.Id.Value));

            Dictionary<RoomId, List<RoomId>> neighbors = new Dictionary<RoomId, List<RoomId>>(roomArray.Length);
            Dictionary<RoomId, List<Connection>> incident = new Dictionary<RoomId, List<Connection>>(roomArray.Length);
            foreach (Room room in roomArray)
            {
                neighbors.Add(room.Id, new List<RoomId>());
                incident.Add(room.Id, new List<Connection>());
            }

            foreach (Connection connection in connectionArray)
            {
                neighbors[connection.From].Add(connection.To);
                neighbors[connection.To].Add(connection.From);
                incident[connection.From].Add(connection);
                incident[connection.To].Add(connection);
            }

            _neighbors = new Dictionary<RoomId, RoomId[]>(roomArray.Length);
            _incident = new Dictionary<RoomId, Connection[]>(roomArray.Length);
            foreach (Room room in roomArray)
            {
                RoomId[] adjacent = neighbors[room.Id].ToArray();
                Array.Sort(adjacent, static (left, right) => left.Value.CompareTo(right.Value));
                _neighbors.Add(room.Id, adjacent);
                _incident.Add(room.Id, incident[room.Id].ToArray());
            }

            _rooms = Array.AsReadOnly(roomArray);
            _connections = Array.AsReadOnly(connectionArray);
        }

        /// <summary>
        /// Gets the rooms of the dungeon, ordered by identifier.
        /// </summary>
        public IReadOnlyList<Room> Rooms => _rooms;

        /// <summary>
        /// Gets the connections of the dungeon, ordered by identifier.
        /// </summary>
        public IReadOnlyList<Connection> Connections => _connections;

        /// <summary>
        /// Gets the number of rooms.
        /// </summary>
        public int RoomCount => _rooms.Count;

        /// <summary>
        /// Gets the number of connections.
        /// </summary>
        public int ConnectionCount => _connections.Count;

        /// <summary>
        /// Determines whether the supplied identifier belongs to a room in this graph.
        /// </summary>
        /// <param name="room">Identifier to test.</param>
        /// <returns><see langword="true"/> when the room exists.</returns>
        public bool ContainsRoom(RoomId room) => _roomsById.ContainsKey(room);

        /// <summary>
        /// Attempts to retrieve a room.
        /// </summary>
        /// <param name="room">Identifier of the room.</param>
        /// <param name="value">Receives the room when it exists.</param>
        /// <returns><see langword="true"/> when the room exists; otherwise <see langword="false"/>.</returns>
        public bool TryGetRoom(RoomId room, [NotNullWhen(true)] out Room? value) => _roomsById.TryGetValue(room, out value);

        /// <summary>
        /// Retrieves a room.
        /// </summary>
        /// <param name="room">Identifier of the room.</param>
        /// <returns>The room with the supplied identifier.</returns>
        /// <exception cref="ArgumentException">Thrown when the room is not part of this graph.</exception>
        public Room GetRoom(RoomId room)
        {
            if (_roomsById.TryGetValue(room, out Room? value))
            {
                return value;
            }

            throw new ArgumentException(
                FormattableString.Invariant($"Room {room} is not part of this graph."),
                nameof(room));
        }

        /// <summary>
        /// Gets the rooms directly connected to the supplied room, ordered by identifier.
        /// </summary>
        /// <param name="room">Room to inspect.</param>
        /// <returns>The adjacent rooms; empty when the room is isolated.</returns>
        /// <exception cref="ArgumentException">Thrown when the room is not part of this graph.</exception>
        public IReadOnlyList<RoomId> GetNeighbors(RoomId room) => Array.AsReadOnly(GetNeighborArray(room));

        /// <summary>
        /// Gets the connections incident to the supplied room, ordered by connection identifier.
        /// </summary>
        /// <param name="room">Room to inspect.</param>
        /// <returns>The incident connections; empty when the room is isolated.</returns>
        /// <exception cref="ArgumentException">Thrown when the room is not part of this graph.</exception>
        public IReadOnlyList<Connection> GetConnections(RoomId room)
        {
            if (!_incident.TryGetValue(room, out Connection[]? connections))
            {
                throw new ArgumentException(
                    FormattableString.Invariant($"Room {room} is not part of this graph."),
                    nameof(room));
            }

            return Array.AsReadOnly(connections);
        }

        /// <summary>
        /// Gets the number of connections incident to the supplied room.
        /// </summary>
        /// <param name="room">Room to inspect.</param>
        /// <returns>The degree of the room.</returns>
        /// <exception cref="ArgumentException">Thrown when the room is not part of this graph.</exception>
        public int GetDegree(RoomId room) => GetNeighborArray(room).Length;

        /// <summary>
        /// Determines whether two rooms share a connection.
        /// </summary>
        /// <param name="first">One room.</param>
        /// <param name="second">The other room.</param>
        /// <returns><see langword="true"/> when a connection joins the rooms directly.</returns>
        /// <exception cref="ArgumentException">Thrown when either room is not part of this graph.</exception>
        public bool AreConnected(RoomId first, RoomId second)
        {
            RoomId[] adjacent = GetNeighborArray(first);
            if (!_roomsById.ContainsKey(second))
            {
                throw new ArgumentException(
                    FormattableString.Invariant($"Room {second} is not part of this graph."),
                    nameof(second));
            }

            return Array.IndexOf(adjacent, second) >= 0;
        }

        /// <summary>
        /// Determines whether a path of connections exists between two rooms.
        /// </summary>
        /// <param name="from">Start room.</param>
        /// <param name="to">Target room.</param>
        /// <returns><see langword="true"/> when the target is reachable from the start room.</returns>
        /// <exception cref="ArgumentException">Thrown when either room is not part of this graph.</exception>
        public bool IsReachable(RoomId from, RoomId to)
        {
            _ = GetNeighborArray(from);
            if (!_roomsById.ContainsKey(to))
            {
                throw new ArgumentException(
                    FormattableString.Invariant($"Room {to} is not part of this graph."),
                    nameof(to));
            }

            if (from == to)
            {
                return true;
            }

            HashSet<RoomId> visited = new HashSet<RoomId> { from };
            Queue<RoomId> queue = new Queue<RoomId>();
            queue.Enqueue(from);

            while (queue.Count > 0)
            {
                RoomId current = queue.Dequeue();
                foreach (RoomId neighbor in _neighbors[current])
                {
                    if (neighbor == to)
                    {
                        return true;
                    }

                    if (visited.Add(neighbor))
                    {
                        queue.Enqueue(neighbor);
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Gets every room reachable from the supplied room, including the room itself.
        /// </summary>
        /// <param name="room">Room to start from.</param>
        /// <returns>The reachable rooms, ordered by identifier.</returns>
        /// <exception cref="ArgumentException">Thrown when the room is not part of this graph.</exception>
        public IReadOnlyList<RoomId> GetReachableRooms(RoomId room)
        {
            _ = GetNeighborArray(room);
            return Array.AsReadOnly(CollectReachable(room));
        }

        /// <summary>
        /// Gets the connected components of the graph.
        /// </summary>
        /// <returns>
        /// One entry per component. Rooms inside a component are ordered by identifier, and components are ordered
        /// by their lowest room identifier. An empty graph yields no components.
        /// </returns>
        public IReadOnlyList<IReadOnlyList<RoomId>> GetConnectedComponents()
        {
            List<IReadOnlyList<RoomId>> components = new List<IReadOnlyList<RoomId>>();
            HashSet<RoomId> assigned = new HashSet<RoomId>();

            foreach (Room room in _rooms)
            {
                if (!assigned.Add(room.Id))
                {
                    continue;
                }

                RoomId[] component = CollectReachable(room.Id);
                foreach (RoomId member in component)
                {
                    assigned.Add(member);
                }

                components.Add(Array.AsReadOnly(component));
            }

            return new ReadOnlyCollection<IReadOnlyList<RoomId>>(components);
        }

        private RoomId[] CollectReachable(RoomId start)
        {
            HashSet<RoomId> visited = new HashSet<RoomId> { start };
            Queue<RoomId> queue = new Queue<RoomId>();
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                RoomId current = queue.Dequeue();
                foreach (RoomId neighbor in _neighbors[current])
                {
                    if (visited.Add(neighbor))
                    {
                        queue.Enqueue(neighbor);
                    }
                }
            }

            RoomId[] result = new RoomId[visited.Count];
            visited.CopyTo(result);
            Array.Sort(result, static (left, right) => left.Value.CompareTo(right.Value));
            return result;
        }

        private RoomId[] GetNeighborArray(RoomId room)
        {
            if (!_neighbors.TryGetValue(room, out RoomId[]? adjacent))
            {
                throw new ArgumentException(
                    FormattableString.Invariant($"Room {room} is not part of this graph."),
                    nameof(room));
            }

            return adjacent;
        }
    }
}
