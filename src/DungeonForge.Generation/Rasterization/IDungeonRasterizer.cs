using DungeonForge.Core;

namespace DungeonForge.Generation.Rasterization
{
    /// <summary>
    /// Converts a logical dungeon into a tile grid.
    /// </summary>
    /// <remarks>
    /// Rasterization is reproducible from the logical model plus configuration alone
    /// (<c>DUNGEONFORGE_SPEC.md</c> §4.2): an implementation must be deterministic and must not consult a random source,
    /// because two runs of the same dungeon that produce different grids would make the grid an authority in practice.
    /// </remarks>
    public interface IDungeonRasterizer
    {
        /// <summary>
        /// Gets the stable identifier of the rasterizer.
        /// </summary>
        string Id { get; }

        /// <summary>
        /// Rasterizes a dungeon.
        /// </summary>
        /// <param name="dungeon">Dungeon to rasterize.</param>
        /// <param name="settings">Rasterization parameters.</param>
        /// <returns>A tile grid covering the dungeon bounds.</returns>
        TileGrid Rasterize(LogicalDungeon dungeon, RasterizationSettings settings);
    }
}
