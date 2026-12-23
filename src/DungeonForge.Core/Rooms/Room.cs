using System;
using DungeonForge.Core.Geometry;

namespace DungeonForge.Core.Rooms
{
    /// <summary>
    /// A room in the logical dungeon: an identifier, an axis-aligned footprint, and a semantic role.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Instances are immutable. Pipeline stages that change a room's role produce a new instance through
    /// <see cref="WithRole"/> rather than mutating shared state, which keeps stage outputs independent and
    /// makes results safe to compare and cache.
    /// </para>
    /// <para>
    /// The footprint is not required to lie inside the dungeon bounds and rooms are not required to be
    /// disjoint. Those are properties of a produced dungeon, checked by validation, not by the model.
    /// </para>
    /// </remarks>
    public sealed record Room
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Room"/> class.
        /// </summary>
        /// <param name="id">Room identifier, unique within its dungeon.</param>
        /// <param name="bounds">Footprint of the room.</param>
        /// <param name="role">Semantic role.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="bounds"/> is empty.</exception>
        public Room(RoomId id, GridRect bounds, RoomRole role)
        {
            if (bounds.IsEmpty)
            {
                throw new ArgumentException("Room bounds must have a positive width and height.", nameof(bounds));
            }

            Id = id;
            Bounds = bounds;
            Role = role;
        }

        /// <summary>
        /// Gets the room identifier.
        /// </summary>
        public RoomId Id { get; }

        /// <summary>
        /// Gets the footprint of the room.
        /// </summary>
        public GridRect Bounds { get; }

        /// <summary>
        /// Gets the semantic role.
        /// </summary>
        public RoomRole Role { get; }

        /// <summary>
        /// Returns a copy of this room with a different role.
        /// </summary>
        /// <param name="role">Replacement role.</param>
        /// <returns>A new room with the same identifier and footprint.</returns>
        public Room WithRole(RoomRole role) => new(Id, Bounds, role);

        /// <summary>
        /// Returns a culture-independent representation of the room.
        /// </summary>
        /// <returns>The formatted room.</returns>
        public override string ToString() =>
            FormattableString.Invariant($"{Id} {Bounds} role={Role.Key}");
    }
}
