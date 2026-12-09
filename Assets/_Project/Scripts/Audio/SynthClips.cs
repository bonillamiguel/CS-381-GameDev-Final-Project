using UnityEngine;

namespace Game.Audio
{
    /// <summary>
    /// Placeholder sounds generated in code (no audio files): short square/noise blips for SFX and a
    /// small looping chiptune for music. The AudioManager uses these only for slots that have no real
    /// AudioClip assigned, so real sounds can be dropped in without touching code.
    /// </summary>
    public static class SynthClips
    {
        private const int Rate = 22050;

        public static AudioClip Shoot() => Make("sfx_shoot", 0.08f, (t, d) => Square(Sweep(t, d, 950f, 480f), t) * Decay(t, d, 3f) * 0.5f);
        public static AudioClip Swing() => Make("sfx_swing", 0.12f, (t, d) => Noise() * Bell(t, d) * 0.45f);
        public static AudioClip EnemyHit() => Make("sfx_enemy_hit", 0.07f, (t, d) => (Noise() * 0.5f + Square(180f, t) * 0.5f) * Decay(t, d, 4f) * 0.55f);
        public static AudioClip PlayerHurt() => Make("sfx_player_hurt", 0.2f, (t, d) => Square(Sweep(t, d, 260f, 110f), t) * Decay(t, d, 2f) * 0.55f);
        public static AudioClip Dash() => Make("sfx_dash", 0.15f, (t, d) => Noise() * Bell(t, d) * 0.35f + Triangle(Sweep(t, d, 300f, 900f), t) * Decay(t, d, 3f) * 0.2f);
        public static AudioClip PlayerDeath() => Make("sfx_player_death", 0.9f, (t, d) => Square(Sweep(t, d, 420f, 55f), t) * Decay(t, d, 1.5f) * 0.5f);
        public static AudioClip EnemyDeath() => Make("sfx_enemy_death", 0.16f, (t, d) => (Noise() * 0.6f + Square(Sweep(t, d, 300f, 80f), t) * 0.4f) * Decay(t, d, 3f) * 0.5f);
        public static AudioClip Upgrade() => Make("sfx_upgrade", 0.36f, (t, d) => Square(Arp(t, 0.09f, 523f, 659f, 784f, 1047f), t) * Decay(t, d, 1.2f) * 0.35f);
        public static AudioClip BossDefeated() => Make("sfx_boss_defeated", 1.4f, (t, d) =>
            (Square(Arp(t, 0.15f, 392f, 523f, 659f, 784f), t) * 0.5f + Triangle(196f, t) * 0.5f) * Decay(t, d, 1f) * 0.45f);

        /// <summary>
        /// One heartbeat thud (used for both the lub and the dub): a low sine falling from 70 to 42 Hz with a fast
        /// decay, and a soft click on top so it still reads on laptop speakers that can't play the low end.
        /// </summary>
        public static AudioClip Heartbeat() => Make("sfx_heartbeat", 0.22f, (t, d) =>
            (Sine(Sweep(t, d, 70f, 42f), t) * 0.85f + Sine(140f, t) * Mathf.Exp(-t * 60f) * 0.25f) *
            Mathf.Clamp01(t / 0.006f) * Decay(t, d, 4f) * 0.7f);

        /// <summary>An 8-second loop (4 bars at 120 bpm, A minor): square bass + triangle arpeggio.</summary>
        public static AudioClip MusicLoop()
        {
            const float beat = 0.5f;
            float[] bass = { 110f, 87.31f, 98f, 82.41f };                  // A2 F2 G2 E2, one per bar
            float[][] chords =
            {
                new[] { 220f, 261.63f, 329.63f, 440f },                    // Am
                new[] { 174.61f, 220f, 261.63f, 349.23f },                 // F
                new[] { 196f, 246.94f, 293.66f, 392f },                    // G
                new[] { 164.81f, 207.65f, 246.94f, 329.63f },              // E
            };
            float length = beat * 16f;
            return Make("music_level1_loop", length, (t, d) =>
            {
                int bar = Mathf.Min(3, (int)(t / (beat * 4f)));
                float inBeat = t % beat;
                float bassNote = Square(bass[bar], t) * Mathf.Exp(-inBeat * 3f) * 0.22f;
                float sixteenth = beat / 4f;
                int step = (int)(t / sixteenth) % 4;
                float inStep = t % sixteenth;
                float arp = Triangle(chords[bar][step] * 2f, t) * Mathf.Exp(-inStep * 14f) * 0.18f;
                float hat = (int)(t / (beat / 2f)) % 2 == 1 ? Noise() * Mathf.Exp(-(t % (beat / 2f)) * 60f) * 0.08f : 0f;
                return bassNote + arp + hat;
            }, fade: false);
        }

        // ---------- Building blocks ----------

        private delegate float Wave(float t, float duration);

        private static AudioClip Make(string name, float duration, Wave wave, bool fade = true)
        {
            int samples = Mathf.CeilToInt(duration * Rate);
            var data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / Rate;
                float v = wave(t, duration);
                if (fade) // avoid clicks at the ends
                    v *= Mathf.Clamp01(t / 0.003f) * Mathf.Clamp01((duration - t) / 0.01f);
                data[i] = Mathf.Clamp(v, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float Sine(float freq, float t) => Mathf.Sin(2f * Mathf.PI * freq * t);
        private static float Square(float freq, float t) => Mathf.Repeat(t * freq, 1f) < 0.5f ? 1f : -1f;
        private static float Triangle(float freq, float t) => 1f - 4f * Mathf.Abs(Mathf.Repeat(t * freq, 1f) - 0.5f);
        private static float Noise() => Random.value * 2f - 1f;
        private static float Decay(float t, float d, float speed) => Mathf.Exp(-t / d * speed);
        private static float Bell(float t, float d) => Mathf.Sin(Mathf.Clamp01(t / d) * Mathf.PI);
        private static float Sweep(float t, float d, float from, float to) => Mathf.Lerp(from, to, Mathf.Clamp01(t / d));

        private static float Arp(float t, float noteLength, params float[] notes) =>
            notes[Mathf.Min(notes.Length - 1, (int)(t / noteLength))];
    }
}
