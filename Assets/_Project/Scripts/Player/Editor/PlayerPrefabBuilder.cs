using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Tools.EditorTools;
using Game.Upgrades;
using UnityEditor;
using UnityEngine;

namespace Game.Player.EditorTools
{
    /// <summary>
    /// Tools > Playtest > Build Player Prefab. Makes Prefabs/Player_Playtest.prefab, a Prefab Variant of
    /// Miguel's Player.prefab with everything the playtest needs added on top (Player.prefab itself is
    /// not touched): tag Player, i-frames after a hit, weapon loadout (Debugger + Knives), melee,
    /// right-click specials, the GameEvents relay and their placeholder visuals.
    /// Rebuilt from scratch on every run, so don't hand-edit the variant; change this builder instead.
    /// </summary>
    public static class PlayerPrefabBuilder
    {
        public const string BasePath = "Assets/_Project/Prefabs/Player.prefab";
        public const string VariantPath = "Assets/_Project/Prefabs/Player_Playtest.prefab";

        // Placeholder look
        private static readonly Color SlashColor = new Color(1f, 1f, 1f, 0.85f);
        private static readonly Color BlinkColor = new Color(0.3f, 0.9f, 1f, 0.5f);
        private static readonly Color LandingColor = new Color(1f, 0.85f, 0.3f, 0.7f);
        private const float InvincibilityAfterHit = 0.6f;
        private static readonly Color PlayerHitFlash = new Color(1f, 0.3f, 0.3f);

        [MenuItem("Tools/Playtest/Build Player Prefab")]
        public static void BuildMenu()
        {
            GameObject variant = Build();
            if (variant != null)
                Debug.Log($"[PlayerPrefabBuilder] Saved {VariantPath}.", variant);
        }

        public static GameObject Build()
        {
            var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BasePath);
            if (basePrefab == null)
            {
                Debug.LogError($"[PlayerPrefabBuilder] {BasePath} is missing.");
                return null;
            }

            WeaponData debugger = WeaponAssetBuilder.BuildDebugger();
            WeaponData knives = WeaponAssetBuilder.BuildKnives();

            var player = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            try
            {
                player.name = "Player_Playtest";
                player.tag = "Player"; // RoomEntryTrigger looks for this tag

                if (player.TryGetComponent(out Health health))
                    EditorAssetUtil.Set(health, ("team", Team.Player), ("invincibilityAfterHit", InvincibilityAfterHit));

                var bodySprites = new List<SpriteRenderer>(player.GetComponentsInChildren<SpriteRenderer>(true));
                foreach (SpriteRenderer sprite in bodySprites)
                {
                    sprite.sortingOrder = SortingOrders.Player; // above the floor tilemap
                    // Placeholder colours (#3): body cyan, the gun barrel on the aim pivot near white.
                    sprite.color = sprite.gameObject == player ? PlaceholderArtBuilder.PlayerColor : PlaceholderArtBuilder.PlayerGunColor;
                }

                AddHitFeedback(player, bodySprites);

                AddCombat(player, debugger, knives);

                return EditorAssetUtil.SavePrefab(player, VariantPath);
            }
            catch
            {
                if (player != null)
                    Object.DestroyImmediate(player);
                throw;
            }
        }

        private static void AddCombat(GameObject player, WeaponData debugger, WeaponData knives)
        {
            EditorAssetUtil.GetOrAdd<PlayerEventRelay>(player);
            EditorAssetUtil.GetOrAdd<PlayerHealthSync>(player); // MaxHealth stat -> Health

            var melee = EditorAssetUtil.GetOrAdd<PlayerMelee>(player);
            SpriteRenderer slash = Effect(player.transform, "Slash", PlaceholderShape.Slash, SlashColor);
            EditorAssetUtil.Set(melee,
                ("attackAction", EditorAssetUtil.ActionRef("Player/Attack")),
                ("slashVisual", slash));

            var loadout = EditorAssetUtil.GetOrAdd<PlayerLoadout>(player);
            EditorAssetUtil.Set(loadout,
                ("weapons", new List<WeaponData> { debugger, knives }),
                ("nextAction", EditorAssetUtil.ActionRef("Player/Next")),
                ("previousAction", EditorAssetUtil.ActionRef("Player/Previous")));

            var special = EditorAssetUtil.GetOrAdd<PlayerSpecial>(player);
            EditorAssetUtil.Set(special,
                ("specialAction", EditorAssetUtil.ActionRef("Player/Special")),
                ("blinkPathVisual", Effect(player.transform, "BlinkPath", PlaceholderShape.Square, BlinkColor)),
                ("landingVisual", Effect(player.transform, "PounceRing", PlaceholderShape.Ring, LandingColor)));

            if (player.TryGetComponent(out PlayerWeapon weapon))
                EditorAssetUtil.Set(weapon, ("startingWeapon", debugger));

            // Upgrade effects (#39): on-hit and dash effects, and the healing flask (E).
            var effects = EditorAssetUtil.GetOrAdd<PlayerUpgradeEffects>(player);
            EditorAssetUtil.Set(effects,
                ("flashSprite", PlaceholderSprites.Get(PlaceholderShape.Circle)),
                ("flashSortingOrder", SortingOrders.Effects));
            var flask = EditorAssetUtil.GetOrAdd<PlayerFlask>(player);
            EditorAssetUtil.Set(flask, ("drinkAction", EditorAssetUtil.ActionRef("Player/Interact")));
        }

        private static void AddHitFeedback(GameObject player, List<SpriteRenderer> bodySprites)
        {
            var flash = EditorAssetUtil.GetOrAdd<DamageFlash>(player);
            EditorAssetUtil.Set(flash,
                ("health", player.GetComponent<Health>()),
                ("renderers", bodySprites),
                ("flashColor", PlayerHitFlash));
            EditorAssetUtil.GetOrAdd<PlayerKnockback>(player);
        }

        /// <summary>A switched-off child sprite used as a short effect.</summary>
        public static SpriteRenderer Effect(Transform parent, string name, PlaceholderShape shape, Color color)
        {
            GameObject go = EditorAssetUtil.Child(parent, name);
            var sprite = EditorAssetUtil.GetOrAdd<SpriteRenderer>(go);
            sprite.sprite = PlaceholderSprites.Get(shape);
            sprite.color = color;
            sprite.sortingOrder = SortingOrders.Effects;
            go.SetActive(false);
            return sprite;
        }
    }
}
