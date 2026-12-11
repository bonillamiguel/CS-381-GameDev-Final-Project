using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Tools.EditorTools
{
    /// <summary>
    /// Small helpers shared by the Tools menu builders: folders, create-or-load assets, and writing
    /// private [SerializeField]s through SerializedObject so the builders never need public setters.
    ///
    /// Create-only policy: builders only fill in assets that didn't exist yet. An asset (data asset, prefab, tile)
    /// that already exists is kept as it is, so values someone tuned in the Inspector are never overwritten:
    ///   Set(...)          on an existing asset does nothing;
    ///   SavePrefab(...)   for an existing prefab keeps it (the new one is thrown away);
    ///   MayWrite(...)     tells other writers (CopySerialized, LoadPrefabContents + SaveAsPrefabAsset, direct field
    ///                     assignments) whether they may touch an asset.
    /// Assets created earlier in the same run can still be filled in (a builder creates, then sets). Objects that
    /// aren't saved assets (scene objects, a prefab being built in memory) are always written; scenes are rebuilt.
    /// To overwrite existing assets with the builders' defaults, use ResetToDefaults (Tools > Playtest > Reset Assets
    /// to Defaults), which runs a build with OverwriteExisting on.
    /// </summary>
    public static class EditorAssetUtil
    {
        public const string InputActionsPath = "Assets/Settings/InputSystem_Actions.inputactions";

        // ---------- Create-only policy ----------

        private static readonly HashSet<string> CreatedThisRun = new HashSet<string>();
        private static readonly HashSet<string> KeptThisRun = new HashSet<string>();

        /// <summary>True only inside ResetToDefaults: builders overwrite existing assets with their defaults.</summary>
        public static bool OverwriteExisting { get; private set; }

        /// <summary>
        /// May a builder write this asset path? Yes if it doesn't exist yet, was created during this run, or we're
        /// resetting to defaults.
        /// </summary>
        public static bool MayWrite(string path)
        {
            if (OverwriteExisting || string.IsNullOrEmpty(path) || CreatedThisRun.Contains(path))
                return true;
            if (AssetDatabase.LoadMainAssetAtPath(path) == null)
                return true;
            Keep(path);
            return false;
        }

        /// <summary>May a builder write this object? Always for scene / in-memory objects; for saved assets see MayWrite(path).</summary>
        public static bool MayWrite(Object target) =>
            target == null || !EditorUtility.IsPersistent(target) || MayWrite(AssetDatabase.GetAssetPath(target));

        /// <summary>Marks a path as created by this run (so the builder may keep filling it in).</summary>
        public static void MarkCreated(string path)
        {
            if (!string.IsNullOrEmpty(path))
                CreatedThisRun.Add(path);
        }

        /// <summary>
        /// Look pass 2: an asset made by an older pass of its builder (its int versionField is below version) may be
        /// written once more, so a redesign reaches assets the previous build already made. The builder then stores the
        /// new version, and the asset is create-only again (Inspector tuning after that is kept).
        /// </summary>
        public static bool RebuildIfOlder(string path, string versionField, int version)
        {
            Object asset = AssetDatabase.LoadMainAssetAtPath(path);
            if (asset == null)
                return false;
            SerializedProperty p = new SerializedObject(asset).FindProperty(versionField);
            if (p == null || p.intValue >= version)
                return false;
            MarkCreated(path);
            Debug.Log($"[EditorAssetUtil] {path}: made by builder pass {p.intValue}, rebuilt as pass {version}.", asset);
            return true;
        }

        /// <summary>
        /// S12 balance pass: a one-time migration of an existing asset. Each field is written only while it still holds
        /// the value it was shipped with (old), so a value someone tuned in the Inspector since is kept, and running it
        /// again changes nothing. Values: float (compared approximately), int, bool, string, Enum. Returns how many fields
        /// changed (and logs them). Does nothing to a missing asset.
        /// </summary>
        public static int Migrate(Object asset, params (string field, object old, object now)[] changes)
        {
            if (asset == null)
                return 0;
            var so = new SerializedObject(asset);
            var changed = new List<string>();
            foreach (var (field, old, now) in changes)
            {
                SerializedProperty p = Prop(so, field);
                if (!Holds(p, old) || Holds(p, now))
                    continue;
                SetValue(p, now);
                changed.Add($"{field} {old} -> {now}");
            }
            if (changed.Count == 0)
                return 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            Debug.Log($"[EditorAssetUtil] {asset.name}: {string.Join(", ", changed)} (S12 balance).", asset);
            return changed.Count;
        }

        /// <summary>Does the property hold this value? (Floats approximately; enums by their number.)</summary>
        private static bool Holds(SerializedProperty p, object value)
        {
            switch (value)
            {
                case float f: return p.propertyType == SerializedPropertyType.Float ? Mathf.Abs(p.floatValue - f) < 0.0001f : p.intValue == Mathf.RoundToInt(f);
                case int i when p.propertyType == SerializedPropertyType.Float: return Mathf.Abs(p.floatValue - i) < 0.0001f;
                case int i: return p.intValue == i;
                case bool b: return p.boolValue == b;
                case string s: return p.stringValue == s;
                case System.Enum e: return p.intValue == System.Convert.ToInt32(e);
                default: throw new System.ArgumentException($"Migrate can't compare {value?.GetType().Name ?? "null"} ({p.name}).");
            }
        }

        /// <summary>
        /// Runs a build that overwrites existing assets with the builders' default values (asks first in the Editor).
        /// Returns false if cancelled.
        /// </summary>
        public static bool ResetToDefaults(string what, System.Action build)
        {
            if (!Application.isBatchMode && !EditorUtility.DisplayDialog("Reset to defaults",
                    $"Overwrite {what} with the builders' default values?\n\nEvery value tuned in the Inspector on those assets is lost " +
                    "(git can bring it back).", "Overwrite", "Cancel"))
                return false;
            OverwriteExisting = true;
            try
            {
                build();
            }
            finally
            {
                OverwriteExisting = false;
                EndRun();
            }
            Debug.Log($"[EditorAssetUtil] Reset {what} to the builders' defaults.");
            return true;
        }

        /// <summary>Logs how many existing assets were kept, and starts a new run. Called after each builder menu / build.</summary>
        public static void EndRun()
        {
            if (KeptThisRun.Count > 0)
                Debug.Log($"[EditorAssetUtil] Kept {KeptThisRun.Count} existing asset(s) as they are (tuned values untouched). " +
                          "Tools > Playtest > Reset Assets to Defaults overwrites them.\n" + string.Join("\n", KeptThisRun.OrderBy(p => p)));
            KeptThisRun.Clear();
            CreatedThisRun.Clear();
        }

        private static void Keep(string path) => KeptThisRun.Add(path);

        /// <summary>A builder run ends when the Editor ticks again (menu items run in one go), so "created this run" resets.</summary>
        [InitializeOnLoadMethod]
        private static void HookEndOfRun() => EditorApplication.update += () =>
        {
            if (CreatedThisRun.Count > 0 || KeptThisRun.Count > 0)
                EndRun();
        };

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        /// <summary>
        /// Loads the ScriptableObject at path, or creates it there. Existing assets keep their GUID; with the create-only
        /// policy the builder's Set calls on an existing asset do nothing (created = false), unless resetting.
        /// </summary>
        public static T LoadOrCreate<T>(string path, out bool created) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            created = asset == null;
            if (asset != null)
                return asset;
            EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            MarkCreated(path);
            return asset;
        }

        public static T LoadOrCreate<T>(string path) where T : ScriptableObject => LoadOrCreate<T>(path, out _);

        public static SerializedProperty Prop(SerializedObject so, string field)
        {
            SerializedProperty p = so.FindProperty(field);
            if (p == null)
                throw new System.InvalidOperationException(
                    $"{so.targetObject.GetType().Name} has no serialized field '{field}'. Update the builder to match.");
            return p;
        }

        /// <summary>
        /// Sets serialized fields by name. Supported values: float, int, bool, string, Enum, Color,
        /// Vector2, Vector3, UnityEngine.Object (or null), and IList of UnityEngine.Object.
        /// Does nothing on an asset that already existed before this run (create-only policy; see the class summary).
        /// </summary>
        public static void Set(Object target, params (string field, object value)[] values)
        {
            if (!MayWrite(target))
                return;
            var so = new SerializedObject(target);
            foreach (var (field, value) in values)
                SetValue(Prop(so, field), value);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        private static void SetValue(SerializedProperty p, object value)
        {
            switch (value)
            {
                case null: p.objectReferenceValue = null; break;
                case float f: p.floatValue = f; break;
                case int i when p.propertyType == SerializedPropertyType.Float: p.floatValue = i; break;
                case int i: p.intValue = i; break;
                case bool b: p.boolValue = b; break;
                case string s: p.stringValue = s; break;
                case System.Enum e: p.intValue = System.Convert.ToInt32(e); break;
                case Color c: p.colorValue = c; break;
                case Vector2 v2: p.vector2Value = v2; break;
                case Vector3 v3: p.vector3Value = v3; break;
                case Object o: p.objectReferenceValue = o; break;
                case System.Collections.IList list:
                    p.arraySize = list.Count;
                    for (int k = 0; k < list.Count; k++)
                    {
                        SerializedProperty element = p.GetArrayElementAtIndex(k);
                        if (element.propertyType == SerializedPropertyType.ObjectReference)
                            element.objectReferenceValue = list[k] as Object;
                        else if (list[k] != null && element.propertyType == SerializedPropertyType.Generic)
                            SetFields(element, list[k]); // a [Serializable] class: field by field
                        else
                            SetValue(element, list[k]);
                    }
                    break;
                default:
                    throw new System.ArgumentException($"Can't set '{p.name}' from a {value.GetType().Name}.");
            }
        }

        /// <summary>Sets the public fields of a [Serializable] class element from an instance of it.</summary>
        private static void SetFields(SerializedProperty element, object value)
        {
            foreach (System.Reflection.FieldInfo f in value.GetType().GetFields(
                         System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
            {
                SerializedProperty child = element.FindPropertyRelative(f.Name);
                if (child != null)
                    SetValue(child, f.GetValue(value));
            }
        }

        /// <summary>The InputActionReference sub-asset for e.g. "Player/Attack" in the project-wide actions.</summary>
        public static InputActionReference ActionRef(string mapSlashAction)
        {
            var refs = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath).OfType<InputActionReference>();
            foreach (var r in refs)
            {
                InputAction action = r.action;
                if (action != null && $"{action.actionMap?.name}/{action.name}" == mapSlashAction)
                    return r;
            }
            Debug.LogWarning($"[EditorAssetUtil] No input action '{mapSlashAction}' in {InputActionsPath}.");
            return null;
        }

        public static List<T> LoadAllInFolder<T>(string folder) where T : Object
        {
            if (!AssetDatabase.IsValidFolder(folder))
                return new List<T>();
            return AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(p => p)
                .Select(AssetDatabase.LoadAssetAtPath<T>)
                .Where(a => a != null)
                .ToList();
        }

        /// <summary>Adds the component if missing and returns it.</summary>
        public static T GetOrAdd<T>(GameObject go) where T : Component
        {
            return go.TryGetComponent(out T existing) ? existing : go.AddComponent<T>();
        }

        /// <summary>Finds or creates a direct child by name, with a reset local transform.</summary>
        public static GameObject Child(Transform parent, string name, Vector3 localPosition = default)
        {
            Transform child = parent.Find(name);
            if (child == null)
            {
                child = new GameObject(name).transform;
                child.SetParent(parent, false);
            }
            child.SetLocalPositionAndRotation(localPosition, Quaternion.identity);
            child.localScale = Vector3.one;
            return child.gameObject;
        }

        /// <summary>
        /// Saves a temporary GameObject as a prefab and destroys it. If the prefab already exists it is kept as it is
        /// (create-only policy) and returned; when resetting it is overwritten in place, so GUIDs and references survive.
        /// </summary>
        public static GameObject SavePrefab(GameObject temp, string path)
        {
            if (!MayWrite(path))
            {
                Object.DestroyImmediate(temp);
                return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, path, out bool ok);
            Object.DestroyImmediate(temp);
            if (!ok)
                Debug.LogError($"[EditorAssetUtil] Could not save prefab {path}.");
            else
                MarkCreated(path);
            return prefab;
        }
    }
}
