using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Tools.EditorTools
{
    /// <summary>
    /// Tools > Playtest > Build Windows. Builds the scenes in the build settings (Title, Level1_Cyberjunk)
    /// for Windows 64-bit into Builds/Windows/Unprompted.exe (Builds/ is ignored by git).
    ///
    /// Command line (builds the scenes first, then the player; exit code 0 = success):
    ///   Unity.exe -batchmode -projectPath . -executeMethod Game.Tools.EditorTools.PlaytestBuild.BuildFromCommandLine -logFile build.log
    /// </summary>
    public static class PlaytestBuild
    {
        public const string OutputFolder = "Builds/Windows";
        public const string ExeName = "Unprompted.exe";

        public static string ExePath => Path.Combine(OutputFolder, ExeName);

        [MenuItem("Tools/Playtest/Build Windows")]
        private static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            if (!HasPlaytestScenes())
            {
                if (!EditorUtility.DisplayDialog("Build Windows",
                        "The build settings don't have the Title and Level1_Cyberjunk scenes yet. Build them now " +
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

        public static BuildReport Build()
        {
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Directory.CreateDirectory(OutputFolder);
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = ExePath,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            string message = $"[PlaytestBuild] {summary.result}: {Path.GetFullPath(ExePath)} " +
                             $"({summary.totalSize / (1024 * 1024)} MB, {summary.totalErrors} errors, {summary.totalTime:mm\\:ss}). " +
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
                PlaytestSceneBuilder.BuildAll();
                BuildReport report = Build();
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
            return paths.Contains(PlaytestSceneBuilder.TitleScenePath) && paths.Contains(PlaytestSceneBuilder.LevelScenePath);
        }
    }
}
