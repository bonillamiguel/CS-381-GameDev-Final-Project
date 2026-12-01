using System.Text;
using Game.Core;

namespace Game.UI
{
    /// <summary>Turns the `controls` DialogueData (speaker = action, text = keys; docs/story.md) into "action = keys;" lines.</summary>
    public static class ControlsFormatter
    {
        public static string Format(DialogueData controls, string keyColorHex = "#9CDCFE")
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
                string action = (line.speaker ?? "").PadRight(width);
                sb.Append($"<color={keyColorHex}>{action}</color> = {line.text};\n");
            }
            return sb.ToString();
        }
    }
}
