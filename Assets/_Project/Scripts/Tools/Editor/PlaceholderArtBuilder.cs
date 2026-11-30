using UnityEditor;
using UnityEngine;

namespace Game.Tools.EditorTools
{
    /// <summary>
    /// Tools > Art > Apply Placeholder Colors. Gives the objects that come from hand-made prefabs (Miguel's
    /// player and Debugger bullet) their placeholder colour and sorting order, so every kind of thing on screen
    /// is a distinct colour. Builder-made objects (enemies, boss, rooms, effects) get theirs from their builders.
    /// The full list is in docs/art-placeholders.md. Real art replaces all of this later (#3).
    /// </summary>
    public static class PlaceholderArtBuilder
    {
        public const string DebuggerProjectilePath = "Assets/_Project/Prefabs/Projectile_Debugger.prefab";

        public static readonly Color PlayerColor = new Color(0.3f, 0.85f, 1f);       // cyan
        public static readonly Color PlayerGunColor = new Color(0.85f, 0.95f, 1f);   // near white
        public static readonly Color PlayerBulletColor = new Color(1f, 0.95f, 0.45f); // pale yellow

        [MenuItem("Tools/Art/Apply Placeholder Colors")]
        public static void Apply()
        {
            StyleDebuggerProjectile();
            Debug.Log("[PlaceholderArtBuilder] Updated the Debugger bullet. The player colour is set by Tools > Playtest > Build Player Prefab.");
        }

        public static void StyleDebuggerProjectile()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(DebuggerProjectilePath) == null)
                return;
            GameObject root = PrefabUtility.LoadPrefabContents(DebuggerProjectilePath);
            try
            {
                foreach (SpriteRenderer sprite in root.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    sprite.color = PlayerBulletColor;
                    sprite.sortingOrder = SortingOrders.Projectiles;
                }
                PrefabUtility.SaveAsPrefabAsset(root, DebuggerProjectilePath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
