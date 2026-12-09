using System.Collections.Generic;

namespace Game.LeetGrind
{
    /// <summary>The languages the code editor can run. Saved by number: add new ones at the END.</summary>
    public enum CodeLanguage
    {
        Java = 0,
        Python = 1,
        Cpp = 2,
    }

    public static class CodeLanguages
    {
        /// <summary>Every language, in the editor's picker order.</summary>
        public static readonly IReadOnlyList<CodeLanguage> All = new[] { CodeLanguage.Java, CodeLanguage.Python, CodeLanguage.Cpp };

        /// <summary>Lower-case name, as shown in the picker and saved: "java", "python", "cpp".</summary>
        public static string Id(CodeLanguage language) =>
            language == CodeLanguage.Python ? "python" : language == CodeLanguage.Cpp ? "cpp" : "java";

        /// <summary>The file the player's code is in, as the editor's tab shows it.</summary>
        public static string FileName(CodeLanguage language) =>
            language == CodeLanguage.Python ? "solution.py" : language == CodeLanguage.Cpp ? "solution.cpp" : "Solution.java";

        /// <summary>The tab's file icon letters.</summary>
        public static string Icon(CodeLanguage language) =>
            language == CodeLanguage.Python ? "Py" : language == CodeLanguage.Cpp ? "C+" : "J";

        public static bool TryParse(string id, out CodeLanguage language)
        {
            foreach (CodeLanguage l in All)
                if (Id(l) == id)
                {
                    language = l;
                    return true;
                }
            language = CodeLanguage.Java;
            return false;
        }

        /// <summary>The next language in the picker (wraps around).</summary>
        public static CodeLanguage Next(CodeLanguage language)
        {
            for (int i = 0; i < All.Count; i++)
                if (All[i] == language)
                    return All[(i + 1) % All.Count];
            return All[0];
        }
    }
}
