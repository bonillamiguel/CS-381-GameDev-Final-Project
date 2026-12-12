using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Game.Hub;
using Game.LeetGrind;
using Game.Meta;
using UnityEngine;

namespace Game.Tools
{
    /// <summary>
    /// The smoke test's LeetGrind terminal checks (stretch #7). On the title screen (Catalog): the six problems are in the
    /// catalog in order with a reward, every example and hidden test fits its harness, each harness compares answers
    /// the way its problem allows, and for every problem the reference solution passes every test while the starter
    /// code fails. In the Hub (Terminal): the workstation opens the list, a correct Two Sum submit pays the reward once,
    /// is saved as solved (in the save file too), and a second solve pays nothing.
    /// </summary>
    public class LeetGrindSmokeChecks
    {
        /// <summary>The terminal's problems, in list order.</summary>
        public static readonly string[] ProblemIds =
        {
            "three-sum", "two-sum", "valid-parentheses", "reverse-linked-list", "best-time-to-buy-and-sell-stock", "climbing-stairs",
        };

        private readonly Action<bool, string> check;
        private readonly Action<string> log;

        public LeetGrindSmokeChecks(Action<bool, string> check, Action<string> log)
        {
            this.check = check;
            this.log = log;
        }

        // ---------- Title screen: the data and the harnesses ----------

        public IEnumerator Catalog(ProblemCatalog catalog)
        {
            check(catalog != null, "leetgrind: the scene has the problem catalog");
            if (catalog == null)
                yield break;
            var found = new List<CodingProblem>();
            foreach (string id in ProblemIds)
                found.Add(catalog.Find(id));
            check(found.TrueForAll(p => p != null), $"leetgrind: all {ProblemIds.Length} problems are in the catalog ({string.Join(", ", ProblemIds)})");
            bool ordered = true, rewarded = true;
            for (int i = 0; i < found.Count; i++)
            {
                if (found[i] == null)
                    continue;
                ordered &= i == 0 || found[i - 1] == null || found[i - 1].TerminalOrder < found[i].TerminalOrder;
                rewarded &= found[i].CreditsReward > 0;
            }
            check(ordered && rewarded, "leetgrind: problems have a terminal order (Three Sum first) and a credits reward");

            HarnessUnitChecks();

            var judge = new CodeJudge();
            foreach (CodingProblem p in found)
            {
                if (p == null)
                    continue;
                IProblemHarness harness = ProblemHarnesses.For(p.Harness);
                var bad = new List<string>();
                var tests = new List<ProblemTest>(p.ExampleTests);
                tests.AddRange(p.HiddenTests);
                if (harness == null)
                    bad.Add("no harness");
                else
                    foreach (ProblemTest t in tests)
                        if (!harness.TryCheckTest(t, out string why))
                            bad.Add($"{t.name}: {why}");
                check(bad.Count == 0 && p.ExampleTests.Count > 0 && p.HiddenTests.Count > 0 && !string.IsNullOrEmpty(p.StarterCode)
                      && !string.IsNullOrEmpty(p.ReferenceSolution) && !string.IsNullOrEmpty(p.Description),
                    $"{p.Id}: text, starter, reference, {p.ExampleTests.Count} examples and {p.HiddenTests.Count} hidden tests fit the harness" +
                    (bad.Count > 0 ? $" ({string.Join("; ", bad)})" : ""));
                int all = p.ExampleTests.Count + p.HiddenTests.Count;
                foreach (CodeLanguage language in CodeLanguages.All)
                {
                    string tag = $"{p.Id} ({CodeLanguages.Id(language)})";
                    check(p.Supports(language) && !string.IsNullOrEmpty(p.ReferenceSolutionFor(language)),
                        $"{tag}: has starter code and a reference solution");
                    if (!p.Supports(language) || (language == CodeLanguage.Java && p.Id == JavaSmokeChecks.ThreeSumId))
                        continue; // Java Three Sum: JavaSmokeChecks.RunThreeSum judges it

                    JudgeResult pass = null;
                    yield return JavaSmokeChecks.Await(judge.JudgeAsync(p, language, p.ReferenceSolutionFor(language), includeHidden: true), r => pass = r);
                    if (pass.Verdict != JudgeVerdict.Passed)
                        log($"{tag} reference: {pass.Verdict} {pass.Message} {pass.CompileErrors} {pass.FirstFailure?.Error}");
                    check(pass.Verdict == JudgeVerdict.Passed && pass.PassedCount == all,
                        $"{tag}: the reference solution passes all {all} tests ({pass.Verdict}, {pass.PassedCount}/{pass.TotalCount}, {pass.ElapsedSeconds:0.00} s)");

                    JudgeResult fail = null;
                    yield return JavaSmokeChecks.Await(judge.JudgeAsync(p, language, p.StarterCodeFor(language), includeHidden: true), r => fail = r);
                    check(fail.Verdict == JudgeVerdict.Failed && fail.PassedCount < all,
                        $"{tag}: the starter code runs and fails ({fail.Verdict}, {fail.PassedCount}/{all})");
                }
            }
        }

