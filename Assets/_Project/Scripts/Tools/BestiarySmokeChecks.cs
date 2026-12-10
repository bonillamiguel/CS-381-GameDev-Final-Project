using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Enemies;
using Game.Hub;
using Game.Meta;
using Game.UI;
using UnityEngine;

namespace Game.Tools
{
    /// <summary>
    /// The smoke test's archive.index checks (stretch #6): every enemy, minion, elite, boss and fragment of a level has an
    /// entry with all its text and a sprite; the level's pause menu has archive.index; the run unlocks (and saves) what it
    /// meets; after the run the Hub's pause menu and desk open the archive, switch tabs and show an unlocked entry.
    /// </summary>
    public class BestiarySmokeChecks
    {
        private readonly Action<bool, string> check;
        private readonly Action<string> log;

        public BestiarySmokeChecks(Action<bool, string> check, Action<string> log)
        {
            this.check = check;
            this.log = log;
        }

        private static string NameOf(GameObject prefab) =>
            prefab != null && prefab.TryGetComponent(out EnemyBase ai) && ai.Data != null ? ai.Data.DisplayName : "";

        /// <summary>On a level's first floor: every type of the level has a complete entry; the menu has archive.index.</summary>
        public void LevelCovered(string tag, FloorData firstFloor)
        {
            var tracker = UnityEngine.Object.FindAnyObjectByType<BestiaryTracker>();
            BestiaryData data = tracker != null ? tracker.Bestiary : null;
            check(data != null && data.Entries.Count > 0, $"{tag} the level tracks archive.index ({data?.Entries.Count} entries)");
            if (data == null)
                return;

            var names = new List<string>();
            for (FloorData f = firstFloor; f != null && f.LevelNumber == firstFloor.LevelNumber; f = f.NextFloor)
            {
                foreach (GameObject e in f.EnemyPool.Concat(f.EliteEnemyPool))
                {
                    names.Add(NameOf(e));
                    if (e != null && e.TryGetComponent(out SummonerEnemy s))
                    {
                        names.Add(NameOf(s.MinionPrefab));
                        names.Add(NameOf(s.RangedMinionPrefab));
                    }
                }
                if (f.BossPrefab != null)
                    names.Add(NameOf(f.BossPrefab));
                foreach (UpgradeData u in f.FragmentUpgrades)
                    if (u != null)
                        names.Add(u.DisplayName);
            }
            names = names.Where(n => !string.IsNullOrEmpty(n)).Distinct().ToList();
            List<string> missing = names.Where(n => data.FindByKey(n) == null).ToList();
            check(missing.Count == 0, $"{tag} archive.index has every enemy, minion, elite, boss and fragment of the level " +
                $"({names.Count}{(missing.Count > 0 ? "; missing: " + string.Join(", ", missing) : "")})");

            var incomplete = data.Entries.Where(e => e == null || e.Sprite == null || string.IsNullOrEmpty(e.ArchivedFrom) ||
                string.IsNullOrEmpty(e.SecondField) || string.IsNullOrEmpty(e.AssistNote) || string.IsNullOrEmpty(e.PlayerNote))
                .Select(e => e != null ? e.Id : "null").ToList();
            check(incomplete.Count == 0, $"{tag} every entry has a sprite, archived from, inspired by (fragments: reminds him of), " +
                "ASSIST's and his note" +
                (incomplete.Count > 0 ? " (missing: " + string.Join(", ", incomplete) + ")" : ""));
            // S5 playtest: archived_from and inspired_by are shown inside double quotes, so they can't contain any.
            var nested = data.Entries.Where(e => e != null && ((e.ArchivedFrom ?? "").Contains("\"") || (e.SecondField ?? "").Contains("\"")))
                .Select(e => e.Id).ToList();
            check(nested.Count == 0, $"{tag} no double quotes inside a quoted archived_from / inspired_by" +
                (nested.Count > 0 ? " (" + string.Join(", ", nested) + ")" : ""));
            // Script v2: the game itself only uses the parody names.
            var real = data.Entries.Where(e => e != null && StorySmokeChecks.HasRealName(
                    $"{e.ArchivedFrom} {e.SecondField} {e.AssistNote} {e.PlayerNote}"))
                .Select(e => e.Id).ToList();
            check(real.Count == 0, $"{tag} archive.index never names a real game (parody names only)" +
                (real.Count > 0 ? " (" + string.Join(", ", real) + ")" : ""));
            foreach (BestiaryKind kind in Enum.GetValues(typeof(BestiaryKind)))
                check(data.OfKind(kind).Count > 0, $"{tag} archive.index has {kind} entries ({data.OfKind(kind).Count})");

            var menu = UnityEngine.Object.FindAnyObjectByType<PauseMenu>();
            check(menu != null && menu.HasArchive, $"{tag} the pause menu has archive.index()");
        }

