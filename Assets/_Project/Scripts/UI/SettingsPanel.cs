using Game.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The settings() window, the same on the Title screen and in the pause menu: master, music and sound-effects volume
    /// sliders and a fullscreen toggle. Every change goes straight to GameSettings (saved in PlayerPrefs, so it persists
    /// between launches). The screen that owns the panel calls Refresh() when it shows it.
    /// Built by SettingsPanelBuilder (Tools > Playtest > Build Playable Scenes).
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Toggle fullscreenToggle;

        [Header("Labels")]
        [SerializeField] private Text masterText;
        [SerializeField] private Text musicText;
        [SerializeField] private Text sfxText;
        [SerializeField] private string masterFormat = "master_volume = {0:0}%;";
        [SerializeField] private string musicFormat = "music_volume = {0:0}%;";
        [SerializeField] private string sfxFormat = "sfx_volume = {0:0}%;";

        private void Awake()
        {
            Hook(masterSlider, SetMasterVolume);
            Hook(musicSlider, SetMusicVolume);
            Hook(sfxSlider, SetSfxVolume);
            if (fullscreenToggle != null)
                fullscreenToggle.onValueChanged.AddListener(GameSettings.SetFullscreen);
        }

        /// <summary>Shows the saved values (without re-saving them).</summary>
        public void Refresh()
        {
            Show(masterSlider, masterText, masterFormat, GameSettings.MasterVolume);
            Show(musicSlider, musicText, musicFormat, GameSettings.MusicVolume);
            Show(sfxSlider, sfxText, sfxFormat, GameSettings.SfxVolume);
            if (fullscreenToggle != null)
                fullscreenToggle.SetIsOnWithoutNotify(GameSettings.Fullscreen);
        }

        public void SetMasterVolume(float volume)
        {
            GameSettings.SetMasterVolume(volume);
            Show(masterSlider, masterText, masterFormat, GameSettings.MasterVolume);
        }

        public void SetMusicVolume(float volume)
        {
            GameSettings.SetMusicVolume(volume);
            Show(musicSlider, musicText, musicFormat, GameSettings.MusicVolume);
        }

        public void SetSfxVolume(float volume)
        {
            GameSettings.SetSfxVolume(volume);
            Show(sfxSlider, sfxText, sfxFormat, GameSettings.SfxVolume);
        }

        /// <summary>The label text for each slider, for the smoke test.</summary>
        public string MasterLabel => masterText != null ? masterText.text : "";
        public string MusicLabel => musicText != null ? musicText.text : "";
        public string SfxLabel => sfxText != null ? sfxText.text : "";
        public bool HasAllControls => masterSlider != null && musicSlider != null && sfxSlider != null && fullscreenToggle != null;

        private static void Hook(Slider slider, UnityEngine.Events.UnityAction<float> onChange)
        {
            if (slider == null)
                return;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.onValueChanged.AddListener(onChange);
        }

        private static void Show(Slider slider, Text label, string format, float volume)
        {
            if (slider != null)
                slider.SetValueWithoutNotify(volume);
            if (label != null)
                label.text = string.Format(format, volume * 100f);
        }
    }
}