        private void HarnessUnitChecks()
        {
            var two = new TwoSumHarness();
            check(two.Matches("[0,1]", "[1,0]") && !two.Matches("[0,1]", "[0,2]") && !two.Matches("[0,1]", "null") && !two.Matches("[0,1]", "[0,1,2]"),
                "two sum harness: indices in either order; wrong, null or extra indices are wrong");
            var parens = new ValidParenthesesHarness();
            check(parens.Matches("true", "true") && !parens.Matches("false", "true") &&
                  !parens.TryCheckTest(new ProblemTest { input = "(a)", expected = "false" }, out _),
                "valid parentheses harness: true/false compare; other characters are rejected as data");
            var list = new ReverseLinkedListHarness();
            check(list.Matches("[3,2,1]", "[3, 2, 1]") && !list.Matches("[3,2,1]", "[1,2,3]") && !list.Matches("[1]", "cycle") && list.Matches("[]", "[]"),
                "reverse linked list harness: lists compare in order; a cycle is a wrong answer");
            IProblemHarness stock = ProblemHarnesses.For(ProblemHarness.BestTimeToBuyAndSellStock);
            IProblemHarness stairs = ProblemHarnesses.For(ProblemHarness.ClimbingStairs);
            check(stock.Matches("5", " 5") && !stock.Matches("5", "4") && stairs.Matches("1836311903", "1836311903") &&
                  !stairs.TryCheckTest(new ProblemTest { input = "[3]", expected = "3" }, out _),
                "int answer harnesses: numbers compare; Climbing Stairs takes an int input");
        }

        // ---------- Hub: the workstation ----------

        public IEnumerator Terminal(HubDirector hub)
        {
            LeetGrindTerminalScreen screen = hub != null ? hub.LeetGrindScreen : null;
            check(hub != null && hub.LeetGrind != null && screen != null && screen.Editor != null,
                "Hub: the LeetGrind workstation is there with its problem list and editor");
            if (screen == null || hub.LeetGrind == null || screen.Editor == null)
                yield break;
            yield return MetaSmokeFlow.WaitFor(() => !GamePause.IsPaused, 5f);
            check(hub.LeetGrind.Prompt.Contains("leetgrind"), $"Hub: the workstation's prompt ('{hub.LeetGrind.Prompt}')");

            hub.LeetGrind.Use();
            bool rowsOk = screen.IsOpen && screen.Problems.Count == ProblemIds.Length;
            for (int i = 0; rowsOk && i < ProblemIds.Length; i++)
                rowsOk &= screen.Problems[i].Id == ProblemIds[i] && screen.RowText(i).Contains(screen.Problems[i].Title);
            check(rowsOk && GamePause.IsPaused && screen.CountShown.Contains($"of {ProblemIds.Length}"),
                $"Hub: the workstation lists the {ProblemIds.Length} problems in order, paused ({screen.CountShown}; row 2 '{screen.RowText(1)}')");
            yield return PlaytestSmokeTest.Screenshot("hub_leetgrind");

            int index = IndexOf(screen, "two-sum");
            CodingProblem twoSum = index >= 0 ? screen.Problems[index] : null;
            if (twoSum == null)
            {
                screen.Close();
                yield break;
            }
            int before = SaveSystem.Data.credits;
            bool wasSolved = SaveSystem.Data.HasSolvedProblem(twoSum.Id);
            check(!wasSolved && screen.RowText(index).Contains($"+{twoSum.CreditsReward}"),
                $"Hub: Two Sum isn't solved yet and shows its reward ('{screen.RowText(index)}')");

            yield return SolveAtTerminal(screen, index, twoSum);
            int paid = SaveSystem.Data.credits - before;
            string file = File.Exists(SaveSystem.FilePath) ? File.ReadAllText(SaveSystem.FilePath) : "";
            check(screen.LastReward == twoSum.CreditsReward && paid == twoSum.CreditsReward && SaveSystem.Data.HasSolvedProblem(twoSum.Id)
                  && file.Contains("\"two-sum\""),
                $"Hub: the first Two Sum solve pays {twoSum.CreditsReward} credits and saves it solved (paid {paid}, in the file {file.Contains("\"two-sum\"")})");
            check(screen.IsOpen && screen.RowText(index).Contains("solved") && screen.Status.Contains("+" + twoSum.CreditsReward),
                $"Hub: back on the list, Two Sum is marked solved ('{screen.RowText(index)}', '{screen.Status}')");
            yield return PlaytestSmokeTest.Screenshot("hub_leetgrind_solved");

