using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using UnityEngine;

namespace Game.Art
{
    /// <summary>
    /// Rewards that feel like rewards (look pass 3), one per level scene; listens to GameEvents only:
    ///   - credits earned (CreditsChanged, + only): a handful of coins burst out of him and fly back in, each with a
    ///     small sparkle as it lands, and "+N" in the sheet's digits rises over his head and fades (AudioManager plays the
    ///     chime);
    ///   - an upgrade picked: a ring and a burst of sparkles around him;
    ///   - an imagination fragment taken: a bigger burst in its own colours.
    /// Every effect runs on unscaled time (the upgrade screen pauses the game), has no collider, and is gone in about a
    /// second. Sprites and colours are set by the scene builder.
    /// </summary>
    public class RewardEffects : MonoBehaviour
    {
        [Header("Sprites (Kenney 1-bit)")]
        [SerializeField] private Sprite coinSprite;
        [SerializeField] private Sprite[] sparkleSprites = new Sprite[0];
        [SerializeField] private Sprite ringSprite;
        [Tooltip("0 to 9.")]
        [SerializeField] private Sprite[] digits = new Sprite[0];
        [SerializeField] private Sprite plusSprite;

        [Header("Credits")]
        [SerializeField] private Color coinColor = new Color(1f, 0.84f, 0.3f);
        [SerializeField] private Color popupColor = new Color(1f, 0.9f, 0.45f);
        [Tooltip("One coin per this many credits, at least Min Coins and at most Max Coins.")]
        [SerializeField, Min(1)] private int creditsPerCoin = 5;
        [SerializeField, Min(1)] private int minCoins = 3;
        [SerializeField, Min(1)] private int maxCoins = 9;
        [SerializeField, Min(0.1f)] private float burstRadius = 1.5f;
        [SerializeField, Min(0.1f)] private float coinTime = 0.85f;
        [SerializeField, Min(0.1f)] private float popupTime = 1.3f;
        [SerializeField, Min(0f)] private float popupRise = 1.1f;
        [SerializeField, Min(0.05f)] private float digitSize = 0.45f;

        [Header("Upgrade and fragment")]
        [SerializeField] private Color upgradeColor = new Color(0.45f, 1f, 0.6f);
        [SerializeField] private Color fragmentColorA = new Color(0.85f, 0.55f, 1f);
        [SerializeField] private Color fragmentColorB = new Color(1f, 0.85f, 0.4f);
        [SerializeField, Min(1)] private int upgradeSparkles = 8;
        [SerializeField, Min(1)] private int fragmentSparkles = 14;
        [SerializeField, Min(0.1f)] private float sparkleTime = 0.8f;

        [SerializeField] private int sortingOrder = 20;
        [Tooltip("Unlit, so a reward reads the same in a dark room (URP's Sprite-Unlit-Default).")]
        [SerializeField] private Material material;

        private enum Motion { Coin, Sparkle, Ring, Popup }

        private class Bit
        {
            public SpriteRenderer R;
            public Motion Motion;
            public Vector2 Out;
            public Color Color;
            public float Start, Life, Size;
            public bool Landed;
        }

        private readonly List<Bit> bits = new List<Bit>();
        private readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();
        private Transform popup;
        private float popupStart = -1f;
        private readonly List<SpriteRenderer> popupDigits = new List<SpriteRenderer>();

        /// <summary>Since the game started (smoke).</summary>
        public static int CoinBursts { get; private set; }
        public static int CoinsLanded { get; private set; }
        public static int UpgradeBursts { get; private set; }
        public static int FragmentBursts { get; private set; }
        /// <summary>The last "+N" shown (its N), and whether it's on screen now.</summary>
        public static int LastPopup { get; private set; }
        public bool PopupShowing => popupStart >= 0f;
        public int Live => bits.Count;

        private static float Now => Time.unscaledTime;

        private void OnEnable()
        {
            GameEvents.CreditsChanged += HandleCredits;
            GameEvents.UpgradePicked += HandleUpgrade;
            GameEvents.FragmentCollected += HandleFragment;
        }

        private void OnDisable()
        {
            GameEvents.CreditsChanged -= HandleCredits;
            GameEvents.UpgradePicked -= HandleUpgrade;
            GameEvents.FragmentCollected -= HandleFragment;
        }

        private static bool At(out Vector3 player)
        {
            Transform t = PlayerLocator.PlayerTransform;
            player = t != null ? t.position : Vector3.zero;
            return t != null;
        }

