using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Game.Core;
using Game.Tools.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Game.Story.EditorTools
{
    /// <summary>
    /// Tools > Story > Import docs/story.md. docs/story.md is the script: every "### `id`" section becomes a DialogueData
    /// at Data/Dialogue/Story/&lt;id&gt;.asset (overwritten each import, GUIDs kept), one line per "- **Speaker:** text"
    /// or "- text" bullet. Draft markers are stripped. Builders get the assets with Get(id). Runs in Build Playable Scenes.
    /// </summary>
    public static class StoryImporter
    {
        public const string Folder = "Assets/_Project/Data/Dialogue/Story";
        public const string DraftMarker = "*(draft, for Harrison to review)*";
        private static readonly Regex Heading = new Regex(@"^###\s+`([a-z0-9\-]+)`\s*$");
        private static readonly Regex SpeakerLine = new Regex(@"^-\s+\*\*(.+?):\*\*\s*(.*)$");
        private static readonly Regex PlainLine = new Regex(@"^-\s+(.*)$");

        public static string ScriptPath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "docs", "story.md"));

        [MenuItem("Tools/Story/Import docs∕story.md")]
        private static void ImportMenu()
        {
            int count = ImportAll();
            EditorUtility.DisplayDialog("Story import", $"Imported {count} conversations from docs/story.md into {Folder}.", "OK");
        }

        /// <summary>Parses docs/story.md: id -> lines (speaker, text).</summary>
        public static Dictionary<string, List<(string speaker, string text)>> Parse(string markdown)
        {
            var result = new Dictionary<string, List<(string, string)>>();
            List<(string, string)> current = null;
            foreach (string raw in markdown.Replace("\r", "").Split('\n'))
            {
                string line = raw.TrimEnd();
                Match heading = Heading.Match(line);
                if (heading.Success)
                {
                    current = new List<(string, string)>();
                    result[heading.Groups[1].Value] = current;
                    continue;
                }
                if (line.StartsWith("#") || line.StartsWith("---"))
                {
                    current = null;
                    continue;
                }
                if (current == null)
                    continue;
                Match m = SpeakerLine.Match(line);
                if (m.Success)
                    current.Add((m.Groups[1].Value.Trim(), Clean(m.Groups[2].Value)));
                else if ((m = PlainLine.Match(line)).Success)
                    current.Add(("", Clean(m.Groups[1].Value)));
            }
            return result;
        }

        private static string Clean(string text) => text.Replace(DraftMarker, "").Trim();

        /// <summary>Writes every conversation in docs/story.md to its DialogueData asset. Returns how many.</summary>
        public static int ImportAll()
        {
            string path = ScriptPath;
            if (!File.Exists(path))
            {
                Debug.LogError($"[StoryImporter] {path} not found.");
                return 0;
            }
            Dictionary<string, List<(string speaker, string text)>> script = Parse(File.ReadAllText(path));
            EditorAssetUtil.EnsureFolder(Folder);
            foreach (KeyValuePair<string, List<(string speaker, string text)>> entry in script)
            {
                string assetPath = AssetPath(entry.Key);
                var asset = AssetDatabase.LoadAssetAtPath<DialogueData>(assetPath);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<DialogueData>();
                    AssetDatabase.CreateAsset(asset, assetPath);
                }
                var so = new SerializedObject(asset);
                so.FindProperty("id").stringValue = entry.Key;
                SerializedProperty lines = so.FindProperty("lines");
                lines.arraySize = entry.Value.Count;
                for (int i = 0; i < entry.Value.Count; i++)
                {
                    SerializedProperty line = lines.GetArrayElementAtIndex(i);
                    line.FindPropertyRelative("speaker").stringValue = entry.Value[i].speaker;
                    line.FindPropertyRelative("text").stringValue = entry.Value[i].text;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
            }
            // Lines cut from the script leave the game too: a conversation whose id is gone from docs/story.md is deleted.
            var removed = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:DialogueData", new[] { Folder }))
            {
                string found = AssetDatabase.GUIDToAssetPath(guid);
                string id = Path.GetFileNameWithoutExtension(found);
                if (Path.GetDirectoryName(found).Replace('\\', '/') == Folder && !script.ContainsKey(id) && AssetDatabase.DeleteAsset(found))
                    removed.Add(id);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[StoryImporter] Imported {script.Count} conversations from docs/story.md." +
                      (removed.Count > 0 ? $" Removed {removed.Count} no longer in it: {string.Join(", ", removed)}." : ""));
            return script.Count;
        }

        public static string AssetPath(string id) => $"{Folder}/{id}.asset";

        /// <summary>The imported conversation (imports first if it's missing). Logs an error if docs/story.md has no such id.</summary>
        public static DialogueData Get(string id)
        {
            var asset = AssetDatabase.LoadAssetAtPath<DialogueData>(AssetPath(id));
            if (asset == null)
            {
                ImportAll();
                asset = AssetDatabase.LoadAssetAtPath<DialogueData>(AssetPath(id));
            }
            if (asset == null)
                Debug.LogError($"[StoryImporter] docs/story.md has no section `{id}`.");
            return asset;
        }

        public static List<DialogueData> GetAll(params string[] ids)
        {
            var list = new List<DialogueData>();
            foreach (string id in ids)
                list.Add(Get(id));
            return list;
        }
    }
}
