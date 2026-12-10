using System;
using System.Collections;
using System.IO;
using System.Threading.Tasks;
using Game.LeetGrind;
using UnityEngine;

namespace Game.Tools
{
    /// <summary>
    /// The C++ part of the smoke test (stretch #11, on the title screen after the Python checks): the bundled g++ is found
    /// with its license files (COPYING.MinGW-w64-runtime.txt in cpp/, the GPL, the GCC runtime exception and a notice in
    /// licenses/cpp/), a program compiles and prints, an endless loop times out and its process is gone, a compile that
    /// runs past its timeout is stopped with g++ and its helpers killed, a missing g++ gives a clear error, every run's
    /// temp folder is deleted, and the main thread keeps running frames throughout. Through the judge (Two Sum): a compile
    /// error is on the player's line, a missing method says what to write, an exception is reported with what the code
    /// printed, and a stack overflow is named. The sources here are runner test inputs.
    /// </summary>
    public static class CppSmokeChecks
    {
        private const string HelloDriver = "#include <cstdio>\nint main() { std::puts(\"Hello, world!\"); return 0; }\n";
        private const string EndlessDriver = "int main() { volatile long long n = 0; for (;;) n++; }\n";
        // Heavy headers: takes g++ well over the tiny compile timeout below.
        private const string SlowDriver = "#include <regex>\n#include <random>\n#include <iostream>\n#include <map>\n#include <future>\n" +
                                          "int main() { std::regex r(\"a+\"); std::cout << std::regex_match(\"aaa\", r); }\n";

        public static IEnumerator Run(CodingProblem twoSum, Action<bool, string> check, Action<string> log)
        {
            var settings = new CppRunnerSettings(); // the defaults the game uses
            var runner = new CppRunner(settings);
            check(runner.CompilerFound, $"c++: bundled g++ found ({runner.CompilerPath})");
            if (!runner.CompilerFound)
                yield break;
            string cpp = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(runner.CompilerPath) ?? "", ".."));
            string notices = Path.Combine(Application.streamingAssetsPath, "licenses", "cpp");
            string gpl = Path.Combine(notices, "COPYING3.txt");
            check(File.Exists(Path.Combine(cpp, "COPYING.MinGW-w64-runtime.txt")) && File.Exists(gpl) &&
                  File.ReadAllText(gpl).Contains("GNU GENERAL PUBLIC LICENSE") &&
                  File.Exists(Path.Combine(notices, "COPYING.RUNTIME.txt")) && File.Exists(Path.Combine(notices, "NOTICE.txt")),
                $"c++: its license files ship with it (cpp/COPYING.MinGW-w64-runtime.txt, licenses/cpp/COPYING3.txt, COPYING.RUNTIME.txt, NOTICE.txt)");
            // A built player ships the trimmed toolchain (CppBuildTrimmer); the Editor runs on the full kit.
            if (!Application.isEditor)
            {
                string[] dropped =
                {
                    "bin/gdb.exe", "bin/cmake.exe", "bin/ninja.exe", "bin/vim.exe", "bin/makensis.exe", "bin/ccache.exe",
                    "bin/busybox.exe", "bin/gcc.exe", "lib32", "share",
                };
                string[] stillThere = Array.FindAll(dropped, p => File.Exists(Path.Combine(cpp, p)) || Directory.Exists(Path.Combine(cpp, p)));
                long bytes = 0;
                foreach (string file in Directory.EnumerateFiles(cpp, "*", SearchOption.AllDirectories))
                    bytes += new FileInfo(file).Length;
                check(stillThere.Length == 0, $"c++: the build ships the trimmed toolchain ({bytes / (1024 * 1024)} MB" +
                                        $"{(stillThere.Length > 0 ? "; still there: " + string.Join(", ", stillThere) : "")})");
            }
            else
                log("c++: in the Editor, the full toolchain (the build's copy is trimmed)");

            JavaRunResult hello = null;
            yield return JavaSmokeChecks.Await(runner.RunAsync(HelloDriver, ""), r => hello = r);
            log($"c++ hello: {hello}");
            check(hello.Succeeded && hello.Stdout.Trim() == "Hello, world!",
                $"c++: hello world compiles and prints (run {hello.ElapsedSeconds:0.00} s, stdout '{hello.Stdout.Trim()}', {hello.Error}{hello.Stderr})");

