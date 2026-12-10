using Game.Art.EditorTools;
using Game.Tools.EditorTools;
using Game.UI;
using Game.UI.EditorTools;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Story.EditorTools
{
    /// <summary>
    /// Things the player reads with E in a level (Readable): the message prefab for Elden Necklace's ground messages, and
    /// the ReadableReader (the "[E] read" prompt) for a level scene. Prefabs are create-only like every builder.
    /// </summary>
    public static class ReadableBuilder
    {
        public const string Folder = "Assets/_Project/Prefabs/Story";
        public const string GroundMessagePath = Folder + "/GroundMessage.prefab";
        public const string NotePath = Folder + "/Note4472.prefab";
        private const int PropOrder = 5; // over the floor and the telegraphs, under enemies and the player
        private const float TriggerRadius = 1f;

        /// <summary>A readable prop: sprite from the art library (with its glow), a trigger, a Readable.</summary>
        public static Readable BuildProp(string path, string artKey, string glowKey, string prompt)
        {
            var root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
            var sprite = root.AddComponent<SpriteRenderer>();
            sprite.sortingOrder = PropOrder;
            ArtApplier.Paint(sprite, artKey);
            ArtApplier.Glow(sprite, glowKey, bob: false);
            var trigger = root.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = TriggerRadius;
            var readable = root.AddComponent<Readable>();
            EditorAssetUtil.Set(readable, ("prompt", prompt));
            GameObject prefab = EditorAssetUtil.SavePrefab(root, path);
            return prefab != null ? prefab.GetComponent<Readable>() : null;
        }

        /// <summary>Elden Necklace's message on the ground (a scroll, glowing faint orange).</summary>
        public static Readable BuildGroundMessage() =>
            BuildProp(GroundMessagePath, "story.message", "story.message.glow", "[E] read the message");

        /// <summary>One of Employee 4472's notes (a folded receipt, glowing pale cyan).</summary>
        public static Readable BuildNote() =>
            BuildProp(NotePath, "story.note", "story.note.glow", "[E] read the note");

        /// <summary>The ReadableReader and its prompt (bottom centre, over the HUD) in the open scene.</summary>
        public static ReadableReader BuildReader(UiTheme theme, DialogueRunner runner)
        {
            Canvas canvas = UiFactory.Canvas("ReadPrompt", PlaytestUiBuilder.HudOrder, theme);
            RectTransform panel = UiFactory.Panel(canvas.transform, "PromptPanel", new Vector2(0.5f, 0f), new Vector2(0f, 200f),
                vertical: false, TextAnchor.MiddleCenter, theme);
            Text text = UiFactory.LayoutLabel(panel, "PromptText", "[E] read", theme.bodySize, theme.text, TextAnchor.MiddleCenter);
            panel.gameObject.SetActive(false);
            var reader = canvas.gameObject.AddComponent<ReadableReader>();
            EditorAssetUtil.Set(reader,
                ("runner", runner),
                ("promptPanel", panel.gameObject),
                ("promptText", text),
                ("interactAction", EditorAssetUtil.ActionRef("Player/Interact")));
            return reader;
        }
    }
}
