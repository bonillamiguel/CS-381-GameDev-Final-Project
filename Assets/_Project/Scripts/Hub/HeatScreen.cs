using System.Collections.Generic;
using Game.Meta;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Hub
{
    /// <summary>
    /// heat.config() at the Hub desk (stretch #9, opened from the DeskMenu): one row per Heat modifier, each switched on
    /// or off with a click (saved straight away, SaveData.heat). Every modifier that's on makes runs harder and adds its
    /// credits bonus; the bottom line shows the total. The DeskMenu opens and closes it (Esc goes back to the menu).
    /// </summary>
    public class HeatScreen : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private HeatData heat;
        [SerializeField] private List<Button> rows = new List<Button>();
        [SerializeField] private Text totalText;
        [SerializeField] private Button backButton;

        [Header("Wording")]
        [SerializeField] private string onFormat = "[x] {0}  <color=#6A9955>// {1}: {2}</color>  <color=#B5CEA8>+{3:0}% credits</color>";
        [SerializeField] private string offFormat = "[ ] <color=#808080>{0}</color>  <color=#6A9955>// {1}: {2}</color>  <color=#808080>+{3:0}% credits</color>";
        [SerializeField] private string totalFormat = "// heat: {0} on. credits earned in runs: +{1:0}%";

        public bool IsOpen => root != null && root.activeSelf;
        public Button BackButton => backButton;
        public HeatData Heat => heat;
        public string TotalShown => totalText != null ? totalText.text : "";

        private void Awake()
        {
            for (int i = 0; i < rows.Count; i++)
            {
                int index = i;
                if (rows[i] != null)
                    rows[i].onClick.AddListener(() => Toggle(index));
            }
            if (root != null)
                root.SetActive(false);
        }

        public void Open()
        {
            if (root == null)
                return;
            Refresh();
            root.SetActive(true);
            Button first = rows.Find(b => b != null && b.gameObject.activeSelf) ?? backButton;
            if (EventSystem.current != null && first != null)
                EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        public void Close()
        {
            if (root != null)
                root.SetActive(false);
        }

        /// <summary>Switches the modifier in this row on or off (saved). Returns whether it's on now.</summary>
        public bool Toggle(int index)
        {
            if (heat == null || index < 0 || index >= heat.Modifiers.Count)
                return false;
            bool on = HeatData.Toggle(heat.Modifiers[index]);
            Refresh();
            return on;
        }

        public string RowText(int index)
        {
            Text label = index >= 0 && index < rows.Count && rows[index] != null ? rows[index].GetComponentInChildren<Text>() : null;
            return label != null ? label.text : "";
        }

        private void Refresh()
        {
            int count = heat != null ? heat.Modifiers.Count : 0;
            for (int i = 0; i < rows.Count; i++)
            {
                Button b = rows[i];
                if (b == null)
                    continue;
                bool exists = i < count && heat.Modifiers[i] != null;
                b.gameObject.SetActive(exists);
                if (!exists)
                    continue;
                HeatModifierData m = heat.Modifiers[i];
                Text label = b.GetComponentInChildren<Text>();
                if (label != null)
                    label.text = string.Format(HeatData.IsOn(m) ? onFormat : offFormat, m.CodeLine, m.DisplayName, m.Description,
                        m.CreditsBonus * 100f);
            }
            if (totalText != null)
                totalText.text = heat != null ? string.Format(totalFormat, heat.ActiveCount, heat.CreditsBonus * 100f) : "";
        }
    }
}