            int frames = 0;
            Task<JavaRunResult> task = runner.RunAsync(EndlessDriver, "");
            while (!task.IsCompleted)
            {
                frames++;
                yield return null;
            }
            JavaRunResult endless = task.Result;
            bool alive = JavaSmokeChecks.IsRunning(endless.ProcessId);
            check(endless.Compiled && endless.TimedOut && !alive && endless.ElapsedSeconds >= settings.runTimeoutSeconds - 0.1f &&
                  endless.ElapsedSeconds < settings.runTimeoutSeconds + 3f,
                $"c++: endless loop timed out after {endless.ElapsedSeconds:0.0} s (run timeout {settings.runTimeoutSeconds} s) and process {endless.ProcessId} was killed (still running: {alive})");
            check(frames > 30, $"c++: the main thread kept running while g++ and the program ran ({frames} frames)");

            var hurried = new CppRunner(new CppRunnerSettings { compileTimeoutSeconds = 0.2f });
            JavaRunResult slow = null;
            yield return JavaSmokeChecks.Await(hurried.RunAsync(SlowDriver, ""), r => slow = r);
            bool compilerAlive = JavaSmokeChecks.IsRunning(slow.ProcessId);
            check(slow.Started && !slow.Compiled && slow.TimedOut && !compilerAlive && slow.Stderr.Contains("didn't finish"),
                $"c++: a compile past its timeout is stopped and g++ {slow.ProcessId} killed (still running: {compilerAlive}; '{slow.Stderr}')");

            var missing = new CppRunner(new CppRunnerSettings { compilerRelativePath = "cpp/bin/no-such-g++.exe" });
            JavaRunResult none = null;
            yield return JavaSmokeChecks.Await(missing.RunAsync(HelloDriver, ""), r => none = r);
            check(!none.Started && none.Error.Contains("not found"), $"c++: a missing g++ gives a clear error ('{none.Error}')");

            yield return new WaitForSecondsRealtime(0.5f); // the killed compiler's helpers let go of their files
            int left = Directory.Exists(runner.TempRoot) ? Directory.GetDirectories(runner.TempRoot).Length : 0;
            check(left == 0, $"c++: temp folders cleaned up ({left} left in {runner.TempRoot})");

            if (twoSum == null || !twoSum.Supports(CodeLanguage.Cpp))
            {
                check(false, "c++: Two Sum has C++ code for the judge checks");
                yield break;
            }
            var judge = new CodeJudge();
            const string head = "class Solution {\npublic:\n    vector<int> twoSum(vector<int>& nums, int target) {\n";

            JudgeResult bad = null;
            yield return JavaSmokeChecks.Await(judge.JudgeAsync(twoSum, CodeLanguage.Cpp, head + "        return {missing};\n    }\n};\n", false),
                r => bad = r);
            check(bad.Verdict == JudgeVerdict.CompileError && bad.CompileErrors.Contains("line 4: error") && bad.CompileErrors.Contains("missing"),
                $"c++: a compile error is on the player's line 4 ({bad.Verdict}: {FirstError(bad.CompileErrors)})");

            JudgeResult noMethod = null;
            yield return JavaSmokeChecks.Await(judge.JudgeAsync(twoSum, CodeLanguage.Cpp, "class Solution {\npublic:\n};\n", false),
                r => noMethod = r);
            check(noMethod.Verdict == JudgeVerdict.CompileError && noMethod.CompileErrors.Contains("test harness") &&
                  noMethod.CompileErrors.Contains("vector<int> twoSum"),
                $"c++: a missing method says what to write ({noMethod.Verdict}: {FirstError(noMethod.CompileErrors)})");

            JudgeResult thrown = null;
            yield return JavaSmokeChecks.Await(judge.JudgeAsync(twoSum, CodeLanguage.Cpp,
                head + "        cout << \"looking\";\n        return {nums.at(99), 0};\n    }\n};\n", false), r => thrown = r);
            string error = thrown.FirstFailure?.Error ?? "";
            string printed = thrown.FirstFailure?.Printed ?? "";
            check(thrown.Verdict == JudgeVerdict.Failed && error.Contains("out_of_range") && printed.Contains("looking"),
                $"c++: an exception is reported with what the code printed ('{error}', printed '{printed.Trim()}')");

            JudgeResult overflow = null;
            yield return JavaSmokeChecks.Await(judge.JudgeAsync(twoSum, CodeLanguage.Cpp,
                head + "        return twoSum(nums, target + 1);\n    }\n};\n", false), r => overflow = r);
            check(overflow.Verdict == JudgeVerdict.Failed && overflow.Message.Contains("stack overflow"),
                $"c++: a crash is named ('{overflow.Message}')");
        }

        private static string FirstError(string errors)
        {
            foreach (string line in (errors ?? "").Split('\n'))
                if (line.Contains("error"))
                    return line;
            return errors ?? "";
        }
    }
}
