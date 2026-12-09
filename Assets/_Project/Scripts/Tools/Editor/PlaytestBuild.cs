using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Tools.EditorTools
{
    /// <summary>
    /// Tools > Playtest > Build Windows. Builds the scenes in the build settings (Title and the three levels)
    /// for Windows 64-bit into Builds/Windows/Unprompted.exe (Builds/ is ignored by git).
    ///
    /// Command line (builds the scenes first, then the player; exit code 0 = success):
    ///   Unity.exe -batchmode -projectPath . -executeMethod Game.Tools.EditorTools.PlaytestBuild.BuildFromCommandLine -logFile build.log
    /// Add -buildOutput &lt;folder&gt; to build somewhere else than Builds/Windows (e.g. to keep a playtest build).
    /// </summary>
    public static class PlaytestBuild
    {
        public const string OutputFolder = "Builds/Windows";
        public const string ExeName = "Unprompted.exe";

        public static string ExePath => Path.Combine(OutputFolder, ExeName);
        private const string OutputArg = "-buildOutput";
        private const string ResetArg = "-resetAssets";

        [MenuItem("Tools/Playtest/Build Windows")]
        private static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            if (!HasPlaytestScenes())
            {
                if (!EditorUtility.DisplayDialog("Build Windows",
                        "The build settings don't have the Title and level scenes yet. Build them now " +
                        "(Tools > Playtest > Build Playable Scenes)?", "Build scenes", "Cancel"))
                    return;
                PlaytestSceneBuilder.BuildAll();
            }

            BuildReport report = Build();
            if (report.summary.result == BuildResult.Succeeded)
                EditorUtility.RevealInFinder(ExePath);
        }

        [MenuItem("Tools/Playtest/Build Windows", true)]
        private static bool CanBuild() => !EditorApplication.isPlayingOrWillChangePlaymode && !BuildPipeline.isBuildingPlayer;

        public static BuildReport Build() => Build(OutputFolder);

        public static BuildReport Build(string outputFolder)
        {
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Directory.CreateDirectory(outputFolder);
            string exePath = Path.Combine(outputFolder, ExeName);
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            };
            BuildReport report;
            // The build rewrites URP's settings assets (and may leave the Input System in Preloaded Assets): put them back.
            using (BuildChurnGuard.ProtectSettings("Windows build"))
                report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            // totalSize is counted before post-processing (e.g. the C++ toolchain trim): the folder's size is what ships.
            long onDisk = Directory.Exists(outputFolder)
                ? Directory.EnumerateFiles(outputFolder, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length)
                : 0;
            string message = $"[PlaytestBuild] {summary.result}: {Path.GetFullPath(exePath)} " +
                             $"({onDisk / (1024 * 1024)} MB on disk,{summary.totalErrors} errors, {summary.totalTime:mm\\:ss}). " +
                             $"Scenes: {string.Join(", ", scenes)}";
            if (summary.result == BuildResult.Succeeded)
                Debug.Log(message);
            else
                Debug.LogError(message);
            return report;
        }

        /// <summary>For -executeMethod: builds the playable scenes, then the Windows player, then exits.</summary>
        public static void BuildFromCommandLine()
        {
            int exitCode = 1;
            try
            {
                // -resetAssets: overwrite existing builder-made assets with the defaults first (normally create-only).
                if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), ResetArg) >= 0)
                    EditorAssetUtil.ResetToDefaults(PlaytestSceneBuilder.ResetScope, PlaytestSceneBuilder.BuildAll);
                else
                    PlaytestSceneBuilder.BuildAll();
                BuildReport report = Build(ArgValue(OutputArg) ?? OutputFolder);
                exitCode = report.summary.result == BuildResult.Succeeded ? 0 : 1;
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
            }
            EditorApplication.Exit(exitCode);
        }

        private static bool HasPlaytestScenes()
        {
            var paths = EditorBuildSettings.scenes.Select(s => s.path).ToList();
            return paths.Contains(PlaytestSceneBuilder.TitleScenePath) && paths.Contains(PlaytestSceneBuilder.LevelScenePath) &&
                   paths.Contains(PlaytestSceneBuilder.Level2ScenePath) && paths.Contains(PlaytestSceneBuilder.Level3ScenePath);
        }

        /// <summary>The value after a command-line flag, e.g. -buildOutput C:/Temp/Build, or null.</summary>
        private static string ArgValue(string flag)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == flag)
                    return args[i + 1];
            return null;
        }
    }
}
