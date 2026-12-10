using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Meta
{
    /// <summary>Scene changes used by menus and the RunManager. Always unpauses first.</summary>
    public static class SceneFlow
    {
        /// <summary>Reloads the active scene (restart the run).</summary>
        public static void ReloadCurrent()
        {
            Load(SceneManager.GetActiveScene().name);
        }

        public static void Load(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                Debug.LogError("[SceneFlow] No scene name given.");
                return;
            }
            // A short fade to black first (SceneFader, which unpauses right before loading), when there is one.
            if (SceneFader.Instance != null && SceneFader.Instance.FadeOutTime > 0f)
            {
                SceneFader.Instance.FadeOutThenLoad(sceneName);
                return;
            }
            GamePause.ResetAll();
            SceneManager.LoadScene(sceneName);
        }

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
