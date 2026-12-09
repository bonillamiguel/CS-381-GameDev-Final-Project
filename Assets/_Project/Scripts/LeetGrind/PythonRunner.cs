using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Game.LeetGrind
{
    /// <summary>
    /// Runs a Python driver and the player's code with the bundled Python (StreamingAssets/python, the Windows embeddable
    /// package), off the main thread, under the same rules as JavaRunner:
    ///
    ///   var runner = new PythonRunner(settings);
    ///   JavaRunResult r = await runner.RunAsync(driverSource, playerSource);
    ///
    /// Writes main.py (the driver) and solution.py (the player's code) to a new folder under
    /// Application.temporaryCachePath/PythonRunner, runs "python [arguments] main.py", reads stdout/stderr (each capped),
    /// waits up to the timeout, and on timeout or cancel kills the whole process tree (ToolProcess). The folder is deleted
    /// after every run. Python has no separate compile step: the driver compiles solution.py itself and, if that fails,
    /// prints the error and CompileFailedMarker on stderr (result.Compiled is then false).
    /// A missing Python gives a result with Error set, never an exception.
    /// </summary>
    public class PythonRunner
    {
        public const string DriverFileName = "main.py";
        public const string SolutionFileName = "solution.py";
        /// <summary>The driver prints this on stderr when the player's code didn't compile (same text as the Java launcher's).</summary>
        public const string CompileFailedMarker = JavaRunner.CompileFailedMarker;

        private readonly PythonRunnerSettings settings;
        private readonly string pythonPath;
        private readonly string tempRoot;

        /// <summary>Create on the main thread (reads Application paths).</summary>
        public PythonRunner(PythonRunnerSettings settings = null)
        {
            this.settings = settings ?? new PythonRunnerSettings();
            pythonPath = Path.GetFullPath(Path.Combine(Application.streamingAssetsPath, this.settings.pythonRelativePath));
            tempRoot = Path.Combine(Application.temporaryCachePath, "PythonRunner");
        }

        public PythonRunnerSettings Settings => settings;
        public string PythonPath => pythonPath;
        public bool PythonFound => File.Exists(pythonPath);
        public string TempRoot => tempRoot;

        /// <summary>Runs the driver with the player's code beside it. Never throws; never blocks the caller.</summary>
        public Task<JavaRunResult> RunAsync(string driver, string solution, string stdin = null, CancellationToken cancel = default)
        {
            float timeout = Mathf.Max(0.5f, settings.timeoutSeconds);
            string args = settings.arguments ?? "";
            int cap = Mathf.Max(1024, settings.maxOutputChars);
            return Task.Run(() => Run(driver ?? "", solution ?? "", stdin, timeout, args, cap, cancel));
        }

        private JavaRunResult Run(string driver, string solution, string stdin, float timeoutSeconds, string args, int cap,
                                  CancellationToken cancel)
        {
            var result = new JavaRunResult();
            var clock = Stopwatch.StartNew();
            if (!File.Exists(pythonPath))
            {
                result.Error = $"Python not found at {pythonPath}. The bundled Python (StreamingAssets/python) is missing " +
                               "from this copy of the game.";
                return result;
            }

            string folder = Path.Combine(tempRoot, Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(folder);
                var utf8 = new UTF8Encoding(false);
                File.WriteAllText(Path.Combine(folder, DriverFileName), driver, utf8);
                File.WriteAllText(Path.Combine(folder, SolutionFileName), solution, utf8);
                ProcessStartInfo info = ToolProcess.Info(pythonPath, $"{args} {DriverFileName}", folder);
                ToolProcess.Execute(info, stdin, clock, Mathf.RoundToInt(timeoutSeconds * 1000f), cap, cancel, result);
                result.Compiled = result.Started && !result.Stderr.Contains(CompileFailedMarker);
            }
            catch (Exception e)
            {
                result.Error = $"Couldn't run python: {e.Message}";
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
