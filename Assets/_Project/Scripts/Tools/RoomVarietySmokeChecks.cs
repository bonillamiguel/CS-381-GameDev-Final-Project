using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Combat;
using Game.Core;
using Game.Dungeon;
using Game.Enemies;
using Game.Meta;
using Game.Upgrades;
using Game.UI;
using UnityEngine;

namespace Game.Tools
{
    /// <summary>
    /// The smoke test's shop and elite room checks (stretch #9), on Level 1's first floor. Shop: a side room with its door
    /// icon and kiosk (no fragment), opens paused on entering, sells an upgrade once, refuses a heal at full HP and a buy
    /// with too few credits, heals when hurt, leave() closes it. Elite: one marked combat room (never the first), with more
    /// waves, its bonus credits and an extra upgrade pick. Credits added for the test are taken back afterwards.
    /// </summary>
    public class RoomVarietySmokeChecks
    {
        private readonly Action<bool, string> check;
        private readonly Action<string> log;

        /// <summary>Layouts tried per room floor by the shop sweep (seeds 1 x 7919 .. SweepSeeds x 7919).</summary>
        private const int SweepSeeds = 30;

        /// <summary>
        /// Every room floor of the run (this floor and the ones after it) gets exactly one shop room, whatever the seed:
        /// a spare generator far from the level builds SweepSeeds layouts of each, then is destroyed. It never moves the
        /// player and raises no floor events.
        /// </summary>
        private IEnumerator ShopInEveryLayout(string tag, FloorGenerator live)
        {
            var floors = new List<FloorData>();
            for (FloorData f = live != null ? live.Floor : null; f != null && floors.Count < 12; f = f.NextFloor)
                if (!f.IsBossFloor)
                    floors.Add(f);
            var go = new GameObject("ShopSweep (smoke test)");
            go.SetActive(false);
            go.transform.position = new Vector3(-4000f, -4000f, 0f);
            var spare = go.AddComponent<FloorGenerator>();
            SetField(spare, "generateOnAwake", false);
            SetField(spare, "raiseFloorStarted", false);
            go.SetActive(true);

            int layouts = 0;
            var missing = new List<string>();
            foreach (FloorData f in floors)
                for (int s = 1; s <= SweepSeeds; s++)
                {
                    SetField(spare, "floor", f);
                    SetField(spare, "seed", s * 7919);
                    spare.Generate();
                    layouts++;
                    if (spare.ShopRooms.Count != 1 || spare.ShopRooms[0].Type != RoomType.Shop ||
                        !spare.SideRooms.All(r => r.Type == RoomType.Reward))
                        missing.Add($"{f.name} seed {s * 7919}: {spare.ShopRooms.Count} shops");
                    if (s % 10 == 0)
                        yield return null;
                }
            UnityEngine.Object.Destroy(go);
            yield return null;
            check(floors.Count >= 2 && missing.Count == 0,
                $"{tag} every room floor gets one shop room in every layout ({layouts - missing.Count}/{layouts} layouts over " +
                $"{floors.Count} room floors{(missing.Count > 0 ? "; missing: " + string.Join(", ", missing.Take(5)) : "")})");
        }

