using System.Collections.Generic;

namespace Game.LeetGrind
{
    public enum JudgeVerdict
    {
        Passed,       // every test passed
        Failed,       // ran, at least one test failed (wrong answer, exception, or no answer)
        CompileError, // javac rejected the code; CompileErrors has the messages on the player's lines
        TimedOut,     // still running at the timeout; the process was killed
        CouldNotRun,  // no JDK, IO error, or bad problem data; Message says why
    }

    /// <summary>One test's outcome. For hidden tests Input / Expected / Actual / Printed are null (never shown).</summary>
    public class TestOutcome
    {
        /// <summary>1-based, examples first, then hidden tests.</summary>
        public int Number;
        public bool Hidden;
        public string Name;
        /// <summary>The harness printed a result for it (false: the program stopped or timed out before it).</summary>
        public bool Ran;
        public bool Passed;
        public string Input;
        public string Expected;
        public string Actual;
        /// <summary>Exception thrown by the player's code, with its line in their code when known; else null.</summary>
        public string Error;
        /// <summary>What the player's code printed during this test (cut short); null if nothing.</summary>
        public string Printed;
    }

    /// <summary>What CodeJudge reports for one Run (examples) or Submit (examples + hidden tests).</summary>
    public class JudgeResult
    {
        public JudgeVerdict Verdict;
        /// <summary>The language the code was judged as.</summary>
        public CodeLanguage Language;
        public bool IncludedHidden;
        public readonly List<TestOutcome> Tests = new List<TestOutcome>();
        public int PassedCount;
        public int TotalCount => Tests.Count;
        /// <summary>The first test that didn't pass, or null.</summary>
        public TestOutcome FirstFailure;
        /// <summary>javac's messages with line numbers in the player's code ("line 7: error: ';' expected").</summary>
        public string CompileErrors = "";
        /// <summary>One-line summary, or why it couldn't run.</summary>
        public string Message = "";
        /// <summary>Stderr of the run with line numbers mapped to the player's code (uncaught errors, JVM messages).</summary>
        public string Stderr = "";
        public double ElapsedSeconds;
        /// <summary>The raw runner result (null when it never got to run).</summary>
        public JavaRunResult Run;
    }
}
