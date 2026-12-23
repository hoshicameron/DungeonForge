using System;
using System.Collections.Generic;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Rooms;
using DungeonForge.Core.Topology;

namespace DungeonForge.Core
{
    /// <summary>
    /// The authoritative, engine-independent description of a dungeon: its extent, its rooms, and the
    /// connections between them.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This is the logical model that generation produces and that every later stage consumes. The grid
    /// representation used by tilemaps is derived from it and is never the state generation mutates
    /// (<c>DUNGEONFORGE_SPEC.md</c> §4).
    /// </para>
    /// <para>
    /// Instances are immutable. <see cref="Bounds"/> is the intended extent of the dungeon; rooms are not
    /// required to fit inside it and are not required to be disjoint. Those properties belong to validation,
    /// which reports violations instead of preventing them from being represented.
    /// </para>
    /// </remarks>
    public sealed class LogicalDungeon
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="LogicalDungeon"/> class.
        /// </summary>
        /// <param name="bounds">Intended extent of the dungeon.</param>
        /// <param name="rooms">Rooms of the dungeon.</param>
        /// <param name="connections">Connections between the rooms.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="bounds"/> is empty.</exception>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="rooms"/> or <paramref name="connections"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Thrown when the rooms or connections violate the structural rules documented on
        /// <see cref="DungeonGraph"/>.
        /// </exception>
        public LogicalDungeon(GridRect bounds, IReadOnlyList<Room> rooms, IReadOnlyList<Connection> connections)
        {
            if (bounds.IsEmpty)
            {
                throw new ArgumentException("Dungeon bounds must have a positive width and height.", nameof(bounds));
            }

            Bounds = bounds;
            Graph = new DungeonGraph(rooms, connections);
        }

        /// <summary>
        /// Gets the intended extent of the dungeon.
        /// </summary>
        public GridRect Bounds { get; }

        /// <summary>
        /// Gets the topology of the dungeon.
        /// </summary>
        public DungeonGraph Graph { get; }

        /// <summary>
        /// Gets the rooms of the dungeon, ordered by identifier.
        /// </summary>
        public IReadOnlyList<Room> Rooms => Graph.Rooms;

        /// <summary>
        /// Gets the connections of the dungeon, ordered by identifier.
        /// </summary>
        public IReadOnlyList<Connection> Connections => Graph.Connections;

        /// <summary>
        /// Returns a culture-independent summary of the dungeon.
        /// </summary>
        /// <returns>The formatted summary.</returns>
        public override string ToString() => FormattableString.Invariant(
            $"dungeon {Bounds} rooms={Graph.RoomCount} connections={Graph.ConnectionCount}");
    }
}
