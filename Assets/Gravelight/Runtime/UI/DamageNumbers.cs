using System.Collections.Generic;
using Gravelight.Combat;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.UI
{
    /// <summary>
    /// Floating numbers where the player's hits land on enemies: gold and larger for the head (1.5x),
    /// white for the body, grey and smaller for an arm or leg (0.6x). They rise and fade in under a
    /// second. Starts itself with the game. Main thread only.
    /// </summary>
    public sealed class DamageNumbers : MonoBehaviour
    {
        private const float Life = 0.9f;
        private const int Pool = 16;
        private static readonly Color HeadColor = new Color(1f, 0.82f, 0.25f);
        private static readonly Color BodyColor = new Color(0.96f, 0.94f, 0.9f);
        private static readonly Color LimbColor = new Color(0.68f, 0.68f, 0.7f);
        private static readonly Color FireColor = new Color(1f, 0.55f, 0.15f);
        private static readonly Color FrostColor = new Color(0.55f, 0.85f, 1f);
        private static readonly Color LightningColor = new Color(0.8f, 0.68f, 1f);
        private static readonly Color PoisonColor = new Color(0.5f, 0.85f, 0.3f);

        private readonly List<Number> _numbers = new List<Number>();
        private RectTransform _root;
        private int _next;

        private sealed class Number
        {
            public Text Text;
            public Vector3 World;
            public float Age = Life;
            public Color Color;
        }

        /// <summary>How many numbers are on screen now (for tests).</summary>
        public int Showing
        {
            get
            {
                int n = 0;
                foreach (Number x in _numbers) if (x.Age < Life) n++;
                return n;
            }
        }

        /// <summary>The last line shown, such as "HEAD 33" (for tests and evidence).</summary>
        public string Last { get; private set; }

        /// <summary>How many numbers have been shown since start (for tests and evidence).</summary>
        public int Shown { get; private set; }

        /// <summary>The one instance, or null before the first scene loads.</summary>
        public static DamageNumbers Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject(nameof(DamageNumbers));
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<DamageNumbers>();
        }

        /// <summary>The text for a hit: "HEAD 33", "27", or "LEG 9".</summary>
        public static string Label(HitZone zone, float damage)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(damage));
            switch (zone)
            {
                case HitZone.Head: return "HEAD " + n;
                case HitZone.Arm: return "ARM " + n;
                case HitZone.Leg: return "LEG " + n;
                default: return n.ToString();
            }
        }

        private void Awake()
        {
            _root = UiKit.MakeCanvas(transform, "DamageNumbersCanvas", 105);
            for (int i = 0; i < Pool; i++)
            {
                Text t = UiKit.MakeText(_root, "Number" + i, 30, TextAnchor.MiddleCenter, Color.white);
                t.fontStyle = FontStyle.Bold;
                t.rectTransform.sizeDelta = new Vector2(240f, 50f);
                var shadow = t.GetComponent<Outline>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
                shadow.effectDistance = new Vector2(2f, -2f);
                t.enabled = false;
                _numbers.Add(new Number { Text = t });
            }
        }

        private void OnEnable()
        {
            BanditAI.Struck += HandleStruck;
            BanditAI.Hurt += HandleHurt;
        }

        private void OnDisable()
        {
            BanditAI.Struck -= HandleStruck;
            BanditAI.Hurt -= HandleHurt;
        }

        // Skill damage that is not a weapon hit: arrow rain, the wolf's bites, poison ticks.
        private void HandleHurt(BanditAI enemy, float damage, DamageKind kind)
        {
            if (damage < 0.5f) return;
            // Spread a little so a wave's numbers on one enemy do not sit on top of each other.
            Vector3 at = enemy.transform.position + Vector3.up * enemy.HitHeight * (kind == DamageKind.Poison ? 0.95f : 0.75f)
                         + CameraRight() * ((Shown % 3) - 1) * 0.18f;
            Show(at, damage, HitZone.Torso, kind);
        }

        private static Vector3 CameraRight() => Camera.main != null ? Camera.main.transform.right : Vector3.right;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void HandleStruck(BanditAI enemy, Hit hit, DamageResult result)
        {
            if (result.HealthDamage <= 0f || hit.Source == null || hit.Source.GetComponent<FighterController>() == null) return;
            Vector3 at = hit.Point ?? enemy.transform.position + Vector3.up * enemy.HitHeight * 0.7f;
            Show(at, result.HealthDamage, hit.Zone, hit.Kind);
        }

        /// <summary>The colour for a kind of damage that is not a plain weapon hit, or null for physical.</summary>
        public static Color? KindColor(DamageKind kind)
        {
            switch (kind)
            {
                case DamageKind.Fire: return FireColor;
                case DamageKind.Frost: return FrostColor;
                case DamageKind.Lightning: return LightningColor;
                case DamageKind.Poison: return PoisonColor;
                default: return null;
            }
        }

        /// <summary>The colour of the last number shown (for tests).</summary>
        public Color LastColor { get; private set; }

        /// <summary>Shows a number at a world point: coloured by zone, or by element for fire, frost, lightning and poison.</summary>
        public void Show(Vector3 world, float damage, HitZone zone, DamageKind kind = DamageKind.Physical)
        {
            Number n = _numbers[_next];
            _next = (_next + 1) % _numbers.Count;
            n.World = world;
            n.Age = 0f;
            n.Color = LastColor = KindColor(kind) ?? (zone == HitZone.Head ? HeadColor : zone == HitZone.Torso ? BodyColor : LimbColor);
            n.Text.text = Last = Label(zone, damage);
            Shown++;
            n.Text.fontSize = zone == HitZone.Head ? 40 : zone == HitZone.Torso ? 32 : 26;
            Place(n);
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            foreach (Number n in _numbers)
            {
                if (n.Age >= Life) continue;
                n.Age += dt;
                Place(n);
            }
        }

        private void Place(Number n)
        {
            Camera cam = Camera.main;
            if (cam == null || n.Age >= Life)
            {
                n.Text.enabled = false;
                return;
            }
            float k = n.Age / Life;
            Vector3 p = cam.WorldToScreenPoint(n.World + Vector3.up * (0.15f + 0.45f * k));
            if (p.z <= 0f)
            {
                n.Text.enabled = false;
                return;
            }
            n.Text.enabled = true;
            var canvas = (RectTransform)_root.transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, p, null, out Vector2 local);
            n.Text.rectTransform.anchoredPosition = local;
            Color c = n.Color;
            c.a = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
            n.Text.color = c;
        }
    }
}
