using System.Collections;
using System.Collections.Generic;
using Game.Core;
using Game.Meta;
using UnityEngine;

namespace Game.Audio
{
    /// <summary>
    /// The one place sounds are played. Listens to GameEvents only:
    ///   PlayerAttacked (shoot / swing), PlayerDashed, PlayerDamaged, PlayerDied, EnemyDamaged, EnemyKilled,
    ///   BossDefeated, UpgradePicked, FragmentCollected, RoomCleared, DialogueStarted, FloorStarted (switches to the
    ///   floor's music if it has one; Level 3's "music" is a server hum) and VitalsTimerChanged (a heartbeat that
    ///   speeds up as ASSIST's vitals timer runs down). UiClickSounds on the same object calls PlayUiClick for button presses.
    /// The clips and their volumes are data: the SoundBank asset (Kenney CC0 packs). A sound with no clips gets a
    /// generated placeholder (SynthClips). See docs/audio.md.
    /// The player's music and sound-effects volumes (GameSettings, the settings() panel) scale the mix below; the master
    /// volume scales everything through AudioListener.volume.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        [Tooltip("Which clips to play and how loud. Empty = every sound is a generated placeholder.")]
        [SerializeField] private SoundBank bank;

        [Header("Music (empty = generated loop; FloorData.Music overrides it)")]
        [SerializeField] private AudioClip music;
        [SerializeField] private bool playMusicOnStart = true;

        [Header("Mix")]
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.8f;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.3f;
        [Tooltip("Music volume while the death screen is up, as a fraction of the normal volume.")]
        [SerializeField, Range(0f, 1f)] private float musicOnDeath = 0.35f;
        [Tooltip("Random pitch +/- this much, so repeated sounds don't feel robotic.")]
        [SerializeField, Range(0f, 0.5f)] private float pitchVariation = 0.08f;
        [Tooltip("The same clip won't start again sooner than this (seconds), e.g. many enemies hit at once.")]
        [SerializeField, Min(0f)] private float sameClipCooldown = 0.03f;
        [SerializeField, Min(1)] private int voices = 10;
        [SerializeField] private bool generatePlaceholders = true;

        private AudioSource musicSource;
        private readonly List<AudioSource> sfxSources = new List<AudioSource>();
        private readonly Dictionary<AudioClip, float> lastPlayed = new Dictionary<AudioClip, float>();
        private readonly Dictionary<SoundBank.Sound, AudioClip> placeholders = new Dictionary<SoundBank.Sound, AudioClip>();
        private int nextVoice;
        private float musicTrackVolume = 1f;
        private bool dimmed;
        private float musicSetting = 1f, sfxSetting = 1f; // GameSettings, cached (they change only from the settings panel)

        // Heartbeat (final fight): two voices of its own (lub, dub: a source's pitch applies to everything it's playing),
        // so shots never cut a beat off. Counts game time, so it stops while paused.
        private AudioSource lubSource, dubSource;
        private bool heartbeatOn;
        private float vitalsLeft, vitalsTotal;
        private float untilLub, untilDub = -1f;

        /// <summary>The bank this manager plays from (null = placeholders only).</summary>
        public SoundBank Bank => bank;
        /// <summary>The clip the last Play call started (for the smoke test).</summary>
        public AudioClip LastPlayed { get; private set; }
        public AudioClip CurrentMusic => musicSource != null ? musicSource.clip : null;
        public float CurrentMusicVolume => musicSource != null ? musicSource.volume : 0f;
        public bool MusicPlaying => musicSource != null && musicSource.isPlaying;
        /// <summary>Raised with each clip that starts playing (the smoke test listens).</summary>
        public event System.Action<AudioClip> Played;
        /// <summary>True while ASSIST's vitals timer runs (the heartbeat is beating).</summary>
        public bool HeartbeatActive => heartbeatOn;
        /// <summary>Seconds between beats right now (from the last VitalsTimerChanged).</summary>
        public float HeartbeatInterval => bank.heartbeatTiming.IntervalAt(vitalsLeft, vitalsTotal);
        /// <summary>Beats (lubs) played since this manager started, for the smoke test.</summary>
        public int HeartbeatsPlayed { get; private set; }

