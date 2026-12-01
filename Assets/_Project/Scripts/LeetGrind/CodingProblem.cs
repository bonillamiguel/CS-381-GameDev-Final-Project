using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.LeetGrind
{
    /// <summary>Which test harness grades a problem (how inputs are passed and answers compared). Add new ones at the END.</summary>
    public enum ProblemHarness
    {
        ThreeSum = 0, // Solution.threeSum(int[] nums) -> List<List<Integer>>; triplets compared ignoring order
    }

    /// <summary>One test: the input and the expected answer, as text in the harness's format (see the tooltips).</summary>
    [Serializable]
    public class ProblemTest
    {
        [Tooltip("Optional label, e.g. \"all zeros\". Shown for example tests.")]
        public string name;
        [Tooltip("Three Sum: the nums array, e.g. [-1,0,1,2,-1,-4].")]
        [TextArea(1, 6)] public string input;
        [Tooltip("Three Sum: every triplet, e.g. [[-1,-1,2],[-1,0,1]]; [] for none. Order doesn't matter.")]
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
    }
}
