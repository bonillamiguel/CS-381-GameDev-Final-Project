using System.Collections.Generic;
using Game.Art.EditorTools;
using Game.Core;
using Game.Story.EditorTools;
using Game.Tools.EditorTools;
using Game.UI;
using Game.UI.EditorTools;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Meta.EditorTools
{
    /// <summary>
    /// archive.index (the bestiary): one BestiaryEntryData per enemy, elite, boss and imagination fragment
    /// (Data/Meta/Bestiary/), listed in Data/Meta/Bestiary.asset, and the BestiaryScreen for a scene. Text comes from
    /// docs/story.md (`bestiary-&lt;id&gt;`, elites share `bestiary-elite`); sprites and tints from the art library.
    /// Create-only like every builder. Run by Build Playable Scenes after the story import and the art library.
    /// </summary>
    public static class BestiaryBuilder
    {
        public const string DataPath = "Assets/_Project/Data/Meta/Bestiary.asset";
        public const string EntryFolder = "Assets/_Project/Data/Meta/Bestiary";
        public const string EliteNotesId = "bestiary-elite";
        private const int RowCount = 16;

        private struct Def
        {
            public string Id, Name, Key, Art;
            public BestiaryKind Kind;
            public int Area;
            public bool HasElite;
        }

        private static Def E(string id, string name, int area, string art, bool elite = true) =>
            new Def { Id = id, Name = name, Key = name, Art = art, Kind = BestiaryKind.Enemy, Area = area, HasElite = elite };

        private static Def B(string id, string name, int area, string art) =>
            new Def { Id = id, Name = name, Key = name, Art = art, Kind = BestiaryKind.Boss, Area = area };

        private static Def Frag(string id, string name) =>
            new Def { Id = id, Name = name, Key = name, Art = "fragment", Kind = BestiaryKind.Fragment, Area = 0 };

        /// <summary>Every entry, in list order. Names are the EnemyData / UpgradeData display names that unlock them.</summary>
        private static readonly Def[] Defs =
        {
            E("junk-drone", "Junk Drone", 1, "l1.enemy.melee"),
            E("booster-gang-punk", "Booster Gang Punk", 1, "l1.enemy.punk"),
            E("corpo-sec-drone", "Corpo Sec Drone", 1, "l1.enemy.secdrone"),
            E("mintac-officer", "MinTac Officer", 1, "l1.enemy.tank"),
            E("popup-ad", "Pop-up Ad", 1, "l1.enemy.minion"),
            E("smashed-turret", "Smashed Turret", 1, "l1.boss.turret", elite: false),
            E("smudged-soldier", "Smudged Soldier", 2, "l2.enemy.soldier"),
            E("night-shift-knight", "Crucible Night-Shift Knight", 2, "l2.enemy.tank"),
            E("leaky-jar", "Leaky Jar", 2, "l2.enemy.exploder"),
            E("spirit-jellyfish", "Spirit Jellyfish", 2, "l2.enemy.jellyfish"),
            E("spirit-letter", "Spirit Letter", 2, "l2.enemy.minion", elite: false),
            E("spirit-postcard", "Spirit Postcard", 2, "l2.enemy.minion.ranged", elite: false),
            E("autocomplete", "Autocomplete", 3, "l3.enemy.autocomplete"),
            E("content-filter", "Content Filter", 3, "l3.enemy.filter"),
            E("hallucination", "Hallucination", 3, "l3.enemy.hallucination"),
            E("captcha-turret", "CAPTCHA Turret", 3, "l3.enemy.captcha"),
            B("adam-smashed", "Adam Smashed", 1, "l1.boss"),
            B("godrick", "Godrick the Glued", 2, "l2.boss"),
            B("assist", "ASSIST", 3, "l3.boss"),
            Frag("speedrunners-notes", "Speedrunner's Notes"),
            Frag("lucky-dice", "Grandpa's Lucky Dice"),
            Frag("fridge-drawing", "Mom's Fridge Drawing"),
            Frag("cold-pizza", "Cold Pizza at 3 A.M."),
            Frag("hand-drawn-map", "Hand-Drawn Map"),
        };

        /// <summary>Creates the entries that are missing and the list. Returns the list.</summary>
        public static BestiaryData Build()
        {
            EditorAssetUtil.EnsureFolder(EntryFolder);
            var entries = new List<BestiaryEntryData>();
            var elites = new List<BestiaryEntryData>();
            DialogueData eliteNotes = StoryImporter.Get(EliteNotesId);
            foreach (Def d in Defs)
            {
                BestiaryEntryData entry = Entry(d.Id, d.Name, d.Kind, d.Area, d.Key, d.Art, StoryImporter.Get("bestiary-" + d.Id), null);
                entries.Add(entry);
                if (d.HasElite)
                    elites.Add(Entry("elite-" + d.Id, "Elite " + d.Name, BestiaryKind.Elite, d.Area, "Elite " + d.Name, d.Art, eliteNotes, entry));
            }
            entries.AddRange(elites);
            var data = EditorAssetUtil.LoadOrCreate<BestiaryData>(DataPath);
            EditorAssetUtil.Set(data, ("entries", entries));
            AssetDatabase.SaveAssets();
            return data;
        }

        public static BestiaryData Load() => AssetDatabase.LoadAssetAtPath<BestiaryData>(DataPath);

        private static BestiaryEntryData Entry(string id, string name, BestiaryKind kind, int area, string key, string art,
                                               DialogueData notes, BestiaryEntryData eliteOf)
        {
            var entry = EditorAssetUtil.LoadOrCreate<BestiaryEntryData>($"{EntryFolder}/Bestiary_{id}.asset");
            EditorAssetUtil.Set(entry,
                ("id", id), ("displayName", name), ("kind", kind), ("area", area), ("unlockKey", key),
                ("sprite", ArtApplier.SpriteOf(art)), ("tint", ArtApplier.TintOf(art)), ("notes", notes), ("eliteOf", eliteOf));
            return entry;
        }

        /// <summary>The archive.index screen in the open scene (over the pause menu). Hidden until a menu opens it.</summary>
        public static BestiaryScreen BuildScreen(UiTheme theme, BestiaryData data)
        {
            Canvas canvas = UiFactory.Canvas("ArchiveIndex", PauseMenuBuilder.SortingOrder + 1, theme);
            RectTransform screen = UiFactory.Fill(canvas.transform, "Screen");
            UiFactory.Image(screen, theme.overlay, raycast: true);
            var center = new Vector2(0.5f, 0.5f);
            RectTransform window = UiFactory.Rect(screen, "Window", center, center, center, Vector2.zero, new Vector2(1720f, 980f));
            UiFactory.Image(window, theme.background, raycast: true);
            RectTransform tabBar = UiFactory.Rect(window, "TabBar", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), Vector2.zero,
                new Vector2(0f, 52f));
            UiFactory.Image(tabBar, theme.panel);
            UiFactory.Label(tabBar, "Tab", "  archive.index", theme.smallSize, theme.text, TextAnchor.MiddleLeft, inset: 12f);

            var tabs = new List<Button>();
            string[] tabLabels = { "enemies", "elites", "bosses", "fragments" };
            for (int i = 0; i < tabLabels.Length; i++)
            {
                Button t = UiFactory.Button(window, $"Tab_{tabLabels[i]}", tabLabels[i], new Vector2(0f, 1f),
                    new Vector2(150f + i * 250f, -100f), new Vector2(230f, 56f), theme, theme.smallSize + 2);
                t.GetComponentInChildren<Text>().color = theme.function;
                tabs.Add(t);
            }
            var rows = new List<Button>();
            for (int i = 0; i < RowCount; i++)
            {
                Button r = UiFactory.Button(window, $"Row{i}", "", new Vector2(0f, 1f), new Vector2(370f, -170f - i * 44f),
                    new Vector2(660f, 40f), theme, theme.smallSize, TextAnchor.MiddleLeft);
                rows.Add(r);
            }
            Text count = UiFactory.Label(
                UiFactory.Rect(window, "Count", Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(40f, 30f), new Vector2(660f, 44f)),
                "", theme.smallSize + 2, theme.comment, TextAnchor.MiddleLeft);

            RectTransform page = UiFactory.Rect(window, "Page", Vector2.zero, Vector2.one, new Vector2(1f, 0.5f),
                new Vector2(-40f, -20f), new Vector2(-760f, -220f));
            UiFactory.Image(page, theme.panel);
            RectTransform iconRect = UiFactory.Rect(page, "Icon", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(30f, -30f), new Vector2(180f, 180f));
            Image icon = UiFactory.Image(iconRect, Color.white);
            icon.preserveAspect = true;
            Text name = UiFactory.Label(
                UiFactory.Rect(page, "Name", new Vector2(0f, 1f), Vector2.one, new Vector2(0f, 1f), new Vector2(240f, -40f), new Vector2(-270f, 70f)),
                "", theme.headingSize, theme.text, TextAnchor.UpperLeft, FontStyle.Bold);
            Text meta = UiFactory.Label(
                UiFactory.Rect(page, "Meta", new Vector2(0f, 1f), Vector2.one, new Vector2(0f, 1f), new Vector2(240f, -120f), new Vector2(-270f, 50f)),
                "", theme.smallSize + 2, theme.comment, TextAnchor.UpperLeft);
            Text body = UiFactory.Label(
                UiFactory.Rect(page, "Body", Vector2.zero, Vector2.one, new Vector2(0.5f, 1f), new Vector2(0f, -240f), new Vector2(-60f, -270f)),
                "", theme.bodySize - 2, theme.text, TextAnchor.UpperLeft);
            body.lineSpacing = 1.15f;
            Button back = UiFactory.Button(window, "BackButton", "< back  [Esc]", new Vector2(1f, 0f), new Vector2(-240f, 52f),
                new Vector2(360f, 64f), theme);

            var bestiary = canvas.gameObject.AddComponent<BestiaryScreen>();
            EditorAssetUtil.Set(bestiary,
                ("root", screen.gameObject), ("bestiary", data), ("tabButtons", tabs), ("rowButtons", rows), ("countText", count),
                ("icon", icon), ("nameText", name), ("metaText", meta), ("bodyText", body), ("backButton", back));
            screen.gameObject.SetActive(false);
            return bestiary;
        }
    }
}
