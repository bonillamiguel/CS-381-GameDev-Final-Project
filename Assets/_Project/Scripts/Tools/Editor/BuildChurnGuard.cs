using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Tools.EditorTools
{
    /// <summary>
    /// Keeps Build Playable Scenes and the Windows build from leaving git diffs when nothing really changed.
    ///
    /// Scenes: the builders make every scene from scratch, so Unity gives every object new random IDs and the whole file
    /// shows as changed. SaveSceneIfChanged saves, then compares with the old file (UnityYamlEquivalence); if only the
    /// IDs differ, it puts the old file back.
    ///
    /// Settings: a player build rewrites Assets/Settings/UniversalRP.asset (URP's shader-stripping "prefiltering" data)
    /// and UniversalRenderPipelineGlobalSettings.asset (its runtime settings list), and the Input System can leave its
    /// settings asset in Player Settings > Preloaded Assets. URP recomputes that data at the start of every build and
    /// the Input System adds its asset again each build, so the committed files don't need them. ProtectSettings
    /// snapshots those files (and the preloaded assets) before, and restores them after.
    /// </summary>
    public static class BuildChurnGuard
    {
        public const string SettingsFolder = "Assets/Settings";
        public const string ProjectSettingsPath = "ProjectSettings/ProjectSettings.asset";
        private const string Tag = "[BuildChurnGuard]";

        /// <summary>
        /// EditorSceneManager.SaveScene, but if the scene already on disk holds the same objects (only Unity's IDs
        /// differ), the file on disk is kept byte for byte and reopened so the open scene matches it.
        /// Returns false if the save failed.
        /// </summary>
        public static bool SaveSceneIfChanged(Scene scene, string path)
        {
            byte[] before = File.Exists(path) ? File.ReadAllBytes(path) : null;
            if (!EditorSceneManager.SaveScene(scene, path))
                return false;
            if (before == null)
                return true;
            byte[] after = File.ReadAllBytes(path);
            if (after.SequenceEqual(before))
                return true;
            if (!UnityYamlEquivalence.Equivalent(Encoding.UTF8.GetString(before), Encoding.UTF8.GetString(after)))
            {
                Debug.Log($"{Tag} {path}: changed, saved.");
                return true;
            }
            File.WriteAllBytes(path, before);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            Debug.Log($"{Tag} {path}: unchanged (only Unity's object IDs differed), kept the file as it was.");
            return true;
        }

        /// <summary>Only assigns the build scene list if it differs (assigning rewrites EditorBuildSettings.asset).</summary>
        public static void SetBuildScenesIfChanged(params string[] paths)
        {
            bool same = EditorBuildSettings.scenes.Length == paths.Length &&
                        EditorBuildSettings.scenes.Select(s => s.enabled ? s.path : null).SequenceEqual(paths);
            if (!same)
                EditorBuildSettings.scenes = paths.Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
        }

        /// <summary>using (BuildChurnGuard.ProtectSettings("...")) { build } : restores Assets/Settings and the preloaded assets after.</summary>
        public static System.IDisposable ProtectSettings(string what) => new SettingsSnapshot(what);

        private sealed class SettingsSnapshot : System.IDisposable
        {
            private readonly string what;
            private readonly Dictionary<string, byte[]> files = new Dictionary<string, byte[]>();
            private readonly Object[] preloaded;
            private readonly byte[] projectSettings;
            private bool disposed;

            public SettingsSnapshot(string what)
            {
                this.what = what;
                AssetDatabase.SaveAssets(); // anything someone changed by hand is on disk before the snapshot
                if (Directory.Exists(SettingsFolder))
                    foreach (string path in Directory.GetFiles(SettingsFolder, "*.asset"))
                        files[path.Replace('\\', '/')] = File.ReadAllBytes(path);
                preloaded = PlayerSettings.GetPreloadedAssets() ?? new Object[0];
                projectSettings = File.Exists(ProjectSettingsPath) ? File.ReadAllBytes(ProjectSettingsPath) : null;
            }

            public void Dispose()
            {
                if (disposed)
                    return;
                disposed = true;
                AssetDatabase.SaveAssets(); // whatever the build left dirty is written now, so it can be compared

                var restored = new List<string>();
                Object[] nowPreloaded = PlayerSettings.GetPreloadedAssets() ?? new Object[0];
                if (!nowPreloaded.SequenceEqual(preloaded))
                {
                    PlayerSettings.SetPreloadedAssets(preloaded);
                    AssetDatabase.SaveAssets();
                    restored.Add("Preloaded Assets");
                }
                foreach (KeyValuePair<string, byte[]> file in files)
                {
                    if (!File.Exists(file.Key) || File.ReadAllBytes(file.Key).SequenceEqual(file.Value))
                        continue;
                    File.WriteAllBytes(file.Key, file.Value);
                    AssetDatabase.ImportAsset(file.Key, ImportAssetOptions.ForceUpdate); // reloads the in-memory asset too
                    restored.Add(file.Key);
                }
                if (restored.Count > 0)
                    Debug.Log($"{Tag} {what}: restored {string.Join(", ", restored)} (rewritten by the build, recomputed each build).");
                if (projectSettings != null && File.Exists(ProjectSettingsPath) &&
                    !File.ReadAllBytes(ProjectSettingsPath).SequenceEqual(projectSettings))
                    Debug.LogWarning($"{Tag} {what}: {ProjectSettingsPath} changed for another reason than Preloaded Assets; " +
                                     "check git diff before committing.");
            }
        }
    }
}
