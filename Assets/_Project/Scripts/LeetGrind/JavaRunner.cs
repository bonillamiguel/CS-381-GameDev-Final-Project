using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Game.LeetGrind
{
    /// <summary>
    /// Compiles and runs one Java source file with the bundled JDK (StreamingAssets/jdk), off the main thread.
    ///
    ///   var runner = new JavaRunner(settings);
    ///   JavaRunResult r = await runner.RunAsync(source);            // or poll the Task from a coroutine
    ///   if (!r.Started) show(r.Error); else if (!r.Compiled) show(r.Stderr); ...
    ///
    /// How: writes the source to Main.java in a new folder under Application.temporaryCachePath/JavaRunner, runs
    /// "java [jvm args] Main.java" (single-file source launch: compiles in memory, then runs the first top-level class),
    /// reads stdout/stderr (each capped), waits up to the timeout, and on timeout or cancel kills the whole process tree
    /// (taskkill /T /F; ToolProcess, shared with the Python and C++ runners). The folder is deleted after every run. A missing JDK or IO problem gives a result with Error set,
    /// never an exception. The Task's continuation runs on the main thread when awaited from Unity code.
    /// </summary>
    public class JavaRunner
    {
        public const string SourceFileName = "Main.java";
        /// <summary>The source launcher prints this on stderr when javac rejected the file.</summary>
        public const string CompileFailedMarker = "error: compilation failed";

        private readonly JavaRunnerSettings settings;
        private readonly string javaPath;
        private readonly string tempRoot;

        /// <summary>Create on the main thread (reads Application paths).</summary>
        public JavaRunner(JavaRunnerSettings settings = null)
        {
            this.settings = settings ?? new JavaRunnerSettings();
            javaPath = Path.GetFullPath(Path.Combine(Application.streamingAssetsPath, this.settings.javaRelativePath));
            tempRoot = Path.Combine(Application.temporaryCachePath, "JavaRunner");
        }

        public JavaRunnerSettings Settings => settings;
        public string JavaPath => javaPath;
        public bool JdkFound => File.Exists(javaPath);

        /// <summary>Runs the source (written to Main.java). Never throws; never blocks the caller.</summary>
        public Task<JavaRunResult> RunAsync(string source, string stdin = null, CancellationToken cancel = default)
        {
            // Copy what the worker needs, so a later settings change can't affect a run in progress.
            float timeout = Mathf.Max(0.5f, settings.timeoutSeconds);
            string args = settings.jvmArguments ?? "";
            int cap = Mathf.Max(1024, settings.maxOutputChars);
            return Task.Run(() => Run(source ?? "", stdin, timeout, args, cap, cancel));
        }

        private JavaRunResult Run(string source, string stdin, float timeoutSeconds, string jvmArgs, int cap, CancellationToken cancel)
        {
            var result = new JavaRunResult();
            var clock = Stopwatch.StartNew();
            if (!File.Exists(javaPath))
            {
                result.Error = $"Java runtime not found at {javaPath}. The bundled JDK (StreamingAssets/jdk) is missing " +
                               "from this copy of the game.";
                return result;
            }

            string folder = Path.Combine(tempRoot, Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder, SourceFileName), source, new UTF8Encoding(false));
                ProcessStartInfo info = ToolProcess.Info(javaPath, $"{jvmArgs} {SourceFileName}", folder);
                ToolProcess.Execute(info, stdin, clock, Mathf.RoundToInt(timeoutSeconds * 1000f), cap, cancel, result);
                result.Compiled = result.Started && !result.Stderr.Contains(CompileFailedMarker);
            }
            catch (Exception e)
            {
                result.Error = $"Couldn't run java: {e.Message}";
            }
            finally
            {
                ToolProcess.DeleteFolder(folder);
                result.ElapsedSeconds = result.ElapsedSeconds > 0 ? result.ElapsedSeconds : clock.Elapsed.TotalSeconds;
            }
            return result;
        }
    }
}
