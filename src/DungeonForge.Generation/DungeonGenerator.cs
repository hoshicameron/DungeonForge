using System;
using DungeonForge.Generation.Algorithms;
using DungeonForge.Generation.Pipeline;
using DungeonForge.Generation.Stages;

namespace DungeonForge.Generation
{
    /// <summary>
    /// The ready-to-use entry point: a configured pipeline that turns settings into a dungeon.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This is a convenience wrapper, not an abstraction layer. It exists so the common case — "give me a dungeon for
    /// these settings" — does not require the caller to assemble four stages, and so samples, tests, and the Unity
    /// adapter all build the same pipeline. Callers who need a different composition use
    /// <see cref="GenerationPipeline"/> directly.
    /// </para>
    /// <para>
    /// A generator is immutable: settings are fixed at construction, so generating twice with the same generator
    /// produces the same dungeon. Use a new instance (or a new seed) to get a different layout.
    /// </para>
    /// </remarks>
    public sealed class DungeonGenerator
    {
        private readonly GenerationPipeline _pipeline;

        /// <summary>
        /// Initializes a new instance of the <see cref="DungeonGenerator"/> class.
        /// </summary>
        /// <param name="pipeline">Pipeline to run.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="pipeline"/> is <see langword="null"/>.</exception>
        public DungeonGenerator(GenerationPipeline pipeline)
        {
            _pipeline = pipeline ?? throw new ArgumentNullException(nameof(pipeline));
        }

        /// <summary>
        /// Gets the pipeline this generator runs.
        /// </summary>
        public GenerationPipeline Pipeline => _pipeline;

        /// <summary>
        /// Gets the configuration of the run.
        /// </summary>
        public GenerationSettings Settings => _pipeline.Settings;

        /// <summary>
        /// Creates a generator that places rooms by rejection sampling.
        /// </summary>
        /// <param name="settings">Configuration of the run.</param>
        /// <param name="placementSettings">Placer parameters; defaults are used when <see langword="null"/>.</param>
        /// <param name="connector">Connector for topology; a spanning tree with loops is used when <see langword="null"/>.</param>
        /// <param name="version">Generator version; defaults to <see cref="GeneratorVersion.Current"/>.</param>
        /// <returns>A generator with the random placement pipeline.</returns>
        public static DungeonGenerator CreateRandom(
            GenerationSettings settings,
            RandomPlacementSettings? placementSettings = null,
            IRoomConnector? connector = null,
            GeneratorVersion? version = null) =>
            Create(settings, new RandomRoomPlacer(placementSettings), connector, version);

        /// <summary>
        /// Creates a generator that places rooms by binary space partitioning.
        /// </summary>
        /// <param name="settings">Configuration of the run.</param>
        /// <param name="placementSettings">Placer parameters; defaults are used when <see langword="null"/>.</param>
        /// <param name="connector">Connector for topology; a spanning tree with loops is used when <see langword="null"/>.</param>
        /// <param name="version">Generator version; defaults to <see cref="GeneratorVersion.Current"/>.</param>
        /// <returns>A generator with the BSP pipeline.</returns>
        public static DungeonGenerator CreateBsp(
            GenerationSettings settings,
            BspPlacementSettings? placementSettings = null,
            IRoomConnector? connector = null,
            GeneratorVersion? version = null) =>
            Create(settings, new BspRoomPlacer(placementSettings), connector, version);

        /// <summary>
        /// Creates a generator from an explicit placer and connector.
        /// </summary>
        /// <param name="settings">Configuration of the run.</param>
        /// <param name="placer">Room placer.</param>
        /// <param name="connector">Connector for topology; a spanning tree with loops is used when <see langword="null"/>.</param>
        /// <param name="version">Generator version; defaults to <see cref="GeneratorVersion.Current"/>.</param>
        /// <returns>A generator with the supplied algorithms.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="settings"/> or <paramref name="placer"/> is <see langword="null"/>.</exception>
        public static DungeonGenerator Create(
            GenerationSettings settings,
            IRoomPlacer placer,
            IRoomConnector? connector = null,
            GeneratorVersion? version = null)
        {
            if (settings is null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            if (placer is null)
            {
                throw new ArgumentNullException(nameof(placer));
            }

            var pipeline = GenerationPipeline
                .Create(settings, version)
                .Then(new RoomPlacementStage(placer))
                .Then(new DungeonAssemblyStage(connector ?? DefaultConnector()))
                .Then(new GenerationResultStage())
                .Build();

            return new DungeonGenerator(pipeline);
        }

        /// <summary>
        /// Creates a generator that places rooms where a cellular automaton finds open space.
        /// </summary>
        /// <param name="settings">Configuration of the run.</param>
        /// <param name="placementSettings">Automaton parameters; defaults are used when <see langword="null"/>.</param>
        /// <param name="connector">Connector for topology; a spanning tree with loops is used when <see langword="null"/>.</param>
        /// <param name="version">Generator version; defaults to <see cref="GeneratorVersion.Current"/>.</param>
        /// <returns>A generator with the cellular automata pipeline.</returns>
        public static DungeonGenerator CreateCellularAutomata(
            GenerationSettings settings,
            CellularAutomataSettings? placementSettings = null,
            IRoomConnector? connector = null,
            GeneratorVersion? version = null) =>
            Create(settings, new CellularAutomataRoomPlacer(placementSettings), connector, version);

        /// <summary>
        /// Creates a generator that places rooms along a random walk.
        /// </summary>
        /// <param name="settings">Configuration of the run.</param>
        /// <param name="placementSettings">Walker parameters; defaults are used when <see langword="null"/>.</param>
        /// <param name="connector">Connector for topology; a spanning tree with loops is used when <see langword="null"/>.</param>
        /// <param name="version">Generator version; defaults to <see cref="GeneratorVersion.Current"/>.</param>
        /// <returns>A generator with the random walk pipeline.</returns>
        public static DungeonGenerator CreateRandomWalk(
            GenerationSettings settings,
            RandomWalkSettings? placementSettings = null,
            IRoomConnector? connector = null,
            GeneratorVersion? version = null) =>
            Create(settings, new RandomWalkRoomPlacer(placementSettings), connector, version);

        /// <summary>
        /// Creates the default connector: a minimum spanning tree with redundant links.
        /// </summary>
        /// <returns>A connector that guarantees reachability and adds loops.</returns>
        public static IRoomConnector DefaultConnector() => new LoopConnector(new MinimumSpanningTreeConnector());

        /// <summary>
        /// Runs the pipeline.
        /// </summary>
        /// <returns>The generation result; check <see cref="GenerationResult.Succeeded"/> before using the dungeon.</returns>
        public GenerationResult Generate() => _pipeline.Execute();
    }
}
