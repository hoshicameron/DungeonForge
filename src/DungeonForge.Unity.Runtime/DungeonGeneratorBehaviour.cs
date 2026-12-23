using DungeonForge.Core;
using DungeonForge.Core.Diagnostics;
using DungeonForge.Generation;
using DungeonForge.Generation.Algorithms;
using DungeonForge.Generation.Presentation;
using DungeonForge.Generation.Rasterization;
using UnityEngine;

namespace DungeonForge.Unity.Runtime
{
    /// <summary>
    /// Generates a dungeon at runtime from a settings asset and exposes the result to the scene.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This component is an adapter, not a generator: it reads inspector values, calls the engine-independent library,
    /// and keeps the result. Everything that decides what a dungeon looks like happens in
    /// <c>DungeonForge.Generation</c>, which is why this class has no algorithms in it.
    /// </para>
    /// <para>
    /// Generation happens once, in <see cref="Start"/>, unless <see cref="GenerateOnStart"/> is off, in which case the
    /// game calls <see cref="Generate()"/> when it wants a dungeon. It never generates in <see cref="Update"/>: a
    /// per-frame generation would be a per-frame allocation of an entire dungeon.
    /// </para>
    /// </remarks>
    [AddComponentMenu("DungeonForge/Dungeon Generator")]
    public sealed class DungeonGeneratorBehaviour : MonoBehaviour
    {
        [Tooltip("Configuration asset. Required.")]
        [SerializeField]
        private DungeonGenerationSettings? settings = null!;

        [Tooltip("Generate once when the scene starts.")]
        [SerializeField]
        private bool generateOnStart = true;

        /// <summary>
        /// Gets or sets the rasterizer used after a successful generation.
        /// </summary>
        public IDungeonRasterizer Rasterizer { get; set; } = new CorridorRasterizer();

        /// <summary>
        /// Gets the last generation result, including diagnostics when it failed.
        /// </summary>
        public GenerationResult? Result { get; private set; }

        /// <summary>
        /// Gets the last generated dungeon, or <see langword="null"/> when generation has not succeeded.
        /// </summary>
        /// <remarks>
        /// A failed result can still carry the dungeon it rejected, so that a caller can inspect what went wrong. That
        /// dungeon is not usable output, which is why this property reports <see langword="null"/> unless the result
        /// succeeded; <see cref="Result"/> is where the rejected attempt remains available.
        /// </remarks>
        public LogicalDungeon? Dungeon => Result is { Succeeded: true } ? Result.Dungeon : null;

        /// <summary>
        /// Gets the rasterized grid of the last successful generation.
        /// </summary>
        public TileGrid? Grid { get; private set; }

        /// <summary>
        /// Gets the render plan of the last successful generation.
        /// </summary>
        public DungeonRenderPlan? Plan { get; private set; }

        /// <summary>
        /// Gets the settings asset, for editor tooling.
        /// </summary>
        public DungeonGenerationSettings? Settings => settings;

        /// <summary>
        /// Generates with the seed from the settings asset.
        /// </summary>
        /// <returns><see langword="true"/> when a dungeon was produced.</returns>
        public bool Generate()
        {
            if (settings == null)
            {
                Debug.LogError("DungeonGeneratorBehaviour has no settings asset assigned.", this);
                return false;
            }

            return Generate(settings.ToGenerationSettings());
        }

        /// <summary>
        /// Generates with a specific seed, keeping every other inspector value.
        /// </summary>
        /// <param name="seed">Seed to use.</param>
        /// <returns><see langword="true"/> when a dungeon was produced.</returns>
        public bool Generate(ulong seed) => settings != null && Generate(settings.ToGenerationSettings().WithSeed(seed));

        /// <summary>
        /// Generates, rasterizes, and builds the render plan.
        /// </summary>
        /// <param name="generationSettings">Configuration to generate with.</param>
        /// <returns><see langword="true"/> when a dungeon was produced.</returns>
        public bool Generate(GenerationSettings generationSettings)
        {
            if (settings == null)
            {
                Debug.LogError("DungeonGeneratorBehaviour has no settings asset assigned.", this);
                return false;
            }

            var result = CreateGenerator(generationSettings, settings.Placer).Generate();
            Result = result;

            foreach (var diagnostic in result.Diagnostics)
            {
                Log(diagnostic);
            }

            if (!result.Succeeded || result.Dungeon == null)
            {
                Grid = null;
                Plan = null;
                return false;
            }

            var grid = Rasterizer.Rasterize(result.Dungeon, settings.ToRasterizationSettings());
            Grid = grid;
            Plan = DungeonRenderPlan.Create(result.Dungeon, grid);
            return true;
        }

        /// <summary>
        /// Clears the last result.
        /// </summary>
        public void Clear()
        {
            Result = null;
            Grid = null;
            Plan = null;
        }

        /// <summary>
        /// Creates the generator for a strategy.
        /// </summary>
        /// <param name="generationSettings">Configuration.</param>
        /// <param name="placer">Layout strategy.</param>
        /// <returns>A generator.</returns>
        public static DungeonGenerator CreateGenerator(GenerationSettings generationSettings, DungeonPlacerKind placer) =>
            placer switch
            {
                DungeonPlacerKind.Random => DungeonGenerator.CreateRandom(generationSettings),
                DungeonPlacerKind.CellularAutomata => DungeonGenerator.CreateCellularAutomata(generationSettings),
                DungeonPlacerKind.RandomWalk => DungeonGenerator.CreateRandomWalk(generationSettings),
                _ => DungeonGenerator.CreateBsp(generationSettings),
            };

        private void Start()
        {
            if (generateOnStart)
            {
                Generate();
            }
        }

        private void Log(Diagnostic diagnostic)
        {
            if (diagnostic.Severity == DiagnosticSeverity.Error)
            {
                Debug.LogError(diagnostic.ToString(), this);
            }
            else if (diagnostic.Severity == DiagnosticSeverity.Warning)
            {
                Debug.LogWarning(diagnostic.ToString(), this);
            }
        }
    }
}
