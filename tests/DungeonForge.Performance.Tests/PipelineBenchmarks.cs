using System;
using BenchmarkDotNet.Attributes;
using DungeonForge.Core;
using DungeonForge.Core.Geometry;
using DungeonForge.Generation;
using DungeonForge.Generation.Algorithms;
using DungeonForge.Generation.Presentation;
using DungeonForge.Generation.Rasterization;
using DungeonForge.Serialization;

namespace DungeonForge.Performance.Tests;

/// <summary>
/// End-to-end costs of generation, rasterization, and serialization.
/// </summary>
/// <remarks>
/// These measure the whole pipeline rather than one algorithm, because that is the number a game actually pays when it
/// loads a level. Algorithm-level numbers belong next to the algorithms, and the point of measuring before optimizing
/// is to know which of these three dominates.
/// </remarks>
[MemoryDiagnoser]
public class PipelineBenchmarks
{
    private GenerationSettings _small = null!;
    private GenerationSettings _large = null!;
    private DungeonGenerator _generator = null!;
    private DungeonGenerator _largeGenerator = null!;
    private DungeonJsonSerializer _serializer = null!;
    private DungeonDocument _document = null!;
    private LogicalDungeon _dungeon = null!;
    private TileGrid _grid = null!;
    private string _json = null!;

    /// <summary>
    /// Prepares the shared inputs.
    /// </summary>
    [GlobalSetup]
    public void Setup()
    {
        _small = new GenerationSettings(
            12345UL,
            new GridRect(0, 0, 64, 48),
            new IntRange(8, 10),
            new IntRange(4, 7),
            new IntRange(4, 7));

        _large = new GenerationSettings(
            12345UL,
            new GridRect(0, 0, 200, 160),
            new IntRange(40, 50),
            new IntRange(5, 10),
            new IntRange(5, 10));

        _generator = DungeonGenerator.CreateBsp(_small);
        _largeGenerator = DungeonGenerator.CreateBsp(_large);

        var result = _generator.Generate();
        _dungeon = result.Dungeon ?? throw new InvalidOperationException("The benchmark seed must generate.");
        _serializer = new DungeonJsonSerializer();
        _document = new DungeonDocument(result.Version, result.Settings, _dungeon);
        _grid = new CorridorRasterizer().Rasterize(_dungeon, new RasterizationSettings());
        _json = _serializer.Serialize(_document);
    }

    /// <summary>
    /// Measures a small BSP generation.
    /// </summary>
    /// <returns>The result, so it is not optimized away.</returns>
    [Benchmark(Baseline = true)]
    public GenerationResult GenerateSmall() => _generator.Generate();

    /// <summary>
    /// Measures a large BSP generation.
    /// </summary>
    /// <returns>The result.</returns>
    [Benchmark]
    public GenerationResult GenerateLarge() => _largeGenerator.Generate();

    /// <summary>
    /// Measures rasterizing an already generated dungeon.
    /// </summary>
    /// <returns>The grid.</returns>
    [Benchmark]
    public TileGrid Rasterize() => new CorridorRasterizer().Rasterize(_dungeon, new RasterizationSettings());

    /// <summary>
    /// Measures building a render plan from a rasterized dungeon.
    /// </summary>
    /// <returns>The plan.</returns>
    [Benchmark]
    public DungeonRenderPlan BuildRenderPlan() => DungeonRenderPlan.Create(_dungeon, _grid);

    /// <summary>
    /// Measures writing a document to JSON.
    /// </summary>
    /// <returns>The JSON text.</returns>
    [Benchmark]
    public string Serialize() => _serializer.Serialize(_document);

    /// <summary>
    /// Measures reading a document from JSON.
    /// </summary>
    /// <returns>The document.</returns>
    [Benchmark]
    public DungeonDocument Deserialize() => _serializer.Deserialize(_json);
}
