using System;
using System.Collections;
using Game.Art;
using Game.Combat;
using Game.Dungeon;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Game.Tools
{
    /// <summary>
    /// S8 look items: each level's lights and post-processing (item 8), each floor's room set and landmark (item 9).
    /// </summary>
    public class LookSmokeChecks
    {
        private readonly Action<bool, string> check;
        private readonly Action<string> log;

        public LookSmokeChecks(Action<bool, string> check, Action<string> log)
        {
            this.check = check;
            this.log = log;
        }

        /// <summary>Item 8: the level's look is on (lights, volume, camera post, player light, unlit player and telegraphs).</summary>
        public void Lighting(string tag, int level, FloorGenerator generator)
        {
            var lighting = UnityEngine.Object.FindAnyObjectByType<LevelLighting>();
            check(lighting != null && lighting.Look != null && lighting.Look.name.EndsWith($"L{level}"),
                $"{tag} look: LevelLighting with LevelLook_L{level} ({(lighting != null && lighting.Look != null ? lighting.Look.name : "none")})");
            if (lighting == null || lighting.Look == null)
                return;
            LevelLookData look = lighting.Look;

            VolumeProfile profile = lighting.Profile;
            bool bloom = profile != null && profile.TryGet(out Bloom b) && b.active && Mathf.Approximately(b.intensity.value, look.bloomIntensity);
            bool vignette = profile != null && profile.TryGet(out Vignette v) && v.active && Mathf.Approximately(v.intensity.value, look.vignetteIntensity);
            bool grading = profile != null && profile.TryGet(out ColorAdjustments c) && c.active && Mathf.Approximately(c.saturation.value, look.saturation);
            check(bloom && vignette && grading, $"{tag} look: volume has bloom {bloom}, vignette {vignette}, colour grading {grading}");

            Camera camera = Camera.main;
            var data = camera != null ? camera.GetComponent<UniversalAdditionalCameraData>() : null;
            check(data != null && data.renderPostProcessing, $"{tag} look: camera renders post-processing");

            Light2D global = null;
            foreach (Light2D l in UnityEngine.Object.FindObjectsByType<Light2D>())
                if (l.lightType == Light2D.LightType.Global)
                    global = l;
            check(global != null && Mathf.Approximately(global.intensity, look.globalIntensity) && global.color == look.globalColor,
                $"{tag} look: global light {global?.color} x{global?.intensity}");

            if (look.playerLight)
                check(lighting.PlayerLight != null && lighting.PlayerLight.transform.IsChildOf(PlayerLocator.PlayerTransform),
                    $"{tag} look: the player carries a light");
            else // look pass 2: the Core has none (no white halo on the pale floor)
                check(lighting.PlayerLight == null, $"{tag} look: no player light (no halo on the pale floor)");
            bool playerUnlit = PlayerLocator.Player != null;
            if (playerUnlit)
                foreach (SpriteRenderer sr in PlayerLocator.Player.GetComponentsInChildren<SpriteRenderer>(true))
                    playerUnlit &= sr.sharedMaterial == lighting.UnlitMaterial;
            check(playerUnlit && lighting.UnlitMaterial != null, $"{tag} look: the player's sprites are unlit (brightest)");
            check(Telegraph.DefaultMaterial != null && Telegraph.DefaultMaterial == lighting.UnlitMaterial,
                $"{tag} look: telegraphs are drawn unlit (red stays red)");

            int expected = generator != null ? generator.AllRooms.Count * Mathf.Min(look.accentsPerRoom, 4) : 0;
            check(look.accentColors.Count == 0 || lighting.Accents.Count == expected,
                $"{tag} look: {lighting.Accents.Count} accent lights in {generator?.AllRooms.Count} rooms (expected {expected})");
            log($"{tag} look: {look.name} global {look.globalColor} bloom {look.bloomIntensity} vignette {look.vignetteIntensity}");
        }

        /// <summary>
        /// Item 9: this floor's dressing is on, no room is empty, the landmark room has its pieces, nothing added collides,
        /// Konbini Plaza's alarms are on. Screenshots of the landmark room and of a combat room (camera moved, then back).
        /// </summary>
        public IEnumerator Dressing(string tag, int level, int floor, FloorGenerator generator)
        {
            var dressing = UnityEngine.Object.FindAnyObjectByType<RoomDressing>();
            float end = Time.realtimeSinceStartup + 3f;
            while (dressing != null && !dressing.Dressed && Time.realtimeSinceStartup < end)
                yield return null;
            check(dressing != null && dressing.Dressed && dressing.Current != null &&
                  dressing.Current.level == level && dressing.Current.floor == floor,
                $"{tag} maps: dressed as L{level}-{floor} ({(dressing != null && dressing.Current != null ? dressing.Current.place : "none")})");
            if (dressing == null || dressing.Current == null || generator == null)
                yield break;
            FloorDressingData data = dressing.Current;

            int empty = 0, fewest = int.MaxValue;
            foreach (Room room in generator.AllRooms)
            {
                int n = dressing.CountIn(room);
                fewest = Mathf.Min(fewest, n);
                if (n < data.minPerRoom)
                    empty++;
            }
            check(empty == 0, $"{tag} maps: every room dressed (fewest pieces {fewest}, minimum {data.minPerRoom}, {empty} short)");

            int colliders = 0;
            foreach (DressingRoot root in UnityEngine.Object.FindObjectsByType<DressingRoot>())
                colliders += root.GetComponentsInChildren<Collider2D>(true).Length;
            check(colliders == 0, $"{tag} maps: dressing adds no colliders ({colliders})");
            // Look pass 3 item 3: nothing solid-looking where the player walks; the open floor only gets floor-level things.
            bool smallOpen = data.floorProps.TrueForAll(p => p == null || p.scale <= 0.7f);
            check(dressing.SolidInOpen == 0 && smallOpen,
                $"{tag} maps: solid-looking props stand against walls or in corners ({dressing.SolidInOpen} in the open" +
                $"{(dressing.SolidInOpen > 0 ? ": " + string.Join("; ", dressing.SolidInOpenNames) : "")}), open-floor props are " +
                $"floor-level ({data.floorProps.Count}, {(smallOpen ? "all small" : "some too big")})");
            // S10: the clusters in the middle of rooms (cars, desks, safes, crates, barrels) are the rooms' own cover: each
            // cover sprite sits on a tile of the room's collider tilemap.
            var offNames = new System.Collections.Generic.List<string>();
            int off = dressing.CoverOffBlocks(offNames);
            if (data.cover.Count > 0)
                check(off == 0, $"{tag} maps: every cover sprite sits on a block you collide with ({dressing.CoverPlaced} placed, " +
                                $"{off} not{(off > 0 ? ": " + string.Join("; ", offNames) : "")})");

            if (data.floorBase != null)
                CalmFloor(tag, data, dressing, generator);
            if (data.groups.Count > 0 && data.groupsPerRoom > 0f)
            {
                check(dressing.GroupsPlaced > 0, $"{tag} maps: {dressing.GroupsPlaced} groups placed, {dressing.GroupsMissed} slots where none fitted " +
                                                 $"({string.Join(", ", data.groups.ConvertAll(g => g.name))})");
                // S15: a floor's every-floor groups (Arasnacka Tower's company sign) are on it, whatever the dice did.
                var always = data.groups.FindAll(g => g != null && g.everyFloor);
                if (always.Count > 0)
                {
                    var missing = new System.Collections.Generic.List<string>();
                    foreach (FloorDressingData.Group g in dressing.EveryFloorMissing)
                        missing.Add(g.name);
                    check(missing.Count == 0, $"{tag} maps: every-floor groups placed ({always.Count - missing.Count} of {always.Count}" +
                                              $"{(missing.Count > 0 ? ", missing: " + string.Join(", ", missing) : ": " + string.Join(", ", always.ConvertAll(g => g.name)))})");
                }
                // S9: a group that can never stand anywhere (an along-wall piece landing in the wall) only showed as "0 placed"
                // when the dice picked nothing else. Every group has to fit in at least one room it may go in.
                var never = new System.Collections.Generic.List<string>();
                foreach (FloorDressingData.Group g in data.groups)
                {
                    bool fits = false;
                    foreach (Room room in generator.AllRooms)
                        if (room != null && !(room == dressing.LandmarkRoom && data.landmarkOnly) && dressing.GroupFits(room, g))
                        {
                            fits = true;
                            break;
                        }
                    if (!fits)
                        never.Add(g.name);
                }
                check(never.Count == 0, $"{tag} maps: every group fits in some room ({(never.Count == 0 ? $"all {data.groups.Count}" : "never: " + string.Join(", ", never))})");
            }

            if (data.landmarkRoom != FloorDressingData.Where.None)
                check(dressing.LandmarkRoom != null && dressing.LandmarkPieces >= Mathf.Min(3, data.landmark.Count),
                    $"{tag} maps: landmark \"{data.landmarkName}\" in {dressing.LandmarkRoom?.name} ({dressing.LandmarkPieces} pieces)");
            if (data.landmarkFacesEntrance && dressing.LandmarkRoom != null)
                ThroneHall(tag, data, dressing);
            if (data.alarmColor.a > 0f)
            {
                int combat = 0;
                foreach (Room room in generator.AllRooms)
                    if (room != null && room.Type == RoomType.Combat)
                        combat++;
                check(dressing.Alarms.Count == combat * 2, $"{tag} maps: alarm lights in every combat room ({dressing.Alarms.Count})");
            }

            if (level == 3)
            {
                int dotted = 0;
                foreach (FloorDressingData.Prop p in data.decals) dotted += Dotted(p.sprite) ? 1 : 0;
                foreach (FloorDressingData.Prop p in data.floorVariants) dotted += Dotted(p.sprite) ? 1 : 0;
                foreach (FloorDressingData.Piece p in data.landmark) dotted += Dotted(p.sprite) ? 1 : 0;
                foreach (FloorDressingData.Group g in data.groups)
                    foreach (FloorDressingData.Piece p in g.pieces)
                        dotted += Dotted(p.sprite) ? 1 : 0;
                int rings = IdleMotion.Count(IdleMotion.Kind.Ripple);
                bool wantRings = data.groups.Exists(g => g.pieces.Exists(p => p.motion == IdleMotion.Kind.Ripple)) ||
                                 data.landmark.Exists(p => p.motion == IdleMotion.Kind.Ripple);
                check(dotted == 0 && (!wantRings || rings > 0),
                    $"{tag} maps: no dotted circles in the Core's dressing ({dotted}); {rings} rings spreading over the water");
            }

            yield return Atmosphere(tag, level, floor, generator);
            Motion(tag, level, data);

            Room landmark = dressing.LandmarkRoom;
            if (landmark != null)
                yield return Peek(landmark, $"landmark_L{level}-{floor}", withPlayer: true, focus: dressing.LandmarkFocus); // him in it, for scale
            Room combatRoom = null;
            foreach (Room room in generator.Rooms)
                if (room != null && room.Type == RoomType.Combat && room != landmark)
                {
                    combatRoom = room;
                    break;
                }
            if (combatRoom != null)
                yield return Peek(combatRoom, $"rooms_L{level}-{floor}");
        }

        /// <summary>
        /// Look pass 2 item A: every floor cell was redrawn in the floor's plain colour with only a few variants, and the
        /// floor sits well under the walls' brightness (the Core: off-white floor, much darker line-art walls).
        /// </summary>
        private void CalmFloor(string tag, FloorDressingData data, RoomDressing dressing, FloorGenerator generator)
        {
            float share = dressing.FloorTiles > 0 ? (float)dressing.VariantTiles / dressing.FloorTiles : 0f;
            check(dressing.FloorTiles > 0 && share <= data.variantShare + 0.05f,
                $"{tag} floor: {dressing.FloorTiles} cells redrawn plain, {share:P0} variants (calm: about {data.variantShare:P0})");

            Color wall = Color.clear;
            foreach (Room room in generator.AllRooms)
            {
                if (room == null)
                    continue;
                foreach (UnityEngine.Tilemaps.TilemapCollider2D c in room.GetComponentsInChildren<UnityEngine.Tilemaps.TilemapCollider2D>())
                {
                    var walls = c.GetComponent<UnityEngine.Tilemaps.Tilemap>();
                    foreach (Vector3Int p in walls.cellBounds.allPositionsWithin)
                        if (walls.HasTile(p))
                        {
                            wall = walls.GetColor(p) * walls.color;
                            break;
                        }
                    if (wall.a > 0f)
                        break;
                }
                if (wall.a > 0f)
                    break;
            }
            float f = Luma(data.floorColor), w = Luma(wall);
            bool pale = f > 0.5f; // the Core's off-white floors
            bool ok = pale ? f > w * 1.5f : w > 0f && f / w >= 0.15f && f / w <= 0.5f;
            check(ok, $"{tag} floor: brightness {f:0.00} vs walls {w:0.00} " +
                      (pale ? "(the Core: off-white floor under darker line art)" : $"(ratio {(w > 0f ? f / w : 0f):0.00}, about a third)"));
        }

        private static float Luma(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;

        /// <summary>Item 10: the floor's particles, backdrops (with room backings), ripples, glitches and neon are running.</summary>
        public IEnumerator Atmosphere(string tag, int level, int floor, FloorGenerator generator)
        {
            var atmosphere = UnityEngine.Object.FindAnyObjectByType<Atmosphere>();
            FloorAtmosphereData data = atmosphere != null ? atmosphere.Current : null;
            check(data != null && data.level == level && data.floor == floor, $"{tag} atmosphere: L{level}-{floor} playing");
            if (data == null)
                yield break;
            // At least 2 s; up to 6 s of game time (S13: counted in game time, so a pause can't eat it; 15 s real at most)
            // for the first ripple / glitch.
            bool wantRipples = data.ripples != null && data.ripples.perSecond > 0f;
            bool wantGlitch = data.glitch != null && data.glitch.perSecond > 0f;
            float start = Time.realtimeSinceStartup, gameStart = Time.time;
            while (Time.realtimeSinceStartup < start + 2f ||
                   (Time.time < gameStart + 6f && Time.realtimeSinceStartup < start + 15f &&
                    ((wantRipples && atmosphere.RipplesSpawned == 0) || (wantGlitch && atmosphere.Glitches == 0))))
                yield return null;
            float gameSeconds = Time.time - gameStart;
            int particles = 0, backdrops = 0;
            foreach (FloorAtmosphereData.Particles p in data.particles)
                particles += p.sprites.Count > 0 ? p.count : 0;
            foreach (FloorAtmosphereData.Backdrop b in data.backdrops)
                backdrops += b.sprites.Count > 0 ? b.count : 0;
            check(atmosphere.ParticleCount == particles && particles > 0,
                $"{tag} atmosphere: {atmosphere.ParticleCount} particles ({string.Join(", ", data.particles.ConvertAll(p => p.name))})");
            check(atmosphere.BackdropCount == backdrops && backdrops > 0,
                $"{tag} atmosphere: {atmosphere.BackdropCount} backdrop pieces ({string.Join(", ", data.backdrops.ConvertAll(b => b.name))})");
            check(atmosphere.BackingCount == generator.AllRooms.Count, $"{tag} atmosphere: every room has a backing ({atmosphere.BackingCount})");
            GoldenTree(tag, data);
            FloatingWords(tag, data, atmosphere);
            if (data.ripples != null && data.ripples.perSecond > 0f)
                check(atmosphere.RipplesSpawned > 0,
                    $"{tag} atmosphere: ripples ({atmosphere.RipplesSpawned} in {gameSeconds:0.0} s of game time; last in {atmosphere.LastRippleRoom}; " +
                    $"{atmosphere.RippleRoomMisses} due with no room in view; time scale {Time.timeScale:0.##}, camera at " +
                    $"{(Camera.main != null ? (Vector2)Camera.main.transform.position : Vector2.zero)})");
            if (data.glitch != null && data.glitch.perSecond > 0f)
                check(atmosphere.Glitches > 0, $"{tag} atmosphere: stitched tiles glitch ({atmosphere.Glitches})");
            if (data.neonFlicker > 0f)
                check(atmosphere.NeonCount > 0, $"{tag} atmosphere: {atmosphere.NeonCount} neon lights can flicker ({atmosphere.NeonCuts} cuts so far)");
        }

        /// <summary>
        /// Look pass 3 item 4: Godrick's throne, its dais and braziers all stand (S9: the throne was in front of the doorway
        /// and only the flat dais was left), the big glued statues line the walls, and warm light pools fill the hall.
        /// </summary>
        private void ThroneHall(string tag, FloorDressingData data, RoomDressing dressing)
        {
            var lost = new System.Collections.Generic.List<string>();
            int skippedStatues = 0;
            foreach (string name in dressing.LandmarkSkipped)
            {
                if (name.StartsWith("Throne") || name.StartsWith("Dais") || name.StartsWith("Brazier") || name == "Crown")
                    lost.Add(name);
                if (name == "Statue")
                    skippedStatues++;
            }
            int bigStatues = data.landmark.FindAll(p => p.name == "Statue" && p.scale.x >= 1.5f).Count;
            int pools = 0;
            foreach (Light2D l in dressing.LandmarkRoom.GetComponentsInChildren<Light2D>())
                if (l.pointLightOuterRadius >= 5f)
                    pools++;
            check(lost.Count == 0 && bigStatues - skippedStatues >= 16 && pools >= 6,
                $"{tag} maps: the throne, its dais and braziers stand ({(lost.Count == 0 ? "all" : "missing: " + string.Join(", ", lost))}), " +
                $"{bigStatues - skippedStatues} big glued statues along the walls, {pools} warm light pools; facing a way in from the " +
                $"{(dressing.LandmarkMirrored ? "south (mirrored)" : "north")}");
        }

        /// <summary>The dotted-circle cells (S9: on the Data Lake they read as targeting icons).</summary>
        private static bool Dotted(Sprite s) => s != null && (s.name == "kenney_c19_r14" || s.name == "kenney_c24_r14");

        /// <summary>
        /// Look pass 3 item 2: word particles are whole words (no stray single letters) and the ripples are soft rings that
        /// spread and fade, in more than one ring, never the dotted circles.
        /// </summary>
        private void FloatingWords(string tag, FloorAtmosphereData data, Game.Art.Atmosphere atmosphere)
        {
            bool letters = false, words = false;
            foreach (FloorAtmosphereData.Particles p in data.particles)
                if (p.sprites.Count >= 26)
                {
                    words |= p.words.Count > 0;
                    letters |= p.words.Count == 0;
                }
            if (words || letters)
                check(!letters && atmosphere.WordParticles > 0 && atmosphere.ShortestWord >= 2,
                    $"{tag} atmosphere: {atmosphere.WordParticles} whole floating words (shortest {atmosphere.ShortestWord} letters), no single letters");
            if (data.ripples != null && data.ripples.perSecond > 0f)
                check(!Dotted(data.ripples.sprite) && data.ripples.rings >= 2,
                    $"{tag} atmosphere: ripples are {data.ripples.rings} soft rings ({data.ripples.sprite?.name}), not dotted circles");
            WordsOutsideRooms(tag, data, atmosphere);
        }

        /// <summary>
        /// S12 item 7 (S11 playtest): on the Data Lake most floating words stay outside the rooms or along their walls, at
        /// most 3-4 in a room's middle at once, and they're lighter than look pass 3's (dark blue-grey, up to 0.8 alpha).
        /// </summary>
        private void WordsOutsideRooms(string tag, FloorAtmosphereData data, Game.Art.Atmosphere atmosphere)
        {
            FloorAtmosphereData.Particles kept = data.particles.Find(p => p.words.Count > 0 && p.outsideRooms);
            if (data.level == 3 && data.floor == 1)
                check(kept != null, $"{tag} atmosphere: the Data Lake's floating words stay outside the rooms");
            if (kept == null)
                return;
            float outside = atmosphere.WordSightings > 0 ? (float)atmosphere.WordSightingsOutside / atmosphere.WordSightings : 0f;
            check(atmosphere.WordSightings > 0 && outside >= 0.6f && atmosphere.MostWordsInRoom <= 4,
                $"{tag} atmosphere: {outside:P0} of the floating words seen were outside the rooms or along the walls, " +
                $"at most {atmosphere.MostWordsInRoom} in a room's middle at once (cap {kept.maxInRoom})");
            check(Luma(kept.tint) >= 0.4f && kept.alphaMax <= 0.6f,
                $"{tag} atmosphere: floating words are low contrast (tint luma {Luma(kept.tint):0.00}, alpha up to {kept.alphaMax:0.00})");
        }

        /// <summary>
        /// Look pass 3 item 1: the golden tree is small and high, its foot behind the far hills (S9: an ochre mass of blob
        /// tiles over every Elden Necklace room, standing on the top wall).
        /// </summary>
        private void GoldenTree(string tag, FloorAtmosphereData data)
        {
            var tree = data.backdrops.FindAll(b => b.name.StartsWith("Golden tree"));
            if (tree.Count == 0)
                return;
            FloorAtmosphereData.Backdrop hills = data.backdrops.Find(b => b.name == "Far hills");
            float low = float.MaxValue, top = float.MinValue, left = float.MaxValue, right = float.MinValue;
            foreach (FloorAtmosphereData.Backdrop b in tree)
            {
                low = Mathf.Min(low, b.y - b.scale.y * 0.5f);
                top = Mathf.Max(top, b.y + b.scale.y * 0.5f);
                left = Mathf.Min(left, b.x - b.scale.x * 0.5f);
                right = Mathf.Max(right, b.x + b.scale.x * 0.5f);
            }
            bool behind = hills != null && low >= hills.y - hills.scale.y * 0.5f && low <= hills.y + hills.scale.y * 0.5f;
            FloorAtmosphereData.Backdrop trunk = tree.Find(b => b.name == "Golden tree trunk");
            FloorAtmosphereData.Backdrop crown = tree.Find(b => b.name == "Golden tree crown");
            bool darker = trunk != null && crown != null && Luma(trunk.tint) < Luma(crown.tint);
            check(behind && darker && right - left <= 6f && top - low <= 4f && low >= 4.5f,
                $"{tag} atmosphere: golden tree {right - left:0.0} wide, {top - low:0.0} tall, foot at {low:0.00} behind the far hills " +
                $"({(hills != null ? $"{hills.y - hills.scale.y * 0.5f:0.00}-{hills.y + hills.scale.y * 0.5f:0.00}" : "missing")}), trunk and branches darker than the canopy");
        }

        /// <summary>
        /// Item 11, after the full run: death bursts, hit sparks, muzzle flashes and dash afterimages were played, scenes
        /// faded in and out, the camera leads the movement, enemies flash when hit.
        /// </summary>
        public void Feel(string tag)
        {
            check(FeelEffects.Bursts > 0 && FeelEffects.Sparks > 0,
                $"{tag} feel: {FeelEffects.Bursts} death bursts, {FeelEffects.Sparks} hit sparks");
            check(FeelEffects.MuzzleFlashes > 0, $"{tag} feel: {FeelEffects.MuzzleFlashes} muzzle flashes");
            check(FeelEffects.Afterimages > 0, $"{tag} feel: {FeelEffects.Afterimages} dash afterimages");
            var fader = Game.Meta.SceneFader.Instance;
            check(fader != null && fader.FadeIns > 0 && fader.FadeOuts > 0 && !fader.Fading,
                $"{tag} feel: scene fades ({fader?.FadeIns} in, {fader?.FadeOuts} out, alpha {fader?.Alpha:0.00})");
            var follow = UnityEngine.Object.FindAnyObjectByType<Game.Player.CameraFollow>();
            check(follow == null || follow.MoveLookAhead > 0f, $"{tag} feel: the camera leads the movement ({follow?.MoveLookAhead})");
            int noFlash = 0;
            foreach (Game.Enemies.EnemyBase enemy in UnityEngine.Object.FindObjectsByType<Game.Enemies.EnemyBase>())
                if (enemy.GetComponentInChildren<DamageFlash>() == null)
                    noFlash++;
            log($"{tag} feel: {FeelEffects.FlashesAdded} hit flashes added at runtime; {noFlash} live enemies without one");
        }

        /// <summary>Item 12: a story scene has its place's look (lights, post) and motes.</summary>
        public void Place(string tag, string key, bool skyline = false)
        {
            var lighting = UnityEngine.Object.FindAnyObjectByType<LevelLighting>();
            check(lighting != null && lighting.Look != null && lighting.Look.name == $"LevelLook_{key}" && lighting.Profile != null,
                $"{tag} look: {(lighting != null && lighting.Look != null ? lighting.Look.name : "no LevelLighting")}");
            Camera camera = Camera.main;
            var data = camera != null ? camera.GetComponent<UniversalAdditionalCameraData>() : null;
            check(data != null && data.renderPostProcessing, $"{tag} look: camera renders post-processing");
            int points = 0;
            foreach (Light2D l in UnityEngine.Object.FindObjectsByType<Light2D>())
                if (l.lightType == Light2D.LightType.Point)
                    points++;
            var atmosphere = UnityEngine.Object.FindAnyObjectByType<Atmosphere>();
            check(atmosphere != null && atmosphere.Current != null && atmosphere.ParticleCount > 0,
                $"{tag} look: {points} point lights, {(atmosphere != null ? atmosphere.ParticleCount : 0)} motes");
            if (skyline)
                WorldSkylines(tag);
        }

        /// <summary>Look pass 2 item F: the scene's skyline is the shared one, built with buildings and a few windows.</summary>
        private void WorldSkylines(string tag)
        {
            WorldSkyline[] all = UnityEngine.Object.FindObjectsByType<WorldSkyline>();
            bool ok = all.Length > 0;
            foreach (WorldSkyline s in all)
                ok &= s.Data != null && s.Buildings > 0 && s.Windows > 0;
            check(ok, $"{tag} skyline: {all.Length} shared skyline(s), {(all.Length > 0 ? all[0].Buildings : 0)} buildings, {(all.Length > 0 ? all[0].Windows : 0)} windows ({(all.Length > 0 && all[0].Data != null ? all[0].Data.name : "no data")})");
        }

        /// <summary>Item 12: the title's skyline is built and animates (drifts, blinks).</summary>
        public IEnumerator TitleSkyline(string tag)
        {
            var skyline = UnityEngine.Object.FindAnyObjectByType<Game.UI.TitleSkyline>();
            check(skyline != null && skyline.Buildings > 0 && skyline.Windows > 0 && skyline.RainDrops > 0 && skyline.Data != null,
                $"{tag} skyline: {skyline?.Buildings} buildings, {skyline?.Windows} windows, {skyline?.RainDrops} rain drops, shared style {(skyline != null && skyline.Data != null ? skyline.Data.name : "missing")}");
            if (skyline == null)
                yield break;
            // S8 build 2: rain and buildings behind the whole menu, and the skyline stays under the lowest button.
            var rt = (RectTransform)skyline.transform;
            float lowestButton = float.MaxValue;
            var corners = new Vector3[4];
            if (rt.parent != null)
                foreach (UnityEngine.UI.Button b in rt.parent.GetComponentsInChildren<UnityEngine.UI.Button>(false))
                {
                    ((RectTransform)b.transform).GetWorldCorners(corners);
                    lowestButton = Mathf.Min(lowestButton, rt.InverseTransformPoint(corners[0]).y - rt.rect.yMin);
                }
            check(rt.GetSiblingIndex() == 0 && lowestButton < float.MaxValue && skyline.TallestTop < lowestButton,
                $"{tag} skyline: behind the whole menu (sibling {rt.GetSiblingIndex()}), tallest top {skyline.TallestTop:0} px under the lowest button ({lowestButton:0} px)");
            float before = skyline.FarOffset;
            float end = Time.realtimeSinceStartup + 2.5f;
            while (Time.realtimeSinceStartup < end)
                yield return null;
            check(!Mathf.Approximately(before, skyline.FarOffset) && skyline.Blinks > 0,
                $"{tag} skyline: drifts ({before:0} -> {skyline.FarOffset:0}) and windows blink ({skyline.Blinks})");
        }

        /// <summary>Item 12: each speaker's lines came in their own box colours (ASSIST, Daniel, system text).</summary>
        public void SpeakerColors(string tag)
        {
            var runner = UnityEngine.Object.FindAnyObjectByType<Game.Story.DialogueRunner>();
            Game.Story.SpeakerStyleData styles = runner != null ? runner.SpeakerStyles : null;
            check(styles != null && styles.styles.Count > 0, $"{tag} speakers: the dialogue box has speaker styles");
            if (styles == null)
                return;
            Color? assist = null, daniel = null;
            foreach (string speaker in new[] { "ASSIST", "4471", "system" })
            {
                var style = styles.For(speaker);
                int i = StorySmokeChecks.Shown.FindIndex(l => l.Speaker == speaker && !l.Card);
                if (style == null || i < 0)
                {
                    check(false, $"{tag} speakers: {speaker} has a style and a line shown");
                    continue;
                }
                Color box = StorySmokeChecks.Shown[i].Box;
                check(Same(box, style.box), $"{tag} speakers: {speaker}'s box is {box} (style {style.box})");
                if (speaker == "ASSIST") assist = box;
                if (speaker == "4471") daniel = box;
            }
            check(assist.HasValue && daniel.HasValue && !Same(assist.Value, daniel.Value), $"{tag} speakers: ASSIST and Daniel look different");
        }

        private static bool Same(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < 0.01f && Mathf.Abs(a.g - b.g) < 0.01f && Mathf.Abs(a.b - b.b) < 0.01f && Mathf.Abs(a.a - b.a) < 0.01f;

        /// <summary>
        /// Moves the camera onto a room for a screenshot, then gives it back to the player. With withPlayer (look pass 2:
        /// landmark shots), the player stands in the room for the shot: his colliders are off meanwhile, so no room is
        /// entered, nothing locks and the minimap doesn't change; then he's put back where he was.
        /// </summary>
        public static IEnumerator Peek(Room room, string shot, bool withPlayer = false, Vector2 focus = default)
        {
            Camera camera = Camera.main;
            if (camera == null || room == null)
                yield break;
            if (withPlayer && ShotsOn && PlayerLocator.Player != null)
            {
                yield return PeekWithPlayer(camera, room, shot, focus);
                yield break;
            }
            var follow = camera.GetComponent<Game.Player.CameraFollow>();
            var snap = camera.GetComponent<Game.Player.CameraRoomSnap>();
            bool followOn = follow != null && follow.enabled, snapOn = snap != null && snap.enabled;
            if (follow != null) follow.enabled = false;
            if (snap != null) snap.enabled = false;
            Vector3 before = camera.transform.position;
            Vector3 at = room.transform.TransformPoint(focus);
            camera.transform.position = new Vector3(at.x, at.y, before.z);
            yield return null;
            yield return null;
            yield return PlaytestSmokeTest.Screenshot(shot);
            camera.transform.position = before;
            if (follow != null) follow.enabled = followOn;
            if (snap != null) snap.enabled = snapOn;
        }
        /// <summary>
        /// Look pass 3 item 5: the player walks with a cycle (walked a few steps here) and casts a shadow; every live enemy
        /// has its own walk/breath, shadow and spawn-in.
        /// </summary>
        public IEnumerator Characters(string tag)
        {
            GameObject player = PlayerLocator.Player;
            CharacterLook look = player != null ? player.GetComponent<CharacterLook>() : null;
            check(look != null && look.FrameCount >= 5,
                $"{tag} characters: the player has walk frames ({(look != null ? look.FrameCount : 0)})");
            check(look != null && look.Shadow != null && look.Shadow.enabled && look.Shadow.transform.position.y < player.transform.position.y,
                $"{tag} characters: the player has a shadow under his feet");
            if (look != null)
            {
                // A few small steps left and right, the way he walks (a jump of a room or more isn't a walk).
                var body = player.GetComponent<Rigidbody2D>();
                Vector2 start = body != null ? body.position : (Vector2)player.transform.position;
                float end = Time.realtimeSinceStartup + 0.9f;
                for (int i = 0; Time.realtimeSinceStartup < end; i++)
                {
                    Place(player, body, start + Vector2.right * (0.6f * Mathf.Sin(i * 0.12f)));
                    yield return null;
                }
                Place(player, body, start);
                check(look.FramesShown >= 4, $"{tag} characters: the player's walk cycle shows its frames ({look.FramesShown})");
            }

            int enemies = 0, looked = 0, shadows = 0;
            foreach (Game.Enemies.EnemyBase enemy in UnityEngine.Object.FindObjectsByType<Game.Enemies.EnemyBase>())
            {
                if (enemy is Game.Bosses.IPhasedBoss)
                    continue;
                enemies++;
                if (!enemy.TryGetComponent(out CharacterLook e) || e.FrameCount < 5)
                    continue;
                looked++;
                if (e.Shadow != null)
                    shadows++;
            }
            check(enemies > 0 && looked == enemies && shadows == enemies,
                $"{tag} characters: {enemies} enemies, {looked} animated, {shadows} with shadows");
            check(CharacterLook.SpawnIns >= enemies, $"{tag} characters: enemies spawned in ({CharacterLook.SpawnIns} spawn-ins)");
        }

        /// <summary>
        /// Look pass 3 item 6: the boss is a presence. Phase 1: glow and light (Adam bigger), or ASSIST's aura and pulse.
        /// Phase 2: Adam's implant and Godrick's dragon head are on and big enough to see. Late in the fight (after): ASSIST
        /// glitches, and more often than at full HP.
        /// </summary>
        public void Boss(string tag, GameObject boss, int phase)
        {
            var p = boss != null ? boss.GetComponent<BossPresence>() : null;
            check(p != null, $"{tag} boss presence: {(boss != null ? boss.name : "no boss")} has a BossPresence");
            if (p == null)
                return;
            bool assist = boss.GetComponent<Game.Bosses.AssistBoss>() != null;
            bool adam = boss.GetComponent<Game.Bosses.AdamSmashedBoss>() != null;
            var look = boss.GetComponent<CharacterLook>();
            if (phase == 1)
            {
                check(look != null && look.Shadow != null, $"{tag} boss presence: a shadow under it");
                if (assist)
                    check(p.HasAura && p.GlitchGap > 0f, $"{tag} boss presence: ASSIST has a dark aura and glitches (gap {p.GlitchGap:0.00}s)");
                else
                    check(p.Glowing && p.HasLight, $"{tag} boss presence: it glows (glow {p.Glowing}, light {p.HasLight})");
                if (adam)
                    check(p.BodyScale > 1.1f && p.DrawnHeight >= 2.8f, $"{tag} boss presence: Adam Smashed drawn bigger ({p.DrawnHeight:0.0} tall)");
            }
            else if (phase == 2 && !assist)
                check(p.PieceShown && p.PieceSize >= 0.6f,
                    $"{tag} boss presence: phase 2 piece on ({(adam ? "implant" : "dragon head")}, {p.PieceSize:0.00} tall)");
            else if (phase == 3 && assist)
                check(p.Glitches >= 2 && p.GlitchGap < 2f,
                    $"{tag} boss presence: ASSIST glitches more as it's hurt ({p.Glitches} flickers, every {p.GlitchGap:0.00}s now)");
        }

        /// <summary>
        /// Look pass 3 item 7: motion everywhere. Every fire in the dressing flickers with its light, neon letters stutter,
        /// the Site of Lace pulses, a message on the ground glows softly and a note of 4472's sways.
        /// </summary>
        private void Motion(string tag, int level, FloorDressingData data)
        {
            int fires = 0, flickering = 0, withLight = 0, neonPieces = 0;
            foreach (IdleMotion m in IdleMotion.Live)
            {
                if (m == null || m.GetComponentInParent<DressingRoot>() == null)
                    continue;
                if (m.Motion == IdleMotion.Kind.Flame)
                {
                    flickering++;
                    if (m.Lamp != null)
                        withLight++;
                }
                if (m.Motion == IdleMotion.Kind.Neon)
                    neonPieces++;
            }
            foreach (SpriteRenderer sr in UnityEngine.Object.FindObjectsByType<SpriteRenderer>())
                if (sr.GetComponentInParent<DressingRoot>() != null && IsFire(sr.name))
                    fires++;
            check(fires == 0 || flickering == fires,
                $"{tag} motion: every fire flickers ({flickering} of {fires}, {withLight} with their light)");
            // S15: only where neon is sure to be there (the landmark's, or an every-floor group's such as Arasnacka's company
            // sign). A neon group that is just one weighted pick may not come up, and S14 failed on that dice roll.
            if (level == 1 && (data.landmark.Exists(p => p.motion == IdleMotion.Kind.Neon) ||
                               data.groups.Exists(g => g.everyFloor && g.pieces.Exists(p => p.motion == IdleMotion.Kind.Neon))))
                check(neonPieces > 0, $"{tag} motion: neon letters flicker ({neonPieces})");
            if (level == 2 && data.floor == 1)
            {
                bool lace = false;
                foreach (IdleMotion m in IdleMotion.Live)
                    if (m != null && m.Motion == IdleMotion.Kind.Pulse && (m.name == "Lace" || m.name == "Glow ring"))
                        lace = true;
                check(lace, $"{tag} motion: the Site of Lace pulses");
            }
            int readables = 0, moving = 0;
            foreach (Game.Story.Readable r in UnityEngine.Object.FindObjectsByType<Game.Story.Readable>())
            {
                if (r.GetComponent<SpriteRenderer>() == null || !(r.name.StartsWith("GroundMessage") || r.name.StartsWith("FixedMessage") || r.name.StartsWith("Note4472")))
                    continue;
                readables++;
                if (r.TryGetComponent(out IdleMotion m) && (m.Motion == IdleMotion.Kind.Sway ||
                                                            m.Motion == IdleMotion.Kind.Glow && m.SoftGlow != null))
                    moving++;
            }
            if (readables > 0)
                check(moving == readables, $"{tag} motion: messages glow and notes stir ({moving} of {readables})");
        }

        private static bool IsFire(string name) =>
            name == "Campfire" || name == "Fire core" || name == "Brazier fire" || name == "Torch" || name == "Candelabra";

        /// <summary>
        /// S10: the apartment window shows the city: low silhouettes with sky above them, a strong orange glow at the
        /// horizon, and nothing but thin frames over it.
        /// </summary>
        public void HubWindow(string tag)
        {
            WorldSkyline window = null;
            foreach (WorldSkyline s in UnityEngine.Object.FindObjectsByType<WorldSkyline>())
                if (s.name == "WindowSkyline")
                    window = s;
            bool covered = false;
            foreach (SpriteRenderer sr in UnityEngine.Object.FindObjectsByType<SpriteRenderer>())
                if (sr.name == "Window" && sr.drawMode == SpriteDrawMode.Tiled)
                    covered = true; // the old tiled window sprite (a solid block over each pane)
            check(window != null && window.Buildings > 0 && window.BottomGlow >= 0.5f && window.TallestTop <= window.Height * 0.95f && !covered,
                $"{tag} window: the city shows ({(window != null ? window.Buildings : 0)} buildings, glow {(window != null ? window.BottomGlow : 0f):0.00} at " +
                $"the horizon, tallest {(window != null ? window.TallestTop : 0f):0.00} of {(window != null ? window.Height : 0f):0.00}; " +
                $"{(covered ? "covered by the tiled window sprite" : "thin frames only")})");
        }

        /// <summary>
        /// S19 item 5: the Opening is his apartment at night, not placeholder shapes: the window shows the city (buildings,
        /// the glow at the horizon, sky above them), the room is lit by the window, the monitor and the lamps (4+ point
        /// lights), it's furnished (many sprites), and the screen and lamps breathe.
        /// </summary>
        public void OpeningRoom(string tag)
        {
            WorldSkyline window = null;
            foreach (WorldSkyline s in UnityEngine.Object.FindObjectsByType<WorldSkyline>())
                if (s.name == "WindowSkyline")
                    window = s;
            int points = 0;
            foreach (Light2D l in UnityEngine.Object.FindObjectsByType<Light2D>())
                if (l.lightType == Light2D.LightType.Point)
                    points++;
            int sprites = UnityEngine.Object.FindObjectsByType<SpriteRenderer>().Length;
            int moving = UnityEngine.Object.FindObjectsByType<IdleMotion>().Length;
            bool city = window != null && window.Buildings > 0 && window.BottomGlow >= 0.4f && window.TallestTop <= window.Height * 0.95f;
            check(city && points >= 4 && sprites >= 150 && moving >= 3,
                $"{tag} room: his apartment at night - window city {(window != null ? $"{window.Buildings} buildings, glow {window.BottomGlow:0.00}, tallest {window.TallestTop:0.00} of {window.Height:0.00}" : "missing")}; " +
                $"{points} point lights (want 4+), {sprites} sprites (want 150+), {moving} glowing things (want 3+)");
        }

        /// <summary>Look pass 3 item 7: the things he can use in the apartment breathe a soft glow.</summary>
        public void HubMotion(string tag)
        {
            int glowing = 0;
            foreach (IdleMotion m in IdleMotion.Live)
                if (m != null && m.Motion == IdleMotion.Kind.Glow && m.SoftGlow != null && m.SoftGlow.enabled)
                    glowing++;
            check(glowing >= 3, $"{tag} motion: the desk screen, terminal, laptop and friends glow softly ({glowing})");
        }

        /// <summary>
        /// Look pass 3 item 8 (over the whole run): credits came in as coins that landed, with "+N"; every upgrade picked
        /// and fragment taken burst into sparkles; cards, fragments and pickups popped in.
        /// </summary>
        public void Rewards(string tag)
        {
            check(RewardEffects.CoinBursts > 0 && RewardEffects.CoinsLanded >= RewardEffects.CoinBursts * 2,
                $"{tag} rewards: {RewardEffects.CoinBursts} coin bursts, {RewardEffects.CoinsLanded} coins landed (last +{RewardEffects.LastPopup})");
            check(RewardEffects.UpgradeBursts > 0, $"{tag} rewards: upgrades picked burst into sparkles ({RewardEffects.UpgradeBursts})");
            int fragments = Game.Meta.RunStats.Current != null ? Game.Meta.RunStats.Current.FragmentsCollected : 0;
            if (fragments > 0)
                check(RewardEffects.FragmentBursts > 0, $"{tag} rewards: fragments taken burst into sparkles ({RewardEffects.FragmentBursts})");
            check(PopIn.Pops > 0, $"{tag} rewards: cards, fragments and pickups popped in ({PopIn.Pops})");
        }

        /// <summary>
        /// S10: the upgrade cards (they pop in while the game is paused) are at full size and clickable a second after the
        /// screen opened: each active card is settled at scale 1, its button interactable, and a pointer at its centre hits it.
        /// </summary>
        public void UpgradeCards(string tag, Game.UI.UpgradeScreen screen)
        {
            int cards = 0, full = 0, clickable = 0;
            var events = UnityEngine.EventSystems.EventSystem.current;
            var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
            foreach (Game.UI.UpgradeChoiceView card in screen.GetComponentsInChildren<Game.UI.UpgradeChoiceView>())
            {
                if (!card.isActiveAndEnabled)
                    continue;
                cards++;
                var pop = card.GetComponent<PopIn>();
                bool settled = (pop == null || pop.Settled) && Vector3.Distance(card.transform.localScale, Vector3.one) < 0.01f; // built at scale 1
                if (settled)
                    full++;
                var rect = (RectTransform)card.transform;
                Canvas canvas = card.GetComponentInParent<Canvas>().rootCanvas;
                Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                Vector2 point = RectTransformUtility.WorldToScreenPoint(cam, rect.TransformPoint(rect.rect.center));
                hits.Clear();
                if (events != null)
                    events.RaycastAll(new UnityEngine.EventSystems.PointerEventData(events) { position = point }, hits);
                bool hit = hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(card.transform);
                if (settled && card.Button != null && card.Button.interactable && hit)
                    clickable++;
            }
            check(cards > 0 && full == cards && clickable == cards,
                $"{tag} upgrade screen: {cards} cards, {full} at full size, {clickable} clickable a second after it opened");
        }

        private static bool ShotsOn => Array.IndexOf(Environment.GetCommandLineArgs(), "-smokeshots") >= 0 && !Application.isBatchMode;

        private static IEnumerator PeekWithPlayer(Camera camera, Room room, string shot, Vector2 focus)
        {
            GameObject player = PlayerLocator.Player;
            var body = player.GetComponent<Rigidbody2D>();
            var colliders = new System.Collections.Generic.List<Collider2D>();
            foreach (Collider2D c in player.GetComponentsInChildren<Collider2D>())
                if (c.enabled)
                {
                    c.enabled = false;
                    colliders.Add(c);
                }
            var follow = camera.GetComponent<Game.Player.CameraFollow>();
            var snap = camera.GetComponent<Game.Player.CameraRoomSnap>();
            bool followOn = follow != null && follow.enabled, snapOn = snap != null && snap.enabled;
            if (follow != null) follow.enabled = false;
            if (snap != null) snap.enabled = false;
            Vector3 cameraHome = camera.transform.position;
            Vector3 home = player.transform.position;

            Vector2 centre = room.transform.TransformPoint(focus); // look pass 3: a landmark's focus (Godrick's throne end)
            Vector2 spot = centre;
            foreach (Vector2 offset in new[] { new Vector2(0f, -2f), new Vector2(1.5f, -2f), new Vector2(-1.5f, -2f), new Vector2(0f, -1f),
                         Vector2.zero, new Vector2(2f, 0f), new Vector2(-2f, 0f), new Vector2(0f, 2f) })
                if (RoomReachability.Reaches(room, centre + offset, 0.45f))
                {
                    spot = centre + offset;
                    break;
                }
            Place(player, body, spot);
            camera.transform.position = new Vector3(centre.x, centre.y, cameraHome.z);
            if (Time.timeScale > 0f)
                yield return new WaitForFixedUpdate(); // never while paused (it would wait forever)
            yield return null;
            yield return null;
            yield return PlaytestSmokeTest.Screenshot(shot);

            Place(player, body, home);
            camera.transform.position = cameraHome;
            if (Time.timeScale > 0f)
                yield return new WaitForFixedUpdate(); // never while paused (it would wait forever)
            foreach (Collider2D c in colliders)
                if (c != null)
                    c.enabled = true;
            if (follow != null) follow.enabled = followOn;
            if (snap != null) snap.enabled = snapOn;
        }

        private static void Place(GameObject player, Rigidbody2D body, Vector2 at)
        {
            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
                body.position = at;
            }
            player.transform.position = new Vector3(at.x, at.y, player.transform.position.z);
            Physics2D.SyncTransforms();
        }
    }
}