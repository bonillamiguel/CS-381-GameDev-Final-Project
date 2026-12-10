using System.Text;
using Game.Core;

namespace Game.UI
{
    /// <summary>
    /// Turns the `controls` DialogueData (speaker = action, text = keys; docs/story.md) into "action = keys;" lines.
    /// A line with no speaker is a note, shown as is in the comment colour (e.g. "// mouse recommended").
    /// </summary>
    public static class ControlsFormatter
    {
        /// <summary>The gamepad list while a gamepad is in use (stretch #10, if there is one), else the keyboard list.</summary>
        public static string Format(DialogueData keyboard, DialogueData gamepad) =>
            Format(Game.Controls.ControlScheme.UsingGamepad && gamepad != null ? gamepad : keyboard);

        public static string Format(DialogueData controls, string keyColorHex = "#9CDCFE", string noteColorHex = "#6A9955")
        {
            if (controls == null)
                return "";
            int width = 0;
            foreach (DialogueLine line in controls.Lines)
                if (line != null && line.speaker != null)
                    width = System.Math.Max(width, line.speaker.Length);
            var sb = new StringBuilder();
            foreach (DialogueLine line in controls.Lines)
            {
                if (line == null)
                    continue;
                if (string.IsNullOrEmpty(line.speaker))
                {
                    sb.Append($"<color={noteColorHex}>{line.text}</color>\n");
                    continue;
                }
                string action = (line.speaker ?? "").PadRight(width);
                sb.Append($"<color={keyColorHex}>{action}</color> = {line.text};\n");
            }
            return sb.ToString();
        }
    }
}