        private void HandleCredits(int total, int delta)
        {
            if (delta <= 0 || !At(out Vector3 at))
                return;
            CoinBursts++;
            int coins = Mathf.Clamp(Mathf.CeilToInt(delta / (float)creditsPerCoin), minCoins, maxCoins);
            for (int i = 0; i < coins; i++)
            {
                float angle = (i + Random.Range(-0.3f, 0.3f)) * Mathf.PI * 2f / coins;
                var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (burstRadius * Random.Range(0.7f, 1f));
                Add(coinSprite, Motion.Coin, at, dir, coinColor, coinTime * Random.Range(0.9f, 1.15f), 0.55f, i * 0.035f);
            }
            ShowPopup(delta);
        }

        private void HandleUpgrade(UpgradeData _)
        {
            if (!At(out Vector3 at))
                return;
            UpgradeBursts++;
            Burst(at, upgradeSparkles, upgradeColor, upgradeColor, 1.3f);
        }

        private void HandleFragment(UpgradeData _)
        {
            if (!At(out Vector3 at))
                return;
            FragmentBursts++;
            Burst(at, fragmentSparkles, fragmentColorA, fragmentColorB, 2f);
        }

        private void Burst(Vector3 at, int count, Color a, Color b, float reach)
        {
            Add(ringSprite, Motion.Ring, at, Vector2.one * reach * 1.6f, a, sparkleTime, 0.3f, 0f);
            for (int i = 0; i < count; i++)
            {
                float angle = (i + Random.Range(-0.3f, 0.3f)) * Mathf.PI * 2f / count;
                var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (reach * Random.Range(0.6f, 1f));
                Add(Sparkle(i), Motion.Sparkle, at, dir, i % 2 == 0 ? a : b, sparkleTime * Random.Range(0.8f, 1.2f),
                    Random.Range(0.4f, 0.6f), i * 0.012f);
            }
        }

        private Sprite Sparkle(int i) => sparkleSprites.Length > 0 ? sparkleSprites[i % sparkleSprites.Length] : null;

        private void Add(Sprite sprite, Motion motion, Vector3 at, Vector2 dir, Color colour, float life, float size, float delay)
        {
            if (sprite == null)
                return;
            SpriteRenderer r = Take(sprite);
            r.transform.position = at;
            r.transform.localScale = Vector3.zero;
            r.color = Color.clear;
            bits.Add(new Bit { R = r, Motion = motion, Out = dir, Color = colour, Start = Now + delay, Life = life, Size = size });
        }

        private SpriteRenderer Take(Sprite sprite)
        {
            SpriteRenderer r = pool.Count > 0 ? pool.Pop() : null;
            if (r == null)
            {
                var go = new GameObject("Reward bit");
                go.transform.SetParent(transform, false);
                r = go.AddComponent<SpriteRenderer>();
                r.sortingOrder = sortingOrder;
                if (material != null)
                    r.sharedMaterial = material;
            }
            r.gameObject.SetActive(true);
            r.sprite = sprite;
            r.flipX = false;
            return r;
        }

        private void LateUpdate()
        {
            bool player = At(out Vector3 home);
            float now = Now;
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                Bit b = bits[i];
                float k = (now - b.Start) / b.Life;
                if (k < 0f)
                    continue;
                if (k >= 1f)
                {
                    if (b.Motion == Motion.Coin && !b.Landed)
                        Land(b, home);
                    Release(b.R);
                    bits.RemoveAt(i);
                    continue;
                }
                Step(b, k, player ? home : b.R.transform.position);
            }
            UpdatePopup(player, home, now);
        }

