using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Controls
{
    /// <summary>
    /// Menus with a gamepad (stretch #10). On the EventSystem of every scene (UiFactory). While the gamepad is in use and
    /// nothing usable is selected, selects the top-left button of the window drawn on top, so the d-pad / stick always
    /// has somewhere to start (menus that choose their own first button still do). Keeps the selected button scrolled
    /// into view inside a ScrollRect (the archive, the LeetGrind list). Text inputs are never picked.
    /// </summary>
    [RequireComponent(typeof(EventSystem))]
    public class GamepadSelection : MonoBehaviour
    {
        [Tooltip("Pixels kept between a selected button and the edge of its scroll view.")]
        [SerializeField, Min(0f)] private float scrollMargin = 12f;

        private EventSystem system;
        private GameObject scrolledTo;
        private readonly List<int> pathA = new List<int>();
        private readonly List<int> pathB = new List<int>();

        /// <summary>What the last automatic pick chose (smoke test).</summary>
        public GameObject LastPicked { get; private set; }

        private void Awake() => system = GetComponent<EventSystem>();

        private void LateUpdate()
        {
            if (system == null || !ControlScheme.UsingGamepad)
                return;
            GameObject selected = system.currentSelectedGameObject;
            if (!Usable(selected))
            {
                Selectable pick = Pick();
                if (pick != null)
                {
                    system.SetSelectedGameObject(pick.gameObject);
                    LastPicked = pick.gameObject;
                    selected = pick.gameObject;
                }
            }
            if (selected != null && selected != scrolledTo)
            {
                scrolledTo = selected;
                ScrollIntoView(selected);
            }
        }

        private static bool Usable(GameObject go) =>
            go != null && go.activeInHierarchy && go.TryGetComponent(out Selectable s) && s.IsInteractable() && !(s is InputField);

        /// <summary>The top-left button of the window on top (the root canvas child it's under), or null.</summary>
        public Selectable Pick()
        {
            Selectable top = null;
            foreach (Selectable s in Selectable.allSelectablesArray)
            {
                if (!Usable(s.gameObject) || s.navigation.mode == Navigation.Mode.None)
                    continue;
                if (top == null || DrawnAbove(s, top))
                    top = s;
            }
            if (top == null)
                return null;
            Transform window = Window(top.transform);
            Selectable best = null;
            Vector3 bestPos = Vector3.zero;
            foreach (Selectable s in Selectable.allSelectablesArray)
            {
                if (!Usable(s.gameObject) || s.navigation.mode == Navigation.Mode.None || Window(s.transform) != window)
                    continue;
                Vector3 p = s.transform.position;
                if (best == null || p.y > bestPos.y + 1f || Mathf.Abs(p.y - bestPos.y) <= 1f && p.x < bestPos.x)
                {
                    best = s;
                    bestPos = p;
                }
            }
            return best;
        }

        private static Transform Window(Transform t)
        {
            Canvas canvas = t.GetComponentInParent<Canvas>();
            Transform root = canvas != null ? canvas.rootCanvas.transform : null;
            while (t.parent != null && t.parent != root)
                t = t.parent;
            return t;
        }

        private bool DrawnAbove(Selectable a, Selectable b)
        {
            Canvas ca = a.GetComponentInParent<Canvas>(), cb = b.GetComponentInParent<Canvas>();
            int oa = ca != null ? ca.rootCanvas.sortingOrder : 0, ob = cb != null ? cb.rootCanvas.sortingOrder : 0;
            if (oa != ob)
                return oa > ob;
            Path(a.transform, pathA);
            Path(b.transform, pathB);
            for (int i = 0; i < pathA.Count && i < pathB.Count; i++)
                if (pathA[i] != pathB[i])
                    return pathA[i] > pathB[i]; // later siblings draw on top
            return pathA.Count > pathB.Count;
        }

        private static void Path(Transform t, List<int> into)
        {
            into.Clear();
            for (; t != null; t = t.parent)
                into.Insert(0, t.GetSiblingIndex());
        }

        private void ScrollIntoView(GameObject selected)
        {
            ScrollRect scroll = selected.GetComponentInParent<ScrollRect>();
            if (scroll == null || scroll.content == null || !scroll.vertical)
                return;
            RectTransform viewport = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
            var item = selected.transform as RectTransform;
            if (item == null || !item.IsChildOf(scroll.content))
                return;
            Bounds b = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, item);
            Rect view = viewport.rect;
            float shift = 0f;
            if (b.max.y > view.yMax - scrollMargin)
                shift = b.max.y - (view.yMax - scrollMargin);
            else if (b.min.y < view.yMin + scrollMargin)
                shift = b.min.y - (view.yMin + scrollMargin);
            if (Mathf.Approximately(shift, 0f))
                return;
            scroll.StopMovement();
            scroll.content.anchoredPosition -= new Vector2(0f, shift);
        }
    }
}
