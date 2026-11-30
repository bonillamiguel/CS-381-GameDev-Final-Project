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
    /// </summary>
    public static class EditorAssetUtil
    {
        public const string InputActionsPath = "Assets/Settings/InputSystem_Actions.inputactions";

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        /// <summary>Loads the ScriptableObject at path, or creates it there. Existing assets keep their GUID.</summary>
        public static T LoadOrCreate<T>(string path, out bool created) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            created = asset == null;
            if (asset != null)
                return asset;
            EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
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
        /// </summary>
        public static void Set(Object target, params (string field, object value)[] values)
        {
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
                        p.GetArrayElementAtIndex(k).objectReferenceValue = list[k] as Object;
                    break;
                default:
                    throw new System.ArgumentException($"Can't set '{p.name}' from a {value.GetType().Name}.");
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

        /// <summary>Saves a temporary GameObject as a prefab (overwriting, so GUIDs and references survive) and destroys it.</summary>
        public static GameObject SavePrefab(GameObject temp, string path)
        {
            EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, path, out bool ok);
            Object.DestroyImmediate(temp);
            if (!ok)
                Debug.LogError($"[EditorAssetUtil] Could not save prefab {path}.");
            return prefab;
        }
    }
}
