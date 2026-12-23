using System;
using DungeonForge.Core;
using DungeonForge.Core.Diagnostics;

namespace DungeonForge.Generation.Validation
{
    /// <summary>
    /// Requires every room to be reachable from every other room.
    /// </summary>
    public sealed class ConnectivityValidator : IDungeonValidator
    {
        /// <summary>
        /// Diagnostic identifier for a disconnected dungeon.
        /// </summary>
        public const string DiagnosticId = "validation.disconnected";

        /// <inheritdoc />
        public string Id => "validation.connectivity";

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

            var components = dungeon.Graph.GetConnectedComponents();
            if (components.Count <= 1)
            {
                return;
            }

            diagnostics.Add(
                DiagnosticId,
                DiagnosticSeverity.Error,
                "dungeon",
                FormattableString.Invariant(
                    $"The dungeon has {components.Count} disconnected components; every room must be reachable."));
        }
    }

    /// <summary>
    /// Requires the room count to lie inside the configured range.
    /// </summary>
    /// <remarks>
    /// Placement may legitimately return fewer rooms than requested, but the result must not be reported as a success:
    /// a designer asked for at least N rooms and got fewer.
    /// </remarks>
    public sealed class RoomCountValidator : IDungeonValidator
    {
        /// <summary>
        /// Diagnostic identifier for a room count outside the configured range.
        /// </summary>
        public const string DiagnosticId = "validation.room-count";

        /// <inheritdoc />
        public string Id => "validation.room-count";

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

            var count = dungeon.Rooms.Count;
            if (count >= settings.RoomCount.Min && count <= settings.RoomCount.Max)
            {
                return;
            }

            diagnostics.Add(
                DiagnosticId,
                DiagnosticSeverity.Error,
                "dungeon",
                FormattableString.Invariant(
                    $"The dungeon has {count} room(s) but the configuration allows {settings.RoomCount.Min} to {settings.RoomCount.Max}."));
        }
    }
}