        /// <summary>After a level: the run unlocked (and saved) what it met there.</summary>
        public void UnlockedAfterLevel(string tag, int level)
        {
            var tracker = UnityEngine.Object.FindAnyObjectByType<BestiaryTracker>();
            BestiaryData data = tracker != null ? tracker.Bestiary : null;
            if (data == null)
                return;
            List<BestiaryEntryData> area = data.Entries.Where(e => e != null && e.Area == level && e.Kind == BestiaryKind.Enemy).ToList();
            int unlocked = area.Count(data.IsUnlocked);
            check(unlocked > 0 && tracker.UnlockedHere.All(SaveSystem.Data.HasBestiary),
                $"{tag} meeting enemies unlocked {unlocked}/{area.Count} of the area's entries, saved ({string.Join(", ", tracker.UnlockedHere)})");
        }

        /// <summary>After the full run: the bosses and a fragment are archived.</summary>
        public void AfterRun()
        {
            string[] bosses = { "adam-smashed", "godrick", "assist" };
            check(bosses.All(SaveSystem.Data.HasBestiary) && SaveSystem.Data.bestiary.Any(id => id == "speedrunners-notes" ||
                  id == "lucky-dice" || id == "fridge-drawing" || id == "cold-pizza" || id == "hand-drawn-map"),
                $"archive.index after the run: the 3 bosses and a fragment ({SaveSystem.Data.bestiary.Count} entries saved)");
        }

        /// <summary>Hub: archive.index from the pause menu, then from the desk.</summary>
        public IEnumerator Hub(PauseMenu menu, DeskMenu desk)
        {
            // Esc is ignored for one frame after anything paused (so the Esc that closes a dialogue doesn't open the menu).
            if (menu != null)
                yield return MetaSmokeFlow.WaitFor(() => menu.CanOpen, 3f);
            if (menu != null && menu.Open())
            {
                menu.ShowArchive();
                BestiaryScreen screen = menu.Bestiary;
                check(menu.ArchiveShown && screen.Tab == BestiaryKind.Enemy && screen.CountShown.Contains("archived"),
                    $"Hub menu: archive.index() opens on enemies ({screen?.CountShown})");
                screen.ShowTab(BestiaryKind.Boss);
                int assist = screen.Shown.ToList().FindIndex(e => e.Id == "assist");
                check(screen.Select(assist) && screen.ShownName == "ASSIST" && screen.ShownBody.Contains("archived_from") &&
                      screen.ShownBody.Contains(screen.Selected.AssistNote), $"archive.index: the bosses tab shows ASSIST's entry");
                screen.ShowTab(BestiaryKind.Elite);
                bool lockedShut = screen.Shown.Select((e, i) => (e, i)).Where(x => !screen.Bestiary.IsUnlocked(x.e)).All(x => !screen.Select(x.i));
                check(lockedShut, "archive.index: locked entries can't be opened");
                yield return PlaytestSmokeTest.Screenshot("archive_index");
                menu.ShowMain();
                check(!menu.ArchiveShown && !screen.IsOpen, "back from archive.index returns to the menu");
                menu.Close();
                yield return null;
                yield return null;
            }
            else
                check(false, "Hub menu opens for archive.index");

            yield return MetaSmokeFlow.WaitFor(() => !GamePause.IsPaused, 3f);
            if (desk != null && desk.Open())
            {
                desk.OpenArchive();
                check(desk.ArchiveOpen && !desk.IsOpen, "desk: archive.index() opens from the desk");
                desk.CloseArchive();
                check(!desk.ArchiveOpen && desk.IsOpen, "desk: back from archive.index returns to the desk menu");
                desk.Close();
                yield return null;
                yield return null;
            }
            else
                check(false, "desk menu opens for archive.index");
        }
    }
}
