namespace DungeonForge.Generation.Rasterization
{
    /// <summary>
    /// What occupies a cell of a rasterized dungeon.
    /// </summary>
    public enum TileKind
    {
        /// <summary>
        /// Nothing. Space outside the dungeon, or solid rock that was never excavated.
        /// </summary>
        Void = 0,

        /// <summary>
        /// Walkable interior of a room or corridor.
        /// </summary>
        Floor = 1,

        /// <summary>
        /// Non-walkable boundary that separates floor from void.
        /// </summary>
        Wall = 2,

        /// <summary>
        /// Walkable cell where a corridor meets a room.
        /// </summary>
        Door = 3,
    }
}
