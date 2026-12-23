using System.Collections.Generic;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Randomness;

namespace DungeonForge.Generation.Algorithms
{
    /// <summary>
    /// Produces room footprints inside a bounded space.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Contract:
    /// </para>
    /// <list type="bullet">
    /// <item>Every returned footprint lies inside <see cref="PlacementRequest.Bounds"/>.</item>
    /// <item>No two footprints overlap, and every pair is separated by at least
    /// <see cref="PlacementRequest.MinimumRoomSpacing"/> empty cells.</item>
    /// <item>Every footprint's width and height lie inside the requested ranges.</item>
    /// <item>The result is deterministic for a given request and random source.</item>
    /// <item>Implementations may return fewer rooms than <see cref="PlacementRequest.RoomCount"/> allows when the space
    /// cannot accommodate more; they never return more than the maximum. Reporting a shortfall is the caller's job,
    /// because only the pipeline knows whether a shortfall is fatal.</item>
    /// </list>
    /// <para>
    /// A placer decides geometry only. Room identifiers and roles are assigned later, which keeps role assignment
    /// independent of how a room came to exist (<c>DUNGEONFORGE_SPEC.md</c> §7.2).
    /// </para>
    /// </remarks>
    public interface IRoomPlacer
    {
        /// <summary>
        /// Gets the stable identifier of the placer.
        /// </summary>
        /// <remarks>
        /// Used as the pipeline stage identifier, so it seeds the placer's random stream.
        /// </remarks>
        string Id { get; }

        /// <summary>
        /// Places rooms.
        /// </summary>
        /// <param name="request">Space and size limits.</param>
        /// <param name="random">Random source for this placer.</param>
        /// <returns>Footprints in a deterministic order.</returns>
        IReadOnlyList<GridRect> Place(PlacementRequest request, IRandomSource random);
    }
}
