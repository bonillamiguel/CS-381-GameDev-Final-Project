using System.Collections.Generic;
using Game.Tools.EditorTools;
using UnityEditor;
using UnityEngine;
using Prop = Game.Art.FloorDressingData.Prop;
using Piece = Game.Art.FloorDressingData.Piece;
using Where = Game.Art.FloorDressingData.Where;
using Group = Game.Art.FloorDressingData.Group;

namespace Game.Art.EditorTools
{
    /// <summary>
    /// Makes Data/Art/Dressing/Dressing_L{level}-{floor}.asset (S8 item 9), one per floor, following docs/script-v2.md
    /// "Maps and landmarks": each floor's room set (what fills the level's room layouts) and its landmark room, from
    /// the Kenney 1-bit sheet. Create-only: an existing asset is never overwritten, so tune them in the Inspector.
    /// Readability: no prop uses red (telegraphs), orange (enemy shots), bright green (the player) or the level's enemy
    /// hue (Cyberjunk magenta, Elden blue, Core violet); nothing has a collider.
    /// </summary>
    public static class FloorDressingBuilder
    {
        public const string Folder = "Assets/_Project/Data/Art/Dressing";

        public static string PathFor(int level, int floor) => $"{Folder}/Dressing_L{level}-{floor}.asset";

        public static List<FloorDressingData> LoadLevel(int level)
        {
            var list = new List<FloorDressingData>();
            for (int floor = 1; floor <= 3; floor++)
            {
                var d = AssetDatabase.LoadAssetAtPath<FloorDressingData>(PathFor(level, floor));
                if (d != null)
                    list.Add(d);
            }
            return list;
        }

        private static Color C(float r, float g, float b, float a = 1f) => new Color(r, g, b, a);

        private static Prop P(string name, int col, int row, Color tint, int weight = 1, bool light = false, float scale = 1f,
            bool flip = true, IdleMotion.Kind motion = IdleMotion.Kind.None) =>
            new Prop { name = name, sprite = KenneyPack.Cell(col, row), tint = tint, weight = weight, light = light, scale = scale, flip = flip,
                motion = motion };

        private static Piece K(string name, int col, int row, Color tint, float x, float y, float sx = 1f, float sy = 1f,
            bool flat = false, bool light = false, int order = 0, float lightRadius = 0f, IdleMotion.Kind motion = IdleMotion.Kind.None,
            float lift = 0f) =>
            new Piece { name = name, sprite = KenneyPack.Cell(col, row), tint = tint, position = new Vector2(x, y),
                scale = new Vector2(sx, sy), flat = flat, light = light, order = order, lightRadius = lightRadius, motion = motion,
                lift = lift };

        private static Group G(string name, int weight, bool alongWall, params Piece[] pieces) =>
            new Group { name = name, weight = weight, alongWall = alongWall, pieces = new List<Piece>(pieces) };

        /// <summary>A word in sheet letters (A-Z), left to right from x.</summary>
        private static IEnumerable<Piece> Word(string word, Color tint, float x, float y, bool light = false,
            IdleMotion.Kind motion = IdleMotion.Kind.None)
        {
            for (int i = 0; i < word.Length; i++)
            {
                int index = char.ToUpperInvariant(word[i]) - 'A';
                if (index < 0 || index > 25)
                    continue;
                yield return K($"Letter {word[i]}", 35 + index % 13, 18 + index / 13, tint, x + i, y, light: light && i == word.Length / 2,
                    motion: motion);
            }
        }

        public static void Build()
        {
            EditorAssetUtil.EnsureFolder(Folder);
            Streets();
            KonbiniPlaza();
            ArasnackaTower();
            Limpgrave();
            StormfailCastle();
            GodrickFloor();
            DataLake();
            TrainingSet();
            AssistArena();
        }

        /// <summary>
        /// Look pass 2: assets made by an older pass (the S8 builds) are rebuilt once with this pass's room sets. Raise it
        /// when a redesign has to reach assets a build already made. 3: the Training Set's chunks as one row (S9 smoke).
        /// 4: look pass 3 (camps with a fire and tents, solid props against the walls, Godrick's hall, motion: flames,
        ///    neon letters, the Site of Lace's ring).
        /// 5: S12, the Data Lake's floating words lie along the walls, lighter (not in the middle of the fights).
        /// </summary>
        public const int Version = 5;

        /// <summary>A floor's calm tiles: one plain colour, a few sparse marks, optionally a checker or a stitched second floor.</summary>
        private class Calm
        {
            public Color color;
            public List<Prop> variants = new List<Prop>();
            public float share = 0.1f;
            public Color checker = Color.clear;
            public Color stitch = Color.clear;
            public Sprite seam;
            public Color seamColor = Color.white;
        }

        private static Calm Floor(Color color, float share, params Prop[] variants) =>
            new Calm { color = color, share = share, variants = new List<Prop>(variants) };

        private static void Make(int level, int floor, string place, List<Prop> wall, List<Prop> open, List<Prop> decals,
            List<Prop> cover, Where where, string landmarkName, List<Piece> landmark, Calm calm, Color wallTint,
            float wallPer100 = 5f, float openPer100 = 2f, float decalsPer100 = 6f, float coverShare = 0.7f, int minPerRoom = 6,
            bool landmarkOnly = true, Color? alarm = null, List<Group> groups = null, float groupsPerRoom = 0f,
            Color? coverBacking = null, bool facesEntrance = false, Vector2? focus = null)
        {
            string path = PathFor(level, floor);
            EditorAssetUtil.RebuildIfOlder(path, "builderVersion", Version);
            var d = EditorAssetUtil.LoadOrCreate<FloorDressingData>(path);
            EditorAssetUtil.Set(d, ("level", level), ("floor", floor), ("place", place),
                ("wallProps", wall), ("floorProps", open), ("decals", decals), ("cover", cover),
                ("wallPropsPer100", wallPer100), ("floorPropsPer100", openPer100), ("decalsPer100", decalsPer100),
                ("coverShare", coverShare), ("minPerRoom", minPerRoom), ("floorTint", Color.white), ("wallTint", wallTint),
                ("landmarkRoom", where), ("landmarkName", landmarkName), ("landmark", landmark), ("landmarkOnly", landmarkOnly),
                ("alarmColor", alarm ?? Color.clear), ("alarmSprite", alarm != null ? KenneyPack.Cell(27, 20) : null),
                ("floorBase", KenneyPack.Cell(8, 5)), ("floorColor", calm.color), ("floorVariants", calm.variants),
                ("variantShare", calm.share), ("checkerColor", calm.checker), ("stitchColor", calm.stitch),
                ("seamSprite", calm.seam), ("seamColor", calm.seamColor), ("builderVersion", Version),
                ("groups", groups ?? new List<Group>()), ("groupsPerRoom", groupsPerRoom), ("coverBacking", coverBacking ?? Color.clear),
                ("landmarkFacesEntrance", facesEntrance), ("landmarkFocus", focus ?? Vector2.zero));
        }

