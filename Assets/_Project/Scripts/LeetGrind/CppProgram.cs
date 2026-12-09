using System.Text;
using System.Text.RegularExpressions;

namespace Game.LeetGrind
{
    /// <summary>
    /// The player's lines in g++'s messages (IPlayerLines for C++). solution.cpp is the player's own file, so its line
    /// numbers are theirs: "solution.cpp:4:12: error: ..." reads "line 4: error: ...". Anything in main.cpp (the driver)
    /// reads "test harness: ..." (CodeJudge adds the signature hint under it), and so does a link error (a method that
    /// is declared but never written). "In file included from" lines and the linker's long paths are dropped.
    /// </summary>
    public sealed class CppProgram : IPlayerLines
    {
        public static readonly CppProgram Instance = new CppProgram();

        private static readonly Regex Solution = new Regex(@"(?:[^\s:""]*[\/])?solution\.cpp:(\d+)(?::\d+)?");
        private static readonly Regex Driver = new Regex(@"(?:[^\s:""]*[\/])?main\.cpp:(\d+)(?::\d+)?");
        private static readonly Regex Linker = new Regex(@"^.*?\bld(?:\.exe)?:\s*(?:[^\s]*\.o:)?(?:main\.cpp:\(\S*\):\s*)?");

        public int ToPlayerLine(int programLine) => programLine;

        public string MapLines(string text)
        {
            if (string.IsNullOrEmpty(text))
                return "";
            var sb = new StringBuilder();
            foreach (string raw in text.Replace("\r\n", "\n").Split('\n'))
            {
                string line = raw;
                string trimmed = line.TrimStart();
                if (trimmed.StartsWith("In file included from") || trimmed.StartsWith("from ") ||
                    trimmed.StartsWith("compilation terminated") || trimmed.StartsWith("collect2") ||
                    trimmed.StartsWith("main.cpp: In ") || trimmed.StartsWith("main.cpp: At "))
                    continue;
                if (trimmed.StartsWith("solution.cpp: "))
                    line = trimmed.Substring("solution.cpp: ".Length); // "In member function '...':"
                if (line.Contains("undefined reference"))
                    line = "test harness: " + Linker.Replace(line, "");
                line = Solution.Replace(line, m => $"line {m.Groups[1].Value}");
                line = Driver.Replace(line, "test harness");
                sb.Append(line).Append('\n');
            }
            return sb.ToString().TrimEnd();
        }
    }
}
