using System.Collections.Generic;

namespace Game.LeetGrind
{
    /// <summary>
    /// Problems whose answer is one int: Best Time to Buy and Sell Stock (int maxProfit(int[] prices), input "[7,1,5]")
    /// and Climbing Stairs (int climbStairs(int n), input "5"). Expected: the number.
    /// </summary>
    public class IntAnswerHarness : IProblemHarness, IPythonHarness, ICppHarness
    {
        private readonly bool arrayInput;
        private readonly string method;
        private readonly string call;
        private readonly string hint;
        private readonly string pythonHint;
        private readonly string cppHint;

        private IntAnswerHarness(bool arrayInput, string method, string call, string hint, string pythonHint, string cppHint)
        {
            this.cppHint = cppHint;
            this.arrayInput = arrayInput;
            this.method = method;
            this.call = call;
            this.hint = hint;
            this.pythonHint = pythonHint;
        }

        public static IntAnswerHarness MaxProfit() => new IntAnswerHarness(true, "maxProfit",
            "String.valueOf(new Solution().maxProfit(parse(tests[i])))",
            "Your code needs: class Solution { public int maxProfit(int[] prices) { ... } }",
            "Your code needs: class Solution: def maxProfit(self, prices: List[int]) -> int: ...",
            "Your code needs: class Solution { public: int maxProfit(vector<int>& prices) { ... } };");

        public static IntAnswerHarness ClimbStairs() => new IntAnswerHarness(false, "climbStairs",
            "String.valueOf(new Solution().climbStairs(Integer.parseInt(tests[i])))",
            "Your code needs: class Solution { public int climbStairs(int n) { ... } }",
            "Your code needs: class Solution: def climbStairs(self, n: int) -> int: ...",
            "Your code needs: class Solution { public: int climbStairs(int n) { ... } };");

        public string SignatureHint => hint;
        public string PythonSignatureHint => pythonHint;
        public string CppSignatureHint => cppHint;

        public string BuildCpp(IReadOnlyList<string> inputs, string marker)
        {
            var tests = new List<(string, string)>();
            foreach (string input in inputs)
                tests.Add((arrayInput ? CppDriver.IntVector("a0", HarnessText.ArrayBody(input)) : "int a0 = " + input.Trim() + ";",
                    $"judge::fmt(Solution().{method}(a0))"));
            return CppDriver.Build(marker, tests);
        }

        public string BuildPython(IReadOnlyList<string> inputs, string marker)
        {
            var tests = new List<string>();
            foreach (string input in inputs)
                tests.Add("(" + (arrayInput ? PythonDriver.List(HarnessText.ArrayBody(input)) : input.Trim()) + ",)");
            return PythonDriver.Build(marker, tests, method, pythonHint, $"fmt(S().{method}(*args))");
        }

        public bool TryCheckTest(ProblemTest test, out string problem)
        {
            problem = null;
            bool inputOk = test != null && (arrayInput ? HarnessText.ArrayBody(test.input) != null : HarnessText.TryParseInt(test.input, out _));
            if (!inputOk)
            {
                problem = $"input '{test?.input}' isn't {(arrayInput ? "an int array like [7,1,5]" : "an int")}";
                return false;
            }
            if (!HarnessText.TryParseInt(test.expected, out _))
            {
                problem = $"expected '{test.expected}' isn't an int";
                return false;
            }
            return true;
        }

        public string BuildMain(IReadOnlyList<string> inputs, string marker)
        {
            var converted = new List<string>();
            foreach (string input in inputs)
                converted.Add(arrayInput ? HarnessText.ArrayBody(input) : input.Trim());
            return JudgeProtocol.Main(marker, HarnessText.TestsDeclaration(converted), call, arrayInput ? HarnessText.JavaParseIntArray : "");
        }

        public bool Matches(string expected, string actual) =>
            HarnessText.TryParseInt(expected, out long want) && HarnessText.TryParseInt(actual, out long got) && want == got;
    }
}