        // ---------- Level 1: Cyberjunk 2177 (enemies magenta: props cyan, yellow, steel) ----------

        private static readonly Color Neon = C(0.35f, 0.95f, 1f);
        private static readonly Color NeonYellow = C(1f, 0.88f, 0.3f);
        private static readonly Color NeonWhite = C(0.8f, 0.9f, 1f);
        private static readonly Color Steel = C(0.42f, 0.48f, 0.56f);
        private static readonly Color DarkSteel = C(0.26f, 0.3f, 0.38f);

        // Look pass 2: the street furniture comes in groups, so a street reads as a street (signs, machines, stalls, cars).

        /// <summary>A neon sign on the wall: a dark panel, the word in small neon letters, a small light.</summary>
        private static Group NeonSign(string word, Color tint, int weight = 1, bool everyFloor = false)
        {
            var pieces = new List<Piece> { K("Sign panel", 8, 5, C(0.05f, 0.05f, 0.08f), 0f, 0f, word.Length * 0.42f + 0.5f, 0.75f) };
            pieces.AddRange(Title(word, tint, 0f, 0f, 0.42f, flat: false, order: 1, motion: IdleMotion.Kind.Neon)); // look pass 3
            pieces.Add(K("Sign light", 8, 5, new Color(tint.r, tint.g, tint.b, 0f), 0f, 0.5f, 0.1f, 0.1f, flat: true, light: true));
            Group sign = G($"Neon sign {word}", weight, true, pieces.ToArray());
            sign.everyFloor = everyFloor; // S15: a floor's company sign always shows (Arasnacka Tower, docs/art.md)
            return sign;
        }

        private static Group VendingRow(int weight = 1) => G("Vending machines", weight, true,
            K("Vending machine", 23, 10, NeonYellow, -1f, 0f, light: true),
            K("Vending machine", 23, 10, Neon, 0f, 0f),
            K("Vending machine", 23, 10, NeonWhite, 1f, 0f),
            K("Bin", 12, 14, Steel, 2f, 0f, 0.8f, 0.8f));

        private static Group FoodStall(int weight = 1) => G("Food stall", weight, true,
            K("Awning", 5, 11, C(0.3f, 0.75f, 0.8f), -0.5f, 0f),
            K("Awning", 7, 11, C(0.3f, 0.75f, 0.8f), 0.5f, 0f),
            K("Lanterns", 22, 10, NeonYellow, 0f, 0.6f, 1.6f, 0.8f, light: true, order: 1),
            K("Stool", 1, 8, Steel, -0.6f, 1.2f, 0.6f, 0.6f),
            K("Stool", 1, 8, Steel, 0.6f, 1.2f, 0.6f, 0.6f));

        private static Group ParkedCars(int weight = 1) => G("Parked cars", weight, true,
            K("Parked car", 11, 19, C(0.3f, 0.55f, 0.65f), -0.9f, 0f, 1.4f, 1.4f),
            K("Parked car", 11, 19, C(0.5f, 0.52f, 0.6f), 0.9f, 0f, 1.4f, 1.4f));

        /// <summary>A puddle: a darker patch with a streak of neon reflected in it (flat).</summary>
        private static Group Puddle(Color reflection, int weight = 1) => G("Puddle", weight, false,
            K("Puddle", 8, 5, C(0.065f, 0.07f, 0.11f, 0.85f), 0f, 0f, 2f, 1f, flat: true),
            K("Reflection", 13, 14, new Color(reflection.r, reflection.g, reflection.b, 0.16f), 0.15f, 0f, 1.3f, 0.35f, flat: true, order: 1));

        private static readonly Color CarBacking = C(0.08f, 0.08f, 0.12f);

        private static void Streets()
        {
            var landmark = new List<Piece>();
            // The neon bar (start room, 14 x 10): a sign over the counter, stools, booths, the jukebox.
            landmark.AddRange(Word("BAR", Neon, -4.5f, 3.5f, light: true, motion: IdleMotion.Kind.Neon)); // look pass 3: it flickers
            landmark.Add(K("Counter", 3, 8, C(0.35f, 0.3f, 0.45f), -5.5f, 2.5f));
            landmark.Add(K("Counter", 4, 8, C(0.35f, 0.3f, 0.45f), -4.5f, 2.5f));
            landmark.Add(K("Counter", 4, 8, C(0.35f, 0.3f, 0.45f), -3.5f, 2.5f));
            landmark.Add(K("Counter", 2, 8, C(0.35f, 0.3f, 0.45f), -2.5f, 2.5f));
            landmark.Add(K("Bottles", 14, 13, NeonYellow, -4.5f, 2.6f, 0.6f, 0.6f, order: 1));
            landmark.Add(K("Bottles", 33, 13, Neon, -3.5f, 2.6f, 0.6f, 0.6f, order: 1));
            for (int i = 0; i < 4; i++)
                landmark.Add(K("Stool", 1, 8, Steel, -5.5f + i, 1.5f, 0.7f, 0.7f));
            landmark.Add(K("Booth table", 6, 7, C(0.3f, 0.32f, 0.42f), 4.5f, 2.5f));
            landmark.Add(K("Booth seat", 10, 21, C(0.25f, 0.6f, 0.7f), 3.5f, 2.5f));
            landmark.Add(K("Booth seat", 10, 21, C(0.25f, 0.6f, 0.7f), 5.5f, 2.5f));
            landmark.Add(K("Booth table", 6, 7, C(0.3f, 0.32f, 0.42f), 4.5f, -2.5f));
            landmark.Add(K("Booth seat", 10, 21, C(0.25f, 0.6f, 0.7f), 3.5f, -2.5f));
            landmark.Add(K("Booth seat", 10, 21, C(0.25f, 0.6f, 0.7f), 5.5f, -2.5f));
            landmark.Add(K("Jukebox", 9, 20, NeonYellow, -5.5f, -3.5f, light: true));
            landmark.Add(K("String lights", 22, 10, NeonYellow, 4.5f, 3.6f, 2f, 1f, light: true));
            landmark.Add(K("Rug", 8, 5, C(0.12f, 0.2f, 0.26f), 0f, -2.5f, 3f, 2f, flat: true));
            Make(1, 1, "Night City's streets", wall: new List<Prop>
                {
                    P("Vending machine", 23, 10, NeonYellow, 2, light: true),
                    P("Shrine with a sign", 23, 11, Neon, 1, light: true),
                    P("Holo-ad", 21, 10, Neon, 2, light: true),
                    P("Street gate", 21, 11, C(0.3f, 0.8f, 0.9f), 1),
                    P("Bin", 12, 14, Steel, 2),
                    P("Hydrant", 13, 12, NeonYellow, 1, scale: 0.8f),
                    P("Arcade cabinet", 10, 20, Steel, 1),
                    // Look pass 3: street junk stands by the walls, not in the middle where you walk.
                    P("Trash bag", 10, 15, DarkSteel, 2, scale: 0.8f),
                    P("Tire", 15, 12, DarkSteel, 1, scale: 0.8f),
                    P("Warning sign", 35, 21, NeonYellow, 1, scale: 0.8f),
                },
                open: new List<Prop>(),
                decals: new List<Prop>
                {
                    P("Manhole", 24, 14, DarkSteel, 1),
                    P("Drain grate", 13, 14, DarkSteel, 1, scale: 0.8f),
                },
                cover: new List<Prop>
                {
                    P("Parked car", 14, 20, C(0.3f, 0.55f, 0.65f), 3, flip: false),
                    P("Van", 8, 19, C(0.45f, 0.5f, 0.6f), 2, flip: false),
                    P("Crate", 7, 5, Steel, 1),
                    P("Food cart", 15, 13, C(0.75f, 0.7f, 0.35f), 1),
                },
                Where.StartRoom, "The neon bar where Kay and Jackie plan the job", landmark,
                calm: Floor(C(0.11f, 0.105f, 0.15f), 0.1f, P("Grit", 5, 0, C(0.15f, 0.145f, 0.2f), 3), P("Paving joint", 13, 1, C(0.14f, 0.135f, 0.19f), 1),
                    P("Wet tile", 8, 5, C(0.085f, 0.085f, 0.125f), 2)),
                wallTint: Color.white, wallPer100: 3f, decalsPer100: 1.5f, coverShare: 1f, coverBacking: CarBacking,
                groups: new List<Group>
                {
                    NeonSign("RAMEN", Neon, 2), NeonSign("HOTEL", NeonYellow), NeonSign("OPEN", NeonWhite), NeonSign("24H", Neon),
                    VendingRow(2), FoodStall(2), ParkedCars(2), Puddle(Neon, 2), Puddle(NeonYellow, 1),
                }, groupsPerRoom: 2.5f);
        }

