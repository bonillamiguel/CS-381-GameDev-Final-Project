using System.IO;
using UnityEditor;
using UnityEngine;

namespace Game.Tools.EditorTools
{
    public enum PlaceholderShape
    {
        Square,
        Circle,
        Ring,
        Triangle, // points right (+X), so it faces the aim / travel direction when rotated
        Diamond,
        Slash,    // crescent opening to the right, for melee swings
    }

    /// <summary>
    /// Generates small white PNG shapes in Assets/_Project/Art/Placeholders/ (64 px = 1 world unit) so
    /// every placeholder is a tinted SpriteRenderer. Replace the sprite on a prefab with real art later;
    /// nothing in code depends on these files. Existing files are left alone (stable GUIDs).
    /// </summary>
    public static class PlaceholderSprites
    {
        public const string Folder = "Assets/_Project/Art/Placeholders";
        private const int Size = 64;
        private const int Samples = 4; // supersampling per axis, for smooth edges

        [MenuItem("Tools/Art/Generate Placeholder Sprites")]
        public static void GenerateAll()
        {
            foreach (PlaceholderShape shape in System.Enum.GetValues(typeof(PlaceholderShape)))
                Get(shape);
            Debug.Log($"[PlaceholderSprites] Placeholder shapes are in {Folder}.");
        }

        public static string PathOf(PlaceholderShape shape) => $"{Folder}/{shape}.png";

        /// <summary>The sprite for the shape, generating and importing the PNG the first time.</summary>
        public static Sprite Get(PlaceholderShape shape)
        {
            string path = PathOf(shape);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null)
                return sprite;

            EditorAssetUtil.EnsureFolder(Folder);
            if (!File.Exists(path))
                File.WriteAllBytes(path, Render(shape).EncodeToPNG());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = Size;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Texture2D Render(PlaceholderShape shape)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    int inside = 0;
                    for (int sy = 0; sy < Samples; sy++)
                    {
                        for (int sx = 0; sx < Samples; sx++)
                        {
                            // -1..1 across the texture
                            float u = (x + (sx + 0.5f) / Samples) / Size * 2f - 1f;
                            float v = (y + (sy + 0.5f) / Samples) / Size * 2f - 1f;
                            if (Inside(shape, u, v))
                                inside++;
                        }
                    }
                    byte a = (byte)(255 * inside / (Samples * Samples));
                    pixels[y * Size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        private static bool Inside(PlaceholderShape shape, float u, float v)
        {
            float r = Mathf.Sqrt(u * u + v * v);
            switch (shape)
            {
                case PlaceholderShape.Square: return true;
                case PlaceholderShape.Circle: return r <= 0.98f;
                case PlaceholderShape.Ring: return r <= 0.98f && r >= 0.78f;
                case PlaceholderShape.Diamond: return Mathf.Abs(u) + Mathf.Abs(v) <= 0.98f;
                case PlaceholderShape.Triangle:
                    // Tip at (0.95, 0), base from (-0.85, -0.9) to (-0.85, 0.9).
                    return u >= -0.85f && Mathf.Abs(v) <= (0.95f - u) / 1.8f * 0.9f;
                case PlaceholderShape.Slash:
                {
                    float dx = u + 0.45f;
                    return r <= 0.98f && Mathf.Sqrt(dx * dx + v * v) >= 0.9f && u > -0.3f;
                }
                default: return false;
            }
        }
    }
}
