using System.Collections.Generic;

namespace Game.LeetGrind
{
    /// <summary>
    /// Two Sum: class Solution { public int[] twoSum(int[] nums, int target) }.
    /// Input "[2,7,11,15]; 9". Expected the two indices, "[0,1]", in either order.
    /// </summary>
    public class TwoSumHarness : IProblemHarness, IPythonHarness, ICppHarness
    {
        public string CppSignatureHint =>
            "Your code needs: class Solution { public: vector<int> twoSum(vector<int>& nums, int target) { ... } };";

        public string BuildCpp(IReadOnlyList<string> inputs, string marker)
        {
            var tests = new List<(string, string)>();
            foreach (string input in inputs)
            {
                HarnessText.TrySplit(input, out string nums, out string target);
                tests.Add((CppDriver.IntVector("a0", HarnessText.ArrayBody(nums)) + " int a1 = " + target.Trim() + ";",
                    "judge::fmt(Solution().twoSum(a0, a1))"));
            }
            return CppDriver.Build(marker, tests);
        }

        public string PythonSignatureHint =>
            "Your code needs: class Solution: def twoSum(self, nums: List[int], target: int) -> List[int]: ...";

        public string BuildPython(IReadOnlyList<string> inputs, string marker)
        {
            var tests = new List<string>();
            foreach (string input in inputs)
            {
                HarnessText.TrySplit(input, out string nums, out string target);
                tests.Add("(" + PythonDriver.List(HarnessText.ArrayBody(nums)) + ", " + target.Trim() + ")");
            }
            return PythonDriver.Build(marker, tests, "twoSum", PythonSignatureHint, "fmt(S().twoSum(*args))");
        }

        public string SignatureHint => "Your code needs: class Solution { public int[] twoSum(int[] nums, int target) { ... } }";

        public bool TryCheckTest(ProblemTest test, out string problem)
        {
            problem = null;
            if (test == null || !HarnessText.TrySplit(test.input, out string nums, out string target) ||
                HarnessText.ArrayBody(nums) == null || !HarnessText.TryParseInt(target, out _))
            {
                problem = $"input '{test?.input}' isn't like [2,7,11,15]; 9";
                return false;
            }
            if (!ThreeSumHarness.TryParseArray(test.expected, out List<long> pair) || pair.Count != 2)
            {
                problem = $"expected '{test.expected}' isn't two indices like [0,1]";
                return false;
            }
            return true;
        }

        public string BuildMain(IReadOnlyList<string> inputs, string marker)
        {
            var converted = new List<string>();
            foreach (string input in inputs)
            {
                HarnessText.TrySplit(input, out string nums, out string target);
                converted.Add(HarnessText.ArrayBody(nums) + ";" + target.Trim());
            }
            return JudgeProtocol.Main(marker, HarnessText.TestsDeclaration(converted),
                "fmt(new Solution().twoSum(parse(tests[i].split(\";\", -1)[0]), Integer.parseInt(tests[i].split(\";\", -1)[1])))",
                HarnessText.JavaParseIntArray + HarnessText.JavaFormatIntArray);
        }

        public bool Matches(string expected, string actual)
        {
            if (!ThreeSumHarness.TryParseArray(expected, out List<long> want) || !ThreeSumHarness.TryParseArray(actual, out List<long> got) ||
                want.Count != 2 || got.Count != 2)
                return false;
            want.Sort();
            got.Sort();
            return want[0] == got[0] && want[1] == got[1];
        }
    }
}
