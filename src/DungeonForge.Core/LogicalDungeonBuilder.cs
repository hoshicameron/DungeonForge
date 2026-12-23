using System;
using System.Collections.Generic;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Rooms;
using DungeonForge.Core.Topology;

namespace DungeonForge.Core
{
    /// <summary>
    /// Builds a <see cref="LogicalDungeon"/> incrementally, assigning identifiers in insertion order.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Generation stages add rooms and connections while they work and call <see cref="Build"/> when the layout
    /// is complete. Identifier assignment follows insertion order, so the same sequence of builder calls always
    /// produces the same identifiers — a prerequisite for deterministic output.
    /// </para>
    /// <para>
    /// <see cref="Build"/> takes a snapshot: later builder calls do not modify dungeons that were already built.
    /// </para>
    /// </remarks>
    public sealed class LogicalDungeonBuilder
    {
        private readonly GridRect _bounds;
        private readonly List<Room> _rooms = new List<Room>();
        private readonly List<Connection> _connections = new List<Connection>();
        private readonly HashSet<RoomId> _roomIds = new HashSet<RoomId>();
        private readonly HashSet<(RoomId First, RoomId Second)> _edges = new HashSet<(RoomId First, RoomId Second)>();
        private int _nextRoomId;
        private int _nextConnectionId;

        /// <summary>
        /// Initializes a new instance of the <see cref="LogicalDungeonBuilder"/> class.
        /// </summary>
        /// <param name="bounds">Intended extent of the dungeon.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="bounds"/> is empty.</exception>
        public LogicalDungeonBuilder(GridRect bounds)
        {
            if (bounds.IsEmpty)
            {
                throw new ArgumentException("Dungeon bounds must have a positive width and height.", nameof(bounds));
            }

            _bounds = bounds;
        }

        /// <summary>
        /// Gets the number of rooms added so far.
        /// </summary>
        public int RoomCount => _rooms.Count;

        /// <summary>
        /// Gets the number of connections added so far.
        /// </summary>
        public int ConnectionCount => _connections.Count;

        /// <summary>
        /// Adds a room, assigning the next available identifier.
        /// </summary>
        /// <param name="bounds">Footprint of the room.</param>
        /// <param name="role">Semantic role; defaults to <see cref="RoomRole.Normal"/>.</param>
        /// <returns>The identifier assigned to the room.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="bounds"/> is empty.</exception>
        public RoomId AddRoom(GridRect bounds, RoomRole role = default)
        {
            RoomId id = new RoomId(_nextRoomId);
            Room room = new Room(id, bounds, role.IsEmpty ? RoomRole.Normal : role);
            _rooms.Add(room);
            _roomIds.Add(id);
            _nextRoomId++;
            return id;
        }

        /// <summary>
        /// Adds a room with an explicit identifier and footprint, such as a room copied from another dungeon.
        /// </summary>
        /// <param name="room">Room to add.</param>
        /// <returns>The identifier of the added room.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="room"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Thrown when a room with the same identifier already exists.</exception>
        public RoomId AddRoom(Room room)
        {
            if (room is null)
            {
                throw new ArgumentNullException(nameof(room));
            }

            if (!_roomIds.Add(room.Id))
            {
                throw new ArgumentException(
                    FormattableString.Invariant($"A room with identifier {room.Id} was already added."),
                    nameof(room));
            }

            _rooms.Add(room);
            if (room.Id.Value >= _nextRoomId)
            {
                _nextRoomId = room.Id.Value + 1;
            }

            return room.Id;
        }

        /// <summary>
        /// Connects two rooms, assigning the next available connection identifier.
        /// </summary>
        /// <param name="first">One endpoint.</param>
        /// <param name="second">The other endpoint.</param>
        /// <returns>The identifier assigned to the connection.</returns>
        /// <exception cref="ArgumentException">
        /// Thrown when either room has not been added, when both endpoints are the same room, or when the rooms
        /// are already connected.
        /// </exception>
        public ConnectionId Connect(RoomId first, RoomId second)
        {
            if (!_roomIds.Contains(first))
            {
                throw new ArgumentException(
                    FormattableString.Invariant($"Room {first} has not been added to this dungeon."),
                    nameof(first));
            }

            if (!_roomIds.Contains(second))
            {
                throw new ArgumentException(
                    FormattableString.Invariant($"Room {second} has not been added to this dungeon."),
                    nameof(second));
            }

            if (first == second)
            {
                throw new ArgumentException("A connection must join two different rooms.", nameof(second));
            }

            (RoomId First, RoomId Second) edge = first.Value <= second.Value ? (first, second) : (second, first);
            if (!_edges.Add(edge))
            {
                throw new ArgumentException(
                    FormattableString.Invariant($"Rooms {first} and {second} are already connected."),
                    nameof(second));
            }

            ConnectionId id = new ConnectionId(_nextConnectionId);
            _connections.Add(new Connection(id, first, second));
            _nextConnectionId++;
            return id;
        }

        /// <summary>
        /// Creates an immutable snapshot of the dungeon built so far.
        /// </summary>
        /// <returns>The logical dungeon.</returns>
        public LogicalDungeon Build() => new LogicalDungeon(_bounds, _rooms, _connections);
    }
}
