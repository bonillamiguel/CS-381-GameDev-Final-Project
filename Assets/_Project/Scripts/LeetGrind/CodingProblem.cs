using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.LeetGrind
{
    /// <summary>Which test harness grades a problem (how inputs are passed and answers compared). Add new ones at the END.</summary>
    public enum ProblemHarness
    {
        ThreeSum = 0, // Solution.threeSum(int[] nums) -> List<List<Integer>>; triplets compared ignoring order
        TwoSum = 1, // Solution.twoSum(int[] nums, int target) -> int[2]; input "[2,7,11,15]; 9", indices in any order
        ValidParentheses = 2, // Solution.isValid(String s) -> boolean; input the brackets as they are
        ReverseLinkedList = 3, // Solution.reverseList(ListNode head) -> ListNode; input/expected "[1,2,3]"
        BestTimeToBuyAndSellStock = 4, // Solution.maxProfit(int[] prices) -> int
        ClimbingStairs = 5, // Solution.climbStairs(int n) -> int; input "5"
    }

    /// <summary>One test: the input and the expected answer, as text in the harness's format (see the tooltips).</summary>
    [Serializable]
    public class ProblemTest
    {
        [Tooltip("Optional label, e.g. \"all zeros\". Shown for example tests.")]
        public string name;
        [Tooltip("The input in the harness's format, e.g. Three Sum [-1,0,1,2,-1,-4], Two Sum [2,7,11,15]; 9. See ProblemHarness.")]
        [TextArea(1, 6)] public string input;
        [Tooltip("The right answer, e.g. Three Sum [[-1,-1,2],[-1,0,1]] ([] for none; order doesn't matter), Two Sum [0,1].")]
        [TextArea(1, 6)] public string expected;
    }

    /// <summary>
    /// A coding problem for the in-game editor, all in data: what the player reads, the code they start from, the
    /// example tests (shown, used by Run) and the hidden tests (used by Submit, never shown). Graded by CodeJudge
    /// with the harness named here. Create with Create > Unprompted > Coding Problem (Data/LeetGrind/).
    /// </summary>
    [CreateAssetMenu(fileName = "Problem_", menuName = "Unprompted/Coding Problem")]
    public class CodingProblem : ScriptableObject
    {
        [Tooltip("Stable id for code and saves, e.g. three-sum.")]
        [SerializeField] private string id;
        [SerializeField] private string title;
        [SerializeField, TextArea(6, 20)] private string description;
        [Tooltip("What the editor starts with. Must define the class and method the harness calls.")]
        [SerializeField, TextArea(6, 20)] private string starterCode;
        [SerializeField] private ProblemHarness harness = ProblemHarness.ThreeSum;

        [Header("Tests")]
        [Tooltip("Shown to the player with input, expected and actual. Run uses these only.")]
        [SerializeField] private List<ProblemTest> exampleTests = new List<ProblemTest>();
        [Tooltip("Never shown (only passed / failed). Submit uses the examples and these.")]
        [SerializeField] private List<ProblemTest> hiddenTests = new List<ProblemTest>();

        [Header("Python")]
        [Tooltip("What the editor starts with in Python. Must define class Solution with the method the harness calls.")]
        [SerializeField, TextArea(6, 20)] private string pythonStarterCode;
        [Tooltip("A correct Python solution, never shown. The smoke test checks that it passes every test.")]
        [SerializeField, TextArea(6, 30)] private string pythonReferenceSolution;

        [Header("C++")]
        [Tooltip("What the editor starts with in C++. Must define class Solution with the method the harness calls.")]
        [SerializeField, TextArea(6, 20)] private string cppStarterCode;
        [Tooltip("A correct C++ solution, never shown. The smoke test checks that it passes every test.")]
        [SerializeField, TextArea(6, 30)] private string cppReferenceSolution;

        [Header("LeetGrind terminal (Hub)")]
        [Tooltip("Credits the first time this problem is solved at the Hub terminal (0 = none, e.g. the opening's problem).")]
        [SerializeField, Min(0)] private int creditsReward;
        [Tooltip("Where it sits in the terminal's list (lowest first).")]
        [SerializeField] private int terminalOrder;

        [Header("Checking the data")]
        [Tooltip("A correct solution, never shown. The smoke test checks that it passes every test.")]
        [SerializeField, TextArea(6, 30)] private string referenceSolution;

        public string Id => id;
        public string Title => title;
        public string Description => description;
        public string StarterCode => starterCode;
        public ProblemHarness Harness => harness;
        public IReadOnlyList<ProblemTest> ExampleTests => exampleTests;
        public IReadOnlyList<ProblemTest> HiddenTests => hiddenTests;
        public string ReferenceSolution => referenceSolution;
        public string PythonStarterCode => pythonStarterCode;
        public string PythonReferenceSolution => pythonReferenceSolution;
        public string CppStarterCode => cppStarterCode;
        public string CppReferenceSolution => cppReferenceSolution;

        /// <summary>The starter code in a language ("" if the problem has none for it).</summary>
        public string StarterCodeFor(CodeLanguage language) =>
            (language == CodeLanguage.Python ? pythonStarterCode : language == CodeLanguage.Cpp ? cppStarterCode : starterCode) ?? "";

        /// <summary>The reference solution in a language ("" if none).</summary>
        public string ReferenceSolutionFor(CodeLanguage language) =>
            (language == CodeLanguage.Python ? pythonReferenceSolution
                : language == CodeLanguage.Cpp ? cppReferenceSolution : referenceSolution) ?? "";

        /// <summary>True if the problem can be solved in this language (it has starter code for it).</summary>
        public bool Supports(CodeLanguage language) => !string.IsNullOrEmpty(StarterCodeFor(language));

        public int CreditsReward => creditsReward;
        public int TerminalOrder => terminalOrder;
    }
}
