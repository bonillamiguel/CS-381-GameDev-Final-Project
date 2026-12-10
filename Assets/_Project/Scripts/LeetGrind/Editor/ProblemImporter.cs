using System;
using System.Collections.Generic;
using System.IO;
using Game.Tools.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Game.LeetGrind.EditorTools
{
    /// <summary>
    /// Data/LeetGrind/Source/&lt;id&gt;.json -> Data/LeetGrind/Problem_&lt;Name&gt;.asset (docs/leetgrind.md). Like the story
    /// importer, the JSON is the source: an imported problem is overwritten on every import (edit the JSON, not the
    /// asset). A file with "fillEmptyOnly": true only fills the asset's empty fields, so a problem written by hand in
    /// the Inspector (Three Sum) keeps its text and tests. Run by Build Playable Scenes, or Tools > LeetGrind > Import.
    /// </summary>
    public static class ProblemImporter
    {
        public const string SourceFolder = LeetGrindSceneSetup.ProblemsFolder + "/Source";

#pragma warning disable CS0649 // filled by JsonUtility
        [Serializable]
        private class LanguageSource
        {
            public string[] starter;
            public string[] reference;
        }

        [Serializable]
        private class ProblemSource
        {
            public string id;
            public string title;
            public string asset;
            public string harness;
            public int creditsReward;
            public int terminalOrder;
            public bool fillEmptyOnly;
            public string[] description;
            public ProblemTest[] examples;
            public ProblemTest[] hidden;
            public LanguageSource java;
            public LanguageSource python;
            public LanguageSource cpp;
        }
#pragma warning restore CS0649

        [MenuItem("Tools/LeetGrind/Import Data∕LeetGrind∕Source")]
        private static void ImportFromMenu()
        {
            int n = ImportAll();
            Debug.Log($"[LeetGrind] Imported {n} problem file(s) from {SourceFolder}.");
        }

        /// <summary>Imports every JSON file in Source. Returns how many were imported.</summary>
        public static int ImportAll()
        {
            string folder = Path.GetFullPath(SourceFolder);
            if (!Directory.Exists(folder))
                return 0;
            var files = new List<string>(Directory.GetFiles(folder, "*.json"));
            files.Sort(StringComparer.Ordinal);
            int count = 0;
            foreach (string file in files)
            {
                ProblemSource source;
                try
                {
                    source = JsonUtility.FromJson<ProblemSource>(File.ReadAllText(file));
                }
                catch (Exception e)
                {
                    Debug.LogError($"[LeetGrind] {Path.GetFileName(file)} isn't valid JSON: {e.Message}");
                    continue;
                }
                if (source == null || string.IsNullOrEmpty(source.id) || !Enum.TryParse(source.harness, out ProblemHarness harness))
                {
                    Debug.LogError($"[LeetGrind] {Path.GetFileName(file)}: needs an id and a harness from the ProblemHarness enum.");
                    continue;
                }
                Import(source, harness);
                count++;
            }
            AssetDatabase.SaveAssets();
            return count;
        }

        /// <summary>"Best Time to Buy" -> "Problem_BestTimeToBuy".</summary>
        public static string AssetName(string title)
        {
            var sb = new System.Text.StringBuilder("Problem_");
            bool upper = true;
            foreach (char c in title ?? "")
            {
                if (!char.IsLetterOrDigit(c))
                {
                    upper = true;
                    continue;
                }
                sb.Append(upper ? char.ToUpperInvariant(c) : c);
                upper = false;
            }
            return sb.ToString();
        }

        private static void Import(ProblemSource source, ProblemHarness harness)
        {
            string name = string.IsNullOrEmpty(source.asset) ? AssetName(source.title) : source.asset;
            string path = $"{LeetGrindSceneSetup.ProblemsFolder}/{name}.asset";
            var problem = AssetDatabase.LoadAssetAtPath<CodingProblem>(path);
            bool created = problem == null;
            if (created)
            {
                problem = ScriptableObject.CreateInstance<CodingProblem>();
                AssetDatabase.CreateAsset(problem, path);
            }
            bool fillOnly = source.fillEmptyOnly && !created;

            var so = new SerializedObject(problem);
            SetString(so, "id", source.id, fillOnly);
            SetString(so, "title", source.title, fillOnly);
            SetString(so, "description", Lines(source.description), fillOnly);
            SetString(so, "starterCode", Lines(source.java?.starter), fillOnly);
            SetString(so, "referenceSolution", Lines(source.java?.reference), fillOnly);
            SetString(so, "pythonStarterCode", Lines(source.python?.starter), fillOnly);
            SetString(so, "pythonReferenceSolution", Lines(source.python?.reference), fillOnly);
            SetString(so, "cppStarterCode", Lines(source.cpp?.starter), fillOnly);
            SetString(so, "cppReferenceSolution", Lines(source.cpp?.reference), fillOnly);
            SetInt(so, "harness", (int)harness, fillOnly);
            SetInt(so, "creditsReward", source.creditsReward, fillOnly);
            SetInt(so, "terminalOrder", source.terminalOrder, fillOnly);
            SetTests(so, "exampleTests", source.examples, fillOnly);
            SetTests(so, "hiddenTests", source.hidden, fillOnly);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(problem);
        }

        /// <summary>Lines joined with "\n" (code gets a final newline), or null if there are none.</summary>
        private static string Lines(string[] lines) =>
            lines == null || lines.Length == 0 ? null : string.Join("\n", lines) + (lines.Length > 1 ? "\n" : "");

        private static void SetString(SerializedObject so, string field, string value, bool fillOnly)
        {
            SerializedProperty p = EditorAssetUtil.Prop(so, field);
            if (value == null || (fillOnly && !string.IsNullOrEmpty(p.stringValue)))
                return;
            p.stringValue = value.EndsWith("\n") && field == "description" ? value.TrimEnd('\n') : value;
        }

        private static void SetInt(SerializedObject so, string field, int value, bool fillOnly)
        {
            SerializedProperty p = EditorAssetUtil.Prop(so, field);
            if (fillOnly && p.intValue != 0)
                return;
            p.intValue = value;
        }

        private static void SetTests(SerializedObject so, string field, ProblemTest[] tests, bool fillOnly)
        {
            SerializedProperty p = EditorAssetUtil.Prop(so, field);
            if (tests == null || tests.Length == 0 || (fillOnly && p.arraySize > 0))
                return;
            p.arraySize = tests.Length;
            for (int i = 0; i < tests.Length; i++)
            {
                SerializedProperty e = p.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("name").stringValue = tests[i].name ?? "";
                e.FindPropertyRelative("input").stringValue = tests[i].input ?? "";
                e.FindPropertyRelative("expected").stringValue = tests[i].expected ?? "";
            }
        }
    }
}