            // Again, in Python (stretch #8): the language button switches the code box, and the choice is remembered.
            int again = SaveSystem.Data.credits;
            yield return SolveAtTerminal(screen, index, twoSum, CodeLanguage.Python);
            check(screen.LastReward == 0 && SaveSystem.Data.credits == again,
                $"Hub: solving Two Sum again (in Python) pays nothing ({SaveSystem.Data.credits - again})");
            check(SaveSystem.Data.codeLanguage == "python", $"Hub: the editor remembers Python in the save ('{SaveSystem.Data.codeLanguage}')");
            yield return LanguageRoundTrip(screen, index, twoSum);

            screen.Close();
            bool unpaused = !screen.IsOpen && !GamePause.IsPaused;
            yield return null;
            // S8 item 3: after a solve ASSIST's line about LeetGrind can start the next frame (a dialogue pauses the game).
            var runner = UnityEngine.Object.FindAnyObjectByType<Game.Story.DialogueRunner>();
            bool onlyAssist = !GamePause.IsPaused || (runner != null && runner.IsPlaying);
            check(unpaused && !screen.IsOpen && onlyAssist,
                $"Hub: the workstation closes (unpaused{(GamePause.IsPaused ? "; then ASSIST's line" : "")})");
        }

        private static int IndexOf(LeetGrindTerminalScreen screen, string id)
        {
            for (int i = 0; i < screen.Problems.Count; i++)
                if (screen.Problems[i].Id == id)
                    return i;
            return -1;
        }

        /// <summary>Opens the problem from the list, submits its reference solution, closes the editor.</summary>
        /// <summary>Opens the problem from the list, switches to the language, submits its reference solution, closes the editor.</summary>
        private IEnumerator SolveAtTerminal(LeetGrindTerminalScreen screen, int index, CodingProblem problem,
                                            CodeLanguage language = CodeLanguage.Java)
        {
            JavaEditorScreen editor = screen.Editor;
            bool opened = screen.OpenProblem(index);
            check(opened && editor.IsOpen && editor.Problem == problem && !screen.IsOpen,
                $"Hub: picking {problem.Title} opens the editor on it");
            if (!opened)
                yield break;
            if (editor.Language != language)
            {
                bool switched = editor.NextLanguage() && editor.Language == language;
                string file = CodeLanguages.FileName(language);
                check(switched && editor.Code == problem.StarterCodeFor(language) && editor.TabText.Contains(file) &&
                      editor.LanguageLabel.Contains(CodeLanguages.Id(language)),
                    $"Hub: the language button switches to {CodeLanguages.Id(language)} with its starter code ('{editor.LanguageLabel}', tab '{editor.TabText}')");
                yield return PlaytestSmokeTest.Screenshot("editor_" + CodeLanguages.Id(language));
            }
            editor.Code = problem.ReferenceSolutionFor(language);
            editor.Submit();
            yield return MetaSmokeFlow.WaitFor(() => !editor.IsRunning, 30f);
            check(editor.LastResult != null && editor.LastResult.Verdict == JudgeVerdict.Passed && editor.LastResult.Language == language,
                $"Hub: {problem.Title} submitted from the workstation in {CodeLanguages.Id(language)} passes ({editor.LastResult?.Verdict})");
            editor.Close();
            yield return null;
        }

        /// <summary>Reopens in the remembered language; switching back to Java brings back the Java draft.</summary>
        private IEnumerator LanguageRoundTrip(LeetGrindTerminalScreen screen, int index, CodingProblem problem)
        {
            JavaEditorScreen editor = screen.Editor;
            if (!screen.OpenProblem(index))
                yield break;
            bool python = editor.Language == CodeLanguage.Python && editor.Code == problem.PythonReferenceSolution;
            bool back = editor.SetLanguage(CodeLanguage.Java) && editor.Code == problem.ReferenceSolution;
            check(python && back && SaveSystem.Data.codeLanguage == "java",
                $"Hub: the editor reopens in Python with its draft, and Java keeps its own draft (python {python}, java {back})");
            editor.Close();
            yield return null;
        }
    }
}
