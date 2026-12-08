using System.Collections.Generic;
using Game.Dungeon.EditorTools;
using Game.Tools.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Game.Audio.EditorTools
{
    /// <summary>
    /// Tools > Audio > Create Sound Bank. Creates Data/Audio/SoundBank.asset from the three Kenney CC0 sound packs in
    /// Assets/ThirdParty (Impact Sounds, Interface Sounds, Sci-Fi Sounds) and gives Levels 1 and 2 their music
    /// (the CC0 tracks in Assets/ThirdParty/Cyberjunk and EldenNecklace; Level 3 keeps the generated loop).
    /// Runs at the start of Build Playable Scenes. Create-only like the other builders: an existing bank is kept as
    /// it is (tuned volumes survive), and a floor's music is only set when it's empty.
    /// Each volume comes from measuring the clip (RMS over its loudest 100 ms) against the placeholder it replaces;
    /// the numbers are in docs/audio.md.
    /// </summary>
    public static class SoundBankBuilder
    {
        public const string BankPath = "Assets/_Project/Data/Audio/SoundBank.asset";
        private const string Impact = "Assets/ThirdParty/kenney_impact-sounds/Audio/";
        private const string Interface = "Assets/ThirdParty/kenney_interface-sounds/Audio/";
        private const string SciFi = "Assets/ThirdParty/kenney_sci-fi-sounds/Audio/";
        private const string Level1Music = "Assets/ThirdParty/Cyberjunk/Music/ruskerdax_-_cybershaman.flac";
        private const string Level2Music = "Assets/ThirdParty/EldenNecklace/Music/whispers_in_the_fog.ogg";

        [MenuItem("Tools/Audio/Create Sound Bank")]
        private static void BuildMenu()
        {
            SoundBank bank = Build();
            Selection.activeObject = bank;
            Debug.Log($"[SoundBankBuilder] {BankPath} ready; Level 1 and 2 music set where empty.", bank);
        }

        public static SoundBank Build()
        {
            var bank = EditorAssetUtil.LoadOrCreate<SoundBank>(BankPath);
            if (EditorAssetUtil.MayWrite(bank)) // just created, or Reset Assets to Defaults
                Fill(bank);
            AudioClip level1 = Clip(Level1Music), level2 = Clip(Level2Music);
            FloorAssetBuilder.SetIfEmpty(FloorAssetBuilder.L1, "music", level1);
            FloorAssetBuilder.SetIfEmpty(FloorAssetBuilder.L2, "music", level2);
            AssetDatabase.SaveAssets();
            return bank;
        }

        /// <summary>
        /// Adds the scene's AudioManager (playing from the bank) with UiClickSounds. Call after NewScene: the bank is
        /// loaded by path here, since opening a scene unloads assets nothing references yet.
        /// </summary>
        public static AudioManager AddToScene(bool playMusic)
        {
            var go = new GameObject("AudioManager");
            var manager = go.AddComponent<AudioManager>();
            EditorAssetUtil.Set(manager,
                ("bank", AssetDatabase.LoadAssetAtPath<SoundBank>(BankPath)),
                ("playMusicOnStart", playMusic));
            go.AddComponent<UiClickSounds>();
            return manager;
        }

        private static void Fill(SoundBank bank)
        {
            var so = new SerializedObject(bank);
            // Placeholder loudness x 0.55 (the old SFX volume) / measured loudness x 0.8 (the new one), rounded.
            SetSound(so, "shoot", 1f, Variants(SciFi + "laserSmall_00", 4));            // 4: the 5th is 3x louder
            SetSound(so, "swing", 0.7f);                                                // no whoosh in the packs: placeholder
            SetSound(so, "dash", 0.7f);                                                 // same
            SetSound(so, "playerHurt", 0.8f, Variants(Impact + "impactPunch_heavy_00", 5));
            SetSound(so, "playerDeath", 0.8f, Clip(SciFi + "lowFrequency_explosion_000.ogg"));
            SetSound(so, "enemyHit", 0.6f, Variants(Impact + "impactGeneric_light_00", 5));
            SetSound(so, "enemyDeath", 0.35f, Clip(SciFi + "explosionCrunch_000.ogg")); // the others run 1.3-2 s
            SetSound(so, "bossDefeated", 0.7f, Clip(SciFi + "lowFrequency_explosion_001.ogg"));
            SetSound(so, "upgradePicked", 0.5f, Clip(Interface + "confirmation_001.ogg"));
            SetSound(so, "fragmentCollected", 0.55f, Clip(Interface + "maximize_006.ogg"));
            SetSound(so, "roomCleared", 0.5f, Clip(SciFi + "doorOpen_001.ogg"), Clip(SciFi + "doorOpen_002.ogg"));
            SetSound(so, "uiClick", 0.6f, Clip(Interface + "select_001.ogg"), Clip(Interface + "select_002.ogg"));
            SetSound(so, "dialogueOpened", 0.4f, Clip(Interface + "open_001.ogg"));

            // Music: all three play at about the generated loop's level (RMS 0.136 x music volume 0.3).
            SerializedProperty tracks = EditorAssetUtil.Prop(so, "musicVolumes");
            var music = new List<(AudioClip clip, float volume)>
            {
                (Clip(Level1Music), 0.4f), // RMS 0.381: a loud master
                (Clip(Level2Music), 1.6f), // RMS 0.093: a quiet ambient track
            };
            tracks.arraySize = music.Count;
            for (int i = 0; i < music.Count; i++)
            {
                SerializedProperty track = tracks.GetArrayElementAtIndex(i);
                track.FindPropertyRelative("clip").objectReferenceValue = music[i].clip;
                track.FindPropertyRelative("volume").floatValue = music[i].volume;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(bank);
        }

        private static void SetSound(SerializedObject so, string field, float volume, params AudioClip[] clips)
        {
            SerializedProperty sound = EditorAssetUtil.Prop(so, field);
            sound.FindPropertyRelative("volume").floatValue = volume;
            SerializedProperty list = sound.FindPropertyRelative("clips");
            list.arraySize = clips.Length;
            for (int i = 0; i < clips.Length; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
        }

        private static AudioClip[] Variants(string prefix, int count)
        {
            var clips = new AudioClip[count];
            for (int i = 0; i < count; i++)
                clips[i] = Clip($"{prefix}{i}.ogg");
            return clips;
        }

        private static AudioClip Clip(string path)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null)
                throw new System.InvalidOperationException($"{path} is missing: the Kenney sound packs and the music should be in Assets/ThirdParty.");
            return clip;
        }
    }
}
