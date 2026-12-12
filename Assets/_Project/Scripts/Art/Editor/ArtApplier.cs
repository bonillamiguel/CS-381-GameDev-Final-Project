using System.Collections.Generic;
using Game.Bosses;
using Game.Core;
using Game.Dungeon;
using Game.Enemies;
using Game.Tools.EditorTools;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Game.Art.EditorTools
{
    /// <summary>
    /// Tools > Art > Apply Art Library (also part of Build Playable Scenes, after the asset builders). Copies the sprites
    /// and tints of Data/Art/ArtLibrary.asset onto the builder-made tiles, rooms, player, enemies, bosses, projectiles
    /// and pickups. Only looks are written (sprites, tints, flips, outline / glow / aim-flip components, the
    /// visual-only "Aim" pivot of ranged enemies and the floating fragment in fragment rooms) and the telegraph colour;
    /// gameplay numbers are never touched, so tuned values stay. Looks are tuned on the ArtLibrary, not on the prefabs:
    /// a sprite or tint set by hand on a prefab is replaced by the library's on the next Apply. The scenes (Hub, door
    /// icons, backgrounds) read the library when Build Playable Scenes builds them. docs/art.md lists every key.
    /// </summary>
    public static class ArtApplier
    {
        private const string Prefabs = "Assets/_Project/Prefabs";
        private const string Enemies = Prefabs + "/Enemies";
        private static ArtLibrary lib;
        private static int saved;

        private static readonly (string tile, string key)[] Tiles =
        {
            ("Assets/_Project/Art/Tiles/Floor.asset", "l1.floor"),
            ("Assets/_Project/Art/Tiles/Wall.asset", "l1.wall"),
            ("Assets/_Project/Art/Tiles/Level2/L2_Stone.asset", "l2.floor"),
            ("Assets/_Project/Art/Tiles/Level2/L2_Moss.asset", "l2.accent"),
            ("Assets/_Project/Art/Tiles/Level2/L2_Wall.asset", "l2.wall"),
            ("Assets/_Project/Art/Tiles/Level3/L3_Floor.asset", "l3.floor"),
            ("Assets/_Project/Art/Tiles/Level3/L3_Circuit.asset", "l3.accent"),
            ("Assets/_Project/Art/Tiles/Level3/L3_Wall.asset", "l3.wall"),
        };

        // Bases first: Level 2/3 variants and elites inherit their children (e.g. the Aim pivot) from these.
        private static readonly (string prefab, string key)[] EnemyPrefabs =
        {
            (Enemies + "/Enemy_JunkDrone.prefab", "l1.enemy.melee"),
            (Enemies + "/Enemy_ArasuckaSecurity.prefab", "l1.enemy.ranged"),
            (Enemies + "/Enemy_MildstromBrawler.prefab", "l1.enemy.rusher"),
            (Enemies + "/Enemy_MinTacOfficer.prefab", "l1.enemy.tank"),
            (Enemies + "/Enemy_Netstroller.prefab", "l1.enemy.summoner"),
            (Enemies + "/Enemy_PopupAd.prefab", "l1.enemy.minion"),
            (Enemies + "/Enemy_PopupBanner.prefab", "l1.enemy.minion.ranged"),
            (Enemies + "/Enemy_Flatbread.prefab", "l1.enemy.exploder"),
            (Enemies + "/Boss_AdamSmashed.prefab", "l1.boss"),
            (Enemies + "/Enemy_AdamTurret.prefab", "l1.boss.turret"),
            (Enemies + "/Boss_GodrickTheGlued.prefab", "l2.boss"),
            (Enemies + "/Boss_Assist.prefab", "l3.boss"),
            (Enemies + "/Level2/Enemy_L2_RottenStray.prefab", "l2.enemy.rusher"),
            (Enemies + "/Level2/Enemy_L2_LordSwornAtArcher.prefab", "l2.enemy.ranged"),
            (Enemies + "/Level2/Enemy_L2_CrucibleNightShiftKnight.prefab", "l2.enemy.tank"),
            (Enemies + "/Level2/Enemy_L2_SpiritMailerSnail.prefab", "l2.enemy.summoner"),
            (Enemies + "/Level2/Enemy_L2_SpiritLetter.prefab", "l2.enemy.minion"),
            (Enemies + "/Level2/Enemy_L2_SpiritPostcard.prefab", "l2.enemy.minion.ranged"),
            (Enemies + "/Level2/Enemy_L2_LeakyJar.prefab", "l2.enemy.exploder"),
            (Enemies + "/Level3/Enemy_L3_Autocomplete.prefab", "l3.enemy.rusher"),
            (Enemies + "/Level3/Enemy_L3_SuggestionBot.prefab", "l3.enemy.ranged"),
            (Enemies + "/Level3/Enemy_L3_Firewall.prefab", "l3.enemy.tank"),
            (Enemies + "/Level3/Enemy_L3_ContentFarm.prefab", "l3.enemy.summoner"),
            (Enemies + "/Level3/Enemy_L3_Listicle.prefab", "l3.enemy.minion"),
            (Enemies + "/Level3/Enemy_L3_Clickbait.prefab", "l3.enemy.minion.ranged"),
            (Enemies + "/Level3/Enemy_L3_ForkBomb.prefab", "l3.enemy.exploder"),
            // The area rosters (stretch #5); Hallucination after the punk it copies.
            (Enemies + "/Level1/Enemy_L1_BoosterGangPunk.prefab", "l1.enemy.punk"),
            (Enemies + "/Level1/Enemy_L1_CorpoSecDrone.prefab", "l1.enemy.secdrone"),
            (Enemies + "/Level2/Enemy_L2_SmudgedSoldier.prefab", "l2.enemy.soldier"),
            (Enemies + "/Level2/Enemy_L2_NightShiftKnight.prefab", "l2.enemy.tank"),
            (Enemies + "/Level2/Enemy_L2_SpiritJellyfish.prefab", "l2.enemy.jellyfish"),
            (Enemies + "/Level3/Enemy_L3_AutocompleteShooter.prefab", "l3.enemy.autocomplete"),
            (Enemies + "/Level3/Enemy_L3_ContentFilter.prefab", "l3.enemy.filter"),
            (Enemies + "/Level3/Enemy_L3_Hallucination.prefab", "l3.enemy.hallucination"),
            (Enemies + "/Level3/Enemy_L3_CaptchaTurret.prefab", "l3.enemy.captcha"),
        };

        private static readonly (string prefab, string key)[] ProjectilePrefabs =
        {
            (Prefabs + "/Projectile_Debugger.prefab", "player.bullet"),
            (Prefabs + "/Projectile_NoonlightWave.prefab", "player.wave"),
            (Enemies + "/Projectile_Enemy.prefab", "enemy.bullet"),
            (Enemies + "/Level2/Projectile_Arrow.prefab", "l2.arrow"),
            (Enemies + "/Projectile_Necklace.prefab", "l2.boss.bullet"),
            (Enemies + "/Projectile_Fire.prefab", "l2.boss.fire"),
            (Enemies + "/Level3/Projectile_Suggestion.prefab", "l3.bullet"),
            (Enemies + "/Projectile_Assist.prefab", "l3.boss.bullet"),
            (Enemies + "/Projectile_AssistCopied.prefab", "l3.boss.copied"),
        };

        private static readonly (string folder, string level)[] RoomFolders =
        {
            (Prefabs + "/Dungeon/Level1", "l1"),
            (Prefabs + "/Dungeon/Level2", "l2"),
            (Prefabs + "/Dungeon/Level3", "l3"),
        };

        private const string WeaponData = "Assets/_Project/Data";
        private static readonly (string weapon, string key)[] Weapons =
        {
            (WeaponData + "/Weapon_Debugger.asset", "weapon.debugger.held"),
            (WeaponData + "/Weapon_MantisButterKnives.asset", "weapon.knives.held"),
            (WeaponData + "/Weapon_Noonveil.asset", "weapon.noonveil.held"),
        };

        private const string PlayerPath = Prefabs + "/Player_Playtest.prefab";
        private const string NoonveilPickupPath = Prefabs + "/Pickup_Noonveil.prefab";
        private const string ElitesFolder = Enemies + "/Elite";
        private const string GroundMessagePath = "Assets/_Project/Prefabs/Story/GroundMessage.prefab";
        private const string NotePath = "Assets/_Project/Prefabs/Story/Note4472.prefab";

        [MenuItem("Tools/Art/Apply Art Library")]
        private static void ApplyMenu()
        {
            int count = ApplyAll();
            Debug.Log($"[ArtApplier] Applied {ArtLibraryBuilder.LibraryPath}: {count} asset(s) saved (room prefabs are always re-saved).");
        }

        /// <summary>Applies the library to every builder-made asset that exists. Returns how many assets were saved.</summary>
        public static int ApplyAll()
        {
            lib = ArtLibraryBuilder.LoadOrBuild();
            saved = 0;
            foreach (var (tile, key) in Tiles)
                ApplyTile(tile, key);
            foreach (var (prefab, key) in EnemyPrefabs)
                Edit(prefab, root => ApplyEnemy(root, key));
            foreach (string elite in PrefabsIn(ElitesFolder))
                Edit(elite, ApplyElite);
            foreach (var (prefab, key) in ProjectilePrefabs)
                Edit(prefab, root => ApplyProjectile(root, key));
            foreach (var (weapon, key) in Weapons)
                ApplyWeapon(weapon, key);
            Edit(PlayerPath, ApplyPlayer);
            Edit(NoonveilPickupPath, ApplyNoonveilPickup);
            // Look pass 3 item 7: a message on the ground glows softly; a note of 4472's stirs in a draught.
            Edit(GroundMessagePath, root => Idle(root, IdleMotion.Kind.Glow, TintOf("story.message.glow")));
            Edit(NotePath, root => Idle(root, IdleMotion.Kind.Sway, Color.clear));
            foreach (var (folder, level) in RoomFolders)
                foreach (string room in PrefabsIn(folder))
                    Edit(room, root => ApplyRoom(root, level));
            AssetDatabase.SaveAssets();
            return saved;
        }

        // ---------- Library access (also used by the scene builders) ----------

        public static ArtLibrary Library => lib != null ? lib : (lib = ArtLibraryBuilder.LoadOrBuild());

        public static Sprite SpriteOf(string key) => Library.SpriteOf(key);
        public static Color TintOf(string key) => Library.TintOf(key, Color.magenta); // magenta = missing key, easy to spot

        /// <summary>Sprite, tint and flip from the library onto a renderer. True if anything changed.</summary>
        public static bool Paint(SpriteRenderer renderer, string key, bool sprite = true)
        {
            ArtLibrary.Entry e = Library.Find(key);
            if (renderer == null || e == null)
            {
                if (e == null)
                    Debug.LogWarning($"[ArtApplier] The art library has no '{key}'.");
                return false;
            }
            bool changed = false;
            if (sprite && e.Sprite != null && renderer.sprite != e.Sprite) { renderer.sprite = e.Sprite; changed = true; }
            if (renderer.color != e.Tint) { renderer.color = e.Tint; changed = true; }
            if (sprite && e.Sprite != null && renderer.flipX != e.FlipX) { renderer.flipX = e.FlipX; changed = true; }
            return changed;
        }

        /// <summary>Draws the sprite tiled over size (world units) instead of stretched; the transform goes back to scale 1.</summary>
        public static bool Tile(SpriteRenderer renderer, Vector2 size)
        {
            bool changed = renderer.drawMode != SpriteDrawMode.Tiled || renderer.size != size || renderer.transform.localScale != Vector3.one;
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.tileMode = SpriteTileMode.Continuous;
            renderer.size = size;
            renderer.transform.localScale = Vector3.one;
            return changed;
        }

        /// <summary>Adds (or updates) the dark outline on a character sprite (worldPixels: 1 world pixel whatever the scale).</summary>
        public static bool Outline(SpriteRenderer renderer, bool worldPixels = false)
        {
            bool changed = !renderer.TryGetComponent(out SpriteOutline outline);
            if (changed)
                outline = renderer.gameObject.AddComponent<SpriteOutline>();
            changed |= Field(outline, "worldPixels", worldPixels);
            return Field(outline, "color", TintOf("outline")) | changed;
        }

        /// <summary>
        /// Look pass 3: a walk cycle with an idle breath and a shadow; enemies also face where they walk and drop in through
        /// a beam when they spawn (the player faces his aim already).
        /// </summary>
        private static bool Look(GameObject root, SpriteRenderer body, bool face, bool spawnIn, bool walk)
        {
            bool changed = !root.TryGetComponent(out CharacterLook look);
            if (changed)
                look = root.AddComponent<CharacterLook>();
            changed |= Field(look, "body", body);
            changed |= Field(look, "walkCycle", walk);
            changed |= Field(look, "faceMovement", face);
            changed |= Field(look, "spawnIn", spawnIn);
            changed |= Field(look, "shadowSprite", KenneyPack.Cell(11, 1));
            changed |= Field(look, "ringSprite", spawnIn ? KenneyPack.Cell(39, 13) : null);
            changed |= Field(look, "beamSprite", spawnIn ? KenneyPack.Cell(8, 5) : null);
            return changed;
        }

        /// <summary>
        /// Look pass 3 item 6: each boss a presence. Adam Smashed bigger with a glow, and in phase 2 ("Firmware update") a
        /// spinning implant bolted on; Godrick with a warm glow and, in phase 2, a dragon head glued onto his arm; ASSIST
        /// with a slow pulse, a soft dark aura and glitch flickers that grow as its HP drops.
        /// </summary>
        private static bool Presence(GameObject root, SpriteRenderer body, string key)
        {
            bool changed = !root.TryGetComponent(out BossPresence p);
            if (changed)
                p = root.AddComponent<BossPresence>();
            var plus = KenneyPack.Cell(36, 20);
            var fields = new List<(string, object)> { ("body", body) };
            switch (key)
            {
                case "l1.boss":
                    fields.AddRange(new (string, object)[]
                    {
                        ("bodyScale", 1.3f),
                        ("glowColor", new Color(1f, 0.4f, 0.85f, 0.3f)), ("phase2GlowColor", new Color(1f, 0.5f, 0.3f, 0.42f)),
                        ("glowScale", 1.2f), ("phase2GlowScale", 1.4f), ("lightRadius", 4.5f), ("lightIntensity", 0.7f),
                        ("phase2Sprite", KenneyPack.Cell(45, 16)), ("phase2Color", new Color(0.4f, 0.95f, 1f)),
                        ("phase2Offset", new Vector2(0.55f, 0.95f)), ("phase2Size", 0.85f), ("phase2Tilt", 0f), ("phase2FlipX", false),
                        ("phase2Spin", 90f), ("phase2LightRadius", 2.2f), ("phase2LightColor", new Color(0.4f, 0.95f, 1f)),
                        ("seamSprite", plus), ("seamColor", new Color(0.75f, 0.8f, 0.85f)), ("seams", 3),
                    });
                    break;
                case "l2.boss":
                    fields.AddRange(new (string, object)[]
                    {
                        ("bodyScale", 1f),
                        ("glowColor", new Color(1f, 0.8f, 0.4f, 0.28f)), ("phase2GlowColor", new Color(1f, 0.5f, 0.2f, 0.4f)),
                        ("glowScale", 1.18f), ("phase2GlowScale", 1.3f), ("lightRadius", 4f), ("lightIntensity", 0.6f),
                        ("phase2Sprite", KenneyPack.Cell(29, 8)), ("phase2Color", new Color(0.5f, 0.78f, 0.42f)),
                        ("phase2Offset", new Vector2(-1.6f, 0.8f)), ("phase2Size", 1.5f), ("phase2Tilt", -10f), ("phase2FlipX", false),
                        ("phase2Spin", 0f), ("phase2LightRadius", 0f),
                        ("seamSprite", plus), ("seamColor", new Color(1f, 0.93f, 0.62f)), ("seams", 3),
                    });
                    break;
                case "l3.boss":
                    fields.AddRange(new (string, object)[]
                    {
                        ("bodyScale", 1f), ("pulseAmount", 0.04f), ("pulsePeriod", 3.2f),
                        ("auraColor", new Color(0.06f, 0.02f, 0.1f, 0.3f)), ("auraScale", 1.45f),
                        ("glitchSprite", KenneyPack.Cell(8, 5)),
                        ("glitchColorA", new Color(0.25f, 0.9f, 1f, 0.85f)), ("glitchColorB", new Color(1f, 0.25f, 0.6f, 0.85f)),
                        ("glitchGapFull", 2.6f), ("glitchGapLow", 0.25f), ("glitchShift", 0.08f),
                    });
                    break;
            }
            foreach (var (field, value) in fields)
                changed |= Field(p, field, value);
            return changed;
        }

        /// <summary>
        /// Adds (or updates) an idle motion on the object with the sprite (look pass 3 item 7): scene builders use it for the
        /// hub's things too. Tint: Glow's colour (clear: the sprite's own).
        /// </summary>
        public static bool Idle(GameObject go, IdleMotion.Kind kind, Color tint, float amount = 1f)
        {
            bool changed = !go.TryGetComponent(out IdleMotion motion);
            if (changed)
                motion = go.AddComponent<IdleMotion>();
            changed |= Field(motion, "kind", kind);
            changed |= Field(motion, "tint", tint);
            changed |= Field(motion, "amount", amount);
            return changed;
        }

        /// <summary>Look pass 3 item 8: a reward pops in (grows past its size and settles) with a ring and a few sparkles.</summary>
        private static bool Pop(GameObject go, bool onEnable, Color colour)
        {
            bool changed = !go.TryGetComponent(out PopIn pop);
            if (changed)
                pop = go.AddComponent<PopIn>();
            changed |= Field(pop, "playOnEnable", onEnable);
            changed |= Field(pop, "unscaledTime", true); // a dialogue or the fragment screen may pause the game as it pops
            changed |= Field(pop, "ringSprite", KenneyPack.Cell(39, 13));
            changed |= Field(pop, "sparkleSprite", KenneyPack.Cell(29, 12));
            changed |= Field(pop, "color", new Color(colour.r, colour.g, colour.b, 0.9f));
            return changed;
        }

        /// <summary>Adds (or updates) the pulsing halo (and bob) of a pickup or fragment.</summary>
        public static bool Glow(SpriteRenderer renderer, string glowKey, bool bob)
        {
            bool changed = !renderer.TryGetComponent(out GlowBob glow);
            if (changed)
                glow = renderer.gameObject.AddComponent<GlowBob>();
            changed |= Field(glow, "glowColor", TintOf(glowKey));
            changed |= Field(glow, "bob", bob);
            return changed;
        }

        // ---------- Assets ----------

        private static void ApplyTile(string path, string key)
        {
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            ArtLibrary.Entry e = Library.Find(key);
            if (tile == null || e == null)
                return;
            if (tile.sprite == e.Sprite && tile.color == e.Tint && (tile.flags & TileFlags.LockColor) != 0)
                return;
            if (e.Sprite != null)
                tile.sprite = e.Sprite;
            tile.color = e.Tint;
            tile.flags |= TileFlags.LockColor;
            EditorUtility.SetDirty(tile);
            saved++;
        }

        private static bool ApplyEnemy(GameObject root, string key)
        {
            bool changed = false;
            Transform body = root.transform.Find("Body");
            if (body != null && body.TryGetComponent(out SpriteRenderer sprite))
            {
                changed |= Paint(sprite, key);
                changed |= Outline(sprite);
                bool isBoss = root.GetComponent<IPhasedBoss>() != null;
                // Bosses: a shadow and a breath (ASSIST floats: no feet), no drop-in; they get a BossPresence below.
                changed |= Look(root, sprite, face: !isBoss, spawnIn: !isBoss, walk: key != "l3.boss");
                if (isBoss)
                    changed |= Presence(root, sprite, key);
            }
            if (root.TryGetComponent(out EnemyBase enemy))
                changed |= Field(enemy, "telegraphColor", TintOf("telegraph"));
            if (root.TryGetComponent(out RangedEnemy ranged))
                changed |= AimPivot(root, ranged, key.Substring(0, 2) + ".enemy.ranged.weapon"); // the level ranged enemy weapon (minions and the turret too)
            if (root.TryGetComponent(out RusherEnemy rusher))
                changed |= Field(rusher, "turnToLunge", false); // upright characters squash instead of turning
            if (root.TryGetComponent(out ExploderEnemy exploder))
                changed |= Field(exploder, "blastSprite", SpriteOf("fx.blast"));
            if (root.TryGetComponent(out TankEnemy _) && root.transform.Find("Shield") is Transform shield &&
                shield.TryGetComponent(out SpriteRenderer shieldSprite))
                changed |= Paint(shieldSprite, key + ".shield", sprite: false);
            if (root.TryGetComponent(out BossBase boss))
                changed |= Field(boss, "effectSprite", SpriteOf("fx.blast"));
            if (root.TryGetComponent(out GodrickBoss godrick))
            {
                changed |= Field(godrick, "necklaceSprite", SpriteOf("l2.boss.necklace"));
                changed |= Field(godrick, "necklaceColor", TintOf("l2.boss.necklace"));
                for (int i = 1; i <= 4; i++)
                {
                    Transform limb = root.transform.Find($"GluedLimb_{i}");
                    if (limb == null || !limb.TryGetComponent(out SpriteRenderer limbSprite))
                        continue;
                    changed |= Paint(limbSprite, $"l2.boss.limb.{i}");
                    changed |= Scale(limb, Vector3.one * 1.2f); // a stretched glove looks wrong; tilted at the builder's angle
                }
            }
            if (root.TryGetComponent(out AssistBoss assist))
            {
                changed |= Field(assist, "wallColor", TintOf("l3.boss.partition"));
                Transform eye = root.transform.Find("Eye");
                if (eye != null && eye.TryGetComponent(out SpriteRenderer eyeSprite))
                {
                    changed |= Paint(eyeSprite, "l3.boss.eye");
                    changed |= Position(eye, new Vector3(0f, 1.55f, 0f)); // a status light above the bubble, not over its face
                    changed |= Scale(eye, Vector3.one * 0.6f);
                }
            }
            return changed;
        }

        /// <summary>
        /// Ranged enemies turn a visual to face their aim. A character sprite must stay upright, so the turning part is a
        /// separate "Aim" pivot holding the weapon ("Weapon", drawn pointing +X, flipped upright by AimFlip).
        /// </summary>
        private static bool AimPivot(GameObject root, RangedEnemy ranged, string weaponKey)
        {
            bool changed = false;
            Transform aim = root.transform.Find("Aim");
            if (aim == null)
            {
                aim = new GameObject("Aim").transform;
                aim.SetParent(root.transform, false);
                changed = true;
            }
            Transform weapon = aim.Find("Weapon");
            if (weapon == null)
            {
                weapon = new GameObject("Weapon").transform;
                weapon.SetParent(aim, false);
                weapon.localPosition = new Vector3(0.62f, 0f, 0f);
                weapon.localScale = Vector3.one * 0.6f;
                weapon.gameObject.AddComponent<SpriteRenderer>().sortingOrder = SortingOrders.Enemies + 1;
                weapon.gameObject.AddComponent<AimFlip>();
                changed = true;
            }
            changed |= Paint(weapon.GetComponent<SpriteRenderer>(), weaponKey);
            changed |= Field(ranged, "facingVisual", aim);
            return changed;
        }

        private static bool ApplyElite(GameObject root)
        {
            Transform marker = root.transform.Find("EliteMarker");
            return marker != null && marker.TryGetComponent(out SpriteRenderer ring) && Paint(ring, "elite.marker");
        }

        /// <summary>
        /// A projectile: its sprite and tint, a 1 px dark outline (so it reads on the Core's white floor), and for the
        /// player's own shots a per-level tint (darker green on the Core, "l3.player.*").
        /// </summary>
        private static bool ApplyProjectile(GameObject root, string key)
        {
            bool changed = false;
            foreach (SpriteRenderer sprite in root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                changed |= Paint(sprite, key);
                changed |= Outline(sprite, worldPixels: true);
                if (key.StartsWith("player."))
                    changed |= LevelTints(sprite, key);
            }
            return changed;
        }

        /// <summary>PlaceTint with one tint per level: "l{n}.key" if the library has it, else the key's own tint.</summary>
        private static bool LevelTints(SpriteRenderer sprite, string key)
        {
            bool changed = !sprite.TryGetComponent(out PlaceTint place);
            if (changed)
                place = sprite.gameObject.AddComponent<PlaceTint>();
            var so = new SerializedObject(place);
            SerializedProperty tints = EditorAssetUtil.Prop(so, "levelTints");
            if (tints.arraySize != 3)
            {
                tints.arraySize = 3;
                changed = true;
            }
            for (int level = 1; level <= 3; level++)
            {
                string perLevel = $"l{level}.{key}";
                Color tint = Library.Has(perLevel) ? TintOf(perLevel) : TintOf(key);
                SerializedProperty p = tints.GetArrayElementAtIndex(level - 1);
                if (p.colorValue != tint)
                {
                    p.colorValue = tint;
                    changed = true;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return changed;
        }

        /// <summary>A weapon's held sprite (and flip) from the library, onto its WeaponData.</summary>
        private static void ApplyWeapon(string path, string key)
        {
            var weapon = AssetDatabase.LoadAssetAtPath<Game.Core.WeaponData>(path);
            ArtLibrary.Entry e = Library.Find(key);
            if (weapon == null || e == null)
                return;
            bool changed = Field(weapon, "heldSprite", e.Sprite) | Field(weapon, "heldSpriteFlipX", e.FlipX);
            if (!changed)
                return;
            EditorUtility.SetDirty(weapon);
            saved++;
        }

        private static bool ApplyPlayer(GameObject root)
        {
            bool changed = false;
            if (root.TryGetComponent(out SpriteRenderer body))
            {
                changed |= Paint(body, "player.body");
                changed |= Outline(body);
                changed |= Look(root, body, face: false, spawnIn: false, walk: true);
            }
            Transform gun = root.transform.Find("AimPivot/Square");
            if (gun != null && gun.TryGetComponent(out SpriteRenderer gunSprite))
            {
                changed |= Paint(gunSprite, "player.gun");
                changed |= Scale(gun, new Vector3(0.6f, 0.6f, 1f));
                if (!gun.TryGetComponent(out AimFlip _))
                {
                    gun.gameObject.AddComponent<AimFlip>();
                    changed = true;
                }
                if (!gun.TryGetComponent(out HeldWeaponView _)) // shows each weapon's own held sprite, swaps with Q
                {
                    gun.gameObject.AddComponent<HeldWeaponView>();
                    changed = true;
                }
            }
            return changed;
        }

        private static bool ApplyNoonveilPickup(GameObject root)
        {
            bool changed = false;
            Transform visual = root.transform.Find("Visual");
            if (visual != null && visual.TryGetComponent(out SpriteRenderer sprite))
            {
                changed |= Paint(sprite, "pickup.noonveil");
                changed |= Scale(visual, Vector3.one);
                if (visual.localRotation != Quaternion.identity)
                {
                    visual.localRotation = Quaternion.identity;
                    changed = true;
                }
                changed |= Glow(sprite, "pickup.glow", bob: false); // WeaponPickup bobs the visual itself
            }
            Transform ring = root.transform.Find("Ring");
            if (ring != null && ring.TryGetComponent(out SpriteRenderer ringSprite))
                changed |= Paint(ringSprite, "pickup.ring");
            changed |= Pop(root, onEnable: true, TintOf("pickup.glow")); // look pass 3: it pops in when it drops
            return changed;
        }

        private static bool ApplyRoom(GameObject root, string level)
        {
            bool changed = false;
            Transform doors = root.transform.Find("Doors");
            if (doors != null)
            {
                foreach (Transform door in doors)
                {
                    changed |= DoorLook(door.Find("Locked"), level + ".locked");
                    changed |= DoorLook(door.Find("Sealed"), level + ".wall");
                }
            }
            if (root.TryGetComponent(out Room room) && room.Type == RoomType.Reward)
                changed |= FragmentInRoom(root);
            if (room != null && room.Type == RoomType.Exit)
                changed |= ExitInRoom(root);
            // A tilemap saves a copy of each tile's sprite and colour. Loading the prefab refreshes them in memory, so a
            // changed tile asset can't be detected here, but the file keeps the old copies until the room is saved again.
            // Saving an unchanged room writes the same file, so rooms are always saved.
            foreach (Tilemap tilemap in root.GetComponentsInChildren<Tilemap>(true))
                tilemap.RefreshAllTiles();
            return true;
        }

        /// <summary>A door's locked / sealed look: the sprite tiled over the doorway (2 x 1 or 1 x 2 tiles).</summary>
        private static bool DoorLook(Transform t, string key)
        {
            if (t == null || !t.TryGetComponent(out SpriteRenderer sprite))
                return false;
            Vector2 size = sprite.drawMode == SpriteDrawMode.Tiled ? sprite.size : (Vector2)t.localScale;
            return Paint(sprite, key) | Tile(sprite, size);
        }

        /// <summary>The fragment floating in the middle of a fragment room: glows, bobs, goes once it's been taken.</summary>
        private static bool FragmentInRoom(GameObject root)
        {
            bool changed = false;
            Transform fragment = root.transform.Find("Fragment");
            if (fragment == null)
            {
                fragment = new GameObject("Fragment").transform;
                fragment.SetParent(root.transform, false);
                fragment.localPosition = new Vector3(0f, 0.5f, 0f);
                fragment.gameObject.AddComponent<SpriteRenderer>().sortingOrder = SortingOrders.Enemies;
                fragment.gameObject.AddComponent<FragmentVisual>();
                changed = true;
            }
            var sprite = fragment.GetComponent<SpriteRenderer>();
            changed |= Paint(sprite, "fragment");
            changed |= Glow(sprite, "fragment.glow", bob: true);
            changed |= Pop(fragment.gameObject, onEnable: false, TintOf("fragment.glow")); // FragmentVisual plays it
            return changed;
        }

        /// <summary>The way down in the middle of a room floor's exit room (RoomPrefabBuilder.AddFloorExit): stairs, glowing.</summary>
        private static bool ExitInRoom(GameObject root)
        {
            Transform exit = root.transform.Find("Exit");
            if (exit == null || !exit.TryGetComponent(out SpriteRenderer sprite))
                return false;
            return Paint(sprite, "floor.exit") | Glow(sprite, "floor.exit.glow", bob: false);
        }

        // ---------- Helpers ----------

        private static IEnumerable<string> PrefabsIn(string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder))
                yield break;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetDirectoryName(path).Replace('\\', '/') == folder)
                    yield return path; // this folder only (Elite and Level2/3 are handled separately)
            }
        }

        /// <summary>Opens a prefab, runs edit, saves it only if edit changed something.</summary>
        private static void Edit(string path, System.Func<GameObject, bool> edit)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                return;
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (!edit(root))
                    return;
                PrefabUtility.SaveAsPrefabAsset(root, path);
                saved++;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static bool Scale(Transform t, Vector3 scale)
        {
            if (t.localScale == scale)
                return false;
            t.localScale = scale;
            return true;
        }

        private static bool Position(Transform t, Vector3 position)
        {
            if (t.localPosition == position)
                return false;
            t.localPosition = position;
            return true;
        }

        /// <summary>Sets a private serialized field if it differs. True if it changed.</summary>
        private static bool Field(Object target, string field, object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = EditorAssetUtil.Prop(so, field);
            switch (value)
            {
                case null when p.objectReferenceValue == null: return false;
                case null: p.objectReferenceValue = null; break;
                case bool b when p.boolValue == b: return false;
                case bool b: p.boolValue = b; break;
                case Color c when p.colorValue == c: return false;
                case Color c: p.colorValue = c; break;
                case System.Enum e when p.intValue == System.Convert.ToInt32(e): return false;
                case System.Enum e: p.intValue = System.Convert.ToInt32(e); break;
                case float f when Mathf.Approximately(p.floatValue, f): return false;
                case float f: p.floatValue = f; break;
                case int i when p.intValue == i: return false;
                case int i: p.intValue = i; break;
                case Vector2 v when p.vector2Value == v: return false;
                case Vector2 v: p.vector2Value = v; break;
                case Object o when p.objectReferenceValue == o: return false;
                case Object o: p.objectReferenceValue = o; break;
                default: throw new System.ArgumentException($"Can't set '{field}' from {value}.");
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }
    }
}
