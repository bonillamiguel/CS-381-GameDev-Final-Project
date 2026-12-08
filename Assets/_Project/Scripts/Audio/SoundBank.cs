using System;
using UnityEngine;

namespace Game.Audio
{
    /// <summary>
    /// Which clips the AudioManager plays, and how loud (data, not code). One per project:
    /// Data/Audio/SoundBank.asset, made by Tools > Audio > Create Sound Bank (also run by Build Playable Scenes).
    /// A sound with no clips falls back to the AudioManager's generated placeholder (SynthClips), at this volume.
    /// Volumes were set by measuring each clip's loudness against the placeholder mix (docs/audio.md).
    /// </summary>
    [CreateAssetMenu(menuName = "Unprompted/Audio/Sound Bank", fileName = "SoundBank")]
    public class SoundBank : ScriptableObject
    {
        [Serializable]
        public class Sound
        {
            [Tooltip("Variants: one is picked at random each time (never the same one twice in a row).")]
            public AudioClip[] clips = new AudioClip[0];
            [Tooltip("Multiplies the AudioManager's SFX volume.")]
            [Range(0f, 1f)] public float volume = 1f;

            [NonSerialized] private int last = -1;

            public bool HasClips => clips != null && clips.Length > 0;

            public AudioClip Pick()
            {
                if (!HasClips)
                    return null;
                if (clips.Length == 1)
                    return clips[0];
                int i;
                if (last < 0 || last >= clips.Length)
                    i = UnityEngine.Random.Range(0, clips.Length);
                else
                {
                    i = UnityEngine.Random.Range(0, clips.Length - 1);
                    if (i >= last)
                        i++; // skip the one played last time
                }
                last = i;
                return clips[i];
            }
        }

        /// <summary>A music clip's own volume, so a loud master and a quiet one sit at the same level.</summary>
        [Serializable]
        public class MusicTrack
        {
            public AudioClip clip;
            [Tooltip("Multiplies the AudioManager's music volume.")]
            [Range(0f, 4f)] public float volume = 1f;
        }

        [Header("Combat")]
        public Sound shoot = new Sound();
        public Sound swing = new Sound();
        public Sound dash = new Sound();
        public Sound playerHurt = new Sound();
        public Sound playerDeath = new Sound();
        public Sound enemyHit = new Sound();
        public Sound enemyDeath = new Sound();
        public Sound bossDefeated = new Sound();

        [Header("Progress")]
        public Sound upgradePicked = new Sound();
        public Sound fragmentCollected = new Sound();
        public Sound roomCleared = new Sound();

        [Header("Interface")]
        public Sound uiClick = new Sound();
        public Sound dialogueOpened = new Sound();

        [Header("Music (the clips themselves are on each FloorData)")]
        public MusicTrack[] musicVolumes = new MusicTrack[0];

        /// <summary>The volume multiplier for a music clip (1 if it isn't listed).</summary>
        public float MusicVolumeOf(AudioClip clip)
        {
            if (clip != null && musicVolumes != null)
                foreach (MusicTrack track in musicVolumes)
                    if (track != null && track.clip == clip)
                        return track.volume;
            return 1f;
        }
    }
}
