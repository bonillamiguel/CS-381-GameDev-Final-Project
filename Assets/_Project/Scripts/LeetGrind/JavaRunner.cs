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
    /// (taskkill /T /F). The folder is deleted after every run. A missing JDK or IO problem gives a result with Error set,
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
            Process process = null;
            try
            {
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder, SourceFileName), source, new UTF8Encoding(false));

                var info = new ProcessStartInfo
                {
                    FileName = javaPath,
                    Arguments = $"{jvmArgs} {SourceFileName}",
                    WorkingDirectory = folder,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8,
                };
                // These make java print "Picked up ..." on stderr, which would look like the player's output.
                info.EnvironmentVariables.Remove("JAVA_TOOL_OPTIONS");
                info.EnvironmentVariables.Remove("_JAVA_OPTIONS");
                info.EnvironmentVariables.Remove("JDK_JAVA_OPTIONS");

                process = Process.Start(info);
                if (process == null)
                {
                    result.Error = "Couldn't start java.";
                    return result;
                }
                result.Started = true;
                result.ProcessId = process.Id;

                var stdout = new CappedReader(process.StandardOutput, cap);
                var stderr = new CappedReader(process.StandardError, cap);
                try
                {
                    if (!string.IsNullOrEmpty(stdin))
                        process.StandardInput.Write(stdin);
                    process.StandardInput.Close();
                }
                catch (IOException)
                {
                    // The program exited (or closed stdin) before reading it.
                }

                int timeoutMs = Mathf.RoundToInt(timeoutSeconds * 1000f);
                bool exited = false;
                while (!exited)
                {
                    int left = timeoutMs - (int)clock.ElapsedMilliseconds;
                    if (left <= 0 || cancel.IsCancellationRequested)
                        break;
                    exited = process.WaitForExit(Math.Min(left, 50));
                }

                if (!exited)
                {
                    result.TimedOut = !cancel.IsCancellationRequested;
                    result.Cancelled = cancel.IsCancellationRequested;
                    KillTree(process);
                }
                else
                {
                    process.WaitForExit(); // flushes the async readers
                    result.ExitCode = process.ExitCode;
                }
                result.ElapsedSeconds = clock.Elapsed.TotalSeconds;

                stdout.Wait(2000);
                stderr.Wait(2000);
                result.Stdout = stdout.Text;
                result.Stderr = stderr.Text;
                result.OutputTruncated = stdout.Truncated || stderr.Truncated;
                result.Compiled = !result.Stderr.Contains(CompileFailedMarker);
            }
            catch (Exception e)
            {
                result.Error = $"Couldn't run java: {e.Message}";
                if (process != null)
                    KillTree(process);
            }
            finally
            {
                process?.Dispose();
                DeleteFolder(folder);
                result.ElapsedSeconds = result.ElapsedSeconds > 0 ? result.ElapsedSeconds : clock.Elapsed.TotalSeconds;
            }
            return result;
        }

        /// <summary>Kills the process and everything it started (taskkill /T /F), then the process itself if still alive.</summary>
        private static void KillTree(Process process)
        {
            try
            {
                if (process.HasExited)
                    return;
                using (Process killer = Process.Start(new ProcessStartInfo
                       {
                           FileName = "taskkill",
                           Arguments = $"/PID {process.Id} /T /F",
                           UseShellExecute = false,
                           CreateNoWindow = true,
                           RedirectStandardOutput = true,
                           RedirectStandardError = true,
                       }))
                {
                    killer?.WaitForExit(3000);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[JavaRunner] taskkill failed: {e.Message}");
            }
            try
            {
                if (!process.HasExited)
                    process.Kill();
                process.WaitForExit(2000);
            }
            catch (Exception)
            {
                // Already gone.
            }
        }

        /// <summary>Deletes the run's folder; retries briefly because a just-killed process can still hold the file.</summary>
        private static void DeleteFolder(string folder)
        {
            for (int attempt = 0; attempt < 10; attempt++)
            {
                try
                {
                    if (Directory.Exists(folder))
                        Directory.Delete(folder, true);
                    return;
                }
                catch (IOException)
                {
                    Thread.Sleep(100);
                }
                catch (UnauthorizedAccessException)
                {
                    Thread.Sleep(100);
                }
            }
            Debug.LogWarning($"[JavaRunner] Couldn't delete {folder}.");
        }

        /// <summary>Reads a stream to the end on a worker thread, keeping at most 'cap' characters (the rest is drained).</summary>
        private sealed class CappedReader
        {
            private readonly StringBuilder text = new StringBuilder();
            private readonly Task task;
            private readonly int cap;

            public bool Truncated { get; private set; }

            public string Text
            {
                get
                {
                    lock (text)
                        return text.ToString();
                }
            }

            public CappedReader(StreamReader reader, int cap)
            {
                this.cap = cap;
                task = Task.Run(() => Pump(reader));
            }

            public void Wait(int milliseconds)
            {
                try
                {
                    task.Wait(milliseconds);
                }
                catch (AggregateException)
                {
                    // The stream broke when the process was killed; keep what was read.
                }
            }

            private void Pump(StreamReader reader)
            {
                var buffer = new char[4096];
                try
                {
                    int n;
                    while ((n = reader.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        lock (text)
                        {
                            int room = cap - text.Length;
                            if (room > 0)
                                text.Append(buffer, 0, Math.Min(room, n));
                            if (n > room)
                                Truncated = true;
                        }
                    }
                }
                catch (IOException)
                {
                }
                catch (ObjectDisposedException)
                {
                }
            }
        }
    }
}
