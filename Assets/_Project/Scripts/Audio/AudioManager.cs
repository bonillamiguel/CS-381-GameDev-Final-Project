using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Audio
{
    /// <summary>
    /// The one place sounds are played. Listens to GameEvents only:
    ///   PlayerAttacked (shoot / swing), PlayerDashed, PlayerDamaged, PlayerDied, EnemyDamaged, EnemyKilled,
    ///   UpgradePicked, BossDefeated, FloorStarted (switches to the floor's music if it has one).
    /// Every slot is a serialized AudioClip. Empty slots get a generated placeholder (SynthClips), so real
    /// sounds can be swapped in by dragging a clip onto the slot, with no code changes. See docs/audio.md.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        [Header("Sound effects (empty = generated placeholder)")]
        [SerializeField] private AudioClip shoot;
        [SerializeField] private AudioClip swing;
        [SerializeField] private AudioClip dash;
        [SerializeField] private AudioClip playerHurt;
        [SerializeField] private AudioClip playerDeath;
        [SerializeField] private AudioClip enemyHit;
        [SerializeField] private AudioClip enemyDeath;
        [SerializeField] private AudioClip upgradePicked;
        [SerializeField] private AudioClip bossDefeated;

        [Header("Music (empty = generated loop; FloorData.Music overrides it)")]
        [SerializeField] private AudioClip music;
        [SerializeField] private bool playMusicOnStart = true;

        [Header("Mix")]
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.55f;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.3f;
        [Tooltip("Random pitch +/- this much, so repeated sounds don't feel robotic.")]
        [SerializeField, Range(0f, 0.5f)] private float pitchVariation = 0.08f;
        [Tooltip("The same clip won't start again sooner than this (seconds), e.g. many enemies hit at once.")]
        [SerializeField, Min(0f)] private float sameClipCooldown = 0.03f;
        [SerializeField, Min(1)] private int voices = 10;
        [SerializeField] private bool generatePlaceholders = true;

        private AudioSource musicSource;
        private readonly List<AudioSource> sfxSources = new List<AudioSource>();
        private readonly Dictionary<AudioClip, float> lastPlayed = new Dictionary<AudioClip, float>();
        private int nextVoice;

        private void Awake()
        {
            if (generatePlaceholders)
            {
                shoot = shoot != null ? shoot : SynthClips.Shoot();
                swing = swing != null ? swing : SynthClips.Swing();
                dash = dash != null ? dash : SynthClips.Dash();
                playerHurt = playerHurt != null ? playerHurt : SynthClips.PlayerHurt();
                playerDeath = playerDeath != null ? playerDeath : SynthClips.PlayerDeath();
                enemyHit = enemyHit != null ? enemyHit : SynthClips.EnemyHit();
                enemyDeath = enemyDeath != null ? enemyDeath : SynthClips.EnemyDeath();
                upgradePicked = upgradePicked != null ? upgradePicked : SynthClips.Upgrade();
                bossDefeated = bossDefeated != null ? bossDefeated : SynthClips.BossDefeated();
                music = music != null ? music : SynthClips.MusicLoop();
            }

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
        }

        private void Start()
        {
            if (playMusicOnStart)
                PlayMusic(music);
        }

        private void OnEnable()
        {
            GameEvents.PlayerAttacked += HandleAttacked;
            GameEvents.PlayerDashed += HandleDashed;
            GameEvents.PlayerDamaged += HandlePlayerDamaged;
            GameEvents.PlayerDied += HandlePlayerDied;
            GameEvents.EnemyDamaged += HandleEnemyDamaged;
            GameEvents.EnemyKilled += HandleEnemyKilled;
            GameEvents.UpgradePicked += HandleUpgradePicked;
            GameEvents.BossDefeated += HandleBossDefeated;
            GameEvents.FloorStarted += HandleFloorStarted;
        }

        private void OnDisable()
        {
            GameEvents.PlayerAttacked -= HandleAttacked;
            GameEvents.PlayerDashed -= HandleDashed;
            GameEvents.PlayerDamaged -= HandlePlayerDamaged;
            GameEvents.PlayerDied -= HandlePlayerDied;
            GameEvents.EnemyDamaged -= HandleEnemyDamaged;
            GameEvents.EnemyKilled -= HandleEnemyKilled;
            GameEvents.UpgradePicked -= HandleUpgradePicked;
            GameEvents.BossDefeated -= HandleBossDefeated;
            GameEvents.FloorStarted -= HandleFloorStarted;
        }

        private void HandleAttacked(WeaponData weapon) =>
            Play(weapon != null && weapon.Kind == WeaponKind.Melee ? swing : shoot);
        private void HandleDashed(Vector2 direction) => Play(dash);
        private void HandlePlayerDamaged(DamageInfo info, float current, float max) => Play(playerHurt);
        private void HandleEnemyDamaged(GameObject enemy, DamageInfo info) => Play(enemyHit);
        private void HandleEnemyKilled(GameObject enemy, EnemyData data) => Play(enemyDeath);
        private void HandleUpgradePicked(UpgradeData upgrade) => Play(upgradePicked, 0f);
        private void HandleBossDefeated(GameObject boss) => Play(bossDefeated, 0f);

        private void HandlePlayerDied()
        {
            Play(playerDeath, 0f);
            musicSource.volume = musicVolume * 0.35f;
        }

        private void HandleFloorStarted(FloorData floor)
        {
            if (floor != null && floor.Music != null)
                PlayMusic(floor.Music);
        }

        // ---------- Playback ----------

        public void PlayMusic(AudioClip clip)
        {
            if (clip == null || (musicSource.clip == clip && musicSource.isPlaying))
                return;
            musicSource.clip = clip;
            musicSource.volume = musicVolume;
            musicSource.Play();
        }

        /// <summary>Plays a one-shot on the next free voice, with a little pitch variation.</summary>
        public void Play(AudioClip clip, float pitchVariationScale = 1f)
        {
            if (clip == null || sfxSources.Count == 0)
                return;
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(clip, out float last) && now - last < sameClipCooldown)
                return;
            lastPlayed[clip] = now;

            AudioSource source = sfxSources[nextVoice];
            nextVoice = (nextVoice + 1) % sfxSources.Count;
            float variation = pitchVariation * pitchVariationScale;
            source.pitch = 1f + Random.Range(-variation, variation);
            source.PlayOneShot(clip, sfxVolume);
        }
    }
}
