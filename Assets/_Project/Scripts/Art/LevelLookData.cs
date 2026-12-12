using System.Collections.Generic;
using UnityEngine;

namespace Game.Art
{
    /// <summary>
    /// One level's (or story scene's) look (S8): its 2D lights and its post-processing (bloom, vignette, colour grading).
    /// Applied by LevelLighting. Readability first: the player and the red telegraphs are drawn unlit, so no light ever
    /// darkens them, and the player carries its own light (the brightest thing on screen).
    /// Data/Look/LevelLook_*.asset, made by LevelLookBuilder (create-only: tune them in the Inspector).
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Level Look", fileName = "LevelLook_")]
    public class LevelLookData : ScriptableObject
    {
        [Header("Global light")]
        public Color globalColor = Color.white;
        [Range(0f, 2f)] public float globalIntensity = 0.85f;

        [Header("Player light (follows him)")]
        public bool playerLight = true;
        public Color playerLightColor = Color.white;
        [Range(0f, 3f)] public float playerLightIntensity = 1f;
        [Min(0.1f)] public float playerLightRadius = 6f;
        [Tooltip("Draw the player's sprites unlit (full brightness).")]
        public bool playerUnlit = true;
        [Tooltip("Draw enemy telegraphs unlit (they keep their red whatever the light).")]
        public bool telegraphsUnlit = true;

        [Header("Room accent lights")]
        [Tooltip("Coloured point lights in each room's corners, cycling through these colours. Empty = none.")]
        public List<Color> accentColors = new List<Color>();
        [Range(0f, 3f)] public float accentIntensity = 0.8f;
        [Min(0.1f)] public float accentRadius = 5f;
        [Tooltip("How far in from a room's corner (fraction of its half size).")]
        [Range(0f, 1f)] public float accentInset = 0.7f;
        [Tooltip("Lights per room (1-4: corners in turn).")]
        [Range(0, 4)] public int accentsPerRoom = 2;
        [Tooltip("Accent lights flicker (neon): 0 = steady.")]
        [Range(0f, 1f)] public float accentFlicker = 0f;

        [Header("Enemy shots (S12)")]
        [Tooltip("Enemy bullets in this level get this outline, all the way round (alpha 0 = keep the prefab's thin one). " +
                 "The Core's white floor needs a strong dark one.")]
        public Color enemyShotOutline = new Color(0f, 0f, 0f, 0f);
        [Tooltip("Its width in world pixels.")]
        [Min(0.5f)] public float enemyShotOutlinePixels = 2f;

        [Header("Post-processing")]
        [Range(0f, 5f)] public float bloomIntensity = 0.8f;
        [Range(0f, 2f)] public float bloomThreshold = 0.9f;
        [Range(0f, 1f)] public float bloomScatter = 0.6f;
        public Color bloomTint = Color.white;
        [Range(0f, 1f)] public float vignetteIntensity = 0.3f;
        public Color vignetteColor = Color.black;
        [Range(-2f, 2f)] public float postExposure;
        [Range(-100f, 100f)] public float contrast = 10f;
        [Range(-100f, 100f)] public float saturation;
        public Color colorFilter = Color.white;

        [Tooltip("Which LevelLookBuilder pass made this asset (an older one is rebuilt once).")]
        public int builderVersion;
    }
}
