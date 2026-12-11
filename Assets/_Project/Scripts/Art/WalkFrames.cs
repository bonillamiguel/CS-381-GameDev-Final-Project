using System.Collections.Generic;
using UnityEngine;

namespace Game.Art
{
    /// <summary>
    /// Walk frames made from one Kenney character cell at runtime (look pass 3): the pack has one pose per character, so
    /// the frames are that pose with its feet moved. 0 stand, 1 left foot lifted one pixel (the other planted), 2 stand,
    /// 3 right foot lifted, 4 stand one pixel up (an idle breath). The pixels come from a GPU copy of
    /// the sheet (its import keeps Read/Write off), once per texture; frames are cached per sprite. Returns null when
    /// that can't be done (no graphics device): the caller keeps the plain sprite.
    /// </summary>
    public static class WalkFrames
    {
        public const int Stand = 0, LeftStep = 1, RightStep = 3, Breath = 4;

        private static readonly Dictionary<Sprite, Sprite[]> frames = new Dictionary<Sprite, Sprite[]>();
        private static readonly Dictionary<Texture2D, Texture2D> copies = new Dictionary<Texture2D, Texture2D>();

        /// <summary>How many sprites have frames (smoke).</summary>
        public static int Made { get; private set; }

        public static Sprite[] For(Sprite source)
        {
            if (source == null)
                return null;
            if (frames.TryGetValue(source, out Sprite[] cached))
                return cached;
            Sprite[] made = null;
            try
            {
                made = Make(source);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[WalkFrames] No frames for {source.name}: {e.Message}");
            }
            frames[source] = made;
            if (made != null)
                Made++;
            return made;
        }

        /// <summary>True if the sprite is one of the generated frames.</summary>
        public static bool IsFrame(Sprite sprite) =>
            sprite != null && sprite.texture != null && sprite.texture.name.EndsWith(" walk", System.StringComparison.Ordinal);

        private static Sprite[] Make(Sprite s)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                return null;
            Texture2D sheet = Readable(s.texture);
            if (sheet == null)
                return null;
            Rect r = s.textureRect;
            int w = Mathf.RoundToInt(r.width), h = Mathf.RoundToInt(r.height);
            Color[] px = sheet.GetPixels(Mathf.RoundToInt(r.x), Mathf.RoundToInt(r.y), w, h);

            // The feet: the lowest row with a pixel; the legs are that row and the two above it.
            int bottom = -1;
            for (int y = 0; y < h && bottom < 0; y++)
                for (int x = 0; x < w; x++)
                    if (px[y * w + x].a > 0.01f)
                    {
                        bottom = y;
                        break;
                    }
            if (bottom < 0)
                return null;
            int top = Mathf.Min(bottom + 2, h - 2);
            Color[] left = Lift(px, w, bottom, top, 0, w / 2);
            Color[] right = Lift(px, w, bottom, top, w / 2, w);

            var texture = new Texture2D(w * 3, h, TextureFormat.RGBA32, false)
            {
                name = s.name + " walk", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
            };
            texture.SetPixels(0, 0, w, h, px);
            texture.SetPixels(w, 0, w, h, left);
            texture.SetPixels(w * 2, 0, w, h, right);
            texture.Apply(false, true);

            Vector2 pivot = new Vector2(s.pivot.x / w, s.pivot.y / h);
            Vector2 up = new Vector2(pivot.x, (s.pivot.y - 1f) / h); // drawn one pixel higher
            Sprite Frame(int column, Vector2 p, int index)
            {
                Sprite f = Sprite.Create(texture, new Rect(column * w, 0, w, h), p, s.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                f.name = $"{s.name} walk {index}";
                return f;
            }
            return new[] { Frame(0, pivot, 0), Frame(1, pivot, 1), Frame(0, pivot, 2), Frame(2, pivot, 3), Frame(0, up, 4) };
        }

        /// <summary>The legs' rows in columns [x0, x1) one pixel up (the foot leaves the ground; the hip row keeps its pixels).</summary>
        private static Color[] Lift(Color[] px, int w, int bottom, int top, int x0, int x1)
        {
            var o = (Color[])px.Clone();
            for (int y = bottom; y <= top; y++)
                for (int x = x0; x < x1; x++)
                    o[y * w + x] = Color.clear;
            for (int y = bottom; y <= top; y++)
                for (int x = x0; x < x1; x++)
                    if (px[y * w + x].a > 0.01f)
                        o[(y + 1) * w + x] = px[y * w + x];
            return o;
        }

        /// <summary>A CPU copy of a texture whose import has Read/Write off (drawn into a render texture, read back).</summary>
        private static Texture2D Readable(Texture2D t)
        {
            if (t == null)
                return null;
            if (t.isReadable)
                return t;
            if (copies.TryGetValue(t, out Texture2D copy))
                return copy;
            RenderTexture rt = RenderTexture.GetTemporary(t.width, t.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
            RenderTexture previous = RenderTexture.active;
            try
            {
                Graphics.Blit(t, rt);
                RenderTexture.active = rt;
                copy = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false) { name = t.name + " (copy)" };
                copy.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0);
                copy.Apply();
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
            }
            copies[t] = copy;
            return copy;
        }
    }
}
