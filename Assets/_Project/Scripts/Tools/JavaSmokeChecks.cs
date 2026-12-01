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
