using System;
using DungeonForge.Core;
using DungeonForge.Core.Geometry;
using DungeonForge.Core.Rooms;

namespace DungeonForge.Generation.Rasterization
{
    /// <summary>
    /// Rasterizes rooms as rectangles and connections as L-shaped corridors.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The algorithm is deliberately plain, because the grid is a derived artifact and its job is to be correct, not
    /// clever:
    /// </para>
    /// <list type="number">
    /// <item>Fill every room footprint with floor.</item>
    /// <item>For each connection, carve an L-shaped corridor between the room centres: horizontal first, then vertical.
    /// The order is fixed rather than random so the same dungeon always produces the same grid.</item>
    /// <item>Corridor cells are never written inside a room, so a corridor that crosses a third room is interrupted by
    /// that room instead of cutting through its walls.</item>
    /// <item>Corridor cells that touch a room become doors, which is where a corridor meets a room wall.</item>
    /// <item>Every void cell within <see cref="RasterizationSettings.WallThickness"/> of floor becomes wall. The
    /// neighbourhood is 8-connected so diagonal gaps are closed.</item>
    /// </list>
    /// <para>
    /// Rooms touching the dungeon bounds have no wall on that side, because there is no cell outside the grid to put one
    /// in. Generation normally keeps rooms inside the bounds with margin, so this only shows up in hand-built dungeons.
    /// </para>
    /// </remarks>
    public sealed class CorridorRasterizer : IDungeonRasterizer
    {
        private static readonly (int Dx, int Dy)[] Neighbours =
        {
            (-1, -1), (0, -1), (1, -1),
            (-1, 0), (1, 0),
            (-1, 1), (0, 1), (1, 1),
        };

        /// <inheritdoc />
        public string Id => "rasterizer.corridors";

        /// <inheritdoc />
        public TileGrid Rasterize(LogicalDungeon dungeon, RasterizationSettings settings)
        {
            if (dungeon is null)
            {
                throw new ArgumentNullException(nameof(dungeon));
            }

            if (settings is null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            var grid = new TileGrid(dungeon.Bounds);
            var roomCells = new bool[grid.Width * grid.Height];

            foreach (var room in dungeon.Rooms)
            {
                FillRoom(grid, roomCells, room.Bounds);
            }

            if (settings.CarveCorridors)
            {
                CarveCorridors(grid, roomCells, dungeon, settings);
            }

            if (settings.WallThickness > 0)
            {
                AddWalls(grid, settings.WallThickness);
            }

            return grid;
        }

        private static void FillRoom(TileGrid grid, bool[] roomCells, GridRect bounds)
        {
            for (var y = bounds.Y; y < bounds.Bottom; y++)
            {
                for (var x = bounds.X; x < bounds.Right; x++)
                {
                    if (!grid.Contains(x, y))
                    {
                        continue;
                    }

                    grid.Set(x, y, TileKind.Floor);
                    roomCells[((y - grid.Bounds.Y) * grid.Width) + (x - grid.Bounds.X)] = true;
                }
            }
        }

        private static void CarveCorridors(
            TileGrid grid,
            bool[] roomCells,
            LogicalDungeon dungeon,
            RasterizationSettings settings)
        {
            var corridorCells = new bool[grid.Width * grid.Height];
            foreach (var connection in dungeon.Connections)
            {
                if (!dungeon.Graph.TryGetRoom(connection.From, out var from) ||
                    !dungeon.Graph.TryGetRoom(connection.To, out var to))
                {
                    continue;
                }

                var start = from.Bounds.Center;
                var end = to.Bounds.Center;
                var half = settings.CorridorWidth / 2;

                for (var x = start.X; x != end.X; x += x < end.X ? 1 : -1)
                {
                    CarveCell(grid, roomCells, corridorCells, x, start.Y, half);
                }

                for (var y = start.Y; y != end.Y; y += y < end.Y ? 1 : -1)
                {
                    CarveCell(grid, roomCells, corridorCells, end.X, y, half);
                }

                CarveCell(grid, roomCells, corridorCells, end.X, end.Y, half);
            }

            if (!settings.AddDoors)
            {
                return;
            }

            for (var index = 0; index < corridorCells.Length; index++)
            {
                if (!corridorCells[index])
                {
                    continue;
                }

                var x = grid.Bounds.X + (index % grid.Width);
                var y = grid.Bounds.Y + (index / grid.Width);
                if (TouchesRoom(grid, roomCells, x, y))
                {
                    grid.Set(x, y, TileKind.Door);
                }
            }
        }

        private static void CarveCell(TileGrid grid, bool[] roomCells, bool[] corridorCells, int x, int y, int half)
        {
            for (var dy = -half; dy <= half; dy++)
            {
                for (var dx = -half; dx <= half; dx++)
                {
                    var cellX = x + dx;
                    var cellY = y + dy;
                    if (!grid.Contains(cellX, cellY))
                    {
                        continue;
                    }

                    var index = ((cellY - grid.Bounds.Y) * grid.Width) + (cellX - grid.Bounds.X);
                    if (roomCells[index])
                    {
                        continue;
                    }

                    grid.Set(cellX, cellY, TileKind.Floor);
                    corridorCells[index] = true;
                }
            }
        }

        private static bool TouchesRoom(TileGrid grid, bool[] roomCells, int x, int y)
        {
            if (IsRoomCell(grid, roomCells, x - 1, y) ||
                IsRoomCell(grid, roomCells, x + 1, y) ||
                IsRoomCell(grid, roomCells, x, y - 1) ||
                IsRoomCell(grid, roomCells, x, y + 1))
            {
                return true;
            }

            return false;
        }

        private static bool IsRoomCell(TileGrid grid, bool[] roomCells, int x, int y)
        {
            if (!grid.Contains(x, y))
            {
                return false;
            }

            return roomCells[((y - grid.Bounds.Y) * grid.Width) + (x - grid.Bounds.X)];
        }

        /// <summary>
        /// Turns every void cell within <paramref name="thickness"/> of floor into wall.
        /// </summary>
        /// <remarks>
        /// This dilates outward from floor rather than probing every void cell inward, so the work follows the walkable
        /// area instead of the whole map: on an 800×600 grid the old pass spent most of its time confirming that empty
        /// space was empty. A wall is never walkable, so writing in place cannot feed back into later checks (AUD-010).
        /// </remarks>
        private static void AddWalls(TileGrid grid, int thickness)
        {
            for (var y = grid.Bounds.Y; y < grid.Bounds.Bottom; y++)
            {
                for (var x = grid.Bounds.X; x < grid.Bounds.Right; x++)
                {
                    if (!grid.IsWalkable(x, y))
                    {
                        continue;
                    }

                    foreach (var neighbour in Neighbours)
                    {
                        for (var step = 1; step <= thickness; step++)
                        {
                            var cellX = x + (neighbour.Dx * step);
                            var cellY = y + (neighbour.Dy * step);
                            if (grid.Contains(cellX, cellY) && grid.Get(cellX, cellY) == TileKind.Void)
                            {
                                grid.Set(cellX, cellY, TileKind.Wall);
                            }
                        }
                    }
                }
            }
        }
    }
}
