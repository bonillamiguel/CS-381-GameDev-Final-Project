using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace Game.Art.EditorTools
{
    /// <summary>
    /// Tools > Art > Import Kenney 1-Bit Pack. Sets the import settings of every texture in
    /// Assets/ThirdParty/kenney_1-bit-pack (Pixels Per Unit 16, Point filter, no compression, no mipmaps, Full Rect) and
    /// slices the white-on-transparent sheet (Tilesheet/monochrome-transparent_packed.png, 49 x 22 cells of 16 px, no
    /// spacing) into one sprite per non-empty cell, named kenney_cCC_rRR (column and row counted from the top-left,
    /// like the grid in docs/art.md). Nothing in the pack's files changes: only Unity's import settings (the .meta).
    /// Safe to run again: it only reimports when a setting differs, and sprite IDs are derived from the names, so
    /// references to the sprites never break. Runs at the start of Build Playable Scenes.
    /// </summary>
    public static class KenneyPack
    {
        public const string Folder = "Assets/ThirdParty/kenney_1-bit-pack";
        public const string SheetPath = Folder + "/Tilesheet/monochrome-transparent_packed.png";
        public const int Columns = 49;
        public const int Rows = 22;
        public const int CellSize = 16;
        public const int PixelsPerUnit = 16;

        private static Dictionary<string, Sprite> cache;

        [MenuItem("Tools/Art/Import Kenney 1-Bit Pack")]
        private static void ImportMenu()
        {
            int changed = Configure();
            Debug.Log($"[KenneyPack] {SheetPath}: {Cells().Count} sprites; {changed} texture(s) re-imported.");
        }

        public static string CellName(int column, int row) => $"kenney_c{column:00}_r{row:00}";

        /// <summary>The sprite of one cell of the sheet (column, row from the top-left), or null.</summary>
        public static Sprite Cell(int column, int row)
        {
            Cells().TryGetValue(CellName(column, row), out Sprite sprite);
            return sprite;
        }

        private static Dictionary<string, Sprite> Cells()
        {
            if (cache != null && cache.Count > 0 && cache.Values.All(s => s != null))
                return cache;
            cache = AssetDatabase.LoadAllAssetsAtPath(SheetPath).OfType<Sprite>().ToDictionary(s => s.name, s => s);
            return cache;
        }

        /// <summary>Applies the import settings (and the slicing) where they differ. Returns how many textures were re-imported.</summary>
        public static int Configure()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
                throw new System.InvalidOperationException($"{Folder} is missing: the Kenney 1-Bit Pack should be in Assets/ThirdParty.");
            int changed = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is TextureImporter importer && ApplySettings(importer, path == SheetPath))
                {
                    importer.SaveAndReimport();
                    changed++;
                }
            }
            if (Slice())
                changed++;
            cache = null;
            return changed;
        }

        /// <summary>PPU 16, Point, uncompressed, no mipmaps, Full Rect (so sprites can be drawn Tiled). True if anything changed.</summary>
        private static bool ApplySettings(TextureImporter importer, bool sheet)
        {
            bool dirty = false;
            void Set<T>(T current, T wanted, System.Action<T> apply)
            {
                if (EqualityComparer<T>.Default.Equals(current, wanted))
                    return;
                apply(wanted);
                dirty = true;
            }
            Set(importer.textureType, TextureImporterType.Sprite, v => importer.textureType = v);
            Set(importer.spriteImportMode, sheet ? SpriteImportMode.Multiple : SpriteImportMode.Single, v => importer.spriteImportMode = v);
            Set(importer.spritePixelsPerUnit, (float)PixelsPerUnit, v => importer.spritePixelsPerUnit = v);
            Set(importer.filterMode, FilterMode.Point, v => importer.filterMode = v);
            Set(importer.textureCompression, TextureImporterCompression.Uncompressed, v => importer.textureCompression = v);
            Set(importer.mipmapEnabled, false, v => importer.mipmapEnabled = v);
            Set(importer.alphaIsTransparency, true, v => importer.alphaIsTransparency = v);
            Set(importer.wrapMode, TextureWrapMode.Clamp, v => importer.wrapMode = v);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (settings.spriteMeshType != SpriteMeshType.FullRect)
            {
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                dirty = true;
            }
            return dirty;
        }

        /// <summary>One sprite per non-empty 16 x 16 cell of the sheet. True if the slicing changed.</summary>
        private static bool Slice()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(SheetPath);
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();

            List<SpriteRect> wanted = WantedRects(importer);
            SpriteRect[] current = provider.GetSpriteRects();
            if (current.Length == wanted.Count &&
                wanted.All(w => current.Any(c => c.name == w.name && c.rect == w.rect && c.spriteID == w.spriteID)))
                return false;

            provider.SetSpriteRects(wanted.ToArray());
            var ids = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            ids?.SetNameFileIdPairs(wanted.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());
            provider.Apply();
            importer.SaveAndReimport();
            return true;
        }

        private static List<SpriteRect> WantedRects(TextureImporter importer)
        {
            var result = new List<SpriteRect>();
            Texture2D sheet = ReadSheet();
            Color32[] pixels = sheet != null ? sheet.GetPixels32() : null;
            int width = sheet != null ? sheet.width : 0;
            for (int row = 0; row < Rows; row++)
            {
                for (int column = 0; column < Columns; column++)
                {
                    var rect = new Rect(column * CellSize, (Rows - 1 - row) * CellSize, CellSize, CellSize);
                    if (pixels != null && IsEmpty(pixels, width, rect))
                        continue;
                    string name = CellName(column, row);
                    result.Add(new SpriteRect
                    {
                        name = name,
                        rect = rect,
                        alignment = SpriteAlignment.Center,
                        pivot = new Vector2(0.5f, 0.5f),
                        border = Vector4.zero,
                        spriteID = StableGuid(name),
                    });
                }
            }
            if (sheet != null)
                Object.DestroyImmediate(sheet);
            return result;
        }

        /// <summary>The sheet's pixels, read from the PNG file (the imported texture isn't readable).</summary>
        private static Texture2D ReadSheet()
        {
            string file = System.IO.Path.GetFullPath(SheetPath);
            if (!System.IO.File.Exists(file))
                return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            return tex.LoadImage(System.IO.File.ReadAllBytes(file)) ? tex : null;
        }

        private static bool IsEmpty(Color32[] pixels, int width, Rect rect)
        {
            for (int y = (int)rect.y; y < (int)rect.yMax; y++)
                for (int x = (int)rect.x; x < (int)rect.xMax; x++)
                    if (pixels[y * width + x].a > 0)
                        return false;
            return true;
        }

        /// <summary>The same GUID for the same name on every machine, so re-slicing keeps every reference.</summary>
        private static GUID StableGuid(string name)
        {
            using (MD5 md5 = MD5.Create())
            {
                byte[] hash = md5.ComputeHash(Encoding.UTF8.GetBytes("kenney-1bit/" + name));
                var hex = new StringBuilder(32);
                foreach (byte b in hash)
                    hex.Append(b.ToString("x2"));
                return new GUID(hex.ToString());
            }
        }
    }
}
