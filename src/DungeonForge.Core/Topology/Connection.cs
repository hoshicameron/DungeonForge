using System;
using DungeonForge.Core.Rooms;

namespace DungeonForge.Core.Topology
{
    /// <summary>
    /// An undirected passage between two rooms in the logical dungeon.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Endpoints are stored in ascending <see cref="RoomId"/> order, so a connection between rooms 1 and 4 is
    /// equal to the same connection declared as 4 and 1. Canonical ordering keeps duplicate detection,
    /// serialization, and comparisons independent of the order in which a generator discovered the edge.
    /// </para>
    /// <para>
    /// A connection states that two rooms are linked; it carries no geometry. Corridor shape, door placement,
    /// and width belong to the corridor and rasterization stages, which derive that geometry from the logical
    /// model plus configuration.
    /// </para>
    /// </remarks>
    public sealed record Connection
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Connection"/> class.
        /// </summary>
        /// <param name="id">Connection identifier, unique within its dungeon.</param>
        /// <param name="first">One endpoint.</param>
        /// <param name="second">The other endpoint.</param>
        /// <exception cref="ArgumentException">Thrown when both endpoints are the same room.</exception>
        public Connection(ConnectionId id, RoomId first, RoomId second)
        {
            if (first == second)
            {
                throw new ArgumentException("A connection must join two different rooms.", nameof(second));
            }

            Id = id;
            From = first.Value <= second.Value ? first : second;
            To = first.Value <= second.Value ? second : first;
        }

        /// <summary>
        /// Gets the connection identifier.
        /// </summary>
        public ConnectionId Id { get; }

        /// <summary>
        /// Gets the endpoint with the lower <see cref="RoomId"/> value.
        /// </summary>
        public RoomId From { get; }

        /// <summary>
        /// Gets the endpoint with the higher <see cref="RoomId"/> value.
        /// </summary>
        public RoomId To { get; }

        /// <summary>
        /// Determines whether the connection touches the supplied room.
        /// </summary>
        /// <param name="room">Room to test.</param>
        /// <returns><see langword="true"/> when <paramref name="room"/> is an endpoint.</returns>
        public bool Touches(RoomId room) => From == room || To == room;

        /// <summary>
        /// Returns the endpoint opposite the supplied room.
        /// </summary>
        /// <param name="room">One endpoint of this connection.</param>
        /// <returns>The other endpoint.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="room"/> is not an endpoint.</exception>
        public RoomId Other(RoomId room)
        {
            if (room == From)
            {
                return To;
            }

            if (room == To)
            {
                return From;
            }

            throw new ArgumentException("The room is not an endpoint of this connection.", nameof(room));
        }

        /// <summary>
        /// Returns a culture-independent representation of the connection.
        /// </summary>
        /// <returns>The formatted connection.</returns>
        public override string ToString() => FormattableString.Invariant($"{Id} {From}->{To}");
    }
}