        private static void KonbiniPlaza()
        {
            Color marble = C(0.78f, 0.8f, 0.88f);
            Color wood = C(0.55f, 0.5f, 0.6f);
            var landmark = new List<Piece>
            {
                // The penthouse suite (exit room, 14 x 10; the way down is in the middle).
                K("Bed", 5, 8, C(0.7f, 0.72f, 0.85f), -5.5f, 3.5f),
                K("Bed", 6, 8, C(0.7f, 0.72f, 0.85f), -4.5f, 3.5f),
                K("Nightstand", 14, 14, wood, -3.5f, 3.5f, 0.8f, 0.8f),
                K("Sofa", 15, 9, C(0.45f, 0.55f, 0.75f), 4.5f, 3.5f),
                K("TV", 14, 8, C(0.5f, 0.85f, 1f), 4.5f, -3.5f, light: true),
                // Look pass 3: the chip case on its pedestal by the east wall (it stood in the middle of the suite).
                K("Pedestal", 8, 15, marble, 5.5f, 2.5f),
                K("The chip case", 13, 15, Neon, 5.5f, 3.3f, 0.7f, 0.7f, light: true, order: 1),
                K("Plant", 5, 1, C(0.4f, 0.6f, 0.55f), -5.5f, -3.5f),
                K("Window", 26, 15, C(0.4f, 0.6f, 0.8f, 0.8f), -5.5f, 0.5f),
                K("Window", 26, 15, C(0.4f, 0.6f, 0.8f, 0.8f), -5.5f, -1.5f),
                K("Rug", 8, 5, C(0.3f, 0.27f, 0.2f), 0f, -1.5f, 3f, 2f, flat: true),
            };
            Make(1, 2, "The Konpeki Plaza heist", wall: new List<Prop>
                {
                    P("Sofa", 15, 9, C(0.45f, 0.55f, 0.75f), 2),
                    P("Plant", 5, 1, C(0.4f, 0.6f, 0.55f), 2),
                    P("Server rack", 15, 15, Neon, 1, light: true),
                    P("Painting", 16, 8, C(0.85f, 0.75f, 0.45f), 1),
                    P("Lamp", 12, 13, NeonYellow, 1, light: true),
                    // Look pass 3: the luggage waits by the walls (S9: suitcases and carts in the middle of the lobby).
                    P("Suitcase", 47, 5, C(0.75f, 0.7f, 0.5f), 2, scale: 0.8f),
                    P("Luggage cart", 15, 13, marble, 1, scale: 0.9f),
                    P("Vase", 4, 14, marble, 1, scale: 0.8f),
                },
                open: new List<Prop>(),
                decals: new List<Prop>(),
                cover: new List<Prop>
                {
                    P("Counter", 2, 8, wood, 2),
                    P("Luggage stack", 21, 12, C(0.6f, 0.55f, 0.65f), 1),
                    P("Server cabinet", 14, 15, Steel, 1),
                },
                Where.EndRoom, "The penthouse suite with the chip case", landmark,
                calm: new Calm { color = C(0.17f, 0.17f, 0.21f), checker = C(0.195f, 0.195f, 0.235f), share = 0.05f,
                    variants = new List<Prop> { P("Marble vein", 12, 12, C(0.23f, 0.23f, 0.28f)) } },
                wallTint: C(0.92f, 0.95f, 1f), wallPer100: 3f, decalsPer100: 0f, coverShare: 1f, coverBacking: C(0.12f, 0.12f, 0.15f),
                alarm: C(1f, 0.3f, 0.22f),
                groups: new List<Group>
                {
                    // The hotel lobby: the front desk, a bank of elevators (a floor number over them).
                    G("Front desk", 2, true,
                        K("Desk", 3, 8, wood, -1f, 0f), K("Desk", 4, 8, wood, 0f, 0f), K("Desk", 2, 8, wood, 1f, 0f),
                        K("Desk lamp", 12, 13, NeonYellow, 0f, 0.2f, 0.6f, 0.6f, light: true, order: 1),
                        K("Plant", 5, 1, C(0.4f, 0.6f, 0.55f), 2f, 0f)),
                    G("Elevators", 2, true,
                        K("Elevator", 6, 16, marble, -1f, 0f), K("Elevator", 6, 16, marble, 1f, 0f),
                        K("Floor display", 8, 5, C(0.05f, 0.05f, 0.08f), 0f, 0f, 0.9f, 0.6f),
                        K("Floor 4", 39, 17, NeonYellow, -0.18f, 0f, 0.36f, 0.36f, order: 1), K("Floor 2", 37, 17, NeonYellow, 0.18f, 0f, 0.36f, 0.36f, order: 1)),
                    G("Lounge", 1, true,
                        K("Sofa", 15, 9, C(0.45f, 0.55f, 0.75f), -0.8f, 0f), K("Sofa", 15, 9, C(0.45f, 0.55f, 0.75f), 0.8f, 0f),
                        K("Lamp", 12, 13, NeonYellow, 0f, 0f, 0.8f, 0.8f, light: true)),
                }, groupsPerRoom: 1.6f);
        }