        private void Step(Bit b, float k, Vector3 home)
        {
            Transform t = b.R.transform;
            switch (b.Motion)
            {
                case Motion.Coin:
                {
                    // Out fast and up a little (a toss), hang, then sucked back into him faster and faster.
                    const float split = 0.45f;
                    Vector3 peak = home + (Vector3)b.Out + Vector3.up * 0.35f;
                    if (k < split)
                    {
                        float e = 1f - Mathf.Pow(1f - k / split, 3f);
                        t.position = Vector3.Lerp(home, peak, e) + Vector3.up * (Mathf.Sin(e * Mathf.PI) * 0.4f);
                    }
                    else
                    {
                        float e = (k - split) / (1f - split);
                        t.position = Vector3.Lerp(peak, home, e * e);
                    }
                    float spin = Mathf.Abs(Mathf.Cos(k * 14f)); // a coin turning over: thin, wide, thin
                    float s = b.Size * Mathf.Min(1f, k * 8f);
                    t.localScale = new Vector3(s * Mathf.Max(0.25f, spin), s, 1f);
                    b.R.color = b.Color;
                    break;
                }
                case Motion.Sparkle:
                {
                    float e = 1f - (1f - k) * (1f - k);
                    t.position = home + (Vector3)(b.Out * e);
                    float s = b.Size * (k < 0.2f ? k / 0.2f : 1f - (k - 0.2f) / 0.8f * 0.6f);
                    t.localScale = new Vector3(s, s, 1f);
                    t.localRotation = Quaternion.Euler(0f, 0f, k * 120f);
                    b.R.color = new Color(b.Color.r, b.Color.g, b.Color.b, 1f - k * k);
                    break;
                }
                case Motion.Ring:
                {
                    float e = 1f - (1f - k) * (1f - k);
                    float s = Mathf.Lerp(b.Size, b.Out.x, e);
                    t.position = home;
                    t.localScale = new Vector3(s, s, 1f);
                    b.R.color = new Color(b.Color.r, b.Color.g, b.Color.b, 0.85f * (1f - k));
                    break;
                }
            }
        }

        /// <summary>A coin reaches him: a tiny sparkle where it went in.</summary>
        private void Land(Bit coin, Vector3 home)
        {
            coin.Landed = true;
            CoinsLanded++;
            Add(Sparkle(CoinsLanded), Motion.Sparkle, home, Random.insideUnitCircle * 0.5f, popupColor, 0.35f, 0.35f, 0f);
        }

        private void Release(SpriteRenderer r)
        {
            r.gameObject.SetActive(false);
            pool.Push(r);
        }

        // ---------- "+N" ----------

        private void ShowPopup(int amount)
        {
            if (digits.Length < 10)
                return;
            LastPopup = amount;
            if (popup == null)
            {
                popup = new GameObject("Credits popup").transform;
                popup.SetParent(transform, false);
            }
            string text = amount.ToString();
            int count = text.Length + (plusSprite != null ? 1 : 0);
            while (popupDigits.Count < count)
            {
                var r = new GameObject("Digit").AddComponent<SpriteRenderer>();
                r.transform.SetParent(popup, false);
                r.sortingOrder = sortingOrder + 1;
                if (material != null)
                    r.sharedMaterial = material;
                r.gameObject.AddComponent<SpriteOutline>(); // dark edge: reads on the Core's white floor too
                popupDigits.Add(r);
            }
            for (int i = 0; i < popupDigits.Count; i++)
            {
                SpriteRenderer r = popupDigits[i];
                r.enabled = i < count;
                if (i >= count)
                    continue;
                bool plus = plusSprite != null && i == 0;
                r.sprite = plus ? plusSprite : digits[text[i - (plusSprite != null ? 1 : 0)] - '0'];
                r.transform.localPosition = new Vector3((i - (count - 1) * 0.5f) * digitSize * 0.8f, 0f, 0f);
                r.transform.localScale = Vector3.one * digitSize;
            }
            popupStart = Now + coinTime * 0.2f; // while the coins are still out (the upgrade screen opens 0.6 s after a clear)
        }

        private void UpdatePopup(bool player, Vector3 home, float now)
        {
            if (popup == null || popupStart < 0f)
                return;
            float k = (now - popupStart) / popupTime;
            if (k >= 1f || !player)
            {
                popupStart = -1f;
                popup.gameObject.SetActive(false);
                return;
            }
            popup.gameObject.SetActive(k >= 0f);
            if (k < 0f)
                return;
            float rise = 1f - (1f - k) * (1f - k);
            popup.position = home + Vector3.up * (0.9f + popupRise * rise);
            float pop = k < 0.12f ? Mathf.Lerp(0.4f, 1.25f, k / 0.12f) : k < 0.22f ? Mathf.Lerp(1.25f, 1f, (k - 0.12f) / 0.1f) : 1f;
            popup.localScale = Vector3.one * pop;
            float a = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f;
            foreach (SpriteRenderer r in popupDigits)
                r.color = new Color(popupColor.r, popupColor.g, popupColor.b, a);
        }
    }
}
