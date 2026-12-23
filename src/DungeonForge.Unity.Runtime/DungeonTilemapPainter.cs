using System.Collections.Generic;
using DungeonForge.Generation.Presentation;
using DungeonForge.Generation.Rasterization;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace DungeonForge.Unity.Runtime
{
    /// <summary>
    /// Paints a render plan onto a <see cref="Tilemap"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// One tile asset per tile kind, because that is the whole of the mapping: the plan already says which cell holds
    /// which kind, in a deterministic order. Anything visual beyond this — autotiling, variants, decoration — is the
    /// project's own concern and belongs in a custom painter rather than in this one.
    /// </para>
    /// <para>
    /// Cells map one to one: tile <c>(x, y)</c> goes to cell <c>(x, y, 0)</c>. DungeonForge coordinates are not offset or
    /// scaled, so aligning the result is a matter of placing the target Tilemap, not of adjusting numbers.
    /// </para>
    /// </remarks>
    [AddComponentMenu("DungeonForge/Dungeon Tilemap Painter")]
    public sealed class DungeonTilemapPainter : MonoBehaviour
    {
        [Tooltip("Tilemap the dungeon is painted onto. Required.")]
        [SerializeField]
        private Tilemap? target = null!;

        [Tooltip("Tile for room and corridor floor.")]
        [SerializeField]
        private TileBase? floorTile = null!;

        [Tooltip("Tile for walls.")]
        [SerializeField]
        private TileBase? wallTile = null!;

        [Tooltip("Tile for doorways. Falls back to the floor tile when empty.")]
        [SerializeField]
        private TileBase? doorTile = null!;

        private readonly List<Vector3Int> _painted = new();

        /// <summary>
        /// Gets or sets the target tilemap.
        /// </summary>
        public Tilemap? Target
        {
            get => target;
            set => target = value;
        }

        /// <summary>
        /// Paints every tile in a plan.
        /// </summary>
        /// <param name="plan">Plan to paint.</param>
        /// <returns>Number of cells painted.</returns>
        public int Paint(DungeonRenderPlan plan)
        {
            if (plan == null)
            {
                Debug.LogError("DungeonTilemapPainter received no plan.", this);
                return 0;
            }

            if (target == null)
            {
                Debug.LogError("DungeonTilemapPainter has no target tilemap assigned.", this);
                return 0;
            }

            Clear();

            var painted = 0;
            foreach (var placement in plan.Tiles)
            {
                var tile = TileFor(placement.Kind);
                if (tile == null)
                {
                    continue;
                }

                var cell = new Vector3Int(placement.X, placement.Y, 0);
                target.SetTile(cell, tile);
                _painted.Add(cell);
                painted++;
            }

            return painted;
        }

        /// <summary>
        /// Removes the tiles this painter placed, leaving every other cell of the tilemap untouched.
        /// </summary>
        /// <remarks>
        /// Only cells painted by the most recent <see cref="Paint"/> call are cleared, so a tilemap shared with
        /// hand-authored decoration survives a regeneration (AUD-015). Use <see cref="ClearAll"/> when the whole tilemap
        /// belongs to DungeonForge.
        /// </remarks>
        public void Clear()
        {
            if (target != null)
            {
                foreach (var cell in _painted)
                {
                    target.SetTile(cell, null!);
                }
            }

            _painted.Clear();
        }

        /// <summary>
        /// Removes every tile from the target tilemap, including tiles this painter did not place.
        /// </summary>
        public void ClearAll()
        {
            if (target != null)
            {
                target.ClearAllTiles();
            }

            _painted.Clear();
        }

        /// <summary>
        /// Chooses the tile asset for a tile kind.
        /// </summary>
        /// <param name="kind">Tile kind.</param>
        /// <returns>The asset, or <see langword="null"/> when the kind is not painted.</returns>
        public TileBase? TileFor(TileKind kind) => kind switch
        {
            TileKind.Floor => floorTile,
            TileKind.Wall => wallTile,
            TileKind.Door => doorTile != null ? doorTile : floorTile,
            _ => null,
        };
    }
}
