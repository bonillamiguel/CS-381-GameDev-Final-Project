using Game.Tools.EditorTools;

namespace Game.Art.EditorTools
{
    /// <summary>
    /// Makes Data/Art/Skyline.asset (look pass 2 item F): the one skyline style the title screen, the ending's walk-out
    /// and the apartment window all use. Create-only (its defaults are SkylineStyle's): tune the city once, in the Inspector.
    /// </summary>
    public static class SkylineBuilder
    {
        public const string AssetPath = "Assets/_Project/Data/Art/Skyline.asset";

        public static SkylineData Load() => EditorAssetUtil.LoadOrCreate<SkylineData>(AssetPath);
    }
}