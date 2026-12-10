using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game.LeetGrind.EditorTools
{
    /// <summary>
    /// After a Windows build: trims the player's copy of the bundled C++ toolchain
    /// (&lt;Name&gt;_Data/StreamingAssets/cpp) with CppToolchainTrim. Assets/StreamingAssets/cpp is never touched.
    /// </summary>
    public class CppBuildTrimmer : IPostprocessBuildWithReport
    {
        /// <summary>The toolchain's folder in StreamingAssets (CppRunnerSettings' compiler path starts with it).</summary>
        public const string ToolchainFolder = "cpp";

        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            BuildTarget target = report.summary.platform;
            if (target != BuildTarget.StandaloneWindows64 && target != BuildTarget.StandaloneWindows)
                return;
            string exe = report.summary.outputPath;
            string data = Path.Combine(Path.GetDirectoryName(exe) ?? "", Path.GetFileNameWithoutExtension(exe) + "_Data");
            string cpp = Path.Combine(data, "StreamingAssets", ToolchainFolder);
            if (!Directory.Exists(cpp))
            {
                Debug.Log($"[CppToolchainTrim] No bundled C++ toolchain in the build ({cpp}): nothing to trim.");
                return;
            }
            CppToolchainTrim.Result result = CppToolchainTrim.Trim(cpp);
            Debug.Log($"[CppToolchainTrim] Trimmed the build's C++ toolchain: {result}.");
        }
    }
}
