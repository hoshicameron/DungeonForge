using System;
using System.Collections.Generic;
using DungeonForge.Core;
using DungeonForge.Core.Diagnostics;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Rooms;
using DungeonForge.Generation.Algorithms;
using DungeonForge.Generation.Pipeline;

namespace DungeonForge.Generation.Stages
{
    /// <summary>
    /// Turns room footprints into a logical dungeon: assigns identifiers, assigns a provisional role, and asks a
    /// connector for topology.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Identifiers are assigned in footprint order, so they are deterministic for a given placer and seed. Every room
    /// starts as <see cref="RoomRole.Normal"/>; semantic roles are assigned by a later stage, which keeps role policy
    /// separate from geometry and topology (<c>DUNGEONFORGE_SPEC.md</c> §7.2).
    /// </para>
    /// <para>
    /// The stage does not decide whether the result is good: it builds what the algorithms produced. Validation is a
    /// separate stage and a separate responsibility (§8).
    /// </para>
    /// </remarks>
    public sealed class DungeonAssemblyStage : IPipelineStage<IReadOnlyList<GridRect>, LogicalDungeon>
    {
        /// <summary>
        /// Diagnostic reported when the connector produced fewer links than the room count requires for connectivity.
        /// </summary>
        public const string UnderConnectedDiagnosticId = "topology.under-connected";

        private readonly IRoomConnector _connector;

        /// <summary>
        /// Initializes a new instance of the <see cref="DungeonAssemblyStage"/> class.
        /// </summary>
        /// <param name="connector">Connector that decides topology.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="connector"/> is <see langword="null"/>.</exception>
        public DungeonAssemblyStage(IRoomConnector connector)
        {
            _connector = connector ?? throw new ArgumentNullException(nameof(connector));
        }

        /// <inheritdoc />
        public string Id => "topology.assembly";

        /// <summary>
        /// Gets the connector this stage delegates to.
        /// </summary>
        public IRoomConnector Connector => _connector;

        /// <inheritdoc />
        public LogicalDungeon Execute(IReadOnlyList<GridRect> input, StageContext context)
        {
            if (input is null)
            {
                throw new ArgumentNullException(nameof(input));
            }

            if (context is null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            var builder = new LogicalDungeonBuilder(context.Settings.Bounds);
            var rooms = new List<Room>(input.Count);
            foreach (var footprint in input)
            {
                var room = new Room(new RoomId(builder.RoomCount), footprint, RoomRole.Normal);
                builder.AddRoom(room);
                rooms.Add(room);
            }

            foreach (var link in _connector.Connect(rooms, context.Random))
            {
                builder.Connect(link.First, link.Second);
            }

            var dungeon = builder.Build();

            if (dungeon.Rooms.Count > 1 && dungeon.Graph.GetConnectedComponents().Count > 1)
            {
                context.Diagnostics.Add(
                    UnderConnectedDiagnosticId,
                    DiagnosticSeverity.Error,
                    "dungeon",
                    FormattableString.Invariant(
                        $"Connector '{_connector.Id}' left the dungeon in {dungeon.Graph.GetConnectedComponents().Count} components."));
            }

            return dungeon;
        }
    }
}
