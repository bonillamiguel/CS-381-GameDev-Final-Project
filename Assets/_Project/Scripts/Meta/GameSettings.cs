using UnityEngine;

namespace Game.Meta
{
    /// <summary>
    /// Player settings that belong to the machine, not the save (PlayerPrefs): master volume (AudioListener.volume) and
    /// fullscreen. Applied when the game starts; the pause menu's settings() changes them.
    /// </summary>
    public static class GameSettings
    {
        private const string VolumeKey = "settings.masterVolume";
        private const string FullscreenKey = "settings.fullscreen";
        private const float DefaultVolume = 1f;

        public static float MasterVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, DefaultVolume));
        public static bool Fullscreen => Screen.fullScreen;

        public static void SetMasterVolume(float volume)
        {
            volume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(VolumeKey, volume);
            PlayerPrefs.Save();
            AudioListener.volume = volume;
        }

        public static void SetFullscreen(bool fullscreen)
        {
            PlayerPrefs.SetInt(FullscreenKey, fullscreen ? 1 : 0);
            PlayerPrefs.Save();
            Screen.fullScreen = fullscreen;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Apply()
        {
            AudioListener.volume = MasterVolume;
            if (PlayerPrefs.HasKey(FullscreenKey) && !Application.isBatchMode)
                Screen.fullScreen = PlayerPrefs.GetInt(FullscreenKey) == 1;
        }
    }
}
