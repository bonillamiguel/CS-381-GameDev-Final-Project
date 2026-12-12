using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.Meta
{
    /// <summary>
    /// Fades between scenes (S8 item 11): every scene fades in from black, and SceneFlow.Load fades out first. Made
    /// once at startup and kept across scenes (a top-most overlay canvas that never blocks clicks). Unscaled time, so it
    /// works while paused.
    /// </summary>
    public class SceneFader : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float fadeOutTime = 0.18f;
        [SerializeField, Min(0f)] private float fadeInTime = 0.35f;
        [SerializeField] private Color colour = Color.black;
        [SerializeField] private int sortingOrder = 32000;

        private Image image;
        private Coroutine running;
        private string loading;

        public static SceneFader Instance { get; private set; }
        public bool Fading => running != null;
        /// <summary>A scene was asked for and hasn't loaded yet (fading out, or loading).</summary>
        public bool Pending { get; private set; }
        /// <summary>Since the game started (smoke).</summary>
        public int FadeIns { get; private set; }
        public int FadeOuts { get; private set; }
        public float Alpha => image != null ? image.color.a : 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create()
        {
            if (Instance != null)
                return;
            var go = new GameObject("SceneFader");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<SceneFader>();
        }

        private void Awake()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var imageGo = new GameObject("Fade");
            imageGo.transform.SetParent(transform, false);
            image = imageGo.AddComponent<Image>();
            image.raycastTarget = false;
            var rt = image.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            SetAlpha(1f);
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void Start()
        {
            // The first scene: if its load event came before this existed, fade it in anyway (never stay black).
            if (running == null && loading == null && Alpha > 0f)
            {
                running = StartCoroutine(Fade(Alpha, 0f, fadeInTime, null));
                FadeIns++;
            }
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (Instance == this)
                Instance = null;
        }

        private void SetAlpha(float a)
        {
            image.color = new Color(colour.r, colour.g, colour.b, a);
            image.enabled = a > 0.001f;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single)
                return;
            loading = null;
            Pending = false;
            if (running != null)
                StopCoroutine(running);
            running = StartCoroutine(Fade(Mathf.Max(Alpha, 1f), 0f, fadeInTime, null));
            FadeIns++;
        }

        /// <summary>Fades to black, then loads the scene (a second request while fading just changes the scene).</summary>
        public void FadeOutThenLoad(string sceneName)
        {
            if (loading != null)
            {
                loading = sceneName;
                return;
            }
            loading = sceneName;
            Pending = true;
            if (running != null)
                StopCoroutine(running);
            FadeOuts++;
            running = StartCoroutine(Fade(Alpha, 1f, fadeOutTime, () =>
            {
                string target = loading;
                loading = null;
                if (string.IsNullOrEmpty(target))
                    return;
                GamePause.ResetAll(); // again: something may have paused during the fade
                SceneManager.LoadScene(target);
            }));
        }

        public float FadeOutTime => fadeOutTime;

        private IEnumerator Fade(float from, float to, float time, System.Action then)
        {
            float t = 0f;
            while (t < time)
            {
                t += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f); // a loading hitch doesn't skip the fade
                SetAlpha(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / time)));
                yield return null;
            }
            SetAlpha(to);
            running = null;
            then?.Invoke();
        }
    }
}
