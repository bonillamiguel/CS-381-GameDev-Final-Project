using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace Game.LeetGrind.EditorTools
{
    /// <summary>
    /// Tools > LeetGrind > Java Runner Test. Editor-only: type Java, press Run, see the JavaRunResult (stdout, stderr,
    /// exit code, compiled, timed out, time). Works outside Play mode. The editor stays responsive while it runs.
    /// </summary>
    public class JavaRunnerWindow : EditorWindow
    {
        private const string HelloWorld =
            "public class Main {\n    public static void main(String[] args) {\n        System.out.println(\"Hello, world!\");\n    }\n}\n";

        [SerializeField] private string source = HelloWorld;
        [SerializeField] private JavaRunnerSettings settings = new JavaRunnerSettings();
        private Task<JavaRunResult> running;
        private JavaRunResult last;
        private Vector2 sourceScroll, outputScroll;

        [MenuItem("Tools/LeetGrind/Java Runner Test")]
        private static void OpenWindow() => GetWindow<JavaRunnerWindow>("Java Runner");

        private void OnEnable() => EditorApplication.update += Poll;
        private void OnDisable() => EditorApplication.update -= Poll;

        private void Poll()
        {
            if (running == null || !running.IsCompleted)
                return;
            last = running.Result;
            running = null;
            Debug.Log($"[JavaRunner] {last}\nstdout:\n{last.Stdout}\nstderr:\n{last.Stderr}{(last.Error.Length > 0 ? "\nerror: " + last.Error : "")}");
            Repaint();
        }

        private void OnGUI()
        {
            var runner = new JavaRunner(settings);
            EditorGUILayout.LabelField("java", runner.JdkFound ? runner.JavaPath : "MISSING: " + runner.JavaPath);
            settings.timeoutSeconds = EditorGUILayout.Slider("Timeout (s)", settings.timeoutSeconds, 0.5f, 30f);

            EditorGUILayout.LabelField("Main.java");
            sourceScroll = EditorGUILayout.BeginScrollView(sourceScroll, GUILayout.Height(220));
            source = EditorGUILayout.TextArea(source, GUILayout.ExpandHeight(true));
            EditorGUILayout.EndScrollView();

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(running != null))
                {
                    if (GUILayout.Button(running != null ? "Running..." : "Run"))
                        running = runner.RunAsync(source);
                    if (GUILayout.Button("Hello world"))
                        source = HelloWorld;
                    if (GUILayout.Button("Infinite loop"))
                        source = "public class Main {\n    public static void main(String[] args) {\n        while (true) { }\n    }\n}\n";
                }
            }

            if (last == null)
                return;
            outputScroll = EditorGUILayout.BeginScrollView(outputScroll);
            EditorGUILayout.LabelField(last.ToString(), EditorStyles.boldLabel);
            if (last.Error.Length > 0)
                EditorGUILayout.HelpBox(last.Error, MessageType.Error);
            EditorGUILayout.LabelField("stdout");
            EditorGUILayout.TextArea(last.Stdout);
            EditorGUILayout.LabelField("stderr");
            EditorGUILayout.TextArea(last.Stderr);
            EditorGUILayout.EndScrollView();
        }
    }
}
