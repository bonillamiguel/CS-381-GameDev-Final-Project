using UnityEditor;

namespace Game.Enemies.EditorTools
{
    /// <summary>
    /// Tools > Enemies > Show Flow Field (Scene view): an Editor-only debug toggle. While on, the active room's flow
    /// field is drawn in the Scene view during Play (EnemyNavigator.OnDrawGizmos): an arrow per node toward the
    /// neighbour enemies walk to (green near the player, cyan far), a circle on the player's node and a small red square
    /// on every node a 2x2 body can't stand on. Turn on Gizmos in the Scene view to see it. Saved per user (EditorPrefs).
    /// </summary>
    public static class FlowFieldGizmoMenu
    {
        private const string MenuPath = "Tools/Enemies/Show Flow Field (Scene view)";

        [MenuItem(MenuPath)]
        private static void Toggle()
        {
            bool on = !EditorPrefs.GetBool(EnemyNavigator.ShowFieldPref, false);
            EditorPrefs.SetBool(EnemyNavigator.ShowFieldPref, on);
            SceneView.RepaintAll();
        }

        [MenuItem(MenuPath, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, EditorPrefs.GetBool(EnemyNavigator.ShowFieldPref, false));
            return true;
        }
    }
}
