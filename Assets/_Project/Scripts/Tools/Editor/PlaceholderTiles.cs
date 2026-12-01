using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Game.Tools.EditorTools
{
    /// <summary>
    /// Creates or updates a flat-colour Tile asset (the white placeholder square, tinted), for placeholder
    /// tilesets until real art (#3). Re-running keeps the asset's GUID, so painted rooms stay linked.
    /// </summary>
    public static class PlaceholderTiles
    {
        public static Tile Get(string path, Color color, bool solid)
        {
            var tile = EditorAssetUtil.LoadOrCreate<Tile>(path);
            tile.sprite = PlaceholderSprites.Get(PlaceholderShape.Square);
            tile.color = color;
            tile.flags = TileFlags.LockColor;
            tile.colliderType = solid ? Tile.ColliderType.Grid : Tile.ColliderType.None;
            EditorUtility.SetDirty(tile);
            return tile;
        }
    }
}
