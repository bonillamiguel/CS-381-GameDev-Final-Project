using TMPro;

namespace Game.LeetGrind
{
    /// <summary>
    /// The code box: a multi-line TMP input field where Tab types spaces (Spaces Per Tab, default 4) instead of a tab
    /// character. Everything else is a normal TMP_InputField (set up by JavaEditorUiBuilder).
    /// </summary>
    public class CodeInputField : TMP_InputField
    {
        [UnityEngine.SerializeField, UnityEngine.Min(1)] private int spacesPerTab = 4;

        protected override void Append(char input)
        {
            if (input == '\t')
            {
                for (int i = 0; i < spacesPerTab; i++)
                    base.Append(' ');
                return;
            }
            base.Append(input);
        }

        /// <summary>Feeds one typed character through the same path as the keyboard (used by the smoke test).</summary>
        public void Type(char c) => Append(c);
    }
}
