using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.UI
{
    /// <summary>
    /// Minimal step-1 HUD, built in code at runtime: health and stamina bars,
    /// engaged-enemy count, a pulsing Overwhelmed indicator, a hit flash,
    /// a crosshair and the death message. Uses a Screen Space Overlay canvas,
    /// which ScreenCapture includes in screenshots.
    /// </summary>
    public sealed class CombatHud : MonoBehaviour
    {
        [SerializeField] private FighterController _fighter;
        [SerializeField] private HudConfig _config;

        private RectTransform _healthFill;
        private RectTransform _staminaFill;
        private Image _staminaFillImage;
        private Text _overwhelmed;
        private Text _engaged;
        private Text _death;
        private Image _flash;
        private float _flashTimer;
        private bool _built;

        /// <summary>Wires dependencies (used by ArenaBuilder).</summary>
        public void Configure(FighterController fighter, HudConfig config)
        {
            _fighter = fighter;
            _config = config;
            if (Application.isPlaying) Build();
        }

        /// <summary>Show the built-in "YOU DIED" message. The raid layer turns it off and shows its own summary.</summary>
        public bool ShowDeathMessage { get; set; } = true;

        /// <summary>True while the Overwhelmed indicator is visible (for tests and the demo).</summary>
        public bool IsOverwhelmedShown => _overwhelmed != null && _overwhelmed.enabled;

        private void Start() => Build();

        private void Build()
        {
            if (_built || _fighter == null || _config == null) return;
            _built = true;

            var canvasGo = new GameObject("HudCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var root = (RectTransform)canvasGo.transform;
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            _flash = MakeImage(root, "HitFlash", new Color(0.6f, 0f, 0f, 0f));
            Stretch(_flash.rectTransform);
            _flash.raycastTarget = false;

            Vector2 m = _config.ScreenMargin;
            Vector2 size = _config.BarSize;
            _staminaFill = MakeBar(root, "Stamina", new Vector2(m.x, m.y), size, _config.StaminaColor, out _staminaFillImage);
            _healthFill = MakeBar(root, "Health", new Vector2(m.x, m.y + size.y + _config.BarSpacing), size, _config.HealthColor, out _);

            _engaged = MakeText(root, "Engaged", font, _config.SmallFontSize, TextAnchor.LowerLeft, Color.white);
            Anchor(_engaged.rectTransform, Vector2.zero, new Vector2(m.x, m.y + (size.y + _config.BarSpacing) * 2f), new Vector2(400f, 30f), Vector2.zero);

            _overwhelmed = MakeText(root, "Overwhelmed", font, _config.OverwhelmedFontSize, TextAnchor.MiddleCenter, _config.OverwhelmedColor);
            _overwhelmed.text = _config.OverwhelmedText;
            _overwhelmed.fontStyle = FontStyle.Bold;
            Anchor(_overwhelmed.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(800f, 60f), new Vector2(0.5f, 1f));
            var outline = _overwhelmed.gameObject.AddComponent<Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(2f, -2f);

            _death = MakeText(root, "Death", font, 64, TextAnchor.MiddleCenter, new Color(0.75f, 0.05f, 0.05f));
            _death.text = _config.DeathText;
            _death.supportRichText = true;
            Anchor(_death.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 200f), new Vector2(0.5f, 0.5f));
            _death.enabled = false;

            var cross = MakeImage(root, "Crosshair", new Color(1f, 1f, 1f, 0.6f));
            Anchor(cross.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4f, 4f), new Vector2(0.5f, 0.5f));

            _fighter.OnHitReceived += HandleHit;
            _fighter.OnDied += () => _death.enabled = ShowDeathMessage;
        }

        private void OnDestroy()
        {
            if (_fighter != null) _fighter.OnHitReceived -= HandleHit;
        }

        private void HandleHit(DamageResult result)
        {
            if (result.HealthDamage > 0f) _flashTimer = _config.HitFlashDuration;
        }

        private void LateUpdate()
        {
            if (!_built || _fighter.Health == null) return;

            SetFill(_healthFill, _fighter.Health.Normalized);
            SetFill(_staminaFill, _fighter.Stamina.Normalized);
            _staminaFillImage.color = _fighter.IsStaminaRegenBlocked ? _config.StaminaRegenBlockedColor : _config.StaminaColor;

            bool overwhelmed = _fighter.IsOverwhelmed && !_fighter.IsDead;
            _overwhelmed.enabled = overwhelmed;
            if (overwhelmed)
            {
                float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * _config.OverwhelmedPulseRate * Mathf.PI * 2f);
                Color c = _config.OverwhelmedColor;
                c.a = pulse;
                _overwhelmed.color = c;
            }

            int threshold = _fighter.Overwhelmed.Threshold;
            _engaged.text = $"Engaged: {_fighter.EngagedCount} / {threshold - 1} fair";
            _engaged.color = overwhelmed ? _config.OverwhelmedColor : Color.white;

            _flashTimer -= Time.deltaTime;
            float a = _config.HitFlashDuration > 0f ? Mathf.Clamp01(_flashTimer / _config.HitFlashDuration) * 0.35f : 0f;
            _flash.color = new Color(0.6f, 0f, 0f, a);
        }

        private static void SetFill(RectTransform fill, float normalized)
        {
            fill.anchorMax = new Vector2(Mathf.Clamp01(normalized), 1f);
        }

        private static RectTransform MakeBar(RectTransform parent, string name, Vector2 position, Vector2 size, Color color, out Image fillImage)
        {
            var bg = MakeImage(parent, name + "Bar", new Color(0f, 0f, 0f, 0.6f));
            Anchor(bg.rectTransform, Vector2.zero, position, size, Vector2.zero);
            fillImage = MakeImage(bg.rectTransform, name + "Fill", color);
            var fill = fillImage.rectTransform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = new Vector2(2f, 2f);
            fill.offsetMax = new Vector2(-2f, -2f);
            return fill;
        }

        private static Image MakeImage(RectTransform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Text MakeText(RectTransform parent, string name, Font font, int size, TextAnchor align, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = align;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private static void Anchor(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size, Vector2 pivot)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
