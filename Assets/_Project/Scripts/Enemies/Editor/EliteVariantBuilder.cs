using System.Collections.Generic;
using Game.Core;
using Game.Tools.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Game.Enemies.EditorTools
{
    /// <summary>
    /// Elite enemies (#36): for each enemy in a level's pool, a Prefab Variant Elite_&lt;name&gt; with its own EnemyData
    /// (a copy with Health x HealthMultiplier, contact and attack damage x DamageMultiplier, Elite Trait set) and a gold
    /// ring marker around it. They go in FloorData.EliteEnemyPool, in the same order as the Enemy Pool; the WaveSpawner
    /// swaps them in from suspicion tier 2. Create-only: tune the elite assets in the Inspector.
    /// </summary>
    public static class EliteVariantBuilder
    {
        public const string PrefabFolder = "Assets/_Project/Prefabs/Enemies/Elite";
        public const string DataFolder = "Assets/_Project/Data/Enemies/Elite";
        private const float HealthMultiplier = 1.6f;
        private const float DamageMultiplier = 1.35f;
        private static readonly Color MarkerColor = new Color(1f, 0.82f, 0.2f, 0.95f);

        public static List<GameObject> Build(IEnumerable<GameObject> pool)
        {
            var elites = new List<GameObject>();
            foreach (GameObject basePrefab in pool)
                elites.Add(basePrefab != null ? Elite(basePrefab) : null);
            AssetDatabase.SaveAssets();
            return elites;
        }

        private static GameObject Elite(GameObject basePrefab)
        {
            string name = "Elite_" + basePrefab.name;
            var baseAi = basePrefab.GetComponent<EnemyBase>();
            if (baseAi == null || baseAi.Data == null)
                return null;
            EnemyData data = EditorAssetUtil.LoadOrCreate<EnemyData>($"{DataFolder}/{name}.asset");
            if (EditorAssetUtil.MayWrite(data))
            {
                string keep = data.name;
                EditorUtility.CopySerialized(baseAi.Data, data);
                data.name = keep;
                EditorAssetUtil.Set(data,
                    ("displayName", "Elite " + baseAi.Data.DisplayName),
                    ("eliteTrait", EliteTrait.Shielded),
                    ("maxHealth", baseAi.Data.MaxHealth * HealthMultiplier),
                    ("contactDamage", baseAi.Data.ContactDamage * DamageMultiplier),
                    ("attackDamage", baseAi.Data.AttackDamage * DamageMultiplier));
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            instance.name = name;
            EditorAssetUtil.Set(instance.GetComponent<EnemyBase>(), ("data", data));
            if (instance.TryGetComponent(out Health health))
                EditorAssetUtil.Set(health, ("maxHealth", data.MaxHealth));
            var marker = new GameObject("EliteMarker");
            marker.transform.SetParent(instance.transform, false);
            marker.transform.localScale = Vector3.one * 1.9f;
            var ring = marker.AddComponent<SpriteRenderer>();
            ring.sprite = PlaceholderSprites.Get(PlaceholderShape.Ring);
            ring.color = MarkerColor;
            ring.sortingOrder = SortingOrders.Enemies - 1;
            return EditorAssetUtil.SavePrefab(instance, $"{PrefabFolder}/{name}.prefab");
        }
    }
}