        private static void ArasnackaTower()
        {
            Color glass = C(0.45f, 0.75f, 0.85f, 0.85f);
            Color pale = C(0.78f, 0.82f, 0.88f);
            var landmark = new List<Piece>
            {
                // The rooftop helipad (boss room, 28 x 18): a big H in a ring, edge lights, a wind sock.
                K("Helipad ring", 24, 14, C(0.9f, 0.88f, 0.55f, 0.5f), 0f, 0f, 7f, 7f, flat: true),
                K("Helipad H", 42, 18, C(0.95f, 0.92f, 0.6f, 0.55f), 0f, 0f, 3f, 3f, flat: true),
                K("Wind sock", 17, 8, NeonYellow, 12.5f, 7.5f),
                K("Antenna", 12, 13, pale, -12.5f, 7.5f),
                K("Antenna", 12, 13, pale, 12.5f, -7.5f),
            };
            foreach (var (x, y) in new[] { (-12.5f, 4.5f), (-12.5f, -4.5f), (12.5f, 4.5f), (12.5f, -4.5f), (-4.5f, 7.5f), (4.5f, 7.5f), (-4.5f, -7.5f), (4.5f, -7.5f) })
                landmark.Add(K("Edge light", 20, 13, NeonYellow, x, y, 0.6f, 0.6f, light: true));
            Make(1, 3, "Arasaka Tower", wall: new List<Prop>
                {
                    P("Glass panel", 26, 15, glass, 3, flip: false),
                    P("Company logo", 37, 0, pale, 1, flip: false),
                    P("Scanner", 17, 10, Neon, 2, light: true),
                    P("Turnstile", 3, 14, Steel, 2),
                    P("Camera", 47, 0, pale, 1, scale: 0.8f),
                    P("Plant", 5, 1, C(0.4f, 0.6f, 0.55f), 1),
                    P("Rope post", 8, 15, pale, 1, scale: 0.8f),
                    P("Cone", 35, 21, NeonYellow, 1, scale: 0.7f),
                },
                open: new List<Prop>(),
                decals: new List<Prop>
                {
                    P("Stripe", 11, 13, NeonYellow, 1),
                },
                cover: new List<Prop>
                {
                    P("Barrier", 3, 14, Steel, 2),
                    P("Checkpoint gate", 13, 11, pale, 1),
                    P("Desk", 2, 8, DarkSteel, 1),
                },
                Where.EndRoom, "The rooftop helipad", landmark,
                calm: Floor(C(0.12f, 0.13f, 0.17f), 0.08f, P("Panel seam", 13, 1, C(0.16f, 0.17f, 0.22f), 2), P("Grit", 46, 17, C(0.2f, 0.21f, 0.26f), 1)),
                wallTint: Color.white, landmarkOnly: false, wallPer100: 3f, decalsPer100: 1f, coverShare: 1f, coverBacking: C(0.1f, 0.1f, 0.14f),
                groups: new List<Group>
                {
                    NeonSign("ARASNACKA", NeonWhite, 2, everyFloor: true), VendingRow(1),
                    G("Security desk", 1, true,
                        K("Desk", 3, 8, DarkSteel, -0.5f, 0f), K("Desk", 2, 8, DarkSteel, 0.5f, 0f),
                        K("Monitor", 14, 8, Neon, 0f, 0.3f, 0.6f, 0.6f, light: true, order: 1)),
                }, groupsPerRoom: 1.2f);
            MarkEveryFloor(1, 3, "Neon sign ARASNACKA");
        }

        /// <summary>
        /// S15: a floor's company sign has to show (docs/art.md: Arasnacka Tower's glass lobby with the company sign), but
        /// it was one weighted pick among three and the S14 smoke run left it out. Sets the group's everyFloor on an asset
        /// an earlier build made, once (a migration: a value set in the Inspector since is kept). Only this field changes.
        /// </summary>
        private static void MarkEveryFloor(int level, int floor, string groupName)
        {
            var d = AssetDatabase.LoadAssetAtPath<FloorDressingData>(PathFor(level, floor));
            int index = d != null ? d.groups.FindIndex(g => g != null && g.name == groupName) : -1;
            if (index >= 0)
                EditorAssetUtil.Migrate(d, ($"groups.Array.data[{index}].everyFloor", false, true));
        }

        // ---------- Level 2: Elden Necklace (enemies spectral blue: props gold, stone, moss, wood) ----------

        private static readonly Color Gold = C(1f, 0.82f, 0.38f);
        private static readonly Color Stone = C(0.55f, 0.53f, 0.47f);
        private static readonly Color DarkStone = C(0.38f, 0.37f, 0.33f);
        private static readonly Color Moss = C(0.33f, 0.45f, 0.24f);
        private static readonly Color Wood = C(0.5f, 0.38f, 0.26f);

        private static readonly Color Canvas = C(0.62f, 0.56f, 0.42f);
        private static readonly Color FireCore = C(1f, 0.95f, 0.72f);

        /// <summary>
        /// A camp against a wall. Look pass 3: the pass-2 camp was a big brown "firelight" disc that read as a stain on the
        /// grass. Now: two tents on the wall row with a pack between them, and one row out a fire you can see (flames over
        /// their logs with a pale hot core, and a warm light pool instead of a painted one) between two stumps to sit on.
        /// (x, y) is the middle of the tents' row; dy (+1 or -1) points away from the wall. The core is lifted onto the
        /// flames (a lift is never flipped with a group's rows).
        /// </summary>
        private static IEnumerable<Piece> Camp(float x, float y, float dy)
        {
            yield return K("Tent", 6, 20, Canvas, x - 1.2f, y);
            yield return K("Tent", 7, 20, Canvas, x + 1.2f, y);
            yield return K("Pack", 47, 5, Wood, x, y, 0.6f, 0.6f);
            yield return K("Campfire", 14, 10, Gold, x, y + 1.15f * dy, light: true, lightRadius: 4.2f, motion: IdleMotion.Kind.Flame);
            yield return K("Fire core", 15, 10, FireCore, x, y + 1.15f * dy, 0.38f, 0.38f, order: 1, lift: 0.12f, motion: IdleMotion.Kind.Flame);
            yield return K("Seat stump", 18, 6, Wood, x - 1.1f, y + 1.35f * dy, 0.55f, 0.55f);
            yield return K("Seat stump", 18, 6, Wood, x + 1.1f, y + 1.35f * dy, 0.55f, 0.55f);
        }

