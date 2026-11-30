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
            GamePause.ResetAll();
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public static void Load(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                Debug.LogError("[SceneFlow] No scene name given.");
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
