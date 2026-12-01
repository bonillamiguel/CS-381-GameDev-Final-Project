using System.Collections.Generic;
using Game.Tools.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Game.LeetGrind.EditorTools
{
    /// <summary>
    /// Scene setup for LeetGrind, called by Build Playable Scenes: a "LeetGrind" object with a ProblemCatalog listing
    /// every CodingProblem asset in Data/LeetGrind. Never creates or changes the problem assets (they are written by
    /// hand in the Inspector).
    /// </summary>
    public static class LeetGrindSceneSetup
    {
        public const string ProblemsFolder = "Assets/_Project/Data/LeetGrind";

        /// <summary>Every CodingProblem in Data/LeetGrind, sorted by asset path.</summary>
        public static List<CodingProblem> AllProblems()
        {
            var problems = new List<CodingProblem>();
            if (!AssetDatabase.IsValidFolder(ProblemsFolder))
                return problems;
            var paths = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(CodingProblem), new[] { ProblemsFolder }))
                paths.Add(AssetDatabase.GUIDToAssetPath(guid));
            paths.Sort(System.StringComparer.Ordinal);
            foreach (string path in paths)
            {
                var p = AssetDatabase.LoadAssetAtPath<CodingProblem>(path);
                if (p != null)
                    problems.Add(p);
            }
            return problems;
        }

        public const string DebugProblemId = "three-sum";

        /// <summary>The problem the editor's debug key opens: Three Sum, or the first one.</summary>
        public static CodingProblem DebugProblem(ProblemCatalog catalog)
        {
            if (catalog == null)
                return null;
            CodingProblem p = catalog.Find(DebugProblemId);
            return p != null ? p : catalog.Problems.Count > 0 ? catalog.Problems[0] : null;
        }

        /// <summary>Adds the catalog object to the open scene.</summary>
        public static ProblemCatalog AddCatalog()
        {
            var catalog = new GameObject("LeetGrind").AddComponent<ProblemCatalog>();
            List<CodingProblem> problems = AllProblems();
            if (problems.Count == 0)
                Debug.LogWarning($"[LeetGrind] No CodingProblem assets in {ProblemsFolder}.");
            EditorAssetUtil.Set(catalog, ("problems", problems));
            return catalog;
        }
    }
}
