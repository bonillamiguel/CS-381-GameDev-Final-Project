using System;
using System.Collections;
using System.Linq;
using Game.Combat;
using Game.Controls;
using Game.Core;
using Game.Hub;
using Game.Meta;
using Game.Player;
using Game.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace Game.Tools
{
    /// <summary>
    /// The smoke test's gamepad checks (stretch #10), with a virtual gamepad (InputSystem.AddDevice) fed state events, the
    /// way a real one is. Title: the gamepad takes over the prompts and the controls list, the d-pad moves through the
    /// menu, B closes a panel, unplugging goes back to the keyboard. Hub: the desk, archive.index and the code editor
    /// close with B. Level 1: the sticks move and aim, RT fires, LT uses the special, A dashes, RB swaps, X reloads,
    /// Y drinks the flask, Start pauses (the d-pad moves through the menu, B closes it), View opens the build screen, and
    /// the HUD's key labels switch. Plug/Unplug around every use; Submit presses A for the upgrade cards and the shop.
    /// </summary>
    public class GamepadSmokeChecks
    {
        private readonly Action<bool, string> check;
        private readonly Action<string> log;
        private Gamepad pad;
        private InputSettings.BackgroundBehavior background;

        public GamepadSmokeChecks(Action<bool, string> check, Action<string> log)
        {
            this.check = check;
            this.log = log;
        }

        public bool Plugged => pad != null && pad.added;

        /// <summary>
        /// A check that needs the EventSystem (d-pad navigation, A on a button). Unity's EventSystem ignores input while
        /// the window isn't focused, so then a miss is logged as skipped instead of failing (keep the window focused).
        /// </summary>
        public void UiCheck(bool ok, string message)
        {
            if (!ok && !Application.isFocused)
                log($"SKIPPED (the game window isn't focused, so the EventSystem ignores input): {message}");
            else
                check(ok, message);
        }

        /// <summary>Adds the virtual gamepad (and lets input through while the window isn't focused).</summary>
        public void Plug()
        {
            if (Plugged)
                return;
            background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            pad = InputSystem.AddDevice<Gamepad>("SmokeTestGamepad");
            pad.MakeCurrent();
        }

        public void Unplug()
        {
            if (!Plugged)
                return;
            InputSystem.RemoveDevice(pad);
            pad = null;
            InputSystem.settings.backgroundBehavior = background;
        }

        private void Send(GamepadState state) => InputSystem.QueueStateEvent(pad, state);

        /// <summary>Presses a button for two frames, then lets go.</summary>
        public IEnumerator Press(GamepadButton button)
        {
            if (!Plugged)
                yield break;
            Send(new GamepadState().WithButton(button));
            yield return null;
            yield return null;
            Send(new GamepadState());
            yield return null;
            yield return null;
        }

        /// <summary>A: submits the selected button (an upgrade card, a shop item).</summary>
        public IEnumerator Submit() => Press(GamepadButton.South);

        /// <summary>Holds a state (sticks, triggers) for a while (real time), then lets go.</summary>
        private IEnumerator Hold(GamepadState state, float seconds)
        {
            Send(state);
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end)
                yield return null;
            Send(new GamepadState());
            yield return null;
            yield return null;
        }

        private static GameObject Selected => EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;

        private static string Name(GameObject go) => go != null ? go.name : "nothing";

        /// <summary>Title screen: prompts and controls switch, the d-pad moves, B closes the controls, unplugging switches back.</summary>
        public IEnumerator Title()
        {
            var title = UnityEngine.Object.FindAnyObjectByType<TitleScreen>();
            if (title == null)
            {
                check(false, "gamepad: title screen found");
                yield break;
            }
            check(!ControlScheme.UsingGamepad, "gamepad: the game starts on the keyboard prompts");
            Plug();
            EventSystem.current?.SetSelectedGameObject(null);
            Send(new GamepadState { leftStick = new Vector2(0f, -0.1f) }); // under the threshold: not "using" it yet
            yield return null;
            yield return null;
            bool idle = !ControlScheme.UsingGamepad;
            yield return Press(GamepadButton.DpadDown);
            check(idle && ControlScheme.UsingGamepad, "gamepad: a press switches to the gamepad (a resting stick doesn't)");
            yield return null;
            GameObject first = Selected;
            check(first != null && first.GetComponent<Button>() != null, $"gamepad: a title button is selected for the d-pad ({Name(first)})");
            yield return Press(GamepadButton.DpadDown);
            GameObject second = Selected;
            UiCheck(second != null && second != first, $"gamepad: the d-pad moves through the title menu ({Name(first)} -> {Name(second)})");

            title.ShowControls();
            yield return null;
            check(title.ControlsShown && title.ControlsText.Contains("right stick") && title.ControlsText.Contains("RT"),
                "gamepad: the controls list shows the gamepad's buttons");
            yield return Press(GamepadButton.East);
            check(!title.ControlsShown, "gamepad: B closes the controls panel");

            Unplug();
            yield return null;
            title.ShowControls();
            yield return null;
            check(!ControlScheme.UsingGamepad && title.ControlsText.Contains("W A S D"),
                "gamepad: unplugging it goes back to the keyboard and mouse controls");
            title.HideControls();
        }

        /// <summary>S22: the first-run controls card with a gamepad: its text switches to the gamepad's buttons, B closes it.</summary>
        public IEnumerator CloseControlsCard(ControlsCard card)
        {
            if (card == null)
                yield break;
            Plug();
            yield return Press(GamepadButton.DpadDown); // switch to the gamepad (the card keeps got_it() selected)
            yield return null;
            string text = card.ShownText;
            check(ControlScheme.UsingGamepad && card.IsOpen && text.Contains("left stick") && text.Contains("RT") && text.Contains("Start"),
                "gamepad: the controls card shows the gamepad's buttons");
            yield return Press(GamepadButton.East);
            check(!card.IsOpen, "gamepad: B closes the controls card");
            Unplug();
            yield return null;
        }

        /// <summary>S22: the Hub's desk line reads [Y] with a gamepad, and [E] again once it's unplugged.</summary>
        public IEnumerator CheckDeskHint(DeskHint hint)
        {
            if (hint == null)
            {
                check(false, "gamepad: the Hub's desk line found");
                yield break;
            }
            yield return MetaSmokeFlow.WaitFor(() => !GamePause.IsPaused, 5f);
            Plug();
            yield return Press(GamepadButton.DpadDown); // switch to the gamepad
            yield return null;
            check(ControlScheme.UsingGamepad && hint.Shown && hint.ShownText.Contains("[Y] desk.open();"),
                $"gamepad: the Hub's desk line reads [Y] ('{hint.ShownText}')");
            Unplug();
            yield return null;
            yield return null;
            check(!ControlScheme.UsingGamepad && hint.Shown && hint.ShownText.Contains("[E] desk.open();"),
                $"gamepad: unplugged, the desk line reads [E] again ('{hint.ShownText}')");
        }

        /// <summary>Hub: the desk, archive.index and the code editor, all closed with B.</summary>
        public IEnumerator Hub(HubDirector hub)
        {
            DeskMenu desk = hub != null ? hub.DeskMenu : null;
            if (desk == null)
            {
                check(false, "gamepad: the Hub desk found");
                yield break;
            }
            Plug();
            yield return Press(GamepadButton.DpadDown); // switch to the gamepad
            check(desk.Open(), "gamepad: the desk menu opens");
            yield return null;
            GameObject first = Selected;
            yield return Press(GamepadButton.DpadDown);
            GameObject second = Selected;
            UiCheck(first != null && second != null && first != second, $"gamepad: the d-pad moves through the desk menu ({Name(first)} -> {Name(second)})");

            desk.OpenArchive();
            yield return null;
            GameObject entry = Selected;
            check(desk.ArchiveOpen && entry != null, $"gamepad: archive.index opens with a selection ({Name(entry)})");
            yield return Press(GamepadButton.DpadDown);
            check(Selected != null, $"gamepad: the d-pad moves through archive.index ({Name(Selected)})");
            yield return Press(GamepadButton.East);
            check(!desk.ArchiveOpen && desk.IsOpen, "gamepad: B goes back from archive.index to the desk");
            yield return Press(GamepadButton.East);
            check(!desk.IsOpen && !GamePause.IsPaused, "gamepad: B closes the desk");

            var terminal = hub.LeetGrindScreen;
            if (terminal != null && terminal.Open())
            {
                yield return null;
                bool opened = terminal.OpenProblem(terminal.Problems.Count - 1); // a problem the LeetGrind checks don't use
                yield return null;
                check(opened && terminal.Editor != null && terminal.Editor.IsOpen, "gamepad: a LeetGrind problem opens the code editor");
                yield return Press(GamepadButton.East);
                check(terminal.Editor != null && !terminal.Editor.IsOpen && terminal.IsOpen,
                    "gamepad: B closes the code editor (back to the LeetGrind list)");
                yield return Press(GamepadButton.East);
                check(!terminal.IsOpen, "gamepad: B closes the LeetGrind list");
            }
            else
            {
                check(false, "gamepad: the LeetGrind list opens");
            }
            Unplug();
            yield return null;
        }

        /// <summary>Level 1 (no menu open, the player invincible): everything the gamepad does in a run.</summary>
        public IEnumerator Play(string tag)
        {
            GameObject player = PlayerLocator.Player;
            if (player == null)
            {
                check(false, $"{tag} gamepad: a player");
                yield break;
            }
            int attacks = 0, dashes = 0, swaps = 0;
            Action<WeaponData> onAttack = _ => attacks++;
            Action<Vector2> onDash = _ => dashes++;
            Action<WeaponData> onSwap = _ => swaps++;
            GameEvents.PlayerAttacked += onAttack;
            GameEvents.PlayerDashed += onDash;
            GameEvents.PlayerWeaponChanged += onSwap;
            Plug();
            try
            {
                yield return Press(GamepadButton.DpadUp);
                // Prompts: the HUD's special row reads [LT].
                InputPrompts.RefreshNow();
                bool padLabel = UnityEngine.Object.FindObjectsByType<Text>().Any(t => t.text.Contains("[LT]"));
                check(ControlScheme.UsingGamepad && padLabel, $"{tag} gamepad: the HUD's key labels switch to the gamepad ([LT] for the special)");

                // Left stick: walks. Right stick: aims.
                var aim = player.GetComponent<PlayerAim>();
                Vector2 start = player.transform.position;
                yield return Hold(new GamepadState { leftStick = new Vector2(0f, 1f) }, 0.3f);
                float walked = ((Vector2)player.transform.position - start).magnitude;
                check(walked > 0.3f, $"{tag} gamepad: the left stick walks ({walked:0.00} units)");
                Send(new GamepadState { rightStick = new Vector2(-1f, 0f) });
                yield return null;
                yield return null;
                check(aim != null && aim.AimDirection.x < -0.9f, $"{tag} gamepad: the right stick aims (aim {aim?.AimDirection})");
                Send(new GamepadState());
                yield return null;
                yield return null;
                check(aim != null && aim.AimDirection.x < -0.9f, $"{tag} gamepad: letting go of the stick keeps the aim");

                // RT fires; X reloads.
                var loadout = player.GetComponent<PlayerLoadout>();
                loadout?.Equip(0);
                var weapon = player.GetComponent<PlayerWeapon>();
                int ammoBefore = weapon != null ? weapon.Ammo : 0;
                yield return Hold(new GamepadState { rightTrigger = 1f }, 0.3f);
                check(attacks > 0, $"{tag} gamepad: RT fires ({attacks} shots, ammo {ammoBefore} -> {weapon?.Ammo})");
                if (weapon != null && weapon.Ammo < ammoBefore)
                {
                    yield return Press(GamepadButton.West);
                    check(weapon.IsReloading, $"{tag} gamepad: X reloads");
                }

                // LT: the special.
                var special = player.GetComponent<PlayerSpecial>();
                float wait = Time.realtimeSinceStartup + 6f;
                while (special != null && !special.IsReady && Time.realtimeSinceStartup < wait)
                    yield return null;
                yield return Hold(new GamepadState { leftTrigger = 1f }, 0.1f);
                check(special != null && !special.IsReady, $"{tag} gamepad: LT uses the special");

                // A: dash.
                yield return new WaitForSecondsRealtime(1.2f); // the dash cooldown, if a test before used it
                yield return Press(GamepadButton.South);
                check(dashes > 0, $"{tag} gamepad: A dashes");

                // RB: swap.
                if (loadout != null && loadout.Weapons.Count > 1)
                {
                    int before = swaps;
                    yield return Press(GamepadButton.RightShoulder);
                    check(swaps > before, $"{tag} gamepad: RB swaps weapons");
                    loadout.Equip(0);
                }

                // Y: the flask (hurt first).
                Health health = PlayerLocator.PlayerHealth;
                var flask = player.GetComponent<PlayerFlask>();
                if (health != null && flask != null && flask.Charges > 0)
                {
                    health.Revive(0.5f);
                    float hp = health.Current;
                    yield return Press(GamepadButton.North);
                    yield return new WaitForSecondsRealtime(0.6f);
                    check(health.Current > hp, $"{tag} gamepad: Y drinks the flask ({hp:0} -> {health.Current:0} HP)");
                    health.Revive(1f);
                }

                // Start: pause; d-pad moves; the controls list; B goes back and closes.
                var pause = UnityEngine.Object.FindAnyObjectByType<PauseMenu>();
                yield return new WaitForSecondsRealtime(0.2f);
                yield return Press(GamepadButton.Start);
                check(pause != null && pause.IsOpen, $"{tag} gamepad: Start opens the pause menu");
                if (pause != null && pause.IsOpen)
                {
                    GameObject first = Selected;
                    yield return Press(GamepadButton.DpadDown);
                    UiCheck(first != null && Selected != null && Selected != first,
                        $"{tag} gamepad: the d-pad moves through the pause menu ({Name(first)} -> {Name(Selected)})");
                    pause.ShowControls();
                    yield return null;
                    check(pause.ControlsText.Contains("LT") && pause.ControlsText.Contains("Start"),
                        $"{tag} gamepad: the pause menu's controls list shows the gamepad");
                    yield return Press(GamepadButton.East);
                    check(pause.IsOpen && !pause.ControlsShown, $"{tag} gamepad: B goes back to the pause menu");
                    yield return Press(GamepadButton.East);
                    check(!pause.IsOpen && !GamePause.IsPaused, $"{tag} gamepad: B closes the pause menu");
                }

                // View: the build screen; B closes it.
                var build = UnityEngine.Object.FindAnyObjectByType<BuildScreen>();
                yield return new WaitForSecondsRealtime(0.2f);
                yield return Press(GamepadButton.Select);
                check(build != null && build.IsOpen, $"{tag} gamepad: View opens the build screen");
                yield return Press(GamepadButton.East);
                check(build != null && !build.IsOpen, $"{tag} gamepad: B closes the build screen");
            }
            finally
            {
                GameEvents.PlayerAttacked -= onAttack;
                GameEvents.PlayerDashed -= onDash;
                GameEvents.PlayerWeaponChanged -= onSwap;
            }
            Unplug();
            yield return null;
            InputPrompts.RefreshNow();
            bool keyLabel = UnityEngine.Object.FindObjectsByType<Text>().Any(t => t.text.Contains("[RMB]")) &&
                            !UnityEngine.Object.FindObjectsByType<Text>().Any(t => t.text.Contains("[LT]"));
            check(!ControlScheme.UsingGamepad && keyLabel, $"{tag} gamepad: unplugged, the labels are the keyboard's again ([RMB])");
        }
    }
}
