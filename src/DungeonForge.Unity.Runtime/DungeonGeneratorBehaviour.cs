using System;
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
        /// <remarks>
        /// Never throws for a bad configuration: inspector values are data, not code, so an invalid range is reported as
        /// an error diagnostic and the call returns <see langword="false"/> (AUD-004).
        /// </remarks>
        public bool Generate()
        {
            if (!TryReadSettings(out var generationSettings, out var rasterizationSettings))
            {
                return false;
            }

            return Generate(generationSettings, rasterizationSettings);
        }

        /// <summary>
        /// Generates with a specific seed, keeping every other inspector value.
        /// </summary>
        /// <param name="seed">Seed to use.</param>
        /// <returns><see langword="true"/> when a dungeon was produced.</returns>
        /// <remarks>Never throws for a bad configuration; see <see cref="Generate()"/>.</remarks>
        public bool Generate(ulong seed)
        {
            if (!TryReadSettings(out var generationSettings, out var rasterizationSettings))
            {
                return false;
            }

            return Generate(generationSettings.WithSeed(seed), rasterizationSettings);
        }

        /// <summary>
        /// Generates, rasterizes, and builds the render plan with explicit settings.
        /// </summary>
        /// <param name="generationSettings">Configuration to generate with.</param>
        /// <param name="rasterizationSettings">Rasterization to apply; the settings asset's values are used when null.</param>
        /// <returns><see langword="true"/> when a dungeon was produced.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="generationSettings"/> is null.</exception>
        public bool Generate(GenerationSettings generationSettings, RasterizationSettings? rasterizationSettings = null)
        {
            if (generationSettings is null)
            {
                throw new ArgumentNullException(nameof(generationSettings));
            }

            if (settings == null)
            {
                Debug.LogError("DungeonGeneratorBehaviour has no settings asset assigned.", this);
                return false;
            }

            if (rasterizationSettings is null)
            {
                if (!TryReadSettings(out _, out rasterizationSettings))
                {
                    return false;
                }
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

            var grid = Rasterizer.Rasterize(result.Dungeon, rasterizationSettings!);
            Grid = grid;
            Plan = DungeonRenderPlan.Create(result.Dungeon, grid);
            return true;
        }

        /// <summary>
        /// Reads and validates the settings asset.
        /// </summary>
        /// <param name="generationSettings">Library configuration, when valid.</param>
        /// <param name="rasterizationSettings">Rasterization configuration, when valid.</param>
        /// <returns><see langword="true"/> when the asset is present and valid.</returns>
        private bool TryReadSettings(
            out GenerationSettings generationSettings,
            out RasterizationSettings? rasterizationSettings)
        {
            generationSettings = null!;
            rasterizationSettings = null;

            if (settings == null)
            {
                Debug.LogError("DungeonGeneratorBehaviour has no settings asset assigned.", this);
                return false;
            }

            if (settings.TryCreateSettings(out var generation, out var rasterization, out var problems))
            {
                generationSettings = generation!;
                rasterizationSettings = rasterization;
                return true;
            }

            foreach (var diagnostic in problems)
            {
                Log(diagnostic);
            }

            Clear();
            return false;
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
