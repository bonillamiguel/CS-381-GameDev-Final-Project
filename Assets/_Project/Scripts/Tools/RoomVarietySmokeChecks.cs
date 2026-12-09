using System;
using System.Collections;
using System.Linq;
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

        public RoomVarietySmokeChecks(Action<bool, string> check, Action<string> log)
        {
            this.check = check;
            this.log = log;
        }

        /// <summary>The floor's shop room: layout, then buying. Call before the floor's upgrades run out.</summary>
        public IEnumerator Shop(string tag, FloorGenerator generator, Action<Room> moveInto)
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
            bool bought = screen.Buy(0);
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
            int extra = SaveSystem.Data.credits - creditsBefore;
            if (extra > 0)
                SaveSystem.TrySpend(extra); // the test's top-up, back out
            log($"{tag} shop done, credits back to {SaveSystem.Data.credits} (were {creditsBefore})");
        }

        /// <summary>The floor's elite room: marked, cleared (more waves), bonus credits and the extra pick.</summary>
        public IEnumerator Elite(string tag, FloorGenerator generator, Action<Room> moveInto, Func<int> killAll)
        {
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
        }
    }
}
