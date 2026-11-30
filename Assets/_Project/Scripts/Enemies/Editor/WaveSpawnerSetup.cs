using System.Collections.Generic;
using Game.Tools.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Enemies.EditorTools
{
    /// <summary>
    /// Tools > Playtest > Add Wave Spawner To Open Scene. Adds (or reconfigures) a "WaveSpawner" object
    /// with the Level 1 enemies as its pool, so any room scene (e.g. the test room) can be played with
    /// enemies. The playable-scene builder uses Configure() for the real level scene.
    /// </summary>
    public static class WaveSpawnerSetup
    {
        [MenuItem("Tools/Playtest/Add Wave Spawner To Open Scene")]
        private static void AddToScene()
        {
            List<GameObject> pool = EnemyAssetBuilder.BuildAll();
            var spawner = Object.FindAnyObjectByType<WaveSpawner>();
            if (spawner == null)
                spawner = new GameObject("WaveSpawner").AddComponent<WaveSpawner>();
            Configure(spawner, null, pool);
            EditorSceneManager.MarkSceneDirty(spawner.gameObject.scene);
            Selection.activeGameObject = spawner.gameObject;
            Debug.Log($"[WaveSpawnerSetup] WaveSpawner ready with {pool.Count} enemy types. Save the scene (Ctrl+S).", spawner);
        }

        [MenuItem("Tools/Playtest/Add Wave Spawner To Open Scene", true)]
        private static bool CanAdd() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>Sets the look and, if given, the enemy pool override. Pass a null pool to use the floor's pool.</summary>
        public static void Configure(WaveSpawner spawner, Game.Core.FloorData floor, List<GameObject> poolOverride)
        {
            EditorAssetUtil.Set(spawner,
                ("floor", floor),
                ("enemyPoolOverride", poolOverride ?? new List<GameObject>()),
                ("warningSprite", PlaceholderSprites.Get(PlaceholderShape.Circle)),
                ("warningSortingOrder", SortingOrders.Telegraphs));
        }
    }
}