        private static void Limpgrave()
        {
            var landmark = new List<Piece>
            {
                // The Site of Lace (start room; the site itself is at (-3.5, 2), placed by MelindaGuide): a ruined
                // shrine in the grass, a camp next to it.
                // Look pass 3: a soft ring that pulses gently (was a dotted circle, which read as a target).
                K("Glow ring", 39, 13, C(1f, 0.85f, 0.45f, 0.4f), -3.5f, 2f, 2.3f, 2.3f, flat: true, motion: IdleMotion.Kind.Pulse),
                K("Broken arch", 12, 11, Stone, -3.5f, 3.6f, 1.5f, 1f),
                K("Pillar", 8, 15, Stone, -5.5f, 2f),
                K("Pillar stump", 0, 13, DarkStone, -1.5f, 2f, 0.8f, 0.8f),
                K("Golden leaves", 30, 12, Gold, -4.5f, 0.5f, 0.6f, 0.6f, light: true),
                K("Tree", 4, 2, Moss, 5.5f, 3.5f),
                K("Tree", 0, 1, Moss, 4.5f, 3.5f),
                K("Tree", 4, 1, Moss, -5.5f, -2.5f),
                K("Ruin block", 19, 11, Stone, -5.5f, -3.5f, 0.9f, 0.9f),
                K("Ruin block", 20, 11, DarkStone, -4.5f, -3.5f, 0.8f, 0.8f),
                K("Flowers", 16, 6, Gold, -3.5f, -3.5f, 0.7f, 0.7f),
            };
            // The camp in the south-east corner, clear of every doorway.
            landmark.AddRange(Camp(4.1f, -3.5f, 1f));
            Make(2, 1, "Limgrave", wall: new List<Prop>
                {
                    P("Broken arch", 12, 11, Stone, 3),
                    P("Ruined wall", 0, 3, Stone, 3),
                    P("Ruin block", 18, 11, Stone, 1), P("Ruin block", 20, 11, Stone, 1),
                    P("Tree", 4, 2, Moss, 2), P("Tree", 0, 1, Moss, 1), P("Tree", 4, 1, Moss, 1),
                    P("Gravestone", 0, 14, DarkStone, 1),
                    P("Shrub", 14, 6, Moss, 1, scale: 0.8f),
                },
                open: new List<Prop>
                {
                    // Floor-level only in the open (look pass 3): pebbles and flowers in the grass.
                    P("Rocks", 16, 12, DarkStone, 2, scale: 0.7f),
                    P("Flowers", 16, 6, Gold, 2, scale: 0.7f),
                },
                decals: new List<Prop>
                {
                    P("Fallen leaves", 29, 11, C(0.75f, 0.58f, 0.25f), 2, scale: 0.7f),
                    P("Stones", 9, 3, DarkStone, 1),
                },
                cover: new List<Prop>
                {
                    P("Boulder", 17, 12, Stone, 2), P("Ruin block", 19, 11, Stone, 2), P("Ruin block", 18, 11, Stone, 1),
                    P("Ruin block", 20, 11, Stone, 1),
                },
                Where.StartRoom, "The Site of Lace", landmark,
                calm: Floor(C(0.12f, 0.16f, 0.09f), 0.12f, P("Grass", 5, 0, C(0.16f, 0.21f, 0.11f), 3), P("Grass", 1, 0, C(0.15f, 0.2f, 0.11f), 2),
                    P("Flower", 46, 17, C(0.42f, 0.36f, 0.16f), 1)),
                wallTint: Color.white, decalsPer100: 2.5f, coverShare: 1f, coverBacking: C(0.2f, 0.19f, 0.17f),
                groups: new List<Group>
                {
                    // Campfire camps against a wall: tents, a fire you can see, stumps to sit on.
                    G("Campfire camp", 3, true, new List<Piece>(Camp(0f, 0f, 1f)).ToArray()),
                    // Ruins against a wall: a broken arch with fallen blocks (look pass 3: it stood in the open).
                    G("Broken arch ruin", 2, true,
                        K("Broken arch", 12, 11, Stone, 0f, 0f, 1.4f, 1.4f),
                        K("Fallen block", 19, 11, DarkStone, -1.3f, 0f, 0.8f, 0.8f),
                        K("Rubble", 16, 12, DarkStone, 1.2f, 0.9f, 0.7f, 0.7f, flat: true)),
                }, groupsPerRoom: 1.3f);
        }

        private static void StormfailCastle()
        {
            Color seal = C(1f, 0.8f, 0.35f, 0.14f);
            var landmark = new List<Piece>
            {
                // The landing room (14 x 10): the sealed front gate in the north wall (towers, arch, portcullis, a glowing
                // golden seal), the side path off east.
                K("Gate tower", 5, 19, Stone, -6f, 3f, 1.4f, 2.2f),
                K("Gate tower", 5, 19, Stone, -2f, 3f, 1.4f, 2.2f),
                K("Gate arch", 12, 11, Stone, -4f, 3.1f, 2.8f, 2.4f),
                K("Portcullis", 5, 3, C(0.42f, 0.4f, 0.36f), -4f, 2.9f, 2.2f, 1.8f),
                K("Seal glow", 11, 1, seal, -4f, 2.6f, 3.2f, 2.6f, flat: true),
                K("Golden seal", 43, 6, Gold, -4f, 2.7f, 1.1f, 1.1f, light: true, order: 1),
                K("Rubble", 16, 12, Stone, -5.5f, 1.2f, 0.8f, 0.8f, flat: true),
                K("Rubble", 17, 12, DarkStone, -2.6f, 1.3f, 0.8f, 0.8f, flat: true),
                K("Banner", 17, 7, Gold, -0.5f, 3.5f),
                K("Torch", 4, 15, Gold, 1f, 3.5f, light: true, motion: IdleMotion.Kind.Flame),
                K("Side path sign", 48, 5, Wood, 4.5f, 1.5f),
                K("Arrow", 29, 20, Gold, 5.5f, 2.5f, 0.8f, 0.8f),
                K("Path stones", 9, 3, Stone, 5.5f, -1.5f, flat: true),
                K("Path stones", 9, 3, Stone, 4.5f, -1.5f, flat: true),
                K("Crates", 7, 5, Wood, 5.5f, -3.5f),
                K("Barrel", 13, 13, Wood, 4.5f, -3.5f),
            };
            Make(2, 2, "Stormveil Castle", wall: new List<Prop>
                {
                    P("Battlement", 0, 3, Stone, 3, flip: false),
                    P("Banner", 17, 7, Gold, 2, flip: false),
                    P("Torch", 4, 15, Gold, 2, light: true, motion: IdleMotion.Kind.Flame),
                    P("Portcullis", 5, 3, DarkStone, 1, flip: false),
                    P("Barrel", 13, 13, Wood, 1),
                    P("Crates", 7, 5, Wood, 1),
                },
                open: new List<Prop>
                {
                    P("Rubble", 16, 12, Stone, 3, scale: 0.7f),
                    P("Bones", 32, 12, C(0.8f, 0.78f, 0.7f), 1, scale: 0.7f),
                    P("Helmet", 32, 0, DarkStone, 1, scale: 0.6f),
                },
                decals: new List<Prop>
                {
                    P("Rubble", 18, 3, DarkStone, 2),
                    P("Moss", 5, 0, Moss, 1),
                },
                cover: new List<Prop>
                {
                    P("Crates", 7, 5, Wood, 2), P("Barrel", 13, 13, Wood, 1),
                    P("Rubble", 17, 12, Stone, 1), P("Wall chunk", 0, 3, Stone, 2),
                },
                Where.StartRoom, "The side path next to the sealed front gate", landmark,
                calm: Floor(C(0.165f, 0.16f, 0.15f), 0.1f, P("Pebble", 9, 3, C(0.21f, 0.2f, 0.19f), 2), P("Rubble", 18, 3, C(0.2f, 0.19f, 0.18f), 1),
                    P("Grit", 5, 0, C(0.2f, 0.195f, 0.185f), 2)),
                wallTint: C(0.95f, 0.95f, 0.92f), decalsPer100: 2.5f, coverShare: 1f, coverBacking: C(0.24f, 0.23f, 0.21f),
                groups: new List<Group>
                {
                    // Ramparts: crenellations along the wall, a torch at the end.
                    G("Rampart", 3, true,
                        K("Battlement", 0, 3, Stone, -1f, 0f), K("Battlement", 0, 3, Stone, 0f, 0f), K("Battlement", 0, 3, Stone, 1f, 0f),
                        K("Torch", 4, 15, Gold, 2f, 0f, light: true, motion: IdleMotion.Kind.Flame)),
                    G("Supply corner", 1, true, // against a wall (look pass 3)
                        K("Crates", 7, 5, Wood, 0f, 0f), K("Barrel", 13, 13, Wood, 1f, 0f), K("Barrel", 13, 13, Wood, 0.5f, 0.9f, 0.8f, 0.8f)),
                }, groupsPerRoom: 1f);
        }

