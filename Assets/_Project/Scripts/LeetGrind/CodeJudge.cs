using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Game.LeetGrind
{
    /// <summary>
    /// Grades the player's code for a CodingProblem like an online judge, without blocking the main thread.
    ///
    ///   var judge = new CodeJudge(javaSettings);                       // on the main thread
    ///   JudgeResult r = await judge.JudgeAsync(problem, code, includeHidden: false); // Run: example tests
    ///   JudgeResult r = await judge.JudgeAsync(problem, code, includeHidden: true);  // Submit: every test
    ///
    /// The problem's harness writes a Main that runs each test input through the player's Solution; JavaProgram puts
    /// it in front of the player's code; JavaRunner runs it (timeout = the settings' timeout, for the whole run). The
    /// answers are compared in C# (expected answers never reach the Java program). Hidden tests only report passed or
    /// failed. Compile errors and exceptions get line numbers in the player's code.
    ///
    /// Python (JudgeAsync with CodeLanguage.Python): the harness's IPythonHarness writes main.py, which loads the
    /// player's solution.py and prints the same marked lines; PythonRunner runs it under the same timeout and kill rules.
    /// C++ (CodeLanguage.Cpp): the harness's ICppHarness writes main.cpp, which #includes the player's solution.cpp;
    /// CppRunner compiles it with g++ and runs it, each step under its own timeout with the same kill rules.
    /// </summary>
    public class CodeJudge
    {
        private readonly JavaRunner runner;
        private readonly PythonRunner pythonRunner;
        private readonly CppRunner cppRunner;

        public CodeJudge(JavaRunnerSettings settings = null, PythonRunnerSettings python = null, CppRunnerSettings cpp = null)
        {
            runner = new JavaRunner(settings);
            pythonRunner = new PythonRunner(python);
            cppRunner = new CppRunner(cpp);
        }

        public JavaRunner Runner => runner;
        public PythonRunner PythonRunner => pythonRunner;
        public CppRunner CppRunner => cppRunner;

        /// <summary>Judges Java code. Call on the main thread (reads the problem asset); the work runs on worker threads.</summary>
        public Task<JudgeResult> JudgeAsync(CodingProblem problem, string playerCode, bool includeHidden,
                                            CancellationToken cancel = default) =>
            JudgeAsync(problem, CodeLanguage.Java, playerCode, includeHidden, cancel);

        /// <summary>Judges code in the given language. Call on the main thread; the work and grading run on worker threads.</summary>
        public Task<JudgeResult> JudgeAsync(CodingProblem problem, CodeLanguage language, string playerCode, bool includeHidden,
                                            CancellationToken cancel = default)
        {
            var result = new JudgeResult { IncludedHidden = includeHidden, Language = language };
            if (problem == null)
                return Fail(result, "No problem to judge.");
            IProblemHarness harness = ProblemHarnesses.For(problem.Harness);
            if (harness == null)
                return Fail(result, $"No harness for {problem.Harness}.");

            // Copy the tests now: ScriptableObjects can't be read from a worker thread.
            var tests = new List<ProblemTest>();
            var hidden = new List<bool>();
            foreach (ProblemTest t in problem.ExampleTests)
            {
                tests.Add(t);
                hidden.Add(false);
            }
            if (includeHidden)
                foreach (ProblemTest t in problem.HiddenTests)
                {
                    tests.Add(t);
                    hidden.Add(true);
                }
            if (tests.Count == 0)
                return Fail(result, $"'{problem.Title}' has no tests.");
            for (int i = 0; i < tests.Count; i++)
                if (!harness.TryCheckTest(tests[i], out string bad))
                    return Fail(result, $"Problem data error in '{problem.Title}', test {i + 1}: {bad}");

            var inputs = new List<string>();
            foreach (ProblemTest t in tests)
                inputs.Add(t.input);
            string marker = "@@JUDGE" + Guid.NewGuid().ToString("N").Substring(0, 12);

            if (language == CodeLanguage.Python)
            {
                if (!(harness is IPythonHarness python))
                    return Fail(result, $"'{problem.Title}' can't be solved in Python yet.");
                string driver = python.BuildPython(inputs, marker);
                return pythonRunner.RunAsync(driver, playerCode ?? "", null, cancel).ContinueWith(
                    run => Grade(result, run.Result, SameLines.Instance, harness, null, tests, hidden, marker),
                    CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
            }

            if (language == CodeLanguage.Cpp)
            {
                if (!(harness is ICppHarness cpp))
                    return Fail(result, $"'{problem.Title}' can't be solved in C++ yet.");
                string driver = cpp.BuildCpp(inputs, marker);
                return cppRunner.RunAsync(driver, playerCode ?? "", null, cancel).ContinueWith(
                    run => Grade(result, run.Result, CppProgram.Instance, harness, cpp.CppSignatureHint, tests, hidden, marker),
                    CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
            }

            JavaProgram program = JavaProgram.Assemble(playerCode, harness.BuildMain(inputs, marker));
            return runner.RunAsync(program.Source, null, cancel).ContinueWith(
                run => Grade(result, run.Result, program, harness, harness.SignatureHint, tests, hidden, marker),
                CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
        }

        private static Task<JudgeResult> Fail(JudgeResult result, string message)
        {
            result.Verdict = JudgeVerdict.CouldNotRun;
            result.Message = message;
            return Task.FromResult(result);
        }

        /// <summary>'signatureHint' is added under a compile error in the harness's code (null: the program prints its own).</summary>
        private static JudgeResult Grade(JudgeResult result, JavaRunResult run, IPlayerLines program, IProblemHarness harness,
                                         string signatureHint, List<ProblemTest> tests, List<bool> hidden, string marker)
        {
            result.Run = run;
            result.ElapsedSeconds = run.ElapsedSeconds;
            if (!run.Started)
            {
                result.Verdict = JudgeVerdict.CouldNotRun;
                result.Message = run.Error;
                return result;
            }
            if (!run.Compiled)
            {
                result.Verdict = JudgeVerdict.CompileError;
                result.CompileErrors = CompileErrors(program.MapLines(run.Stderr), signatureHint);
                result.Message = "Compile error.";
                return result;
            }
            result.Stderr = program.MapLines(run.Stderr).Trim();

            // Parse the marked lines.
            var answers = new Dictionary<int, string>();
            var errors = new Dictionary<int, string>();
            var printed = new Dictionary<int, string>();
            bool done = false;
            foreach (string raw in run.Stdout.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (!line.StartsWith(marker))
                    continue;
                string rest = line.Substring(marker.Length);
                if (rest == " DONE")
                {
                    done = true;
                }
                else if (rest.StartsWith("OUT ") && TrySplitIndex(rest.Substring(4), out int oi, out string text))
                {
                    printed[oi] = JudgeProtocol.Unescape(text);
                }
                else if (rest.StartsWith(" ") && TrySplitIndex(rest.Substring(1), out int i, out string body))
                {
                    if (body.StartsWith("OK "))
                        answers[i] = body.Substring(3);
                    else if (body.StartsWith("EXC "))
                        errors[i] = ExceptionText(body.Substring(4), program);
                }
            }

            for (int i = 0; i < tests.Count; i++)
            {
                var outcome = new TestOutcome { Number = i + 1, Hidden = hidden[i], Name = tests[i].name };
                if (answers.TryGetValue(i, out string actual))
                {
                    outcome.Ran = true;
                    outcome.Passed = harness.Matches(tests[i].expected, actual);
                    outcome.Actual = actual;
                }
                else if (errors.TryGetValue(i, out string error))
                {
                    outcome.Ran = true;
                    outcome.Error = error;
                }
                if (!outcome.Hidden)
                {
                    outcome.Input = tests[i].input;
                    outcome.Expected = tests[i].expected;
                    printed.TryGetValue(i, out outcome.Printed);
                }
                else
                {
                    outcome.Actual = null;
                    if (outcome.Error != null) // the exception's type and line, not its message (it could show the input)
                        outcome.Error = outcome.Error.Split(':')[0].Split(' ')[0] + LineSuffix(outcome.Error);
                }
                if (outcome.Passed)
                    result.PassedCount++;
                else if (result.FirstFailure == null)
                    result.FirstFailure = outcome;
                result.Tests.Add(outcome);
            }

            int finished = 0;
            foreach (TestOutcome t in result.Tests)
                if (t.Ran)
                    finished++;

            if (run.TimedOut)
            {
                result.Verdict = JudgeVerdict.TimedOut;
                result.Message = $"Time limit exceeded: still running after {run.ElapsedSeconds:0.#} s " +
                                 $"({finished}/{tests.Count} tests finished).";
            }
            else if (run.Cancelled)
            {
                result.Verdict = JudgeVerdict.CouldNotRun;
                result.Message = "Stopped.";
            }
            else if (result.PassedCount == tests.Count && done)
            {
                result.Verdict = JudgeVerdict.Passed;
                result.Message = $"Accepted: {tests.Count}/{tests.Count} tests passed.";
            }
            else
            {
                result.Verdict = JudgeVerdict.Failed;
                string where = result.FirstFailure != null
                    ? (result.FirstFailure.Hidden ? $"hidden test {result.FirstFailure.Number}" : $"test {result.FirstFailure.Number}")
                    : "the end";
                string stopped = !done ? $" The program stopped early (exit code {run.ExitCode}{CrashText(run.ExitCode)})." : "";
                result.Message = $"Wrong answer: {result.PassedCount}/{tests.Count} tests passed; first failure: {where}.{stopped}";
            }
            return result;
        }

        /// <summary>What a Windows crash exit code means (C++ programs), e.g. ": a stack overflow"; "" for others.</summary>
        public static string CrashText(int exitCode)
        {
            switch ((uint)exitCode)
            {
                case 0xC0000005: return ": it read or wrote memory it doesn't own (a bad pointer or an index out of range)";
                case 0xC00000FD: return ": a stack overflow (recursion too deep?)";
                case 0xC0000094: return ": an integer division by zero";
                case 0xC0000409: return ": it overran a buffer";
                case 3: return ": it aborted (an uncaught exception or a failed assert)";
                default: return "";
            }
        }

        /// <summary>"12 OK [[...]]" -> 12, "OK [[...]]".</summary>
        private static bool TrySplitIndex(string s, out int index, out string rest)
        {
            index = -1;
            rest = "";
            int space = s.IndexOf(' ');
            string number = space < 0 ? s : s.Substring(0, space);
            if (!int.TryParse(number, out index))
                return false;
            rest = space < 0 ? "" : s.Substring(space + 1);
            return true;
        }

        /// <summary>"java.lang.ArithmeticException: / by zero @57" -> "java.lang.ArithmeticException: / by zero (line 4)".</summary>
        private static string ExceptionText(string body, IPlayerLines program)
        {
            int at = body.LastIndexOf(" @", StringComparison.Ordinal);
            string message = JudgeProtocol.Unescape(at >= 0 ? body.Substring(0, at) : body);
            if (at >= 0 && int.TryParse(body.Substring(at + 2), out int javaLine) && javaLine > 0)
            {
                int line = program.ToPlayerLine(javaLine);
                if (line > 0)
                    message += $" (line {line})";
            }
            return message;
        }

        private static string LineSuffix(string error)
        {
            int i = error.LastIndexOf(" (line ", StringComparison.Ordinal);
            return i >= 0 ? error.Substring(i) : "";
        }

        /// <summary>Drops the launcher's closing line; adds the signature hint when the error is in the harness's code.</summary>
        private static string CompileErrors(string mapped, string signatureHint)
        {
            var sb = new StringBuilder();
            bool harnessError = false;
            foreach (string raw in mapped.Replace("\r\n", "\n").Split('\n'))
            {
                if (raw.Trim() == JavaRunner.CompileFailedMarker)
                    continue;
                if (raw.StartsWith("test harness"))
                    harnessError = true;
                sb.Append(raw).Append('\n');
            }
            if (harnessError && !string.IsNullOrEmpty(signatureHint))
                sb.Append(signatureHint).Append('\n');
            return sb.ToString().TrimEnd();
        }
    }
}
