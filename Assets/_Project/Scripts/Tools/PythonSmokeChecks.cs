using System;
using System.Collections;
using System.IO;
using System.Threading.Tasks;
using Game.LeetGrind;
using UnityEngine;

namespace Game.Tools
{
    /// <summary>
    /// The Python part of the smoke test (stretch #8, on the title screen after the Java checks): the bundled Python is
    /// found with its license file, a script prints, an endless loop times out and its process is gone afterwards, a
    /// missing Python gives a clear error, every run's temp folder is deleted, and the main thread keeps running frames
    /// while Python runs. Through the judge (Two Sum): a syntax error and a missing method are compile errors on the
    /// player's line, and an exception is reported on the player's line. The sources here are runner test inputs.
    /// </summary>
    public static class PythonSmokeChecks
    {
        private const string HelloDriver = "print('Hello, world!')\n";
        private const string EndlessDriver = "n = 0\nwhile True:\n    n += 1\n";

        public static IEnumerator Run(CodingProblem twoSum, Action<bool, string> check, Action<string> log)
        {
            var settings = new PythonRunnerSettings(); // the defaults the game uses (5 s timeout)
            var runner = new PythonRunner(settings);
            check(runner.PythonFound, $"python: bundled Python found ({runner.PythonPath})");
            if (!runner.PythonFound)
                yield break;
            string license = Path.Combine(Path.GetDirectoryName(runner.PythonPath) ?? "", "LICENSE.txt");
            check(File.Exists(license), $"python: its license file ships with it ({license})");

            JavaRunResult hello = null;
            yield return JavaSmokeChecks.Await(runner.RunAsync(HelloDriver, ""), r => hello = r);
            log($"python hello: {hello}");
            check(hello.Succeeded && hello.Stdout.Trim() == "Hello, world!",
                $"python: hello world prints ({hello.ElapsedSeconds:0.00} s, stdout '{hello.Stdout.Trim()}')");

            int frames = 0;
            Task<JavaRunResult> task = runner.RunAsync(EndlessDriver, "");
            while (!task.IsCompleted)
            {
                frames++;
                yield return null;
            }
            JavaRunResult endless = task.Result;
            bool alive = JavaSmokeChecks.IsRunning(endless.ProcessId);
            check(endless.Started && endless.TimedOut && !alive &&
                  endless.ElapsedSeconds >= settings.timeoutSeconds - 0.1f && endless.ElapsedSeconds < settings.timeoutSeconds + 3f,
                $"python: endless loop timed out after {endless.ElapsedSeconds:0.0} s (timeout {settings.timeoutSeconds} s) and process {endless.ProcessId} was killed (still running: {alive})");
            check(frames > 30, $"python: the main thread kept running while Python ran ({frames} frames)");

            var missing = new PythonRunner(new PythonRunnerSettings { pythonRelativePath = "python/no-such-python.exe" });
            JavaRunResult none = null;
            yield return JavaSmokeChecks.Await(missing.RunAsync(HelloDriver, ""), r => none = r);
            check(!none.Started && none.Error.Contains("not found"), $"python: a missing Python gives a clear error ('{none.Error}')");

            int left = Directory.Exists(runner.TempRoot) ? Directory.GetDirectories(runner.TempRoot).Length : 0;
            check(left == 0, $"python: temp folders cleaned up ({left} left in {runner.TempRoot})");

            if (twoSum == null || !twoSum.Supports(CodeLanguage.Python))
            {
                check(false, "python: Two Sum has Python code for the judge checks");
                yield break;
            }
            var judge = new CodeJudge();

            const string syntax = "class Solution:\n    def twoSum(self, nums, target):\n        return [0,\n";
            JudgeResult bad = null;
            yield return JavaSmokeChecks.Await(judge.JudgeAsync(twoSum, CodeLanguage.Python, syntax, false), r => bad = r);
            check(bad.Verdict == JudgeVerdict.CompileError && bad.CompileErrors.Contains("line 3") && bad.CompileErrors.Contains("SyntaxError"),
                $"python: a syntax error is a compile error on the player's line 3 ({bad.Verdict}: {bad.CompileErrors.Split('\n')[0]})");

            JudgeResult noMethod = null;
            yield return JavaSmokeChecks.Await(judge.JudgeAsync(twoSum, CodeLanguage.Python, "class Solution:\n    pass\n", false), r => noMethod = r);
            check(noMethod.Verdict == JudgeVerdict.CompileError && noMethod.CompileErrors.Contains("def twoSum"),
                $"python: a missing method says what to write ({noMethod.Verdict}: {noMethod.CompileErrors.Split('\n')[0]})");

            const string throws = "class Solution:\n    def twoSum(self, nums, target):\n        print('looking')\n        return [nums[99], 0]\n";
            JudgeResult crash = null;
            yield return JavaSmokeChecks.Await(judge.JudgeAsync(twoSum, CodeLanguage.Python, throws, false), r => crash = r);
            string error = crash.FirstFailure?.Error ?? "";
            string printed = crash.FirstFailure?.Printed ?? "";
            check(crash.Verdict == JudgeVerdict.Failed && error.Contains("IndexError") && error.Contains("(line 4)") && printed.Contains("looking"),
                $"python: an exception is reported on the player's line 4 with what it printed ('{error}', printed '{printed.Trim()}')");
        }
    }
}
