using System;
using BenchmarkDotNet.Attributes;
using DungeonForge.Core;
using DungeonForge.Core.Geometry;
using DungeonForge.Generation;
using DungeonForge.Generation.Presentation;
using DungeonForge.Generation.Rasterization;
using DungeonForge.Serialization;

namespace DungeonForge.Performance.Tests;

/// <summary>
/// End-to-end costs of generation, rasterization, plan construction, and serialization at three dungeon sizes.
/// </summary>
/// <remarks>
/// <para>
/// These measure the whole pipeline rather than one algorithm, because that is the number a game actually pays when it
/// loads a level. Algorithm-level numbers belong next to the algorithms, and the point of measuring before optimizing
/// is to know which of these stages dominates.
/// </para>
/// <para>
/// The sizes are the ones the v1.0.0 audit asked for (AUD-010): a small level (64×48), a large one (200×160), and a
/// world-sized 800×600 grid, which is where rasterization cost used to hide. The v1.0.0 benchmark only measured the
/// small size, so the 6× cost of rasterization at large sizes was invisible.
/// </para>
/// </remarks>
[MemoryDiagnoser]
public class PipelineBenchmarks
{
    private GenerationSettings _settings = null!;
    private DungeonGenerator _generator = null!;
    private LogicalDungeon _dungeon = null!;
    private TileGrid _grid = null!;
    private DungeonJsonSerializer _serializer = null!;
    private DungeonDocument _document = null!;
    private string _json = null!;
    private RasterizationSettings _rasterization = null!;

    /// <summary>
    /// Gets or sets the width of the dungeon, in cells; the height is three quarters of it.
    /// </summary>
    [Params(64, 200, 800)]
    public int Width { get; set; }

    private GridRect Bounds => new(0, 0, Width, (Width * 3) / 4);

    /// <summary>
    /// Prepares the shared inputs.
    /// </summary>
    [GlobalSetup]
    public void Setup()
    {
        var roomCount = Math.Max(8, (Width * Width) / 640);
        _settings = new GenerationSettings(
            12345UL,
            Bounds,
            new IntRange(roomCount, roomCount + 2),
            new IntRange(4, 8),
            new IntRange(4, 8));

        _generator = DungeonGenerator.CreateBsp(_settings);
        _rasterization = new RasterizationSettings();

        var result = _generator.Generate();
        _dungeon = result.Dungeon ?? throw new InvalidOperationException("The benchmark seed must generate.");
        _grid = new CorridorRasterizer().Rasterize(_dungeon, _rasterization);
        _serializer = new DungeonJsonSerializer();
        _document = new DungeonDocument(result.Version, result.Settings, _dungeon);
        _json = _serializer.Serialize(_document);
    }

    /// <summary>
    /// Measures room placement, topology, role assignment, and validation.
    /// </summary>
    /// <returns>The result, so it is not optimized away.</returns>
    [Benchmark(Baseline = true)]
    public GenerationResult Generate() => _generator.Generate();

    /// <summary>
    /// Measures rasterizing an already generated dungeon.
    /// </summary>
    /// <returns>The grid.</returns>
    [Benchmark]
    public TileGrid Rasterize() => new CorridorRasterizer().Rasterize(_dungeon, _rasterization);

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

    /// <summary>
    /// Measures what a game pays on level load: generate, rasterize, and build the plan.
    /// </summary>
    /// <returns>The plan.</returns>
    [Benchmark]
    public DungeonRenderPlan FullPipeline()
    {
        var result = _generator.Generate();
        var dungeon = result.Dungeon ?? throw new InvalidOperationException("The benchmark seed must generate.");
        var grid = new CorridorRasterizer().Rasterize(dungeon, _rasterization);
        return DungeonRenderPlan.Create(dungeon, grid);
    }
}