        /// <summary>
        /// S5 playtest: after leaving, interact at the kiosk opens the shop again while the player is in the room. At the
        /// kiosk the prompt shows and claims the interact key (the flask doesn't drink); using it opens the same stock,
        /// paused; away from the kiosk the prompt hides.
        /// </summary>
        private IEnumerator KioskReopens(string tag, Room shop, ShopScreen screen, GamepadSmokeChecks gamepad = null)
        {
            var kiosk = shop.GetComponentInChildren<ShopKiosk>();
            GameObject player = PlayerLocator.Player;
            if (kiosk == null || player == null)
            {
                check(false, $"{tag} shop kiosk ({kiosk != null}) and player found");
                yield break;
            }
            bool soldBefore = screen.IsSold(0);
            Teleport(player, (Vector2)kiosk.transform.position + Vector2.down);
            yield return MetaSmokeFlow.WaitFor(() => screen.KioskPromptShown.Length > 0, 2f);
            check(screen.KioskInRange && Game.Player.InteractFocus.Taken && screen.KioskPromptShown.Contains("[E]"),
                $"{tag} at the shop kiosk: '{screen.KioskPromptShown}', E opens the shop, not the flask (focus {Game.Player.InteractFocus.Taken})");
            bool reopened;
            if (gamepad != null)
            {
                // Stretch #10: the real button (Y is Player/Interact on a gamepad).
                gamepad.Plug();
                yield return gamepad.Press(UnityEngine.InputSystem.LowLevel.GamepadButton.North);
                gamepad.Unplug();
                reopened = screen.IsOpen;
                check(reopened, $"{tag} gamepad: Y at the kiosk opens the shop again");
                if (!reopened)
                    reopened = screen.UseKiosk();
            }
            else
            {
                reopened = screen.UseKiosk();
            }
            check(reopened && screen.IsOpen && GamePause.IsPaused && screen.IsSold(0) == soldBefore,
                $"{tag} E at the kiosk opens the shop again with the same stock (first item sold: {screen.IsSold(0)})");
            check(screen.KioskPromptShown.Length == 0, $"{tag} no kiosk prompt over the open shop");
            screen.Leave();
            yield return null;
            Teleport(player, (Vector2)kiosk.transform.position + Vector2.right * 4.5f);
            yield return MetaSmokeFlow.WaitFor(() => screen.KioskPromptShown.Length == 0, 2f);
            check(!screen.KioskInRange && screen.KioskPromptShown.Length == 0 && !screen.IsOpen,
                $"{tag} away from the kiosk: no prompt ('{screen.KioskPromptShown}')");
        }

        private static void Teleport(GameObject player, Vector2 position)
        {
            if (player.TryGetComponent(out Rigidbody2D body))
            {
                body.position = position;
                body.linearVelocity = Vector2.zero;
            }
            player.transform.position = position;
            Physics2D.SyncTransforms();
        }

        private static void SetField(FloorGenerator generator, string field, object value) =>
            typeof(FloorGenerator).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(generator, value);

        public RoomVarietySmokeChecks(Action<bool, string> check, Action<string> log)
        {
            this.check = check;
            this.log = log;
        }