        /// <summary>A brazier: a stone bowl on legs with a fire lifted onto it and a warm light pool around it.</summary>
        private static IEnumerable<Piece> Brazier(float x, float y, float radius)
        {
            yield return K("Brazier", 5, 14, C(0.5f, 0.48f, 0.44f), x, y);
            yield return K("Brazier fire", 15, 10, Gold, x, y, 0.75f, 0.75f, light: true, order: 1, lightRadius: radius, lift: 0.5f, motion: IdleMotion.Kind.Flame);
        }

        private static void GodrickFloor()
        {
            Color statue = C(0.62f, 0.6f, 0.55f);
            Color throne = C(0.58f, 0.44f, 0.18f);
            var landmark = new List<Piece>();
            // The throne hall (boss room, 30 x 20). Look pass 3: the S9 throne stood in front of the north doorway, so the
            // door clearance dropped everything but the flat dais. It is laid out for a way in from the north and mirrored
            // for one from the south (landmarkFacesEntrance): the carpet runs from the way in to a two-step dais at the far
            // wall, the throne on it with the crown above and a brazier on each side; big statues with glued arms line the
            // walls, wall braziers between them; a gold ring inlaid in the floor and a warm light pool fill the middle.
            const float far = -8.2f; // the far wall's row
            landmark.Add(K("Dais", 8, 5, C(0.3f, 0.25f, 0.17f), 0f, -7.4f, 7.5f, 2.6f, flat: true));
            landmark.Add(K("Dais step", 8, 5, C(0.4f, 0.33f, 0.21f), 0f, -7.9f, 5f, 1.6f, flat: true, order: 1));
            // Carpet (order 1) from the way in to the dais; the ring inlay under it (order 0): no flat overlaps at one order.
            landmark.Add(K("Royal carpet", 8, 5, C(0.34f, 0.2f, 0.11f), 0f, 1.2f, 2.6f, 14.6f, flat: true, order: 1));
            landmark.Add(K("Carpet trim", 8, 5, C(0.8f, 0.64f, 0.27f, 0.7f), -1.375f, 1.2f, 0.15f, 14.6f, flat: true, order: 1));
            landmark.Add(K("Carpet trim", 8, 5, C(0.8f, 0.64f, 0.27f, 0.7f), 1.375f, 1.2f, 0.15f, 14.6f, flat: true, order: 1));
            landmark.Add(K("Floor ring", 39, 13, C(1f, 0.82f, 0.38f, 0.22f), 0f, 1f, 8.5f, 8.5f, flat: true));
            landmark.Add(K("Floor ring", 39, 13, C(1f, 0.82f, 0.38f, 0.16f), 0f, 1f, 5.5f, 5.5f, flat: true));
            landmark.Add(K("Hall light", 8, 5, C(1f, 0.72f, 0.38f, 0f), 0f, 1f, 0.1f, 0.1f, flat: true, light: true, lightRadius: 8f));
            // The throne: a tall gold back, the seat and arms lifted down onto it, the crown lifted above (lifts never mirror).
            landmark.Add(K("Throne back", 10, 9, throne, 0f, -7.9f, 1.9f, 2.3f));
            landmark.Add(K("Throne seat", 8, 5, C(0.42f, 0.3f, 0.13f), 0f, -7.9f, 1.5f, 0.45f, order: 1, lift: -0.55f));
            landmark.Add(K("Throne arm", 8, 5, throne, -0.85f, -7.9f, 0.25f, 0.9f, order: 1, lift: -0.35f));
            landmark.Add(K("Throne arm", 8, 5, throne, 0.85f, -7.9f, 0.25f, 0.9f, order: 1, lift: -0.35f));
            landmark.Add(K("Crown", 44, 2, Gold, 0f, -7.9f, 0.9f, 0.9f, light: true, order: 1, lift: 1.4f));
            landmark.AddRange(Brazier(-3.4f, -7.6f, 6f));
            landmark.AddRange(Brazier(3.4f, -7.6f, 6f));
            foreach (float x in new[] { -13.2f, 13.2f })
                foreach (float y in new[] { -4.3f, 4.3f })
                    landmark.AddRange(Brazier(x, y, 5f));
            // Big statues with glued-on arms: along the near and far walls, then down both side walls.
            var spots = new List<(float x, float y)>();
            foreach (float x in new[] { -12.2f, -8.9f, -5.6f, 5.6f, 8.9f, 12.2f })
            {
                spots.Add((x, 8.2f));
                spots.Add((x, far));
            }
            foreach (float y in new[] { -6f, -2.6f, 2.6f, 6f })
            {
                spots.Add((-13.2f, y));
                spots.Add((13.2f, y));
            }
            for (int i = 0; i < spots.Count; i++)
            {
                var (x, y) = spots[i];
                landmark.Add(K("Statue", 24, 0, statue, x, y, 1.6f, 1.6f));
                landmark.Add(K("Glued arm", i % 2 == 0 ? 41 : 42, i % 2 == 0 ? 0 : 1, statue, x - 0.95f, y, 1.1f, 1.1f, order: 1, lift: 0.25f));
                landmark.Add(K("Glued arm", 40, 1, statue, x + 0.95f, y, 1.1f, 1.1f, order: 1, lift: -0.15f));
            }
            Make(2, 3, "Godrick's boss fight", wall: new List<Prop>
                {
                    P("Statue", 24, 0, statue, 2, flip: false),
                    P("Glued arm", 41, 0, statue, 2), P("Glued arm", 42, 1, statue, 1),
                    P("Bead string", 43, 7, Gold, 2),
                    P("Candelabra", 5, 15, Gold, 2, light: true, motion: IdleMotion.Kind.Flame),
                    P("Banner", 17, 7, Gold, 1, flip: false),
                },
                open: new List<Prop>
                {
                    P("Beads", 43, 6, Gold, 2, scale: 0.6f),
                    P("Loose arm", 40, 0, statue, 1, scale: 0.7f),
                },
                decals: new List<Prop>
                {
                    P("Rubble", 18, 3, DarkStone, 1),
                },
                cover: new List<Prop>
                {
                    P("Statue base", 8, 15, Stone, 2), P("Fallen statue", 24, 0, DarkStone, 1, flip: false),
                },
                Where.EndRoom, "The throne hall with the glued statues", landmark,
                calm: new Calm { color = C(0.18f, 0.16f, 0.13f), checker = C(0.165f, 0.148f, 0.12f), share = 0.06f,
                    variants = new List<Prop> { P("Pebble", 9, 3, C(0.23f, 0.21f, 0.17f), 1), P("Grit", 5, 0, C(0.22f, 0.2f, 0.16f), 1) } },
                wallTint: C(1f, 0.97f, 0.9f), landmarkOnly: true, wallPer100: 4f, decalsPer100: 1.5f, coverShare: 1f,
                coverBacking: C(0.25f, 0.23f, 0.19f), facesEntrance: true, focus: new Vector2(0f, -3.2f),
                groups: new List<Group>
                {
                    // A statue with arms glued on, along a wall.
                    G("Glued statue", 1, true,
                        K("Statue", 24, 0, statue, 0f, 0f),
                        K("Glued arm", 41, 0, statue, -0.6f, 0.15f, 0.7f, 0.7f, order: 1),
                        K("Glued arm", 40, 1, statue, 0.6f, -0.1f, 0.7f, 0.7f, order: 1),
                        K("Bead string", 43, 7, Gold, 1.6f, 0f, 0.8f, 0.8f)),
                }, groupsPerRoom: 1f);
        }

