using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Player;
using Gravelight.Skills;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.UI
{
    /// <summary>
    /// The raid HUD, built in code at runtime in the steel-and-brass look of <see cref="UiSkin"/>:
    /// health and (Wizard) mana bars in brass-capped troughs, the engaged-enemy count, a pulsing
    /// Overwhelmed indicator, a hit flash, a ring crosshair, skill plaques with a brass key cap and
    /// the death message. Uses a Screen Space Overlay canvas, which ScreenCapture includes in screenshots.
    /// </summary>
    public sealed class CombatHud : MonoBehaviour
    {
        [SerializeField] private FighterController _fighter;
        [SerializeField] private HudConfig _config;

        private RectTransform _healthFill;

        private Text _overwhelmed;
        private Text _engaged;
        private Text _death;
        private Image _flash;
        private Image _cross;
        private float _flashTimer;
        private bool _built;

        // Step 3: class resources and skills.
        private SkillCaster _caster;
        private RectTransform _manaBar;
        private RectTransform _manaFill;
        private readonly SkillSlotView[] _slotViews = new SkillSlotView[2];
        private Image _vanishTint;
        private Text _vanishLabel;
        private Image _blinkFlash;
        private float _blinkTimer;
        private bool _wasHidden;
        private float _revealTimer;
        private Text _wardLabel;
        private RectTransform _drawBar;
        private RectTransform _drawFill;
        private RangedAttack _bow;
        private readonly System.Collections.Generic.List<Image> _sightMarkers = new System.Collections.Generic.List<Image>();
        private RectTransform _hudRoot;
        private Camera _camera;

        private struct SkillSlotView
        {
            public GameObject Root;
            public Image CooldownFill;
            public Text Label;
        }

        /// <summary>Wires dependencies (used by ArenaBuilder).</summary>
        public void Configure(FighterController fighter, HudConfig config)
        {
            _fighter = fighter;
            _config = config;
            if (Application.isPlaying) Build();
        }

        /// <summary>Show the built-in "YOU DIED" message. The raid layer turns it off and shows its own summary.</summary>
        public bool ShowDeathMessage { get; set; } = true;

        /// <summary>True while the player works on something up close: what is only for fighting (the crosshair, the skills) is out of the way. How hurt they are still shows.</summary>
        public bool Quiet { get; set; }

        /// <summary>Takes all of it off the screen, for the menus between raids.</summary>
        public bool Hidden
        {
            get => _hidden;
            set
            {
                _hidden = value;
                if (_canvas != null) _canvas.enabled = !value;
            }
        }

        private bool _hidden;
        private Canvas _canvas;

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
            _canvas = canvas;
            canvas.enabled = !_hidden;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var root = (RectTransform)canvasGo.transform;
            Font font = UiKit.DefaultFont;

            _flash = MakeImage(root, "HitFlash", new Color(0.6f, 0f, 0f, 0f));
            Stretch(_flash.rectTransform);
            _flash.raycastTarget = false;

            Vector2 m = _config.ScreenMargin;
            Vector2 size = _config.BarSize;
            _healthFill = MakeBar(root, "Health", new Vector2(m.x, m.y), size, _config.HealthColor, out _);

            _manaFill = MakeBar(root, "Mana", new Vector2(m.x, m.y + size.y + _config.BarSpacing), size, new Color(0.3f, 0.45f, 0.95f), out _);
            _manaBar = (RectTransform)_manaFill.parent.parent;
            _manaBar.gameObject.SetActive(false);

            _engaged = MakeText(root, "Engaged", font, _config.SmallFontSize, TextAnchor.LowerLeft, UiSkin.Ivory);
            Anchor(_engaged.rectTransform, Vector2.zero, EngagedPosition(false), new Vector2(400f, 30f), Vector2.zero);
            Shade(_engaged);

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

            var cross = MakeImage(root, "Crosshair", new Color(1f, 0.97f, 0.88f, 0.7f));
            cross.sprite = UiSkin.Reticle;
            Anchor(cross.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 22f), new Vector2(0.5f, 0.5f));
            _cross = cross;

            BuildSkillUi(root, font);
            BuildDamageIndicators(root);

            _fighter.OnHitReceived += HandleHit;
            _fighter.OnDied += () => _death.enabled = ShowDeathMessage;
        }

        private void BuildSkillUi(RectTransform root, Font font)
        {
            _caster = _fighter.GetComponent<SkillCaster>();
            _hudRoot = root;
            Vector2 m = _config.ScreenMargin;
            _wardLabel = MakeText(root, "Ward", font, _config.SmallFontSize, TextAnchor.LowerLeft, new Color(0.6f, 0.8f, 1f));
            Shade(_wardLabel);
            Anchor(_wardLabel.rectTransform, Vector2.zero, new Vector2(m.x + _config.BarSize.x + 12f, m.y + _config.BarSize.y + _config.BarSpacing), new Vector2(260f, 30f), Vector2.zero);
            _wardLabel.enabled = false;

            _bow = _fighter.GetComponent<RangedAttack>();
            _drawFill = MakeBar(root, "Draw", Vector2.zero, new Vector2(160f, 8f), new Color(0.95f, 0.85f, 0.55f), out _);
            _drawBar = (RectTransform)_drawFill.parent.parent;
            Anchor(_drawBar, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(160f, 8f), new Vector2(0.5f, 0.5f));
            _drawBar.gameObject.SetActive(false);

            _vanishTint = MakeImage(root, "VanishTint", new Color(0f, 0f, 0f, 0f));
            Stretch(_vanishTint.rectTransform);
            _vanishTint.transform.SetSiblingIndex(0);
            _vanishLabel = MakeText(root, "Vanished", font, _config.SmallFontSize + 6, TextAnchor.MiddleCenter, new Color(0.7f, 0.8f, 1f));
            Anchor(_vanishLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -215f), new Vector2(700f, 40f), new Vector2(0.5f, 1f));
            _vanishLabel.enabled = false;
            Shade(_vanishLabel);

            _blinkFlash = MakeImage(root, "BlinkFlash", new Color(0f, 0f, 0f, 0f));
            Stretch(_blinkFlash.rectTransform);

            for (int i = 0; i < _slotViews.Length; i++)
            {
                // An iron-bound plaque: a brass key cap on the left, the skill's name, and a
                // cooldown that drains across the floor of the plaque.
                var bg = UiSkin.Apply(MakeImage(root, "Skill" + i, Color.white), UiSkin.Panel);
                Anchor(bg.rectTransform, new Vector2(0.5f, 0f), new Vector2(i == 0 ? -160f : 160f, 30f), new Vector2(300f, 66f), new Vector2(0.5f, 0f));
                var floor = new GameObject("Floor", typeof(RectTransform)).GetComponent<RectTransform>();
                floor.SetParent(bg.rectTransform, false);
                Stretch(floor);
                floor.offsetMin = new Vector2(11f, 11f);
                floor.offsetMax = new Vector2(-11f, -11f);
                var fill = MakeImage(floor, "Cooldown", new Color(0.42f, 0.36f, 0.26f, 0.55f));
                fill.rectTransform.anchorMin = Vector2.zero;
                fill.rectTransform.anchorMax = new Vector2(0f, 1f);
                fill.rectTransform.offsetMin = Vector2.zero;
                fill.rectTransform.offsetMax = Vector2.zero;
                var cap = UiSkin.Apply(MakeImage(bg.rectTransform, "KeyCap", UiSkin.Brass), UiSkin.Plate);
                Anchor(cap.rectTransform, new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(36f, 36f), new Vector2(0f, 0.5f));
                var key = MakeText(cap.rectTransform, "Key", font, _config.SmallFontSize, TextAnchor.MiddleCenter, new Color(0.14f, 0.1f, 0.04f));
                Stretch(key.rectTransform);
                key.fontStyle = FontStyle.Bold;
                key.text = i == 0 ? "Q" : "E";
                var label = MakeText(bg.rectTransform, "Label", font, _config.SmallFontSize, TextAnchor.MiddleLeft, UiSkin.Ivory);
                Stretch(label.rectTransform);
                label.rectTransform.offsetMin = new Vector2(62f, 0f);
                label.supportRichText = true;
                Shade(label);
                _slotViews[i] = new SkillSlotView { Root = bg.gameObject, CooldownFill = fill, Label = label };
                bg.gameObject.SetActive(false);
            }

            if (_caster != null) _caster.OnSkillCast += s => { if (s is BlinkSkill) _blinkTimer = 1f; };
        }

        private void UpdateSkillUi()
        {
            _cross.enabled = !Quiet;
            ResourcePool mana = _caster != null ? _caster.Mana : null;
            _manaBar.gameObject.SetActive(mana != null);
            if (mana != null) SetFill(_manaFill, mana.Normalized);
            _engaged.rectTransform.anchoredPosition = EngagedPosition(mana != null);

            for (int i = 0; i < _slotViews.Length; i++)
            {
                PlayerSkill skill = _caster != null && i < _caster.Slots.Count ? _caster.Slots[i] : null;
                SkillSlotView view = _slotViews[i];
                view.Root.SetActive(skill != null && !_fighter.IsDead && !Quiet);
                if (skill == null) continue;
                CooldownTimer cd = skill.Cooldown;
                float remaining = cd != null ? cd.Remaining : 0f;
                string state = skill.IsActive ? "<color=#9FB8FF>active</color>"
                    : remaining > 0f ? $"{Mathf.CeilToInt(remaining)}s"
                    : mana != null && mana.Current < skill.ManaCost ? "<color=#8899CC>no mana</color>" : "ready";
                view.Label.text = $"{skill.DisplayName}  <size={_config.SmallFontSize - 4}><color=#A89E88>{state}</color></size>";
                view.CooldownFill.rectTransform.anchorMax = new Vector2(cd != null ? cd.Normalized : 0f, 1f);
            }

            bool hidden = _fighter.IsHidden && !_fighter.IsDead;
            VanishSkill vanish = _caster != null ? _caster.Find<VanishSkill>() : null;
            bool configured = vanish != null && vanish.Config != null;
            Color tint = configured ? vanish.Config.ScreenTint : new Color(0.25f, 0.35f, 0.6f, 0.7f);
            if (hidden) _vanishTint.sprite = UiShapes.EdgeGlowSprite(configured ? vanish.Config.ScreenTintClear : 0.55f);   // edges only
            _vanishTint.color = hidden ? tint : new Color(0f, 0f, 0f, 0f);
            if (_wasHidden && !hidden) _revealTimer = 1.5f;
            _wasHidden = hidden;
            _revealTimer -= Time.deltaTime;
            _vanishLabel.enabled = hidden || _revealTimer > 0f;
            _vanishLabel.text = hidden ? "VANISHED - unseen until you strike or loot" : "REVEALED";
            if (_fighter.IsGrabbed)
            {
                _vanishLabel.enabled = true;
                _vanishLabel.text = $"GRABBED - mash SPACE to break free ({_fighter.Grab.Presses}/{_fighter.Grab.PressesToBreak})";
            }

            _wardLabel.enabled = _fighter.Ward.IsActive && !_fighter.IsDead;
            if (_wardLabel.enabled) _wardLabel.text = $"WARD {Mathf.CeilToInt(_fighter.Ward.Amount)}";
            UpdateArcaneSight();

            bool drawing = _bow != null && _bow.enabled && _bow.IsDrawing && !_fighter.IsDead && !Quiet;
            _drawBar.gameObject.SetActive(drawing);
            if (drawing) SetFill(_drawFill, _bow.Draw);

            _blinkTimer = Mathf.Max(0f, _blinkTimer - Time.deltaTime * 5f);
            _blinkFlash.color = new Color(0.6f, 0.7f, 1f, 0.5f * _blinkTimer);
        }

        // Arcane Sight: a marker over every living enemy within range, through walls.
        private void UpdateArcaneSight()
        {
            // Arcane Sight and Tracker show enemies in range; Hunter's Mark shows its target at any range.
            float range = _fighter.IsDead ? 0f : _fighter.Modifiers.ArcaneSightRange;
            int used = 0;
            if (_camera == null) _camera = _fighter.GetComponentInChildren<Camera>();
            if (_camera != null && !_fighter.IsDead)
            {
                float sqr = range * range;
                foreach (Enemies.BanditAI b in Enemies.BanditAI.Living)
                {
                    bool marked = b.IsMarked;
                    Vector3 top = b.transform.position + Vector3.up * 2.1f;
                    if (!marked && (range <= 0f || (top - _fighter.transform.position).sqrMagnitude > sqr)) continue;
                    Vector3 screen = _camera.WorldToScreenPoint(top);
                    if (screen.z <= 0f) continue;
                    Image marker = Marker(used++);
                    marker.enabled = true;
                    marker.color = marked ? new Color(1f, 0.25f, 0.2f, 0.95f) : new Color(0.75f, 0.55f, 1f, 0.85f);
                    marker.rectTransform.position = new Vector3(screen.x, screen.y, 0f);
                }
            }
            for (int i = used; i < _sightMarkers.Count; i++) _sightMarkers[i].enabled = false;
        }

        private Image Marker(int index)
        {
            while (_sightMarkers.Count <= index)
            {
                Image img = MakeImage(_hudRoot, "SightMarker", new Color(0.75f, 0.55f, 1f, 0.85f));
                img.rectTransform.sizeDelta = new Vector2(14f, 14f);
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = Vector2.zero;
                img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                img.enabled = false;
                _sightMarkers.Add(img);
            }
            return _sightMarkers[index];
        }

        private void OnDestroy()
        {
            if (_fighter != null) _fighter.OnHitReceived -= HandleHit;
        }

        private void HandleHit(DamageResult result)
        {
            if (result.HealthDamage > 0f) _flashTimer = _config.HitFlashDuration;
            if (result.Outcome == HitOutcome.NoEffect || _config.DamageIndicatorSeconds <= 0f || _indicators == null) return;
            ShowDamageFrom(_fighter.LastHitSource, result.Outcome == HitOutcome.Blocked);
        }

        /// <summary>Shows an arc pointing at <paramref name="source"/> (also used by tests).</summary>
        public void ShowDamageFrom(Vector3 source, bool blocked)
        {
            DamageArc arc = _indicators[_nextIndicator];
            _nextIndicator = (_nextIndicator + 1) % _indicators.Length;
            arc.Source = source;
            arc.Timer = _config.DamageIndicatorSeconds;
            arc.Blocked = blocked;
            _indicators[(_nextIndicator + _indicators.Length - 1) % _indicators.Length] = arc;
        }

        /// <summary>How many damage arcs are showing (for tests).</summary>
        public int ActiveDamageIndicators
        {
            get
            {
                int n = 0;
                if (_indicators != null) foreach (DamageArc a in _indicators) if (a.Timer > 0f) n++;
                return n;
            }
        }

        /// <summary>The angle the newest arc points at, degrees clockwise from straight ahead (for tests).</summary>
        public float LastIndicatorAngle { get; private set; }

        // Arcs follow the player's turning, so the attacker stays pointed at while the arc fades.
        private void UpdateDamageIndicators()
        {
            if (_indicators == null) return;
            Vector3 me = _fighter.transform.position;
            for (int i = 0; i < _indicators.Length; i++)
            {
                DamageArc arc = _indicators[i];
                if (arc.Timer <= 0f)
                {
                    if (arc.Pivot.gameObject.activeSelf) arc.Pivot.gameObject.SetActive(false);
                    continue;
                }
                arc.Timer -= Time.unscaledDeltaTime;
                _indicators[i] = arc;
                float angle = HitDirection.RelativeAngle(_fighter.Yaw, arc.Source.x - me.x, arc.Source.z - me.z);
                if (i == (_nextIndicator + _indicators.Length - 1) % _indicators.Length) LastIndicatorAngle = angle;
                arc.Pivot.gameObject.SetActive(arc.Timer > 0f && !_fighter.IsDead);
                arc.Pivot.localRotation = Quaternion.Euler(0f, 0f, -angle);
                Color c = arc.Blocked ? _config.BlockedIndicatorColor : _config.DamageIndicatorColor;
                c.a *= Mathf.Clamp01(arc.Timer / (_config.DamageIndicatorSeconds * 0.6f));
                arc.Image.color = c;
            }
        }

        private struct DamageArc
        {
            public RectTransform Pivot;
            public Image Image;
            public Vector3 Source;
            public float Timer;
            public bool Blocked;
        }

        private DamageArc[] _indicators;
        private int _nextIndicator;

        private void BuildDamageIndicators(RectTransform root)
        {
            _indicators = new DamageArc[4];
            for (int i = 0; i < _indicators.Length; i++)
            {
                var pivotGo = new GameObject("DamageArc" + i, typeof(RectTransform));
                pivotGo.transform.SetParent(root, false);
                var pivot = (RectTransform)pivotGo.transform;
                pivot.anchorMin = pivot.anchorMax = new Vector2(0.5f, 0.5f);
                pivot.sizeDelta = Vector2.zero;
                Image bar = MakeImage(pivot, "Bar", _config.DamageIndicatorColor);
                Anchor(bar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, _config.DamageIndicatorRadius), _config.DamageIndicatorSize, new Vector2(0.5f, 0.5f));
                bar.raycastTarget = false;
                pivotGo.SetActive(false);
                _indicators[i] = new DamageArc { Pivot = pivot, Image = bar };
            }
        }

        // The engaged count sits above the health bar, or above the mana bar when there is one.
        private Vector2 EngagedPosition(bool manaShown)
        {
            Vector2 m = _config.ScreenMargin;
            float rows = manaShown ? 2f : 1f;
            return new Vector2(m.x + 4f, m.y + (_config.BarSize.y + _config.BarSpacing) * rows);
        }

        private void LateUpdate()
        {
            if (!_built || _fighter.Health == null) return;
            UpdateDamageIndicators();

            SetFill(_healthFill, _fighter.Health.Normalized);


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
            _engaged.color = overwhelmed ? _config.OverwhelmedColor : UiSkin.Ivory;
            _engaged.enabled = !Quiet || _fighter.EngagedCount > 0;   // up close there may be words where it stands, so there it is only a warning

            UpdateSkillUi();

            _flashTimer -= Time.deltaTime;
            float a = _config.HitFlashDuration > 0f ? Mathf.Clamp01(_flashTimer / _config.HitFlashDuration) * 0.35f : 0f;
            _flash.color = new Color(0.6f, 0f, 0f, a);
        }

        private const float CapWidth = 9f;

        // A dark edge round HUD text, so it reads over bright stone.
        private static void Shade(Text text)
        {
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
        }

        private static void SetFill(RectTransform fill, float normalized)
        {
            fill.anchorMax = new Vector2(Mathf.Clamp01(normalized), 1f);
        }

        private static RectTransform MakeBar(RectTransform parent, string name, Vector2 position, Vector2 size, Color color, out Image fillImage)
        {
            // A recessed trough with a brass cap at each end; the fill carries a soft shine.
            var bg = UiSkin.Apply(MakeImage(parent, name + "Bar", Color.white), UiSkin.Trough);
            Anchor(bg.rectTransform, Vector2.zero, position, size, Vector2.zero);
            var inner = new GameObject("Inner", typeof(RectTransform)).GetComponent<RectTransform>();
            inner.SetParent(bg.rectTransform, false);
            Stretch(inner);
            inner.offsetMin = new Vector2(CapWidth + 1f, 3f);
            inner.offsetMax = new Vector2(-CapWidth - 1f, -3f);
            fillImage = MakeImage(inner, name + "Fill", color);
            fillImage.sprite = UiSkin.Fill;
            var fill = fillImage.rectTransform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            for (int side = 0; side < 2; side++)
            {
                var cap = UiSkin.Apply(MakeImage(bg.rectTransform, side == 0 ? "CapLeft" : "CapRight", UiSkin.Brass), UiSkin.Plate);
                cap.rectTransform.anchorMin = new Vector2(side, 0f);
                cap.rectTransform.anchorMax = new Vector2(side, 1f);
                cap.rectTransform.pivot = new Vector2(side, 0.5f);
                cap.rectTransform.sizeDelta = new Vector2(CapWidth, size.y < 16f ? 0f : 4f);
                cap.rectTransform.anchoredPosition = Vector2.zero;
            }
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
            text.font = font == UiSkin.Font ? UiSkin.FontFor(size) : font;   // headings in small capitals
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
