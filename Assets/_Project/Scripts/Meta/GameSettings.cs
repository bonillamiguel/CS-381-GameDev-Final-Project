using System;
using UnityEngine;

namespace Game.Meta
{
    /// <summary>
    /// Player settings that belong to the machine, not the save (PlayerPrefs, so they persist between launches):
    ///   master volume  AudioListener.volume, scales everything;
    ///   music volume   the AudioManager's music (Level 1-2 tracks, the title loop, Level 3's hum);
    ///   sound effects  the AudioManager's one-shots (shots, hits, UI clicks, the heartbeat);
    ///   fullscreen.
    /// Applied when the game starts. The settings() panel (SettingsPanel, on the Title and in the pause menu) changes them.
    /// </summary>
    public static class GameSettings
    {
        private const string MasterKey = "settings.masterVolume";
        private const string MusicKey = "settings.musicVolume";
        private const string SfxKey = "settings.sfxVolume";
        private const string FullscreenKey = "settings.fullscreen";
        private const float DefaultVolume = 1f;

        /// <summary>A volume changed (the AudioManager listens, to re-apply its music volume).</summary>
        public static event Action Changed;

        public static float MasterVolume => Get(MasterKey);
        public static float MusicVolume => Get(MusicKey);
        public static float SfxVolume => Get(SfxKey);
        public static bool Fullscreen => Screen.fullScreen;

        public static void SetMasterVolume(float volume)
        {
            Set(MasterKey, volume);
            AudioListener.volume = MasterVolume;
            Changed?.Invoke();
        }

        public static void SetMusicVolume(float volume)
        {
            Set(MusicKey, volume);
            Changed?.Invoke();
        }

        public static void SetSfxVolume(float volume)
        {
            Set(SfxKey, volume);
            Changed?.Invoke();
        }

        public static void SetFullscreen(bool fullscreen)
        {
            PlayerPrefs.SetInt(FullscreenKey, fullscreen ? 1 : 0);
            PlayerPrefs.Save();
            Screen.fullScreen = fullscreen;
        }

        private static float Get(string key) => Mathf.Clamp01(PlayerPrefs.GetFloat(key, DefaultVolume));

        private static void Set(string key, float volume)
        {
            PlayerPrefs.SetFloat(key, Mathf.Clamp01(volume));
            PlayerPrefs.Save();
        }

        // Music and SFX volumes are read by the AudioManager when it starts; master and fullscreen are applied here.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Apply()
        {
            AudioListener.volume = MasterVolume;
            if (PlayerPrefs.HasKey(FullscreenKey) && !Application.isBatchMode)
                Screen.fullScreen = PlayerPrefs.GetInt(FullscreenKey) == 1;
        }
    }
}
