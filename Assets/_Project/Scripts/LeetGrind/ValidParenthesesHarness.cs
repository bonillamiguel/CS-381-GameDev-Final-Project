using System.Collections.Generic;

namespace Game.LeetGrind
{
    /// <summary>
    /// Valid Parentheses: class Solution { public boolean isValid(String s) }.
    /// Input: the brackets as they are, e.g. ()[]{} (only the characters ()[]{}). Expected "true" or "false".
    /// </summary>
    public class ValidParenthesesHarness : IProblemHarness, IPythonHarness, ICppHarness
    {
        public string CppSignatureHint => "Your code needs: class Solution { public: bool isValid(string s) { ... } };";

        public string BuildCpp(IReadOnlyList<string> inputs, string marker)
        {
            var tests = new List<(string, string)>();
            foreach (string input in inputs)
                tests.Add(("string a0 = " + CppDriver.Quote(input) + ";", "judge::fmt(Solution().isValid(a0))"));
            return CppDriver.Build(marker, tests);
        }

        public string PythonSignatureHint => "Your code needs: class Solution: def isValid(self, s: str) -> bool: ...";

        public string BuildPython(IReadOnlyList<string> inputs, string marker)
        {
            var tests = new List<string>();
            foreach (string input in inputs)
                tests.Add("(" + PythonDriver.Quote(input) + ",)");
            return PythonDriver.Build(marker, tests, "isValid", PythonSignatureHint, "fmt(S().isValid(*args))");
        }

        public string SignatureHint => "Your code needs: class Solution { public boolean isValid(String s) { ... } }";

        public bool TryCheckTest(ProblemTest test, out string problem)
        {
            problem = null;
            string s = test != null ? test.input ?? "" : null;
            if (s == null || s.Length == 0)
            {
                problem = "empty input";
                return false;
            }
            foreach (char c in s)
                if ("()[]{}".IndexOf(c) < 0)
                {
                    problem = $"input '{s}' has '{c}' (only ()[]{{}} allowed)";
                    return false;
                }
            string e = HarnessText.Strip(test.expected).ToLowerInvariant();
            if (e != "true" && e != "false")
            {
                problem = $"expected '{test.expected}' isn't true or false";
                return false;
            }
            return true;
        }

        public string BuildMain(IReadOnlyList<string> inputs, string marker) =>
            JudgeProtocol.Main(marker, HarnessText.TestsDeclaration(inputs), "String.valueOf(new Solution().isValid(tests[i]))", "");

        public bool Matches(string expected, string actual) =>
            HarnessText.Strip(expected).ToLowerInvariant() == HarnessText.Strip(actual).ToLowerInvariant();
    }
}
