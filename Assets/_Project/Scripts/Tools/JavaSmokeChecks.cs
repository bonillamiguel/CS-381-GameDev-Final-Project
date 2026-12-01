using System;
using System.Collections;
using System.IO;
using System.Threading.Tasks;
using Game.LeetGrind;
using UnityEngine;

namespace Game.Tools
{
    /// <summary>
    /// The Java part of the smoke test (PlaytestSmokeTest runs it first, on the title screen): the bundled JDK is found,
    /// hello world prints, a compile error is reported as one, an endless loop times out and its process is gone
    /// afterwards, a missing JDK gives a clear error, every run's temp folder is deleted, and the main thread keeps
    /// running frames while Java runs. The sources here are runner test inputs, not game content.
    /// Three Sum (RunThreeSum, with the problem from the scene's ProblemCatalog): answers compare ignoring order, the
    /// problem's reference solution passes every test (Submit) and the examples (Run, with input/expected/actual shown),
    /// the starter code (returns nothing) fails with hidden tests kept hidden, and a compile error is reported on the
    /// player's own line.
    /// </summary>
    public static class JavaSmokeChecks
    {
        private const string HelloSource =
            "public class Main {\n    public static void main(String[] args) {\n        System.out.println(\"Hello, world!\");\n    }\n}\n";
        private const string CompileErrorSource =
            "public class Main {\n    public static void main(String[] args) {\n        int x = ;\n    }\n}\n";
        private const string EndlessSource =
            "public class Main {\n    public static void main(String[] args) {\n        long n = 0;\n        while (true) { n++; }\n    }\n}\n";

        public static IEnumerator Run(Action<bool, string> check, Action<string> log)
        {
            var settings = new JavaRunnerSettings(); // the defaults the game uses (5 s timeout)
            var runner = new JavaRunner(settings);
            check(runner.JdkFound, $"java: bundled JDK found ({runner.JavaPath})");
            if (!runner.JdkFound)
                yield break;

            JavaRunResult hello = null;
            yield return Await(runner.RunAsync(HelloSource), r => hello = r);
            log($"java hello: {hello}");
            check(hello.Succeeded && hello.Stdout.Trim() == "Hello, world!",
                $"java: hello world prints ({hello.ElapsedSeconds:0.00} s, stdout '{hello.Stdout.Trim()}')");

            JavaRunResult broken = null;
            yield return Await(runner.RunAsync(CompileErrorSource), r => broken = r);
            check(broken.Started && !broken.Compiled && broken.ExitCode != 0 && broken.Stderr.Contains("Main.java:3: error"),
                $"java: compile error reported (compiled={broken.Compiled}, exit {broken.ExitCode}, line 3 in stderr: {broken.Stderr.Contains("Main.java:3")})");

            JavaRunResult endless = null;
            int frames = 0;
            Task<JavaRunResult> task = runner.RunAsync(EndlessSource);
            while (!task.IsCompleted)
            {
                frames++;
                yield return null;
            }
            endless = task.Result;
            bool alive = IsRunning(endless.ProcessId);
            check(endless.Started && endless.TimedOut && !alive &&
                  endless.ElapsedSeconds >= settings.timeoutSeconds - 0.1f && endless.ElapsedSeconds < settings.timeoutSeconds + 3f,
                $"java: endless loop timed out after {endless.ElapsedSeconds:0.0} s (timeout {settings.timeoutSeconds} s) and process {endless.ProcessId} was killed (still running: {alive})");
            check(frames > 30, $"java: the main thread kept running while Java ran ({frames} frames)");

            var missing = new JavaRunner(new JavaRunnerSettings { javaRelativePath = "jdk/bin/no-such-java.exe" });
            JavaRunResult none = null;
            yield return Await(missing.RunAsync(HelloSource), r => none = r);
            check(!none.Started && none.Error.Contains("not found"), $"java: a missing JDK gives a clear error ('{none.Error}')");

            string temp = Path.Combine(Application.temporaryCachePath, "JavaRunner");
            int left = Directory.Exists(temp) ? Directory.GetDirectories(temp).Length : 0;
            check(left == 0, $"java: temp folders cleaned up ({left} left in {temp})");
        }

        public const string ThreeSumId = "three-sum";

