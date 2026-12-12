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
        [Tooltip("Credits earned (look pass 3): a chime as the coins fly in.")]
        public Sound creditsEarned = new Sound();

        /// <summary>
        /// How the heartbeat during ASSIST's vitals timer speeds up. Each beat is a "lub" and a quieter "dub" of the
        /// heartbeat sound. Urgency goes from 0 (timer full) to 1 (timer at zero); the curve shapes it.
        /// </summary>
        [Serializable]
        public class HeartbeatTiming
        {
            [Tooltip("Seconds between beats with the timer full (1 = 60 bpm).")]
            [Min(0.1f)] public float slowestInterval = 1f;
            [Tooltip("Seconds between beats with the timer at zero (0.42 = about 140 bpm).")]
            [Min(0.1f)] public float fastestInterval = 0.42f;
            [Tooltip("Urgency = (time used)^curve. Above 1 the speed-up is gentle at first and steep near the end.")]
            [Range(0.25f, 4f)] public float curve = 1.6f;
            [Tooltip("The dub comes this fraction of a beat after the lub.")]
            [Range(0.05f, 0.6f)] public float dubDelay = 0.3f;
            [Tooltip("The dub's volume as a fraction of the lub's.")]
            [Range(0f, 1f)] public float dubVolume = 0.6f;
            [Tooltip("Pitch of the lub and the dub: below 1 makes the thud deeper.")]
            [Range(0.3f, 2f)] public float lubPitch = 0.7f;
            [Range(0.3f, 2f)] public float dubPitch = 0.8f;
            [Tooltip("Volume (times the sound's own volume) with the timer full, and at zero.")]
            [Range(0f, 1f)] public float volumeAtStart = 0.55f;
            [Range(0f, 1f)] public float volumeAtEnd = 1f;

            /// <summary>0 with the timer full, 1 at zero, shaped by the curve.</summary>
            public float Urgency(float secondsLeft, float totalSeconds)
            {
                if (totalSeconds <= 0f)
                    return 1f;
                float used = Mathf.Clamp01(1f - secondsLeft / totalSeconds);
                return Mathf.Pow(used, curve);
            }

            public float IntervalAt(float secondsLeft, float totalSeconds) =>
                Mathf.Lerp(slowestInterval, fastestInterval, Urgency(secondsLeft, totalSeconds));

            public float VolumeAt(float secondsLeft, float totalSeconds) =>
                Mathf.Lerp(volumeAtStart, volumeAtEnd, Urgency(secondsLeft, totalSeconds));
        }

        [Header("Interface")]
        public Sound uiClick = new Sound();
        public Sound dialogueOpened = new Sound();

        [Header("Final fight: heartbeat while ASSIST's vitals timer runs")]
        public Sound heartbeat = new Sound();
        public HeartbeatTiming heartbeatTiming = new HeartbeatTiming();

        [Header("Music (the clips themselves are on each FloorData; Level 3's is the server hum, not music)")]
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
