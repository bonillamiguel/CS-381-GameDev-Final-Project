using Game.Combat;
using Game.Tools.EditorTools;
using UnityEngine;

namespace Game.Art.EditorTools
{
    /// <summary>
    /// Makes Data/Art/Feel.asset (S8 item 11: death bursts, hit sparks, muzzle flash, dash afterimages) from Kenney
    /// cells. Create-only: tune it in the Inspector.
    /// </summary>
    public static class FeelBuilder
    {
        public const string Path = "Assets/_Project/Data/Art/Feel.asset";

        public static FeelData Build()
        {
            var feel = EditorAssetUtil.LoadOrCreate<FeelData>(Path);
            EditorAssetUtil.Set(feel,
                ("unlitMaterial", LevelLookBuilder.UnlitMaterial),
                ("chunkSprite", KenneyPack.Cell(48, 11)),   // a solid block
                ("ringSprite", KenneyPack.Cell(39, 13)),    // a ring
                ("muzzleSprite", KenneyPack.Cell(28, 12)),  // a starburst
                ("chunks", 9), ("bossMultiplier", 4f), ("sparkChunks", 3),
                ("trailDuration", 0.16f), ("trailInterval", 0.03f), ("trailLifetime", 0.22f));
            return feel;
        }
    }
}
