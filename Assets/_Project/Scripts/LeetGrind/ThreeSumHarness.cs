using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Game.LeetGrind
{
    /// <summary>
    /// Three Sum, LeetCode style: the player writes
    ///   class Solution { public List&lt;List&lt;Integer&gt;&gt; threeSum(int[] nums) { ... } }
    /// Test input: the array, "[-1,0,1,2,-1,-4]". Expected: the triplets, "[[-1,-1,2],[-1,0,1]]" ("[]" for none).
    /// Answers are compared ignoring the order of the triplets and the order inside each triplet; duplicates count
    /// (a duplicate triplet is a wrong answer).
    /// </summary>
    public class ThreeSumHarness : IProblemHarness, IPythonHarness, ICppHarness
    {
        public string CppSignatureHint =>
            "Your code needs: class Solution { public: vector<vector<int>> threeSum(vector<int>& nums) { ... } };";

        public string BuildCpp(IReadOnlyList<string> inputs, string marker)
        {
            var tests = new List<(string, string)>();
            foreach (string input in inputs)
                tests.Add((CppDriver.IntVector("a0", HarnessText.ArrayBody(input)), "judge::fmt(Solution().threeSum(a0))"));
            return CppDriver.Build(marker, tests);
        }

        public string PythonSignatureHint =>
            "Your code needs: class Solution: def threeSum(self, nums: List[int]) -> List[List[int]]: ...";

        public string BuildPython(IReadOnlyList<string> inputs, string marker)
        {
            var tests = new List<string>();
            foreach (string input in inputs)
                tests.Add("(" + PythonDriver.List(HarnessText.ArrayBody(input)) + ",)");
            return PythonDriver.Build(marker, tests, "threeSum", PythonSignatureHint, "fmt(S().threeSum(*args))");
        }

        public string SignatureHint => "Your code needs: class Solution { public List<List<Integer>> threeSum(int[] nums) { ... } }";

        public bool TryCheckTest(ProblemTest test, out string problem)
        {
            problem = null;
            if (test == null)
            {
                problem = "empty test";
                return false;
            }
            if (!TryParseArray(test.input, out _))
            {
                problem = $"input '{test.input}' isn't an int array like [-1,0,1]";
                return false;
            }
            if (!TryParseTriplets(test.expected, out _))
            {
                problem = $"expected '{test.expected}' isn't a list of int lists like [[-1,0,1]]";
                return false;
            }
            return true;
        }

        public string BuildMain(IReadOnlyList<string> inputs, string marker)
        {
            var decl = new StringBuilder("String[] tests = {");
            for (int i = 0; i < inputs.Count; i++)
            {
                TryParseArray(inputs[i], out List<long> nums);
                if (i > 0)
                    decl.Append(", ");
                decl.Append(JudgeProtocol.JavaString(string.Join(",", nums.ConvertAll(v => v.ToString(CultureInfo.InvariantCulture)))));
            }
            decl.Append("};");

            const string helpers =
                "    static int[] parse(String s) {\n" +
                "        if (s.isEmpty()) return new int[0];\n" +
                "        String[] parts = s.split(\",\");\n" +
                "        int[] a = new int[parts.length];\n" +
                "        for (int k = 0; k < parts.length; k++) a[k] = Integer.parseInt(parts[k]);\n" +
                "        return a;\n" +
                "    }\n" +
                "    static String fmt(java.util.List<java.util.List<Integer>> r) {\n" +
                "        if (r == null) return \"null\";\n" +
                "        StringBuilder sb = new StringBuilder(\"[\");\n" +
                "        for (int k = 0; k < r.size(); k++) {\n" +
                "            if (k > 0) sb.append(',');\n" +
                "            java.util.List<Integer> t = r.get(k);\n" +
                "            if (t == null) { sb.append(\"null\"); continue; }\n" +
                "            sb.append('[');\n" +
                "            for (int j = 0; j < t.size(); j++) {\n" +
                "                if (j > 0) sb.append(',');\n" +
                "                sb.append(t.get(j));\n" +
                "            }\n" +
                "            sb.append(']');\n" +
                "        }\n" +
                "        return sb.append(']').toString();\n" +
                "    }\n";
            return JudgeProtocol.Main(marker, decl.ToString(), "fmt(new Solution().threeSum(parse(tests[i])))", helpers);
        }

        public bool Matches(string expected, string actual)
        {
            if (!TryParseTriplets(expected, out List<long[]> want) || !TryParseTriplets(actual, out List<long[]> got))
                return false;
            if (want.Count != got.Count)
                return false;
            Normalize(want);
            Normalize(got);
            for (int i = 0; i < want.Count; i++)
            {
                if (want[i].Length != got[i].Length)
                    return false;
                for (int j = 0; j < want[i].Length; j++)
                    if (want[i][j] != got[i][j])
                        return false;
            }
            return true;
        }

        // ---------- Parsing (pure, public for tests) ----------

        /// <summary>Sorts inside each triplet, then the triplets themselves.</summary>
        public static void Normalize(List<long[]> triplets)
        {
            foreach (long[] t in triplets)
                Array.Sort(t);
            triplets.Sort(Compare);
        }

        private static int Compare(long[] a, long[] b)
        {
            for (int i = 0; i < Math.Min(a.Length, b.Length); i++)
                if (a[i] != b[i])
                    return a[i].CompareTo(b[i]);
            return a.Length.CompareTo(b.Length);
        }

        /// <summary>"[1, -2,3]" -> [1,-2,3]. Whitespace is ignored; "[]" is empty.</summary>
        public static bool TryParseArray(string text, out List<long> values)
        {
            values = new List<long>();
            string s = Strip(text);
            if (s.Length < 2 || s[0] != '[' || s[s.Length - 1] != ']')
                return false;
            string inner = s.Substring(1, s.Length - 2);
            if (inner.Length == 0)
                return true;
            foreach (string part in inner.Split(','))
            {
                if (!long.TryParse(part, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long v) ||
                    v < int.MinValue || v > int.MaxValue)
                    return false;
                values.Add(v);
            }
            return true;
        }

        /// <summary>"[[1,2,3],[4,5,6]]" -> two arrays. "[]" is none. "null" or a null triplet fails.</summary>
        public static bool TryParseTriplets(string text, out List<long[]> triplets)
        {
            triplets = new List<long[]>();
            string s = Strip(text);
            if (s.Length < 2 || s[0] != '[' || s[s.Length - 1] != ']')
                return false;
            int i = 1;
            while (i < s.Length - 1)
            {
                if (s[i] == ',')
                {
                    i++;
                    continue;
                }
                if (s[i] != '[')
                    return false;
                int close = s.IndexOf(']', i);
                if (close < 0)
                    return false;
                if (!TryParseArray(s.Substring(i, close - i + 1), out List<long> values))
                    return false;
                triplets.Add(values.ToArray());
                i = close + 1;
            }
            return true;
        }

        private static string Strip(string text)
        {
            if (string.IsNullOrEmpty(text))
                return "";
            var sb = new StringBuilder(text.Length);
            foreach (char c in text)
                if (!char.IsWhiteSpace(c))
                    sb.Append(c);
            return sb.ToString();
        }
    }
}