        public static IEnumerator RunThreeSum(CodingProblem problem, Action<bool, string> check, Action<string> log)
        {
            check(problem != null && problem.ExampleTests.Count > 0 && problem.HiddenTests.Count > 0 &&
                  !string.IsNullOrEmpty(problem.ReferenceSolution),
                $"three sum: problem data found with examples and hidden tests ({problem?.ExampleTests.Count} + {problem?.HiddenTests.Count})");
            if (problem == null)
                yield break;

            var harness = new ThreeSumHarness();
            check(harness.Matches("[[-1,-1,2],[-1,0,1]]", "[[1,0,-1],[2,-1,-1]]") &&
                  !harness.Matches("[[-1,0,1]]", "[[-1,0,1],[0,1,-1]]") && !harness.Matches("[]", "null"),
                "three sum: answers compare ignoring triplet order and order inside; duplicates and null are wrong");

            var judge = new CodeJudge();
            int examples = problem.ExampleTests.Count, all = examples + problem.HiddenTests.Count;

            JudgeResult submit = null;
            yield return Await(judge.JudgeAsync(problem, problem.ReferenceSolution, includeHidden: true), r => submit = r);
            log($"three sum reference submit: {submit.Verdict} {submit.Message} {submit.CompileErrors} {submit.Stderr}");
            check(submit.Verdict == JudgeVerdict.Passed && submit.PassedCount == all && submit.TotalCount == all,
                $"three sum: a correct solution passes all {all} tests ({submit.Verdict}, {submit.PassedCount}/{submit.TotalCount}, {submit.ElapsedSeconds:0.00} s)");

            JudgeResult run = null;
            yield return Await(judge.JudgeAsync(problem, problem.ReferenceSolution, includeHidden: false), r => run = r);
            bool shown = run.Tests.TrueForAll(t => !t.Hidden && t.Input != null && t.Expected != null && t.Actual != null);
            check(run.Verdict == JudgeVerdict.Passed && run.TotalCount == examples && shown,
                $"three sum: Run uses the {examples} examples and shows input/expected/actual ({run.Verdict}, {run.TotalCount} tests)");

            JudgeResult wrong = null;
            yield return Await(judge.JudgeAsync(problem, problem.StarterCode, includeHidden: true), r => wrong = r);
            bool hiddenKept = wrong.Tests.TrueForAll(t => !t.Hidden || (t.Input == null && t.Expected == null && t.Actual == null));
            check(wrong.Verdict == JudgeVerdict.Failed && wrong.PassedCount < all && wrong.FirstFailure != null && hiddenKept,
                $"three sum: a wrong solution fails ({wrong.Verdict}, {wrong.PassedCount}/{all}, first failure test {wrong.FirstFailure?.Number}); hidden tests stay hidden");

            // A compile error on a known line of the player's code.
            string[] lines = problem.ReferenceSolution.Replace("\r\n", "\n").Split('\n');
            int classLine = Array.FindIndex(lines, l => l.Contains("class Solution"));
            var broken = new System.Collections.Generic.List<string>(lines);
            broken.Insert(classLine + 1, "    int broken = ;");
            int badLine = classLine + 2;
            JudgeResult compile = null;
            yield return Await(judge.JudgeAsync(problem, string.Join("\n", broken), includeHidden: false), r => compile = r);
            check(compile.Verdict == JudgeVerdict.CompileError && compile.CompileErrors.Contains($"line {badLine}: error"),
                $"three sum: compile error mapped to the player's line {badLine} ({compile.Verdict}: {compile.CompileErrors.Split('\n')[0]})");

            // An exception thrown on a known line of the player's code.
            int methodLine = Array.FindIndex(lines, l => l.Contains("threeSum("));
            var throwing = new System.Collections.Generic.List<string>(lines);
            throwing.Insert(methodLine + 1, "        int[] none = new int[0]; none[1] = 1;");
            int throwLine = methodLine + 2;
            JudgeResult crash = null;
            yield return Await(judge.JudgeAsync(problem, string.Join("\n", throwing), includeHidden: false), r => crash = r);
            string error = crash.FirstFailure?.Error ?? "";
            check(crash.Verdict == JudgeVerdict.Failed && error.Contains("ArrayIndexOutOfBoundsException") && error.Contains($"(line {throwLine})"),
                $"three sum: an exception is reported on the player's line {throwLine} ('{error}')");
        }

        /// <summary>Waits for the task without blocking the main thread, then hands over its result.</summary>
        public static IEnumerator Await<T>(Task<T> task, Action<T> done)
        {
            while (!task.IsCompleted)
                yield return null;
            done(task.Result);
        }

        private static bool IsRunning(int pid)
        {
            if (pid <= 0)
                return false;
            try
            {
                using (var p = System.Diagnostics.Process.GetProcessById(pid))
                    return !p.HasExited;
            }
            catch (ArgumentException)
            {
                return false; // no such process
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }
    }
}