        private void Awake()
        {
            if (bank == null)
                bank = ScriptableObject.CreateInstance<SoundBank>(); // all placeholders
            if (generatePlaceholders)
            {
                placeholders[bank.shoot] = SynthClips.Shoot();
                placeholders[bank.swing] = SynthClips.Swing();
                placeholders[bank.dash] = SynthClips.Dash();
                placeholders[bank.playerHurt] = SynthClips.PlayerHurt();
                placeholders[bank.playerDeath] = SynthClips.PlayerDeath();
                placeholders[bank.enemyHit] = SynthClips.EnemyHit();
                placeholders[bank.enemyDeath] = SynthClips.EnemyDeath();
                placeholders[bank.upgradePicked] = SynthClips.Upgrade();
                placeholders[bank.bossDefeated] = SynthClips.BossDefeated();
                placeholders[bank.heartbeat] = SynthClips.Heartbeat();
                music = music != null ? music : SynthClips.MusicLoop();
            }
            PreloadBank(); // Kenney clips load on first use otherwise, which can make the first shot late

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.volume = musicVolume;
            for (int i = 0; i < voices; i++)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                sfxSources.Add(source);
            }
            lubSource = gameObject.AddComponent<AudioSource>();
            lubSource.playOnAwake = false;
            dubSource = gameObject.AddComponent<AudioSource>();
            dubSource.playOnAwake = false;
        }

        private IEnumerator Start()
        {
            if (!playMusicOnStart)
                yield break;
            // The floor's own music arrives with FloorStarted (FloorGenerator.Start); wait a frame so the default
            // loop doesn't start first and get cut.
            yield return null;
            if (!musicSource.isPlaying)
                PlayMusic(music);
        }

        private void OnEnable()
        {
            GameSettings.Changed += HandleSettingsChanged;
            HandleSettingsChanged();
            GameEvents.PlayerAttacked += HandleAttacked;
            GameEvents.PlayerDashed += HandleDashed;
            GameEvents.PlayerDamaged += HandlePlayerDamaged;
            GameEvents.PlayerDied += HandlePlayerDied;
            GameEvents.EnemyDamaged += HandleEnemyDamaged;
            GameEvents.EnemyKilled += HandleEnemyKilled;
            GameEvents.UpgradePicked += HandleUpgradePicked;
            GameEvents.FragmentCollected += HandleFragmentCollected;
            GameEvents.RoomCleared += HandleRoomCleared;
            GameEvents.CreditsChanged += HandleCreditsChanged;
            GameEvents.BossDefeated += HandleBossDefeated;
            GameEvents.DialogueStarted += HandleDialogueStarted;
            GameEvents.FloorStarted += HandleFloorStarted;
            GameEvents.VitalsTimerChanged += HandleVitalsTimerChanged;
        }

        private void OnDisable()
        {
            GameSettings.Changed -= HandleSettingsChanged;
            GameEvents.PlayerAttacked -= HandleAttacked;
            GameEvents.PlayerDashed -= HandleDashed;
            GameEvents.PlayerDamaged -= HandlePlayerDamaged;
            GameEvents.PlayerDied -= HandlePlayerDied;
            GameEvents.EnemyDamaged -= HandleEnemyDamaged;
            GameEvents.EnemyKilled -= HandleEnemyKilled;
            GameEvents.UpgradePicked -= HandleUpgradePicked;
            GameEvents.FragmentCollected -= HandleFragmentCollected;
            GameEvents.RoomCleared -= HandleRoomCleared;
            GameEvents.CreditsChanged -= HandleCreditsChanged;
            GameEvents.BossDefeated -= HandleBossDefeated;
            GameEvents.DialogueStarted -= HandleDialogueStarted;
            GameEvents.FloorStarted -= HandleFloorStarted;
            GameEvents.VitalsTimerChanged -= HandleVitalsTimerChanged;
            heartbeatOn = false;
        }

        private void HandleAttacked(WeaponData weapon) =>
            Play(weapon != null && weapon.Kind == WeaponKind.Melee ? bank.swing : bank.shoot);
        private void HandleDashed(Vector2 direction) => Play(bank.dash);
        private void HandlePlayerDamaged(DamageInfo info, float current, float max) => Play(bank.playerHurt);
        private void HandleEnemyDamaged(GameObject enemy, DamageInfo info) => Play(bank.enemyHit);
        private void HandleEnemyKilled(GameObject enemy, EnemyData data) => Play(bank.enemyDeath);
        private void HandleUpgradePicked(UpgradeData upgrade) => Play(bank.upgradePicked, 0f);
        private void HandleFragmentCollected(UpgradeData upgrade) => Play(bank.fragmentCollected, 0f);
        private void HandleRoomCleared(GameObject room) => Play(bank.roomCleared, 0.5f);
        private void HandleCreditsChanged(int total, int delta)
        {
            if (delta > 0) // earned, not spent
                Play(bank.creditsEarned, 0.6f);
        }
        private void HandleBossDefeated(GameObject boss) => Play(bank.bossDefeated, 0f);
        private void HandleDialogueStarted(DialogueData dialogue) => Play(bank.dialogueOpened, 0f);

        private void HandleSettingsChanged()
        {
            musicSetting = GameSettings.MusicVolume;
            sfxSetting = GameSettings.SfxVolume;
            if (musicSource != null)
                ApplyMusicVolume();
        }

        /// <summary>A UI button was pressed (UiClickSounds).</summary>
        public void PlayUiClick() => Play(bank.uiClick, 0.5f);

        private void HandlePlayerDied()
        {
            Play(bank.playerDeath, 0f);
            dimmed = true;
            ApplyMusicVolume();
        }

        private void HandleFloorStarted(FloorData floor)
        {
            if (floor != null && floor.Music != null)
                PlayMusic(floor.Music);
        }

        // ---------- Heartbeat (ASSIST's vitals timer) ----------

        private void HandleVitalsTimerChanged(float secondsLeft, float totalSeconds, bool running)
        {
            vitalsLeft = secondsLeft;
            vitalsTotal = totalSeconds;
            if (running && !heartbeatOn)
            {
                untilLub = 0f; // first beat right away
                untilDub = -1f;
            }
            heartbeatOn = running;
        }

        private void Update()
        {
            if (!heartbeatOn && untilDub < 0f)
                return;
            float dt = GamePause.RealDeltaTime; // S19: real time like the vitals timer (slow motion doesn't slow it); none while paused
            if (untilDub >= 0f)
            {
                untilDub -= dt;
                if (untilDub < 0f)
                    Beat(false);
            }
            if (!heartbeatOn)
                return;
            untilLub -= dt;
            if (untilLub > 0f)
                return;
            float interval = HeartbeatInterval;
            untilLub += interval;
            if (untilLub < 0f)
                untilLub = interval; // a long frame: don't play a burst of catch-up beats
            Beat(true);
            untilDub = interval * bank.heartbeatTiming.dubDelay;
        }

        /// <summary>One half of a beat: the "lub" (louder, deeper) or the "dub".</summary>
        private void Beat(bool lub)
        {
            SoundBank.Sound sound = bank.heartbeat;
            AudioClip clip = sound.HasClips ? sound.Pick() : placeholders.TryGetValue(sound, out AudioClip p) ? p : null;
            if (clip == null)
                return;
            SoundBank.HeartbeatTiming timing = bank.heartbeatTiming;
            float volume = sound.volume * timing.VolumeAt(vitalsLeft, vitalsTotal) * (lub ? 1f : timing.dubVolume);
            AudioSource source = lub ? lubSource : dubSource;
            source.pitch = lub ? timing.lubPitch : timing.dubPitch;
            source.PlayOneShot(clip, sfxVolume * sfxSetting * volume);
            if (lub)
                HeartbeatsPlayed++;
            LastPlayed = clip;
            Played?.Invoke(clip);
        }

        // ---------- Playback ----------

        public void PlayMusic(AudioClip clip)
        {
            if (clip == null || (musicSource.clip == clip && musicSource.isPlaying))
                return;
            musicSource.clip = clip;
            musicTrackVolume = bank.MusicVolumeOf(clip);
            dimmed = false;
            ApplyMusicVolume();
            musicSource.Play();
        }

        /// <summary>Stops the music (e.g. the Core's hum when ASSIST's connection is lost). PlayMusic starts it again.</summary>
        public void StopMusic()
        {
            if (musicSource != null)
                musicSource.Stop();
        }

        private void ApplyMusicVolume() =>
            musicSource.volume = Mathf.Clamp01(musicVolume * musicSetting * musicTrackVolume * (dimmed ? musicOnDeath : 1f));

        /// <summary>Plays one of the sound's clips (or its placeholder) on the next voice, with a little pitch variation.</summary>
        public void Play(SoundBank.Sound sound, float pitchVariationScale = 1f)
        {
            if (sound == null)
                return;
            AudioClip clip = sound.HasClips ? sound.Pick() : placeholders.TryGetValue(sound, out AudioClip p) ? p : null;
            Play(clip, sound.volume, pitchVariationScale);
        }

        /// <summary>Plays a one-shot on the next voice, with a little pitch variation.</summary>
        public void Play(AudioClip clip, float volume = 1f, float pitchVariationScale = 1f)
        {
            if (clip == null || sfxSources.Count == 0)
                return;
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(clip, out float last) && now - last < sameClipCooldown)
                return;
            lastPlayed[clip] = now;
            LastPlayed = clip;
            Played?.Invoke(clip);

            AudioSource source = sfxSources[nextVoice];
            nextVoice = (nextVoice + 1) % sfxSources.Count;
            float variation = pitchVariation * pitchVariationScale;
            source.pitch = 1f + Random.Range(-variation, variation);
            source.PlayOneShot(clip, sfxVolume * sfxSetting * volume);
        }

        private void PreloadBank()
        {
            foreach (SoundBank.Sound sound in new[]
                     {
                         bank.shoot, bank.swing, bank.dash, bank.playerHurt, bank.playerDeath, bank.enemyHit,
                         bank.enemyDeath, bank.bossDefeated, bank.upgradePicked, bank.fragmentCollected,
                         bank.roomCleared, bank.creditsEarned, bank.uiClick, bank.dialogueOpened,
                     })
            {
                if (sound == null || !sound.HasClips)
                    continue;
                foreach (AudioClip clip in sound.clips)
                    if (clip != null && clip.loadState == AudioDataLoadState.Unloaded)
                        clip.LoadAudioData();
            }
        }
    }
}