        /// <summary>The floor's shop room: layout, then buying. Call before the floor's upgrades run out.</summary>
        public IEnumerator Shop(string tag, FloorGenerator generator, Action<Room> moveInto, GamepadSmokeChecks gamepad = null)
        {
            Room shop = generator != null && generator.ShopRooms.Count > 0 ? generator.ShopRooms[0] : null;
            check(shop != null && generator.ShopRooms.Count == 1 && shop.Type == RoomType.Shop && generator.AllRooms.Contains(shop) &&
                  generator.SideRooms.All(r => r.Type == RoomType.Reward),
                $"{tag} one shop room off the main path ({generator?.ShopRooms.Count}), fragment rooms unchanged");
            if (shop == null)
                yield break;
            Transform kiosk = shop.transform.Find("ShopKiosk");
            check(kiosk != null && kiosk.TryGetComponent(out SpriteRenderer kioskSprite) && kioskSprite.sprite != null &&
                  shop.GetComponentsInChildren<Game.Art.FragmentVisual>(true).Length == 0,
                $"{tag} the shop has its kiosk and no fragment ({shop.name})");
            var icons = UnityEngine.Object.FindAnyObjectByType<DoorIcons>();
            check(icons != null && icons.CountOf(RoomType.Shop) >= 1, $"{tag} the shop's door is marked ({icons?.CountOf(RoomType.Shop)} icons)");

            var screen = UnityEngine.Object.FindAnyObjectByType<ShopScreen>(FindObjectsInactive.Include);
            Health health = PlayerLocator.PlayerHealth;
            if (screen == null || health == null)
            {
                check(false, $"{tag} shop screen and player found");
                yield break;
            }
            int creditsBefore = SaveSystem.Data.credits;
            SaveSystem.AddCredits(screen.UpgradePrice + screen.HealPrice);
            health.Revive(1f);
            moveInto(shop);
            yield return MetaSmokeFlow.WaitFor(() => screen.IsOpen, 5f);
            check(screen.IsOpen && GamePause.IsPaused && screen.ItemCount >= 2 && screen.IsUpgrade(0) && !screen.IsUpgrade(screen.ItemCount - 1),
                $"{tag} walking in opens the shop, paused ({screen.ItemCount} items: upgrades, then a heal)");
            if (!screen.IsOpen)
            {
                SaveSystem.TrySpend(SaveSystem.Data.credits - creditsBefore);
                yield break;
            }

            // An upgrade: paid for, applied, sold once.
            UpgradeData upgrade = screen.UpgradeAt(0);
            int owned = RunStats.Current.CountOf(upgrade);
            int credits = SaveSystem.Data.credits;
            bool bought;
            if (gamepad != null)
            {
                // Stretch #10: bought with a gamepad (the first item is selected; A submits it).
                gamepad.Plug();
                yield return gamepad.Submit();
                gamepad.Unplug();
                bought = screen.IsSold(0);
                gamepad.UiCheck(bought, $"{tag} gamepad: A buys the selected shop item");
                if (!bought)
                    bought = screen.Buy(0);
            }
            else
            {
                bought = screen.Buy(0);
            }
            check(bought && SaveSystem.Data.credits == credits - screen.PriceAt(0) && screen.PriceAt(0) == screen.UpgradePrice &&
                  RunStats.Current.CountOf(upgrade) == owned + 1 && screen.IsSold(0) && screen.Status.Contains(upgrade.DisplayName),
                $"{tag} shop: bought {upgrade?.DisplayName} for {screen.PriceAt(0)} credits ('{screen.Status}')");
            check(!screen.Buy(0) && SaveSystem.Data.credits == credits - screen.UpgradePrice, $"{tag} shop: a sold item can't be bought again");

            // The heal: refused at full HP, heals when hurt.
            int heal = screen.ItemCount - 1;
            check(!screen.Buy(heal) && screen.Status.Contains("full") && !screen.IsSold(heal),
                $"{tag} shop: no patch at full HP ('{screen.Status}')");
            health.Revive(0.5f);
            float before = health.Current;
            credits = SaveSystem.Data.credits;
            check(screen.Buy(heal) && Mathf.Abs(health.Current - before - health.Max * screen.HealFraction) < 0.5f &&
                  SaveSystem.Data.credits == credits - screen.HealPrice,
                $"{tag} shop: the patch healed {health.Current - before:0} of {health.Max:0} HP for {screen.HealPrice} credits");
            health.Revive(1f);

            // Too few credits: refused, nothing changes.
            int poor = screen.IsUpgrade(1) && !screen.IsSold(1) ? 1 : -1;
            if (poor >= 0)
            {
                int stash = SaveSystem.Data.credits;
                SaveSystem.TrySpend(stash);
                UpgradeData second = screen.UpgradeAt(poor);
                int secondOwned = RunStats.Current.CountOf(second);
                check(!screen.Buy(poor) && !screen.IsSold(poor) && RunStats.Current.CountOf(second) == secondOwned &&
                      screen.Status.Contains("not enough"),
                    $"{tag} shop: refused with too few credits ('{screen.Status}')");
                SaveSystem.AddCredits(stash);
            }

            screen.Leave();
            check(!screen.IsOpen && !GamePause.IsPaused && Time.timeScale == 1f, $"{tag} shop: leave() closes it, the game resumes");
            yield return KioskReopens(tag, shop, screen, gamepad);
            int extra = SaveSystem.Data.credits - creditsBefore;
            if (extra > 0)
                SaveSystem.TrySpend(extra); // the test's top-up, back out
            log($"{tag} shop done, credits back to {SaveSystem.Data.credits} (were {creditsBefore})");
        }

