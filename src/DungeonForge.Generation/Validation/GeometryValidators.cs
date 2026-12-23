using System;
using DungeonForge.Core;
using DungeonForge.Core.Diagnostics;
using DungeonForge.Core.Geometry;

namespace DungeonForge.Generation.Validation
{
    /// <summary>
    /// Requires every room to lie inside the dungeon bounds.
    /// </summary>
    /// <remarks>
    /// A room outside the bounds cannot be rasterized, and the failure is silent unless something checks: the logical
    /// model deliberately permits it so that validation can describe a bad dungeon instead of refusing to build it.
    /// </remarks>
    public sealed class RoomBoundsValidator : IDungeonValidator
    {
        /// <summary>
        /// Diagnostic identifier for a room outside the dungeon bounds.
        /// </summary>
        public const string DiagnosticId = "validation.room-outside-bounds";

        /// <inheritdoc />
        public string Id => "validation.room-bounds";

        /// <inheritdoc />
        public void Validate(LogicalDungeon dungeon, GenerationSettings settings, DiagnosticBag diagnostics)
        {
            if (dungeon is null)
            {
                throw new ArgumentNullException(nameof(dungeon));
            }

            if (diagnostics is null)
            {
                throw new ArgumentNullException(nameof(diagnostics));
            }

            foreach (var room in dungeon.Rooms)
            {
                if (!dungeon.Bounds.Contains(room.Bounds))
                {
                    diagnostics.Add(
                        DiagnosticId,
                        DiagnosticSeverity.Error,
                        FormattableString.Invariant($"room:{room.Id.Value}"),
                        FormattableString.Invariant($"Room {room.Id.Value} {room.Bounds} is outside the dungeon bounds {dungeon.Bounds}."));
                }
            }
        }
    }

    /// <summary>
    /// Requires rooms to keep the configured spacing, which implies they never overlap.
    /// </summary>
    /// <remarks>
    /// Overlap is the hard failure; insufficient spacing is the softer one, and both are reported under the same
    /// identifier because the fix is the same — move a room.
    /// </remarks>
    public sealed class RoomSpacingValidator : IDungeonValidator
    {
        /// <summary>
        /// Diagnostic identifier for overlapping or too-close rooms.
        /// </summary>
        public const string DiagnosticId = "validation.room-overlap";

        /// <inheritdoc />
        public string Id => "validation.room-spacing";

        /// <inheritdoc />
        public void Validate(LogicalDungeon dungeon, GenerationSettings settings, DiagnosticBag diagnostics)
        {
            if (dungeon is null)
            {
                throw new ArgumentNullException(nameof(dungeon));
            }

            if (settings is null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            if (diagnostics is null)
            {
                throw new ArgumentNullException(nameof(diagnostics));
            }

            var rooms = dungeon.Rooms;
            for (var first = 0; first < rooms.Count; first++)
            {
                for (var second = first + 1; second < rooms.Count; second++)
                {
                    var separation = Separation(rooms[first].Bounds, rooms[second].Bounds);
                    if (separation >= settings.MinimumRoomSpacing)
                    {
                        continue;
                    }

                    var subject = FormattableString.Invariant($"room:{rooms[first].Id.Value},room:{rooms[second].Id.Value}");
                    var message = separation < 0
                        ? FormattableString.Invariant(
                            $"Rooms {rooms[first].Id.Value} {rooms[first].Bounds} and {rooms[second].Id.Value} {rooms[second].Bounds} overlap.")
                        : FormattableString.Invariant(
                            $"Rooms {rooms[first].Id.Value} and {rooms[second].Id.Value} are {separation} cell(s) apart but {settings.MinimumRoomSpacing} are required.");

                    diagnostics.Add(DiagnosticId, DiagnosticSeverity.Error, subject, message);
                }
            }
        }

        private static int Separation(GridRect first, GridRect second)
        {
            var horizontal = Math.Max(second.X - first.Right, first.X - second.Right);
            var vertical = Math.Max(second.Y - first.Bottom, first.Y - second.Bottom);
            return Math.Max(horizontal, vertical);
        }
    }
}
