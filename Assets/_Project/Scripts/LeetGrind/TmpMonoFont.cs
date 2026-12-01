using Game.UI;
using TMPro;
using UnityEngine;

namespace Game.LeetGrind
{
    /// <summary>
    /// A TMP font asset made at runtime from the theme's installed OS monospace font (Consolas on Windows), so the
    /// code editor gets a monospace font without shipping a font file (like UiFontApplier does for the legacy UI).
    /// The SDF shader must be in the build: the editor screen references it (Font Shader), which also makes
    /// TMP's Shader.Find work. Returns null if no listed font is installed (the field keeps its built-in font).
    /// </summary>
    public static class TmpMonoFont
    {
        private static TMP_FontAsset cached;

        public static TMP_FontAsset Get(UiTheme theme, Shader shader)
        {
            if (cached != null)
                return cached;
            if (theme == null || theme.fontNames == null)
                return null;
            foreach (string name in theme.fontNames)
            {
                try
                {
                    TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(name, "Regular");
                    if (font == null)
                        continue;
                    if (shader != null && font.material != null)
                        font.material.shader = shader;
                    font.name = $"{name} (OS, runtime)";
                    cached = font;
                    return font;
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[TmpMonoFont] Couldn't make a TMP font from '{name}': {e.Message}");
                }
            }
            return null;
        }
    }
}