        /// <summary>The floor's elite room: marked, cleared (more waves), bonus credits and the extra pick.</summary>
        public IEnumerator Elite(string tag, FloorGenerator generator, Action<Room> moveInto, Func<int> killAll)
        {
            yield return ShopInEveryLayout(tag, generator);
            Room elite = generator != null && generator.EliteRooms.Count > 0 ? generator.EliteRooms[0] : null;
            EliteRoom marker = elite != null ? elite.GetComponent<EliteRoom>() : null;
            check(elite != null && marker != null && elite.Type == RoomType.Combat && elite != generator.Rooms[1] &&
                  generator.Rooms.Contains(elite) && !elite.IsCleared,
                $"{tag} an elite combat room on the main path, not the first ({elite?.name})");
            var icons = UnityEngine.Object.FindAnyObjectByType<DoorIcons>();
            check(icons != null && icons.EliteCount >= 1, $"{tag} the elite room's door is marked ({icons?.EliteCount} icons)");
            if (elite == null || marker == null)
                yield break;

            var spawner = UnityEngine.Object.FindAnyObjectByType<WaveSpawner>();
            var awarder = UnityEngine.Object.FindAnyObjectByType<CreditsAwarder>();
            var screen = UnityEngine.Object.FindAnyObjectByType<UpgradeScreen>();
            bool cleared = false;
            Action<GameObject> onCleared = r => cleared |= r == elite.gameObject;
            GameEvents.RoomCleared += onCleared;
            moveInto(elite);
            float deadline = Time.realtimeSinceStartup + 60f;
            while (!cleared && Time.realtimeSinceStartup < deadline)
            {
                yield return new WaitForSecondsRealtime(1.5f);
                killAll();
            }
            GameEvents.RoomCleared -= onCleared;
            check(cleared, $"{tag} elite room cleared");
            check(spawner != null && spawner.LastWasElite && spawner.LastWaves >= 1 + marker.ExtraWaves && spawner.LastSpawned > 0,
                $"{tag} elite room: {spawner?.LastWaves} waves, {spawner?.LastSpawned} enemies, {spawner?.LastElitesSpawned} swapped for elites");
            int basePay = awarder != null && awarder.Progression != null ? awarder.Progression.CreditsPerRoomCleared : 0;
            int expected = awarder != null && awarder.Heat != null ? awarder.Heat.WithBonus(basePay + marker.BonusCredits) : 0;
            check(awarder != null && marker.BonusCredits > 0 && awarder.LastPaid == expected,
                $"{tag} elite room paid {awarder?.LastPaid} credits ({basePay} + {marker.BonusCredits} bonus, with Heat {expected})");

            // One pick plus the bonus picks, one screen after another.
            int picks = 0;
            int wanted = 1 + marker.BonusPicks;
            for (int i = 0; i < wanted + 1 && screen != null; i++)
            {
                yield return MetaSmokeFlow.WaitFor(() => screen.IsOpen, 4f);
                if (!screen.IsOpen)
                    break;
                float end = Time.realtimeSinceStartup + 3f;
                while (screen.IsOpen && Time.realtimeSinceStartup < end)
                {
                    screen.Pick(0);
                    yield return null;
                }
                picks++;
            }
            check(picks == wanted && Time.timeScale == 1f, $"{tag} elite room: {picks} upgrade picks (wanted {wanted})");
            check(marker.BonusPicks == 0 && marker.BonusCredits >= 50,
                $"{tag} S12: an elite room pays credits ({marker.BonusCredits}), not an extra upgrade pick ({marker.BonusPicks})");

        }
    }
}
