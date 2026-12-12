using System.Collections.Generic;
using Game.Dungeon.EditorTools;
using Game.Tools.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Game.Audio.EditorTools
{
    /// <summary>
    /// Tools > Audio > Create Sound Bank. Creates Data/Audio/SoundBank.asset from the Kenney CC0 sound packs in
    /// Assets/ThirdParty and gives Levels 1 and 2 their music
    /// (the CC0 tracks in Assets/ThirdParty/Cyberjunk and EldenNecklace). Level 3 gets no music on purpose: its
    /// "track" is a low server hum, and ASSIST's vitals timer adds a heartbeat (docs/story.md, "Sound in the Core").
    /// Runs at the start of Build Playable Scenes. Create-only like the other builders: an existing bank is kept as
    /// it is (tuned volumes survive), except that sounds added later (the heartbeat, the hum's volume) are filled in
    /// while they're still empty; a floor's music is only set when it's empty.
    /// Tools > Audio > Apply Final Combat Mix updates the melee, dash, enemy hit and enemy death sounds in an
    /// existing bank. The mix and its calibration are in docs/audio.md.
    /// </summary>
    public static class SoundBankBuilder
    {
        public const string BankPath = "Assets/_Project/Data/Audio/SoundBank.asset";
        private const string Impact = "Assets/ThirdParty/kenney_impact-sounds/Audio/";
        private const string Interface = "Assets/ThirdParty/kenney_interface-sounds/Audio/";
        private const string SciFi = "Assets/ThirdParty/kenney_sci-fi-sounds/Audio/";
        private const string RpgAudio = "Assets/ThirdParty/kenney_rpg_audio/Audio/";
        private const string Level1Music = "Assets/ThirdParty/Cyberjunk/Music/ruskerdax_-_cybershaman.flac";
        private const string Level2Music = "Assets/ThirdParty/EldenNecklace/Music/whispers_in_the_fog.ogg";
        private const float TitleMusicVolume = 0.25f;
        private const float SwingVolume = 0.7f;
        private const float DashVolume = 0.7f;
        private const float EnemyHitVolume = 0.945f;
        private const float EnemyDeathVolume = 0.8925f;
        /// <summary>Level 3's ambient hum: a 5-second low engine loop, the closest thing in the packs to a server room.</summary>
        private const string Level3Hum = SciFi + "spaceEngineLow_002.ogg";
        private const string HeartbeatPrefix = Impact + "impactSoft_heavy_00"; // a soft, heavy thud, pitched down
        // Not measured like the others (no clip analysis this time): chosen to sit low. Check by ear (docs/audio.md).
        private const float HeartbeatVolume = 0.7f;
        private const float HumVolume = 0.45f;

        [MenuItem("Tools/Audio/Create Sound Bank")]
        private static void BuildMenu()
        {
            SoundBank bank = Build();
            Selection.activeObject = bank;
            Debug.Log($"[SoundBankBuilder] {BankPath} ready; Level 1-2 music and the Level 3 hum set where empty.", bank);
        }

        [MenuItem("Tools/Audio/Apply Final Combat Mix")]
        private static void ApplyFinalCombatMix()
        {
            SoundBank bank = AssetDatabase.LoadAssetAtPath<SoundBank>(BankPath);
            if (bank == null)
                bank = Build();

            var so = new SerializedObject(bank);
            SetFinalCombatSounds(so);
            so.ApplyModifiedProperties();
            AssetDatabase.SaveAssetIfDirty(bank);
            Selection.activeObject = bank;
            Debug.Log("[SoundBankBuilder] Applied the swing, dash, enemy hit and enemy death sounds.", bank);
        }

        public static SoundBank Build()
        {
            var bank = EditorAssetUtil.LoadOrCreate<SoundBank>(BankPath);
            if (EditorAssetUtil.MayWrite(bank)) // just created, or Reset Assets to Defaults
                Fill(bank);
            else
                AddMissing(bank);
            AudioClip level1 = Clip(Level1Music), level2 = Clip(Level2Music), level3 = Clip(Level3Hum);
            FloorAssetBuilder.SetIfEmpty(FloorAssetBuilder.L1, "music", level1);
            FloorAssetBuilder.SetIfEmpty(FloorAssetBuilder.L2, "music", level2);
            FloorAssetBuilder.SetIfEmpty(FloorAssetBuilder.L3, "music", level3);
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

        private const float CreditsVolume = 0.45f;
        private static AudioClip[] CreditsClips() => new[] { Clip(Interface + "glass_002.ogg"), Clip(Interface + "glass_003.ogg") };

        public static void AddToTitle()
        {
            AudioManager manager = AddToScene(playMusic: true);
            EditorAssetUtil.Set(manager, ("music", Clip(Level1Music)), ("musicVolume", TitleMusicVolume));
        }

        private static void Fill(SoundBank bank)
        {
            var so = new SerializedObject(bank);
            // Placeholder loudness x 0.55 (the old SFX volume) / measured loudness x 0.8 (the new one), rounded.
            SetSound(so, "shoot", 1f, Variants(SciFi + "laserSmall_00", 4));            // 4: the 5th is 3x louder
            SetFinalCombatSounds(so);
            SetSound(so, "playerHurt", 0.8f, Variants(Impact + "impactPunch_heavy_00", 5));
            SetSound(so, "playerDeath", 0.8f, Clip(SciFi + "lowFrequency_explosion_000.ogg"));
            SetSound(so, "bossDefeated", 0.7f, Clip(SciFi + "lowFrequency_explosion_001.ogg"));
            SetSound(so, "upgradePicked", 0.5f, Clip(Interface + "confirmation_001.ogg"));
            SetSound(so, "fragmentCollected", 0.55f, Clip(Interface + "maximize_006.ogg"));
            SetSound(so, "roomCleared", 0.5f, Clip(SciFi + "doorOpen_001.ogg"), Clip(SciFi + "doorOpen_002.ogg"));
            SetSound(so, "creditsEarned", CreditsVolume, CreditsClips());
            SetSound(so, "uiClick", 0.6f, Clip(Interface + "select_001.ogg"), Clip(Interface + "select_002.ogg"));
            SetSound(so, "dialogueOpened", 0.4f, Clip(Interface + "open_001.ogg"));
            SetSound(so, "heartbeat", HeartbeatVolume, Variants(HeartbeatPrefix, 5));

            // Music: all three play at about the generated loop's level (RMS 0.136 x music volume 0.3).
            SerializedProperty tracks = EditorAssetUtil.Prop(so, "musicVolumes");
            var music = new List<(AudioClip clip, float volume)>
            {
                (Clip(Level1Music), 0.4f), // RMS 0.381: a loud master
                (Clip(Level2Music), 1.6f), // RMS 0.093: a quiet ambient track
                (Clip(Level3Hum), HumVolume), // not music: a hum under everything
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

        private static void SetFinalCombatSounds(SerializedObject so)
        {
            SetSound(so, "swing", SwingVolume, Clip(RpgAudio + "knifeSlice.ogg"), Clip(RpgAudio + "knifeSlice2.ogg"));
            SetSound(so, "dash", DashVolume, Clip(SciFi + "doorOpen_000.ogg"));
            // Match the approved one-shot levels: 0.42 * 1.8 (hit) and 0.42 * 1.7 (death), with a 0.8 SFX base.
            SetSound(so, "enemyHit", EnemyHitVolume, Clip(SciFi + "impactMetal_004.ogg"));
            SetSound(so, "enemyDeath", EnemyDeathVolume, Clip(SciFi + "explosionCrunch_000.ogg"));
        }

        /// <summary>
        /// For a bank made before a sound existed: fills the heartbeat and adds the hum's music volume, only while
        /// they're empty or missing. Everything already in the bank is left as it is.
        /// </summary>
        private static void AddMissing(SoundBank bank)
        {
            var so = new SerializedObject(bank);
            bool changed = false;
            if (!bank.creditsEarned.HasClips) // look pass 3
            {
                SetSound(so, "creditsEarned", CreditsVolume, CreditsClips());
                changed = true;
            }
            if (!bank.heartbeat.HasClips)
            {
                SetSound(so, "heartbeat", HeartbeatVolume, Variants(HeartbeatPrefix, 5));
                changed = true;
            }
            AudioClip hum = Clip(Level3Hum);
            bool listed = false;
            foreach (SoundBank.MusicTrack track in bank.musicVolumes)
                listed |= track != null && track.clip == hum;
            if (!listed)
            {
                SerializedProperty tracks = EditorAssetUtil.Prop(so, "musicVolumes");
                int i = tracks.arraySize++;
                SerializedProperty track = tracks.GetArrayElementAtIndex(i);
                track.FindPropertyRelative("clip").objectReferenceValue = hum;
                track.FindPropertyRelative("volume").floatValue = HumVolume;
                changed = true;
            }
            if (!changed)
                return;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(bank);
            Debug.Log("[SoundBankBuilder] Added the heartbeat and the Level 3 hum to the existing SoundBank.", bank);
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
