using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using DungeonForge.Core.Diagnostics;
using DungeonForge.Core.Geometry;
using DungeonForge.Generation.Algorithms;
using DungeonForge.Generation.Pipeline;

namespace DungeonForge.Generation.Stages
{
    /// <summary>
    /// Turns run configuration into room footprints using a room placer.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The stage is a thin adapter: it converts configuration into a <see cref="PlacementRequest"/>, delegates to the
    /// placer, and reports a shortfall when fewer rooms were placed than the configuration requires. That division keeps
    /// the placer free of policy and the policy free of geometry.
    /// </para>
    /// <para>
    /// The stage identifier is the placer's identifier, so swapping placers changes the random stream as well as the
    /// algorithm — which is correct, because both change the output.
    /// </para>
    /// </remarks>
    public sealed class RoomPlacementStage : IPipelineStage<GenerationSettings, IReadOnlyList<GridRect>>
    {
        /// <summary>
        /// Diagnostic reported when the placer produced fewer rooms than the configuration permits at minimum.
        /// </summary>
        public const string ShortfallDiagnosticId = "layout.room-shortfall";

        private readonly IRoomPlacer _placer;

        /// <summary>
        /// Initializes a new instance of the <see cref="RoomPlacementStage"/> class.
        /// </summary>
        /// <param name="placer">Placer to delegate to.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="placer"/> is <see langword="null"/>.</exception>
        public RoomPlacementStage(IRoomPlacer placer)
        {
            _placer = placer ?? throw new ArgumentNullException(nameof(placer));
        }

        /// <inheritdoc />
        public string Id => _placer.Id;

        /// <summary>
        /// Gets the placer this stage delegates to.
        /// </summary>
        public IRoomPlacer Placer => _placer;

        /// <inheritdoc />
        public IReadOnlyList<GridRect> Execute(GenerationSettings settings, StageContext context)
        {
            if (settings is null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            if (context is null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            var footprints = _placer.Place(PlacementRequest.FromSettings(settings), context.Random);
            var rooms = new ReadOnlyCollection<GridRect>(new List<GridRect>(footprints));

            if (rooms.Count < settings.RoomCount.Min)
            {
                context.Diagnostics.Add(
                    ShortfallDiagnosticId,
                    DiagnosticSeverity.Error,
                    "dungeon",
                    FormattableString.Invariant(
                        $"Placed {rooms.Count} room(s) but the configuration requires at least {settings.RoomCount.Min}."));
            }

            return rooms;
        }
    }
}
