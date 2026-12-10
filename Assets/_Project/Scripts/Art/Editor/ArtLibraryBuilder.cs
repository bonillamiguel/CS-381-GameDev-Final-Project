using System.Collections.Generic;
using System.Linq;
using Game.Tools.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Game.Art.EditorTools
{
    /// <summary>
    /// Tools > Art > Create Art Library. Creates Data/Art/ArtLibrary.asset with the default art: cells of the Kenney
    /// 1-Bit Pack sheet (KenneyPack.Cell) tinted with each place's palette (docs/art.md has the same table, with
    /// readability rules). Create-only like the other builders: keys missing from the asset are added, existing entries
    /// (someone's swapped-in art) are kept. Tools > Playtest > Reset Assets to Defaults puts these defaults back.
    /// </summary>
    public static class ArtLibraryBuilder
    {
        public const string LibraryPath = "Assets/_Project/Data/Art/ArtLibrary.asset";

        /// <summary>One default entry: a sheet cell (column, row; -1 = no sprite, or the placeholder shape) and a tint.</summary>
        private readonly struct Default
        {
            public readonly string Key;
            public readonly int Column, Row;
            public readonly PlaceholderShape? Placeholder;
            public readonly Color Tint;
            public readonly bool FlipX;
            public readonly string Note;

            public Default(string key, int column, int row, Color tint, string note, bool flipX = false, PlaceholderShape? placeholder = null)
            {
                Key = key; Column = column; Row = row; Tint = tint; Note = note; FlipX = flipX; Placeholder = placeholder;
            }
        }

        private static Default D(string key, int column, int row, Color tint, string note, bool flipX = false) =>
            new Default(key, column, row, tint, note, flipX);
        private static Default C(string key, Color tint, string note) => new Default(key, -1, -1, tint, note);
        private static Default P(string key, PlaceholderShape shape, Color tint, string note) => new Default(key, -1, -1, tint, note, false, shape);
        private static Color Rgb(float r, float g, float b, float a = 1f) => new Color(r, g, b, a);

        // Readability colours, the same on every level (docs/art.md).
        public static readonly Color PlayerGreen = Rgb(0.25f, 1f, 0.4f);   // brightest, most saturated thing on screen
        public static readonly Color PlayerShot = Rgb(0.7f, 1f, 0.45f);    // player projectiles: pale lime
        public static readonly Color EnemyShot = Rgb(1f, 0.55f, 0.12f);    // every enemy projectile: orange
        public static readonly Color TelegraphRed = Rgb(1f, 0.12f, 0.12f, 0.55f); // every enemy telegraph
        public static readonly Color RewardGold = Rgb(1f, 0.9f, 0.45f);    // pickups and fragments

        private static IEnumerable<Default> Defaults()
        {
            // ---- Readability (every level) ----
            yield return D("player.body", 25, 0, PlayerGreen, "Player (Employee 4471): plain human");
            yield return D("player.gun", 37, 9, Rgb(0.8f, 1f, 0.85f), "Player's held weapon on the aim pivot: tint for every weapon; the sprite comes from weapon.*.held", flipX: true);
            yield return D("weapon.debugger.held", 37, 9, Color.white, "Debugger, held: pistol (drawn pointing left). Only sprite and flip are used (tint: player.gun)", flipX: true);
            yield return D("weapon.knives.held", 35, 6, Color.white, "Mantis Butter Knives, held: knife. Only sprite and flip are used");
            yield return D("weapon.noonveil.held", 36, 9, Color.white, "Noonveil, held: sword (same as its pickup). Only sprite and flip are used");
            yield return D("player.bullet", 42, 2, PlayerShot, "Debugger bullets: bullet pointing right");
            yield return P("player.wave", PlaceholderShape.Slash, Rgb(0.75f, 1f, 0.6f, 0.9f),
                "Noonveil's Noonlight wave: placeholder crescent kept (the pack's crescents are diagonal and projectiles turn to face +X)");
            yield return C("outline", Rgb(0.03f, 0.03f, 0.05f, 0.85f), "Dark outline around the player, enemies and bosses");
            yield return C("telegraph", TelegraphRed, "Every enemy telegraph and spawn warning (alpha pulses)");
            yield return D("enemy.bullet", 43, 12, EnemyShot, "Enemy bullets (Level 1 enemies, Adam Smashed, turrets): orb");
            yield return D("pickup.noonveil", 36, 9, RewardGold, "Noonveil weapon pickup (Level 2 start room): sword");
            yield return D("pickup.ring", 39, 13, Rgb(1f, 0.9f, 0.45f, 0.5f), "Ring under weapon pickups");
            yield return C("pickup.glow", Rgb(1f, 0.9f, 0.45f, 0.5f), "Pulsing halo of pickups");
            yield return D("fragment", 32, 10, RewardGold, "Fragment floating in fragment rooms: gem");
            yield return C("fragment.glow", Rgb(1f, 0.9f, 0.45f, 0.55f), "Pulsing halo of fragments");
            yield return D("door.icon.combat", 30, 11, Rgb(0.92f, 0.9f, 0.85f, 0.95f), "Door icon: combat room behind (crossed swords)");
            yield return D("door.icon.fragment", 32, 10, Rgb(1f, 0.9f, 0.45f, 0.95f), "Door icon: fragment room behind (gem)");
            yield return D("door.icon.boss", 34, 12, Rgb(0.85f, 0.4f, 1f, 0.95f), "Door icon: boss room behind (skull)");
            yield return D("door.icon.exit", 2, 6, Rgb(0.45f, 1f, 0.75f, 0.95f), "Door icon: the exit room behind, the way to the next floor (stairs)");
            yield return D("door.icon.shop", 35, 16, Rgb(1f, 0.85f, 0.3f, 0.95f), "Door icon: a shop room behind (dollar sign; stretch #9)");
            yield return D("door.icon.elite", 43, 2, Rgb(1f, 0.75f, 0.2f, 1f), "Door icon: an elite combat room behind (crown; stretch #9)");
            yield return D("shop.kiosk", 40, 4, Rgb(1f, 0.85f, 0.3f), "The shop in a shop room (coin stack; stretch #9)");
            yield return D("floor.exit", 2, 6, Rgb(0.45f, 1f, 0.75f), "The way down in a room floor's exit room: stairs, mint (no enemy or reward uses it)");
            yield return C("floor.exit.glow", Rgb(0.45f, 1f, 0.75f, 0.45f), "Pulsing halo of the floor exit");
            yield return D("elite.marker", 39, 13, Rgb(1f, 0.82f, 0.2f, 0.95f), "Gold ring around elite enemies");
            yield return D("story.message", 33, 15, Rgb(1f, 0.68f, 0.3f), "A message an old player left on the ground (Elden Necklace): scroll, warm orange");
            yield return C("story.message.glow", Rgb(1f, 0.6f, 0.2f, 0.45f), "Faint glow of a ground message");
            yield return D("story.note", 34, 15, Rgb(0.75f, 0.95f, 1f), "One of Employee 4472's notes: a folded receipt, pale cyan");
            yield return C("story.note.glow", Rgb(0.5f, 0.9f, 1f, 0.45f), "Faint glow of a 4472 note");
            yield return D("fx.blast", 27, 12, Color.white, "Explosion / boss impact flash (colour comes from the attack)");

            // ---- Level 1: Cyberjunk 2177 (neon magenta and cyan on near-black). Enemies: magenta/pink, a hue the cyan walls never use ----
            yield return C("l1.void", Rgb(0.04f, 0.03f, 0.07f), "Camera background; shows through the floor pattern");
            yield return D("l1.floor", 19, 12, Rgb(0.13f, 0.06f, 0.17f), "Floor: metal grate, dim magenta");
            yield return D("l1.wall", 5, 13, Rgb(0.16f, 0.5f, 0.58f), "Walls (and sealed doorways): framed panel, cyan");
            yield return D("l1.locked", 16, 5, Rgb(0.45f, 0.92f, 1f), "Locked door: bars, bright cyan (magenta is the enemies' hue)");
            yield return D("l1.enemy.melee", 30, 6, Rgb(0.92f, 0.45f, 0.82f), "Junk Drone: boxy robot");
            yield return D("l1.enemy.ranged", 28, 1, Rgb(0.86f, 0.3f, 0.72f), "Arasucka Security: masked guard");
            yield return D("l1.enemy.ranged.weapon", 37, 9, Rgb(0.98f, 0.62f, 0.88f), "Arasucka's (and the turret's) gun: pistol", flipX: true);
            yield return D("l1.enemy.rusher", 25, 9, Rgb(0.95f, 0.32f, 0.58f), "Mild-strom Brawler: big brawler");
            yield return D("l1.enemy.tank", 26, 4, Rgb(0.72f, 0.3f, 0.88f), "MinTac Officer: helmeted officer");
            yield return C("l1.enemy.tank.shield", Rgb(1f, 0.75f, 0.95f), "MinTac's shield bar (placeholder bar kept)");
            yield return D("l1.enemy.summoner", 31, 1, Rgb(0.95f, 0.55f, 0.92f), "Netstroller: helmet with antenna");
            yield return D("l1.enemy.minion", 36, 13, Rgb(1f, 0.78f, 0.95f), "Pop-up Ad: \"!\" pop-up");
            yield return D("l1.enemy.minion.ranged", 24, 15, Rgb(1f, 0.7f, 0.9f), "Pop-up Banner (ranged minion): long banner bar");
            yield return D("l1.enemy.exploder", 34, 19, Rgb(0.9f, 0.48f, 0.66f), "Flatbread: flat loaf");
            yield return D("l1.enemy.punk", 27, 2, Rgb(1f, 0.38f, 0.62f), "Booster Gang Punk: spiky-haired punk, arms up");
            yield return D("l1.enemy.secdrone", 47, 0, Rgb(0.88f, 0.5f, 0.98f), "Corpo Sec Drone: camera-eye bot");
            yield return D("l1.boss", 24, 9, Rgb(0.88f, 0.32f, 0.72f), "Adam Smashed: hulking hooded heavy");
            yield return D("l1.boss.turret", 28, 9, Rgb(0.8f, 0.42f, 0.86f), "Adam's turret: small sentry robot");

            // ---- Level 2: Elden Necklace (mossy green and muted gold on gray stone). Enemies: spectral blue, not in the walls or floor ----
            yield return C("l2.void", Rgb(0.12f, 0.12f, 0.11f), "Camera background; shows through the floor pattern");
            yield return D("l2.floor", 4, 0, Rgb(0.34f, 0.34f, 0.32f), "Floor: gray cobblestones");
            yield return D("l2.accent", 4, 0, Rgb(0.27f, 0.39f, 0.2f), "Moss patches: the same cobbles, mossy green");
            yield return D("l2.wall", 10, 17, Rgb(0.58f, 0.56f, 0.48f), "Walls (and sealed doorways): stone bricks");
            yield return D("l2.locked", 16, 5, Rgb(0.8f, 0.66f, 0.3f), "Locked door: bars, muted gold");
            yield return D("l2.enemy.rusher", 31, 7, Rgb(0.45f, 0.6f, 0.92f), "Rotten Stray: dog");
            yield return D("l2.enemy.ranged", 29, 6, Rgb(0.72f, 0.82f, 1f), "Lord-Sworn-At Archer: skeleton");
            yield return D("l2.enemy.ranged.weapon", 29, 20, Rgb(0.62f, 0.74f, 1f), "Archer's aim: arrow pointer");
            yield return D("l2.enemy.tank", 27, 3, Rgb(0.42f, 0.52f, 0.88f), "Crucible Night-Shift Knight: knight");
            yield return C("l2.enemy.tank.shield", Rgb(0.75f, 0.85f, 1f), "Knight's shield bar (placeholder bar kept)");
            yield return D("l2.enemy.summoner", 31, 8, Rgb(0.55f, 0.75f, 0.98f), "Spirit Mailer Snail: snail");
            yield return D("l2.enemy.minion", 27, 8, Rgb(0.82f, 0.9f, 1f), "Spirit Letter: ghost");
            yield return D("l2.enemy.minion.ranged", 32, 15, Rgb(0.78f, 0.86f, 1f), "Spirit Postcard (ranged minion): parchment");
            yield return D("l2.enemy.exploder", 40, 11, Rgb(0.5f, 0.66f, 1f), "Leaky Jar: flask");
            yield return D("l2.enemy.soldier", 25, 3, Rgb(0.6f, 0.68f, 0.85f), "Smudged Soldier: helmeted foot soldier");
            yield return C("l2.enemy.soldier.shield", Rgb(0.82f, 0.86f, 0.95f), "Smudged Soldier's shield bar (placeholder bar kept)");
            yield return D("l2.enemy.jellyfish", 25, 8, Rgb(0.7f, 0.82f, 1f), "Spirit Jellyfish: drifting jellyfish");
            yield return D("l2.arrow", 29, 21, EnemyShot, "Archer's arrows");
            yield return D("l2.melinda", 24, 1, Rgb(0.96f, 0.86f, 0.68f), "Melinda: a woman in a hood, waiting at the Site of Lace");
            yield return D("l2.lace", 28, 12, Rgb(1f, 0.84f, 0.42f), "Site of Lace: a small golden glint on the ground");
            yield return D("l2.boss", 30, 8, Rgb(0.55f, 0.62f, 0.95f), "Godrick the Glued: ogre");
            yield return D("l2.boss.limb.1", 41, 0, Rgb(0.45f, 0.55f, 0.85f), "Godrick's glued-on limb 1: glove");
            yield return D("l2.boss.limb.2", 42, 0, Rgb(0.62f, 0.72f, 0.98f), "Godrick's glued-on limb 2: other glove");
            yield return D("l2.boss.limb.3", 39, 0, Rgb(0.5f, 0.58f, 0.8f), "Godrick's glued-on limb 3: greaves");
            yield return D("l2.boss.limb.4", 40, 1, Rgb(0.68f, 0.78f, 1f), "Godrick's glued-on limb 4: boots");
            yield return D("l2.boss.necklace", 43, 7, Rgb(1f, 0.85f, 0.35f), "Godrick's orbiting necklaces");
            yield return D("l2.boss.bullet", 43, 6, EnemyShot, "Godrick's necklace bullets: ring");
            yield return D("l2.boss.fire", 27, 11, EnemyShot, "Godrick's fire breath: burst");

            // ---- Level 3: the Core (white and pale gray, cold blue accent). Enemies: dark violet, not in the walls or floor ----
            yield return C("l3.void", Rgb(0.7f, 0.73f, 0.78f), "Camera background; shows through the floor pattern");
            yield return D("l3.floor", 11, 1, Rgb(0.93f, 0.94f, 0.96f), "Floor: white slabs");
            yield return D("l3.accent", 13, 15, Rgb(0.7f, 0.79f, 0.97f), "Circuit lines: chip, pale cold blue");
            yield return D("l3.wall", 11, 1, Rgb(0.62f, 0.66f, 0.72f), "Walls (and sealed doorways): solid pale gray block");
            yield return D("l3.locked", 16, 5, Rgb(0.3f, 0.5f, 0.95f), "Locked door: bars, cold blue");
            yield return D("l3.enemy.rusher", 35, 10, Rgb(0.48f, 0.22f, 0.68f), "Autocomplete: mouse cursor");
            yield return D("l3.enemy.ranged", 27, 9, Rgb(0.4f, 0.2f, 0.52f), "Suggestion Bot: robot");
            yield return D("l3.enemy.ranged.weapon", 29, 20, Rgb(0.65f, 0.36f, 0.85f), "Suggestion Bot's aim: arrow pointer");
            yield return D("l3.enemy.tank", 26, 3, Rgb(0.32f, 0.14f, 0.42f), "Firewall: grille-faced robot");
            yield return C("l3.enemy.tank.shield", Rgb(0.6f, 0.32f, 0.78f), "Firewall's shield bar (placeholder bar kept)");
            yield return D("l3.enemy.summoner", 29, 7, Rgb(0.44f, 0.24f, 0.58f), "Content Farm: cow");
            yield return D("l3.enemy.minion", 33, 15, Rgb(0.58f, 0.36f, 0.75f), "Listicle: list");
            yield return D("l3.enemy.minion.ranged", 35, 21, Rgb(0.62f, 0.4f, 0.8f), "Clickbait (ranged minion): warning sign");
            yield return D("l3.enemy.exploder", 45, 9, Rgb(0.28f, 0.12f, 0.34f), "Fork Bomb: bomb");
            yield return D("l3.enemy.autocomplete", 35, 10, Rgb(0.4f, 0.22f, 0.66f), "Autocomplete: mouse cursor");
            yield return D("l3.enemy.filter", 37, 3, Rgb(0.34f, 0.14f, 0.44f), "Content Filter: shield with a face");
            yield return C("l3.enemy.filter.shield", Rgb(0.6f, 0.32f, 0.78f), "Content Filter's shield bar (placeholder bar kept)");
            yield return D("l3.enemy.hallucination", 27, 2, Rgb(0.62f, 0.45f, 0.85f), "Hallucination: the Cyberjunk punk, in Core purple (it flickers)");
            yield return D("l3.enemy.captcha", 39, 15, Rgb(0.42f, 0.2f, 0.55f), "CAPTCHA Turret: checkbox");
            yield return D("l3.bullet", 39, 13, EnemyShot, "Suggestion Bot's shots: ring");
            yield return D("l3.boss", 35, 14, Rgb(0.15f, 0.08f, 0.2f),
                "ASSIST: smiling face (the round face is the silhouette; a filled-frame icon tinted this dark reads as a box)");
            yield return D("l3.boss.eye", 27, 20, Rgb(0.9f, 0.5f, 1f), "ASSIST's status light");
            yield return D("l3.boss.bullet", 43, 12, EnemyShot, "ASSIST's bullets: orb");
            yield return D("l3.boss.copied", 42, 2, EnemyShot, "ASSIST's copies of your bullets: your bullet's shape, enemy colour");
            yield return C("l3.player.bullet", Rgb(0.1f, 0.5f, 0.16f), "Your Debugger bullets on the Core: darker green so they read on the white floor");
            yield return C("l3.player.wave", Rgb(0.12f, 0.55f, 0.22f, 0.9f), "Noonveil's wave on the Core: darker green");
            yield return C("l3.boss.partition", Rgb(0.3f, 0.5f, 0.95f, 0.95f), "ASSIST's partition walls");

            // ---- Hub: his apartment (hazy brown-gray, orange glow) ----
            yield return C("hub.void", Rgb(0.3f, 0.27f, 0.25f), "Camera background; shows through the floorboards");
            yield return D("hub.floor", 13, 16, Rgb(0.47f, 0.4f, 0.35f), "Floor: floorboards");
            yield return D("hub.wall", 10, 17, Rgb(0.2f, 0.17f, 0.15f), "Walls: bricks");
            yield return D("hub.window", 17, 7, Rgb(0.16f, 0.12f, 0.1f), "Window frames along the top wall (the glow shows through)");
            yield return C("hub.glow", Rgb(1f, 0.55f, 0.18f), "Orange glow of the data centers outside");
            yield return D("hub.skyline", 3, 21, Rgb(0.1f, 0.08f, 0.08f), "Data-center silhouettes in the window");
            yield return C("hub.haze", Rgb(1f, 0.55f, 0.2f, 0.07f), "Orange haze over the room");
            yield return D("hub.desk", 16, 10, Rgb(0.55f, 0.4f, 0.28f), "Desk (starts a run)");
            yield return D("hub.monitor", 17, 10, Rgb(0.45f, 0.65f, 0.95f), "Monitor on the desk");
            yield return D("hub.terminal", 11, 6, Rgb(0.35f, 0.7f, 0.55f), "Terminal (permanent upgrades)");
            yield return D("hub.bed", 5, 8, Rgb(0.6f, 0.52f, 0.55f), "Bed");
            yield return D("ending.box", 9, 6, Rgb(0.72f, 0.55f, 0.35f), "Ending: the box his desk is cleared into");
            yield return D("ending.reader", 24, 15, Rgb(0.32f, 0.32f, 0.36f), "Ending: the lobby's badge reader");
            yield return D("epilogue.employee", 28, 0, Rgb(0.7f, 0.8f, 0.95f), "Epilogue: Employee 5119 at his old desk");
            yield return D("epilogue.dragon", 28, 8, Rgb(0.78f, 0.74f, 0.68f), "Epilogue: the tiny six-legged dragon scratched into the desk");
            yield return D("frog.frog", 29, 7, Rgb(0.45f, 0.85f, 0.35f), "His old frog game: the frog on its title screen");
            yield return D("hub.fridge", 12, 7, Rgb(0.8f, 0.82f, 0.84f), "Fridge (its door used to have stuff on it)");
            yield return D("hub.drawing", 32, 15, Rgb(1f, 0.84f, 0.5f), "The six-legged dragon drawing taped to the fridge");
            yield return D("hub.dice", 47, 15, Rgb(0.96f, 0.95f, 0.88f), "Grandpa's lucky dice on the desk (a six)");
            yield return D("hub.laptop", 45, 5, Rgb(0.42f, 0.42f, 0.48f), "The old laptop, closed (offline copy of the archive)");
            yield return D("hub.laptop.open", 46, 5, Rgb(0.5f, 0.95f, 0.55f), "The old laptop opened again: the frog game's green glow");

            // ---- Workplace: Archive Division, floor 31 (cold fluorescent gray-blue; nothing personal) ----
            yield return C("work.void", Rgb(0.22f, 0.23f, 0.27f), "Camera background; shows through the carpet");
            yield return D("work.floor", 1, 17, Rgb(0.3f, 0.32f, 0.37f), "Floor: office carpet (fine checker)");
            yield return D("work.wall", 12, 17, Rgb(0.17f, 0.19f, 0.23f), "Walls: plain panels");
            yield return D("work.window", 17, 7, Rgb(0.12f, 0.13f, 0.16f), "Window frames along the top wall");
            yield return C("work.sky", Rgb(0.78f, 0.82f, 0.88f), "Pale morning sky behind the windows");
            yield return D("work.skyline", 3, 21, Rgb(0.42f, 0.45f, 0.52f), "Data centers through the window, by day");
            yield return D("work.desk", 3, 8, Rgb(0.58f, 0.6f, 0.64f), "Identical desks in rows");
            yield return D("work.monitor", 17, 10, Rgb(0.5f, 0.62f, 0.78f), "Monitor on each desk");
            yield return D("work.chair", 11, 9, Rgb(0.33f, 0.35f, 0.42f), "Office chair");
            yield return D("work.coworker", 26, 0, Rgb(0.56f, 0.59f, 0.67f), "A coworker: unfocused, listening to their own ASSIST");
            yield return D("work.cabinet", 12, 8, Rgb(0.45f, 0.47f, 0.52f), "Filing cabinet");
            yield return D("work.plant", 5, 1, Rgb(0.36f, 0.5f, 0.42f), "Office plant (the only living thing, and it's company-issued)");
            yield return D("work.screen", 14, 7, Rgb(0.4f, 0.75f, 0.95f), "Wall screen");
        }

        [MenuItem("Tools/Art/Create Art Library")]
        private static void BuildMenu()
        {
            ArtLibrary library = Build();
            Debug.Log($"[ArtLibraryBuilder] {LibraryPath}: {library.Entries.Count} entries.", library);
        }

        /// <summary>
        /// Tools > Art > Reset Art Library to Defaults: every entry back to the defaults above (asks first), then Apply.
        /// Only the library and the looks Apply writes change; nothing else is reset. Also runnable from the command line:
        /// -executeMethod Game.Art.EditorTools.ArtLibraryBuilder.ResetFromCommandLine
        /// </summary>
        [MenuItem("Tools/Art/Reset Art Library to Defaults")]
        public static void ResetMenu()
        {
            if (EditorAssetUtil.ResetToDefaults("the art library (every sprite and tint)", () => Build()))
                ArtApplier.ApplyAll();
        }

        public static void ResetFromCommandLine()
        {
            int exitCode = 0;
            try
            {
                ResetMenu();
                AssetDatabase.SaveAssets();
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                exitCode = 1;
            }
            EditorApplication.Exit(exitCode);
        }

        /// <summary>The library asset (null if it doesn't exist yet).</summary>
        public static ArtLibrary Load() => AssetDatabase.LoadAssetAtPath<ArtLibrary>(LibraryPath);

        /// <summary>Loads the library, creating it (or adding missing keys) first.</summary>
        public static ArtLibrary LoadOrBuild() => Load() is ArtLibrary lib && Defaults().All(d => lib.Has(d.Key)) ? lib : Build();

        /// <summary>Creates the library or adds the keys it's missing; existing entries are kept unless resetting.</summary>
        public static ArtLibrary Build()
        {
            KenneyPack.Configure();
            var library = EditorAssetUtil.LoadOrCreate<ArtLibrary>(LibraryPath, out bool created);
            var order = new List<string>();
            int added = 0;
            foreach (Default d in Defaults())
            {
                order.Add(d.Key);
                if (library.Has(d.Key) && !created && !EditorAssetUtil.OverwriteExisting)
                    continue;
                Sprite sprite = d.Placeholder.HasValue ? PlaceholderSprites.Get(d.Placeholder.Value)
                    : d.Column >= 0 ? KenneyPack.Cell(d.Column, d.Row) : null;
                if (d.Column >= 0 && sprite == null)
                    Debug.LogWarning($"[ArtLibraryBuilder] No sprite {KenneyPack.CellName(d.Column, d.Row)} for '{d.Key}'.");
                string note = d.Column >= 0 ? $"{d.Note} [Kenney 1-Bit {KenneyPack.CellName(d.Column, d.Row)}]" : d.Note;
                library.Put(new ArtLibrary.Entry(d.Key, sprite, d.Tint, d.FlipX, note));
                added++;
            }
            if (added > 0)
            {
                library.SortBy(order);
                EditorUtility.SetDirty(library);
                AssetDatabase.SaveAssets();
            }
            return library;
        }
    }
}
