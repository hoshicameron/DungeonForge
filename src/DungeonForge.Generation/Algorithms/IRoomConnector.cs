using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using DungeonForge.Core.Rooms;
using DungeonForge.Core.Randomness;

namespace DungeonForge.Generation.Algorithms
{
    /// <summary>
    /// An undirected pair of rooms that should be connected.
    /// </summary>
    /// <remarks>
    /// Connectors decide topology, not geometry: the corridor that realises a link is created during rasterization.
    /// Endpoint order is preserved as produced; canonicalization happens when the <see cref="Core.Topology.Connection"/>
    /// is created.
    /// </remarks>
    public readonly record struct RoomLink
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="RoomLink"/> struct.
        /// </summary>
        /// <param name="first">One endpoint.</param>
        /// <param name="second">The other endpoint.</param>
        public RoomLink(RoomId first, RoomId second)
        {
            First = first;
            Second = second;
        }

        /// <summary>
        /// Gets one endpoint.
        /// </summary>
        public RoomId First { get; }

        /// <summary>
        /// Gets the other endpoint.
        /// </summary>
        public RoomId Second { get; }
    }

    /// <summary>
    /// Decides which rooms are connected.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Contract:
    /// </para>
    /// <list type="bullet">
    /// <item>Every returned link names two distinct rooms that exist in the supplied list.</item>
    /// <item>No link is returned twice, in either direction.</item>
    /// <item>The result is deterministic for a given input and random source.</item>
    /// <item>Whether the resulting graph is connected is the connector's responsibility to intend and validation's
    /// responsibility to confirm — connectors do not silently drop rooms.</item>
    /// </list>
    /// <para>
    /// Connectors receive rooms, not footprints, because topology decisions such as "nearest neighbour" or
    /// "shortest spanning tree" need positions and identifiers. They must not modify the rooms.
    /// </para>
    /// </remarks>
    public interface IRoomConnector
    {
        /// <summary>
        /// Gets the stable identifier of the connector.
        /// </summary>
        /// <remarks>
        /// Used as part of the assembly stage's identity; it also names the topology algorithm in diagnostics.
        /// </remarks>
        string Id { get; }

        /// <summary>
        /// Chooses links between rooms.
        /// </summary>
        /// <param name="rooms">Rooms to connect, in deterministic order.</param>
        /// <param name="random">Random source for this connector.</param>
        /// <returns>Links in a deterministic order.</returns>
        IReadOnlyList<RoomLink> Connect(IReadOnlyList<Room> rooms, IRandomSource random);
    }

    /// <summary>
    /// Connects rooms in identifier order, forming a path.
    /// </summary>
    /// <remarks>
    /// The minimal connector: it always yields a connected graph with <c>n - 1</c> links, which makes it useful as a
    /// baseline and as a fallback when a layout has no meaningful spatial structure. It ignores geometry, so the
    /// resulting corridors may cross the dungeon; MST-based connectivity (M4) is the intended default for real use.
    /// </remarks>
    public sealed class SequentialConnector : IRoomConnector
    {
        /// <inheritdoc />
        public string Id => "graph.sequential";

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
            for (var index = 1; index < rooms.Count; index++)
            {
                links.Add(new RoomLink(rooms[index - 1].Id, rooms[index].Id));
            }

            return new ReadOnlyCollection<RoomLink>(links);
        }
    }
}