        // ---------- Level 3: the Core (enemies dark violet: dark blue-grey line art on off-white; never violet) ----------

        /// <summary>Look pass 2: the Core's props are dark blue-grey line art, so they read on the off-white floor.</summary>
        private static readonly Color Line = C(0.3f, 0.37f, 0.5f);
        private static readonly Color CoreWalls = C(0.5f, 0.56f, 0.68f);

        /// <summary>A word or number in small sheet letters, centred on x (flat on the floor, or standing).</summary>
        private static IEnumerable<Piece> Title(string text, Color tint, float x, float y, float size, bool flat = true, int order = 1,
            IdleMotion.Kind motion = IdleMotion.Kind.None)
        {
            float start = x - (text.Length - 1) * size * 0.5f;
            for (int i = 0; i < text.Length; i++)
            {
                char c = char.ToUpperInvariant(text[i]);
                int col, row;
                if (c >= 'A' && c <= 'Z') { int k = c - 'A'; col = 35 + k % 13; row = 18 + k / 13; }
                else if (c >= '0' && c <= '9') { col = 35 + (c - '0'); row = 17; }
                else continue;
                yield return K($"Letter {c}", col, row, tint, start + i * size, y, size, size, flat: flat, order: order, motion: motion);
            }
        }

        private static void DataLake()
        {
            // Look pass 3: rings spread out and fade (Ripple motion) instead of the dotted circles that read as targets.
            Color ring = C(0.38f, 0.48f, 0.66f, 0.6f);
            var ripple = IdleMotion.Kind.Ripple;
            var landmark = new List<Piece>
            {
                // Around 4472's note 7: rings spreading from it, and the one human thing in the lake (an office chair, a cup).
                K("Ripple", 39, 13, ring, 0f, 0f, 4f, 2.4f, flat: true, motion: ripple),
                K("Ripple", 39, 13, C(0.38f, 0.48f, 0.66f, 0.4f), 0f, 0f, 6.5f, 3.9f, flat: true, motion: ripple),
                K("Office chair", 11, 9, Line, 1.5f, 0.5f, flat: true), // floating, not standing in the way (look pass 3)
                K("Cup", 4, 14, Line, -1.2f, -0.6f, 0.6f, 0.6f),
            };
            var groups = new List<Group>();
            // Words floating on the lake: the letters bob as a wave, a soft ring spreads out from under them now and then.
            // S12: along the walls (not in the middle of the fights), lighter.
            foreach (string word in new[] { "HELLO", "THANKS", "SORRY", "DRAFT", "HELP", "WHY", "OK", "AGAIN" })
            {
                var pieces = new List<Piece>
                {
                    K("Ripple", 39, 13, C(0.38f, 0.48f, 0.66f, 0.35f), 0f, 0f, word.Length * 0.42f + 1.4f, 1.2f, flat: true, motion: ripple),
                };
                pieces.AddRange(Title(word, C(0.42f, 0.49f, 0.63f, 0.6f), 0f, 0f, 0.42f, motion: IdleMotion.Kind.Bob));
                groups.Add(G($"Floating word {word}", 1, true, pieces.ToArray()));
            }
            Make(3, 1, "ASSIST's own space", wall: new List<Prop>
                {
                    P("Buoy", 8, 15, Line, 2, scale: 0.8f),
                    P("Terminal", 14, 15, Line, 1, light: true),
                },
                open: new List<Prop>
                {
                    P("Floating file", 42, 16, Line, 2, scale: 0.6f),
                    P("Floating page", 45, 5, Line, 1, scale: 0.6f),
                },
                decals: new List<Prop>
                {
                    P("Wave", 37, 20, C(0.5f, 0.6f, 0.78f), 3, flip: false), P("Swell", 40, 20, C(0.5f, 0.6f, 0.78f), 1, flip: false),
                },
                cover: new List<Prop>
                {
                    P("Deep water", 8, 5, C(0.52f, 0.64f, 0.82f), 1, flip: false),
                },
                Where.NoteRoom, "Where 4472's note 7 is found", landmark,
                calm: Floor(C(0.84f, 0.88f, 0.93f), 0.07f, P("Wave", 37, 20, C(0.7f, 0.77f, 0.88f), 2), P("Dot", 46, 17, C(0.52f, 0.6f, 0.74f), 1)),
                wallTint: CoreWalls, wallPer100: 2.5f, decalsPer100: 4f, landmarkOnly: false,
                groups: groups, groupsPerRoom: 1.5f);
        }

