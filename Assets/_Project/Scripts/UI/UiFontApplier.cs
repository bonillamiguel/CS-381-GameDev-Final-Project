using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Put on a Canvas root. On Awake, switches every Text below it to the theme's OS font (Consolas on
    /// Windows), so the UI looks like a code editor without shipping a font file. If none of the fonts is
    /// installed, the Texts keep the font they were built with.
    /// </summary>
    public class UiFontApplier : MonoBehaviour
    {
        [SerializeField] private UiTheme theme;

        private static readonly Dictionary<string, Font> Cache = new Dictionary<string, Font>();

        private void Awake()
        {
            Font font = LoadFont(theme);
            if (font == null)
                return;
            foreach (Text text in GetComponentsInChildren<Text>(true))
                text.font = font;
        }

        public static Font LoadFont(UiTheme theme)
        {
            if (theme == null || theme.fontNames == null || theme.fontNames.Length == 0)
                return null;
            string key = string.Join("|", theme.fontNames);
            if (Cache.TryGetValue(key, out Font cached) && cached != null)
                return cached;

            var installed = new HashSet<string>(Font.GetOSInstalledFontNames());
            foreach (string name in theme.fontNames)
            {
                if (!installed.Contains(name))
                    continue;
                Font font = Font.CreateDynamicFontFromOSFont(name, theme.bodySize);
                Cache[key] = font;
                return font;
            }
            return null;
        }
    }
}
