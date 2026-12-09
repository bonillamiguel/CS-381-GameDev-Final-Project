using System.Collections.Generic;

namespace Game.LeetGrind
{
    /// <summary>
    /// Grades one kind of problem. Pure C# (runs on a worker thread; no Unity API).
    ///
    /// BuildMain writes the Java class Main that CodeJudge puts in front of the player's code. Main must run every
    /// input through the player's code and print, per test i (0-based), on the real stdout:
    ///   {marker} {i} OK {answer}            the answer, in the format Matches() reads
    ///   {marker} {i} EXC {message} @{line}  an exception, with the Main.java line it came from (-1 if unknown)
    ///   {marker}OUT {i} {text}              what the player's code printed during the test (optional, escaped)
    /// and "{marker} DONE" at the end. JudgeProtocol has the Java helpers for this.
    /// Expected answers never go into the Java program; Matches() compares in C#.
    /// </summary>
    public interface IProblemHarness
    {
        /// <summary>Shown when the player's code doesn't fit the harness, e.g. the method signature to write.</summary>
        string SignatureHint { get; }

        /// <summary>False (and why) if a test's input or expected text isn't in this harness's format.</summary>
        bool TryCheckTest(ProblemTest test, out string problem);

        /// <summary>The Java source of class Main (no imports; fully qualified names) for these inputs.</summary>
        string BuildMain(IReadOnlyList<string> inputs, string marker);

        /// <summary>True if 'actual' (as printed by Main) is a right answer for 'expected' (as in the data).</summary>
        bool Matches(string expected, string actual);
    }

    public static class ProblemHarnesses
    {
        public static IProblemHarness For(ProblemHarness kind)
        {
            switch (kind)
            {
                case ProblemHarness.ThreeSum: return new ThreeSumHarness();
                case ProblemHarness.TwoSum: return new TwoSumHarness();
                case ProblemHarness.ValidParentheses: return new ValidParenthesesHarness();
                case ProblemHarness.ReverseLinkedList: return new ReverseLinkedListHarness();
                case ProblemHarness.BestTimeToBuyAndSellStock: return IntAnswerHarness.MaxProfit();
                case ProblemHarness.ClimbingStairs: return IntAnswerHarness.ClimbStairs();
                default: return null;
            }
        }
    }
}