        private static void TrainingSet()
        {
            Color l1Wall = C(0.25f, 0.65f, 0.75f);
            Color l2Wall = C(0.68f, 0.65f, 0.55f);
            Color glitch = C(0.3f, 1f, 1f);
            Color screen = C(0.05f, 0.05f, 0.08f), frame = C(0.45f, 0.5f, 0.62f);
            var landmark = new List<Piece>();
            // A wall of every archived game's title screen, copied (exit room, 14 x 10; north row next to the door, south
            // row by the south wall, the way down stays clear in the middle). Each is a dark screen in a frame with its
            // title spelled out in its own colours. Flat, like posters on the floor of the archive.
            var screens = new (float x, float y, string line1, string line2, Color tint)[]
            {
                (-3.4f, 2.9f, "CYBERJUNK", "2177", Neon),
                (3.4f, 2.9f, "ELDEN", "NECKLACE", Gold),
                (-3.4f, -2.9f, "SPACE", "ROCKS II", C(1f, 0.65f, 0.75f)),
                (3.4f, -2.9f, "KART", "QUEST 64", C(0.8f, 0.88f, 1f)),
            };
            foreach (var s in screens)
            {
                // The frame is four strips around the screen (nothing flat overlaps at the same order).
                landmark.Add(K("Title screen", 8, 5, screen, s.x, s.y, 4.8f, 1.55f, flat: true));
                landmark.Add(K("Frame top", 8, 5, frame, s.x, s.y + 0.85f, 5f, 0.15f, flat: true));
                landmark.Add(K("Frame bottom", 8, 5, frame, s.x, s.y - 0.85f, 5f, 0.15f, flat: true));
                landmark.Add(K("Frame left", 8, 5, frame, s.x - 2.475f, s.y, 0.15f, 1.55f, flat: true));
                landmark.Add(K("Frame right", 8, 5, frame, s.x + 2.475f, s.y, 0.15f, 1.55f, flat: true));
                landmark.AddRange(Title(s.line1, s.tint, s.x, s.y + 0.32f, 0.42f, order: 1));
                landmark.AddRange(Title(s.line2, s.tint, s.x, s.y - 0.32f, 0.42f, order: 1));
                landmark.Add(K("Screen light", 8, 5, new Color(s.tint.r, s.tint.g, s.tint.b, 0f), s.x, s.y, 0.1f, 0.1f, flat: true, light: true));
            }
            Make(3, 2, "Original: stitched from the earlier levels", wall: new List<Prop>
                {
                    P("Copied vending machine", 23, 10, NeonYellow, 2, light: true),
                    P("Copied holo-ad", 21, 10, l1Wall, 2, light: true),
                    P("Copied banner", 17, 7, Gold, 2, flip: false),
                    P("Copied torch", 4, 15, Gold, 1, light: true),
                    P("Copied tire", 15, 12, Steel, 1, scale: 0.8f),
                },
                open: new List<Prop>
                {
                    P("Copied rubble", 16, 12, l2Wall, 1, scale: 0.7f),
                },
                decals: new List<Prop>
                {
                    P("Glitch seam", 12, 12, glitch, 1, flip: false),
                },
                cover: new List<Prop>
                {
                    P("Neon wall", 5, 13, l1Wall, 1, flip: false),
                    P("Castle wall", 10, 17, l2Wall, 1, flip: false),
                },
                Where.EndRoom, "A wall of every archived game's title screen, copied", landmark,
                calm: new Calm { color = C(0.11f, 0.105f, 0.15f), stitch = C(0.165f, 0.16f, 0.15f), seam = KenneyPack.Cell(12, 12),
                    seamColor = glitch, share = 0.08f, variants = new List<Prop> { P("Grit", 5, 0, C(0.15f, 0.145f, 0.2f)) } },
                wallTint: CoreWalls, decalsPer100: 1.5f, coverShare: 1f, coverBacking: C(0.1f, 0.095f, 0.13f),
                groups: new List<Group>
                {
                    // A chunk of Cyberjunk (neon wall, the BAR sign) stitched to a chunk of castle brick, a glitch seam between.
                    // One row of 5 against the wall (S9: a 6-wide chunk with a second row inward never found room next to
                    // the doors and enemy spawns of the Core's rooms): the BAR sign is lit on the neon wall itself.
                    G("Cyberjunk next to castle", 2, true,
                        K("Neon wall", 5, 13, l1Wall, -2f, 0f), K("Neon wall", 5, 13, l1Wall, -1f, 0f),
                        K("BAR sign B", 36, 18, NeonYellow, -2.25f, 0f, 0.5f, 0.5f, light: true, order: 1),
                        K("BAR sign A", 35, 18, NeonYellow, -1.75f, 0f, 0.5f, 0.5f, order: 1),
                        K("BAR sign R", 39, 19, NeonYellow, -1.25f, 0f, 0.5f, 0.5f, order: 1),
                        K("Glitch seam", 12, 12, glitch, 0f, 0f),
                        K("Castle brick", 10, 17, l2Wall, 1f, 0f), K("Castle brick", 10, 17, l2Wall, 2f, 0f),
                        K("Copied banner", 17, 7, Gold, 1.5f, 0f, 0.7f, 0.7f, order: 1)),
                    G("Street next to castle", 1, true,
                        K("Copied vending machine", 23, 10, NeonYellow, -2f, 0f, light: true), K("Neon wall", 5, 13, l1Wall, -1f, 0f),
                        K("Glitch seam", 12, 12, glitch, 0f, 0f),
                        K("Castle brick", 10, 17, l2Wall, 1f, 0f), K("Copied torch", 4, 15, Gold, 2f, 0f, light: true)),
                }, groupsPerRoom: 1.2f);
        }

        private static void AssistArena()
        {
            // "One white, empty arena": a plain white floor, dark walls, a faint trace or two and nothing else.
            Make(3, 3, "Original: ASSIST's arena", wall: new List<Prop>(), open: new List<Prop>(),
                decals: new List<Prop>
                {
                    P("Circuit trace", 13, 15, C(0.72f, 0.76f, 0.84f), 1, flip: false),
                },
                cover: new List<Prop>(), Where.None, "ASSIST's fight (the arena stays empty)", new List<Piece>(),
                calm: Floor(C(0.93f, 0.93f, 0.94f), 0f), wallTint: CoreWalls, decalsPer100: 0.7f, minPerRoom: 0);
        }
    }
}
