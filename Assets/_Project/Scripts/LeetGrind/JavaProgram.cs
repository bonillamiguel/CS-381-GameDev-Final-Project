using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace Game.LeetGrind
{
    /// <summary>
    /// Puts the harness's Main and the player's code into one Main.java, and maps Main.java line numbers back to the
    /// player's lines. Pure C#.
    ///
    /// Layout (the source launcher runs the FIRST top-level class, so Main comes first, and Java needs every import
    /// before the first class, so the player's imports move up):
    ///   line 1            import java.util.*;      (LeetCode-style default)
    ///   lines 2..         the player's import lines, one per line (their own line blanked where it was)
    ///   then              class Main (the harness)
    ///   then              the player's code, line for line (player line n = Main.java line n + offset)
    /// </summary>
    public class JavaProgram : IPlayerLines
    {
        private static readonly Regex ImportLine = new Regex(@"^\s*import\s+(static\s+)?[\w.]+(\.\*)?\s*;\s*$");
        private static readonly Regex PackageLine = new Regex(@"^\s*package\s+[\w.]+\s*;\s*$");
        private static readonly Regex FileLine = new Regex(@"Main\.java:(\d+)");

        public string Source { get; private set; }
        /// <summary>Main.java line of the player's line 1.</summary>
        public int CodeStartLine { get; private set; }

        private readonly Dictionary<int, int> importLines = new Dictionary<int, int>(); // Main.java line -> player line

        public static JavaProgram Assemble(string playerCode, string mainClass)
        {
            var program = new JavaProgram();
            string[] lines = (playerCode ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            var header = new StringBuilder("import java.util.*;\n");
            int javaLine = 2;
            for (int i = 0; i < lines.Length; i++)
            {
                if (ImportLine.IsMatch(lines[i]))
                {
                    header.Append(lines[i].Trim()).Append('\n');
                    program.importLines[javaLine++] = i + 1;
                    lines[i] = "";
                }
                else if (PackageLine.IsMatch(lines[i]))
                {
                    lines[i] = ""; // everything lives in the default package
                }
            }

            string main = mainClass.EndsWith("\n") ? mainClass : mainClass + "\n";
            program.CodeStartLine = javaLine + CountLines(main);
            program.Source = header + main + string.Join("\n", lines) + "\n";
            return program;
        }

        /// <summary>The player's line for a Main.java line, or 0 if it is in the harness's code.</summary>
        public int ToPlayerLine(int javaLine)
        {
            if (javaLine >= CodeStartLine)
                return javaLine - CodeStartLine + 1;
            return importLines.TryGetValue(javaLine, out int line) ? line : 0;
        }

        /// <summary>"Main.java:12" -> "line 7" (player code) or "test harness" (harness code), everywhere in the text.</summary>
        public string MapLines(string text)
        {
            if (string.IsNullOrEmpty(text))
                return "";
            return FileLine.Replace(text, m =>
            {
                int player = ToPlayerLine(int.Parse(m.Groups[1].Value));
                return player > 0 ? $"line {player}" : "test harness";
            });
        }

        private static int CountLines(string text)
        {
            int n = 0;
            foreach (char c in text)
                if (c == '\n')
                    n++;
            return n;
        }
    }
}
