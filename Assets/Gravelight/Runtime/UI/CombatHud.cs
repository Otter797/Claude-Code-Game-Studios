using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Player;
using Gravelight.Skills;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.UI
{
    /// <summary>
    /// What the screen shows of the fight (display only), small and at its edges: health and a wizard's mana in the lower left corner,
    /// the two skills at the foot, a ring in the middle to aim by and round it where blows come from. In words, high up in the middle,
    /// only what is wrong: too many enemies at once, held fast, unseen. A bar in a corner is easily overlooked in a fight, so with little
    /// health left the edges of the screen turn red. What there is to know of the raid itself is on <see cref="Raid.RaidScreen"/>.
    /// <example><code>
    /// hud.Configure(player, hudConfig);
    /// hud.Hidden = true;                  // between raids
    /// hud.ShowDamageFrom(attacker.position, blocked: false);
    /// </code></example>
    /// </summary>
    public sealed class CombatHud : MonoBehaviour
    {
        [SerializeField] private FighterController _fighter;
        [SerializeField] private HudConfig _config;

        // Between the bars, and from a bar to its number.
        private const float BetweenBars = 11f, Beside = 12f;
        // A skill: how wide it is, how high, and how far from the next.
        private const float SkillWide = 216f, SkillHigh = 40f, SkillsApart = 48f;
        // Seconds in which a skill that has come back fades from white to its own colour, and "Revealed" stays.
        private const float SkillFlash = 0.6f, RevealedStays = 1.5f;
        // How far below the top of the screen the warnings stand.
        private const float WarningTop = 172f, StateTop = 274f;
        private static readonly Color Calm = MenuKit.Of(0xA9C0EC), Waiting = MenuKit.Of(0x9A8E77), Ready = MenuKit.Of(0xE2D4B1);

        private bool _built, _hidden;
        private Canvas _canvas;
        private RectTransform _root;
        private Camera _camera;
        private SkillCaster _caster;
        private RangedAttack _bow;

        private Bar _health, _mana;
        private Text _healthNumber, _manaNumber, _wardNumber;
        private Image _ward;
        private int _healthShown = -1, _manaShown = -1, _wardShown = -1;
        private float _lost = 1f, _healthBefore = 1f, _lostAt = -100f;

        private readonly SkillView[] _skills = new SkillView[LoadoutRules.MaxSkills];
        private Image _cross, _drawn;
        private RectTransform _draw;

        private Text _overwhelmed, _howMany, _state, _stateLine, _death;
        private RectTransform _grabKeys, _grabLine;
        private Image _grabbed;
        private int _countShown = -1;
        private Image _vanishTint, _lowGlow, _blinkFlash, _hitFlash;
        private float _hitTimer, _blinkTimer, _revealTimer;
        private bool _wasHidden;

        private readonly List<Image> _sightMarkers = new List<Image>();
        private DamageArc[] _arcs;
        private int _nextArc;

        private sealed class Bar
        {
            public RectTransform Root;
            public Image Fill, Lost;
        }

        private sealed class SkillView
        {
            public RectTransform Root;
            public Text Name, Wait;
            public Image Line;
            public float Flash;
            public bool WasReady = true;
            public string Shown;
            public int WaitShown = -1;
        }

        private struct DamageArc
        {
            public RectTransform Pivot;
            public Image Image;
            public Vector3 Source;
            public float Timer;
            public bool Blocked;
        }

        /// <summary>Wires dependencies (used by ArenaBuilder).</summary>
        public void Configure(FighterController fighter, HudConfig config)
        {
            _fighter = fighter;
            _config = config;
            if (Application.isPlaying) Build();
        }

        /// <summary>Show the built-in "YOU DIED" message. The raid layer turns it off and shows its own page.</summary>
        public bool ShowDeathMessage { get; set; } = true;

        /// <summary>True while the player works on something up close: what is only for fighting (the ring, the skills) is out of the way. How hurt they are still shows.</summary>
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

        /// <summary>How far the display stays from the edges of the screen.</summary>
        public Vector2 Margin => _config != null ? _config.Margin : new Vector2(44f, 38f);

        /// <summary>True while the warning of too many enemies is up (for tests and the demo).</summary>
        public bool IsOverwhelmedShown => _overwhelmed != null && _overwhelmed.enabled;

        /// <summary>How red the edges of the screen are for want of health, 0..1 (for tests).</summary>
        public float LowHealthShown => _lowGlow != null ? _lowGlow.color.a : 0f;

        private void Start() => Build();

        private void OnDestroy()
        {
            if (_fighter == null) return;
            _fighter.OnHitReceived -= HandleHit;
            _fighter.OnDied -= HandleDied;
        }

        // ---------- building it ----------

        private void Build()
        {
            if (_built || _fighter == null || _config == null) return;
            _built = true;
            _caster = _fighter.GetComponent<SkillCaster>();
            _bow = _fighter.GetComponent<RangedAttack>();
            _root = MenuKit.MakeCanvas(transform, "HudCanvas", 100);
            _canvas = _root.GetComponent<Canvas>();
            _canvas.enabled = !_hidden;

            // What covers the whole screen lies under all that is written.
            _vanishTint = Cover("VanishTint");
            _lowGlow = Cover("LowHealth");
            _lowGlow.sprite = UiShapes.EdgeGlowSprite(_config.LowHealthClear);
            _blinkFlash = Cover("BlinkFlash");
            _hitFlash = Cover("HitFlash");

            BuildBody();
            for (int i = 0; i < _skills.Length; i++) _skills[i] = MakeSkill(i);
            BuildAim();
            BuildWarnings();

            _fighter.OnHitReceived += HandleHit;
            _fighter.OnDied += HandleDied;
            if (_caster != null) _caster.OnSkillCast += s => { if (s is BlinkSkill) _blinkTimer = 1f; };
        }

        private Image Cover(string name)
        {
            Image cover = UiKit.MakeImage(_root, name, Color.clear);
            UiKit.Stretch(cover.rectTransform);
            return cover;
        }

        private void BuildBody()
        {
            _health = MakeBar("Health", _config.HealthBar.y, _config.HealthRed);
            _mana = MakeBar("Mana", _config.ManaBarHeight, _config.ManaBlue);
            _ward = UiKit.MakeImage(_health.Root, "Ward", _config.WardBlue);
            const float thick = 3f, above = 3f;
            UiKit.Anchor(_ward.rectTransform, new Vector2(0f, 1f), new Vector2(0f, above), new Vector2(0f, thick), Vector2.zero);
            _healthNumber = Number("HealthNumber", 21, MenuKit.Bright);
            _manaNumber = Number("ManaNumber", 17, MenuKit.Of(0xA9BEE6));
            _wardNumber = Number("WardNumber", 17, _config.WardBlue);
        }

        // A thin dark trough with a line round it, as long as the settings say; the fill grows from its left.
        private Bar MakeBar(string name, float high, Color colour)
        {
            Image trough = UiKit.MakeImage(_root, name + "Bar", MenuKit.Of(0x0B0A09, 0.74f));
            UiKit.Anchor(trough.rectTransform, Vector2.zero, _config.Margin, new Vector2(_config.HealthBar.x, high), Vector2.zero);
            RectTransform inner = MenuKit.Empty(trough.rectTransform, "Inner");
            UiKit.Stretch(inner);
            (inner.offsetMin, inner.offsetMax) = (Vector2.one * LineWide, Vector2.one * -LineWide);
            var bar = new Bar { Root = trough.rectTransform, Lost = Fill(inner, name + "Lost", _config.LostColor), Fill = Fill(inner, name + "Fill", colour) };
            bar.Fill.sprite = MenuArt.Bar;
            MenuKit.Line(trough.rectTransform, MenuKit.Of(0x6A5B3F));
            return bar;
        }

        private const float LineWide = 2f;

        private static Image Fill(RectTransform inner, string name, Color colour)
        {
            Image fill = UiKit.MakeImage(inner, name, colour);
            UiKit.Stretch(fill.rectTransform);
            return fill;
        }

        private Text Number(string name, int size, Color colour)
        {
            Text number = MenuKit.OnPicture(MenuKit.Words(_root, name, "", size, colour, 0f, 0f, 0f));
            number.font = UiSkin.PlainFont;
            return number;
        }

        private SkillView MakeSkill(int index)
        {
            RectTransform root = MenuKit.Empty(_root, "Skill" + index);
            var foot = new Vector2(0.5f, 0f);
            UiKit.Anchor(root, foot, new Vector2(0f, _config.Margin.y), new Vector2(SkillWide, SkillHigh), foot);
            const float line = 3f, words = 36f;
            float cap = MenuKit.Key(root, index == 0 ? "Q" : "E", 0f, 2f).sizeDelta.x;
            var view = new SkillView { Root = root };
            view.Name = MenuKit.OnPicture(MenuKit.Heading(root, "Name", "", 21, Ready, cap + 11f, 1f, SkillWide - words));
            view.Wait = MenuKit.OnPicture(MenuKit.Words(root, "Wait", "", 17, MenuKit.Body, SkillWide - 90f, 4f, 90f, TextAnchor.MiddleRight));
            view.Wait.font = UiSkin.PlainFont;
            Image under = UiKit.MakeImage(root, "Under", new Color(0f, 0f, 0f, 0.62f));
            MenuKit.Place(under.rectTransform, 0f, SkillHigh - line - 2f, SkillWide, line + 2f);
            RectTransform inner = MenuKit.Empty(under.rectTransform, "Inner");
            UiKit.Stretch(inner);
            (inner.offsetMin, inner.offsetMax) = (Vector2.one, -Vector2.one);
            view.Line = Fill(inner, "Line", MenuKit.Accent);
            root.gameObject.SetActive(false);
            return view;
        }

        private void BuildAim()
        {
            var middle = new Vector2(0.5f, 0.5f);
            _cross = UiKit.MakeImage(_root, "Crosshair", new Color(1f, 0.97f, 0.88f, 0.62f));
            _cross.sprite = UiSkin.Reticle;
            UiKit.Anchor(_cross.rectTransform, middle, Vector2.zero, new Vector2(20f, 20f), middle);

            Image draw = UiKit.MakeImage(_root, "Draw", new Color(0f, 0f, 0f, 0.6f));
            _draw = draw.rectTransform;
            UiKit.Anchor(_draw, middle, new Vector2(0f, -38f), new Vector2(132f, 5f), middle);
            RectTransform inner = MenuKit.Empty(_draw, "Inner");
            UiKit.Stretch(inner);
            (inner.offsetMin, inner.offsetMax) = (Vector2.one, -Vector2.one);
            _drawn = Fill(inner, "DrawFill", MenuKit.Of(0xF0DB96));
            _draw.gameObject.SetActive(false);

            _arcs = new DamageArc[4];
            Sprite arc = UiShapes.Arc(_config.DamageIndicatorRadius, _config.DamageIndicatorSize, out Rect place);
            for (int i = 0; i < _arcs.Length; i++)
            {
                RectTransform pivot = UiKit.MakePivot(_root, "DamageArc" + i, Vector2.zero);
                Image shown = UiKit.MakePicture(pivot, "Arc", arc, place);
                pivot.gameObject.SetActive(false);
                _arcs[i] = new DamageArc { Pivot = pivot, Image = shown };
            }
        }

        private void BuildWarnings()
        {
            _overwhelmed = High("Overwhelmed", "Overwhelmed", 42, _config.OverwhelmedColor, WarningTop, heading: true);
            _howMany = High("HowMany", "", 21, MenuKit.Bright, WarningTop + 58f);
            _state = High("State", "", 30, Calm, StateTop, heading: true);
            _stateLine = High("StateLine", "", 20, MenuKit.Body, StateTop + 43f);

            const float grabWide = 220f;
            _grabKeys = MenuKit.KeysOnPicture(MenuKit.Keys(_root, "GrabKeys", 0f, 0f, TextAnchor.MiddleCenter, "Space", "again and again to break free"));
            var top = new Vector2(0.5f, 1f);
            UiKit.Anchor(_grabKeys, top, new Vector2(0f, -StateTop - 46f), _grabKeys.sizeDelta, top);
            Image under = UiKit.MakeImage(_root, "Grab", new Color(0f, 0f, 0f, 0.62f));
            _grabLine = under.rectTransform;
            UiKit.Anchor(_grabLine, top, new Vector2(0f, -StateTop - 86f), new Vector2(grabWide, 6f), top);
            RectTransform inner = MenuKit.Empty(_grabLine, "Inner");
            UiKit.Stretch(inner);
            (inner.offsetMin, inner.offsetMax) = (Vector2.one, -Vector2.one);
            _grabbed = Fill(inner, "GrabFill", MenuKit.Accent);
            _grabKeys.gameObject.SetActive(false);
            _grabLine.gameObject.SetActive(false);

            _death = UiKit.MakeText(_root, "Death", 64, TextAnchor.MiddleCenter, new Color(0.75f, 0.05f, 0.05f));
            _death.text = _config.DeathText;
            var middle = new Vector2(0.5f, 0.5f);
            UiKit.Anchor(_death.rectTransform, middle, Vector2.zero, new Vector2(900f, 200f), middle);
            _death.enabled = false;
        }

        // Words in the middle of the screen, their top this far below that of the screen.
        private Text High(string name, string words, int size, Color colour, float top, bool heading = false)
        {
            Text made = heading ? MenuKit.Heading(_root, name, words, size, colour, 0f, 0f, 0f, TextAnchor.MiddleCenter, size * 0.1f)
                : MenuKit.Words(_root, name, words, size, colour, 0f, 0f, 0f, TextAnchor.MiddleCenter);
            var above = new Vector2(0.5f, 1f);
            UiKit.Anchor(made.rectTransform, above, new Vector2(0f, -top), new Vector2(900f, size * 1.5f), above);
            made.enabled = false;
            return MenuKit.OnPicture(made);
        }

        // ---------- every frame ----------

        private void LateUpdate()
        {
            if (!_built || _fighter.Health == null) return;
            UpdateBody();
            UpdateSkills();
            UpdateAim();
            UpdateWarnings();
            UpdateArcaneSight();
            UpdateDamageArcs();

            _hitTimer -= Time.deltaTime;
            float hit = _config.HitFlashDuration > 0f ? Mathf.Clamp01(_hitTimer / _config.HitFlashDuration) * 0.35f : 0f;
            _hitFlash.color = new Color(0.6f, 0f, 0f, hit);
            _blinkTimer = Mathf.Max(0f, _blinkTimer - Time.deltaTime * 5f);
            _blinkFlash.color = new Color(0.6f, 0.7f, 1f, 0.5f * _blinkTimer);
        }

        private void UpdateBody()
        {
            HealthModel health = _fighter.Health;
            ResourcePool mana = _caster != null ? _caster.Mana : null;
            float share = health.Normalized;

            // The mana is under the health. What a blow has taken stays pale in the bar for a moment.
            _mana.Root.gameObject.SetActive(mana != null);
            float foot = _config.Margin.y + (mana != null ? _config.ManaBarHeight + BetweenBars : 0f);
            _health.Root.anchoredPosition = new Vector2(_config.Margin.x, foot);
            if (share < _healthBefore - 0.0005f) _lostAt = Time.time;
            _healthBefore = share;
            if (_lost <= share) _lost = share;
            else if (Time.time - _lostAt > _config.LostStays) _lost = Mathf.MoveTowards(_lost, share, _config.LostGoes * Time.deltaTime);
            SetShare(_health.Fill, share);
            SetShare(_health.Lost, _lost);
            float right = _config.Margin.x + _config.HealthBar.x + Beside;
            Show(_healthNumber, ref _healthShown, Mathf.CeilToInt(health.Current), "", right, foot + _config.HealthBar.y * 0.5f);
            _healthNumber.color = share < _config.LowHealth ? MenuKit.Warning : MenuKit.Bright;

            _manaNumber.enabled = mana != null;
            if (mana != null)
            {
                SetShare(_mana.Fill, mana.Normalized);
                Show(_manaNumber, ref _manaShown, Mathf.FloorToInt(mana.Current), "", right, _config.Margin.y + _config.ManaBarHeight * 0.5f);
            }

            bool ward = _fighter.Ward.IsActive && !_fighter.IsDead;
            _ward.enabled = _wardNumber.enabled = ward;
            if (ward)
            {
                _ward.rectTransform.sizeDelta = new Vector2(_config.HealthBar.x * Mathf.Clamp01(_fighter.Ward.Amount / Mathf.Max(1f, health.Max)), _ward.rectTransform.sizeDelta.y);
                Show(_wardNumber, ref _wardShown, Mathf.CeilToInt(_fighter.Ward.Amount), "+", right + _healthNumber.preferredWidth + Beside, foot + _config.HealthBar.y * 0.5f);
            }

            // With little left the edges swell red, the more so the less there is.
            float want = _config.LowHealth > 0f ? Mathf.Clamp01(1f - share / _config.LowHealth) : 0f;
            Color glow = _config.LowHealthGlow;
            float swell = 0.86f + 0.14f * Mathf.Sin(Time.unscaledTime * _config.LowHealthPulse * 2f * Mathf.PI);
            glow.a *= share < _config.LowHealth ? Mathf.Lerp(0.45f, 1f, want) * swell : 0f;
            _lowGlow.color = glow;
            _lowGlow.enabled = glow.a > 0f;
        }

        // A number beside a bar, its middle at the height of the bar's.
        private static void Show(Text number, ref int shown, int now, string before, float x, float y)
        {
            if (now != shown)
            {
                shown = now;
                number.text = before + now;
            }
            UiKit.Anchor(number.rectTransform, Vector2.zero, new Vector2(x, y), new Vector2(90f, number.fontSize * 1.5f), new Vector2(0f, 0.5f));
        }

        private static void SetShare(Image fill, float share) => fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(share), 1f);

        private PlayerSkill SkillIn(int slot) => _caster != null && slot < _caster.Slots.Count ? _caster.Slots[slot] : null;

        private void UpdateSkills()
        {
            ResourcePool mana = _caster != null ? _caster.Mana : null;
            bool shown = !_fighter.IsDead && !Quiet;
            int count = 0;
            for (int i = 0; i < _skills.Length; i++) if (SkillIn(i) != null) count++;
            float x = -(count - 1) * (SkillWide + SkillsApart) * 0.5f;
            for (int i = 0; i < _skills.Length; i++)
            {
                PlayerSkill skill = SkillIn(i);
                SkillView view = _skills[i];
                view.Root.gameObject.SetActive(skill != null && shown);
                if (skill == null) continue;
                view.Root.anchoredPosition = new Vector2(x, _config.Margin.y);
                x += SkillWide + SkillsApart;
                if (shown) Show(view, skill, mana);
            }
        }

        // Its line fills as it comes back, and is gilt once it can be used again; while it lasts, or lacks mana, it is blue.
        private static void Show(SkillView view, PlayerSkill skill, ResourcePool mana)
        {
            CooldownTimer rest = skill.Cooldown;
            int wait = rest != null ? Mathf.CeilToInt(rest.Remaining) : 0;
            bool poor = mana != null && mana.Current < skill.ManaCost, back = wait == 0 && !skill.IsActive;
            if (back && !view.WasReady) view.Flash = 1f;
            view.WasReady = back;
            view.Flash = Mathf.Max(0f, view.Flash - Time.deltaTime / SkillFlash);

            if (view.Shown != skill.DisplayName) view.Name.text = view.Shown = skill.DisplayName;
            int say = wait > 0 ? wait : skill.IsActive || !poor ? 0 : -2;      // the seconds; or nothing; or that there is no mana for it
            if (say != view.WaitShown)
            {
                view.WaitShown = say;
                view.Wait.text = say > 0 ? say.ToString() : say < 0 ? "no mana" : "";
            }
            SetShare(view.Line, rest != null && wait > 0 ? 1f - rest.Normalized : 1f);
            Color line = skill.IsActive ? Calm : wait > 0 ? Waiting : poor ? MenuKit.Of(0x4F5F80) : MenuKit.Accent;
            Color name = skill.IsActive ? Calm : wait > 0 || poor ? Waiting : Ready;
            view.Line.color = Color.Lerp(line, Color.white, view.Flash);
            view.Name.color = Color.Lerp(name, Color.white, view.Flash);
        }

        private void UpdateAim()
        {
            _cross.enabled = !Quiet;
            bool drawing = _bow != null && _bow.enabled && _bow.IsDrawing && !_fighter.IsDead && !Quiet;
            _draw.gameObject.SetActive(drawing);
            if (drawing) SetShare(_drawn, _bow.Draw);
        }

        private void UpdateWarnings()
        {
            bool overwhelmed = _fighter.IsOverwhelmed && !_fighter.IsDead;
            _overwhelmed.enabled = _howMany.enabled = overwhelmed;
            if (overwhelmed)
            {
                Color c = _config.OverwhelmedColor;
                c.a = 0.7f + 0.3f * Mathf.Sin(Time.unscaledTime * _config.OverwhelmedPulseRate * Mathf.PI * 2f);
                _overwhelmed.color = c;
                if (_countShown != _fighter.EngagedCount)
                {
                    _countShown = _fighter.EngagedCount;
                    _howMany.text = $"{_countShown} on you: your guard will not hold";
                }
            }

            bool unseen = _fighter.IsHidden && !_fighter.IsDead, held = _fighter.IsGrabbed && !_fighter.IsDead;
            VanishSkill vanish = _caster != null ? _caster.Find<VanishSkill>() : null;
            bool configured = vanish != null && vanish.Config != null;
            Color tint = configured ? vanish.Config.ScreenTint : new Color(0.085f, 0.13f, 0.235f, 0.45f);
            if (unseen) _vanishTint.sprite = UiShapes.EdgeGlowSprite(configured ? vanish.Config.ScreenTintClear : 0.62f);   // edges only
            _vanishTint.color = unseen ? tint : Color.clear;
            if (_wasHidden && !unseen) _revealTimer = RevealedStays;
            _wasHidden = unseen;
            _revealTimer -= Time.deltaTime;

            _state.enabled = held || unseen || _revealTimer > 0f;
            _stateLine.enabled = unseen && !held;
            _grabKeys.gameObject.SetActive(held);
            _grabLine.gameObject.SetActive(held);
            if (!_state.enabled) return;
            _state.text = held ? "Grabbed" : unseen ? "Vanished" : "Revealed";
            _state.color = held ? MenuKit.Warning : Calm;
            if (unseen) _stateLine.text = "unseen until you strike or loot";
            if (held) SetShare(_grabbed, _fighter.Grab.Presses / (float)_fighter.Grab.PressesToBreak);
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
                Image img = UiKit.MakeImage(_root, "SightMarker", new Color(0.75f, 0.55f, 1f, 0.85f));
                img.rectTransform.sizeDelta = new Vector2(12f, 12f);
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = Vector2.zero;
                img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                img.enabled = false;
                _sightMarkers.Add(img);
            }
            return _sightMarkers[index];
        }

        // ---------- hits ----------

        private void HandleDied() => _death.enabled = ShowDeathMessage;

        private void HandleHit(DamageResult result)
        {
            if (result.HealthDamage > 0f) _hitTimer = _config.HitFlashDuration;
            if (result.Outcome == HitOutcome.NoEffect || _config.DamageIndicatorSeconds <= 0f || _arcs == null) return;
            ShowDamageFrom(_fighter.LastHitSource, result.Outcome == HitOutcome.Blocked);
        }

        /// <summary>Shows an arc pointing at <paramref name="source"/> (also used by tests).</summary>
        public void ShowDamageFrom(Vector3 source, bool blocked)
        {
            DamageArc arc = _arcs[_nextArc];
            (arc.Source, arc.Timer, arc.Blocked) = (source, _config.DamageIndicatorSeconds, blocked);
            _arcs[_nextArc] = arc;
            _nextArc = (_nextArc + 1) % _arcs.Length;
        }

        /// <summary>How many damage arcs are showing (for tests).</summary>
        public int ActiveDamageIndicators
        {
            get
            {
                int n = 0;
                if (_arcs != null) foreach (DamageArc a in _arcs) if (a.Timer > 0f) n++;
                return n;
            }
        }

        /// <summary>The angle the newest arc points at, degrees clockwise from straight ahead (for tests).</summary>
        public float LastIndicatorAngle { get; private set; }

        // Arcs follow the player's turning, so the attacker stays pointed at while the arc fades.
        private void UpdateDamageArcs()
        {
            Vector3 me = _fighter.transform.position;
            int newest = (_nextArc + _arcs.Length - 1) % _arcs.Length;
            for (int i = 0; i < _arcs.Length; i++)
            {
                DamageArc arc = _arcs[i];
                if (arc.Timer <= 0f)
                {
                    if (arc.Pivot.gameObject.activeSelf) arc.Pivot.gameObject.SetActive(false);
                    continue;
                }
                arc.Timer -= Time.unscaledDeltaTime;
                _arcs[i] = arc;
                float angle = HitDirection.RelativeAngle(_fighter.Yaw, arc.Source.x - me.x, arc.Source.z - me.z);
                if (i == newest) LastIndicatorAngle = angle;
                arc.Pivot.gameObject.SetActive(arc.Timer > 0f && !_fighter.IsDead);
                arc.Pivot.localRotation = Quaternion.Euler(0f, 0f, -angle);
                Color c = arc.Blocked ? _config.BlockedIndicatorColor : _config.DamageIndicatorColor;
                c.a *= Mathf.Clamp01(arc.Timer / (_config.DamageIndicatorSeconds * 0.6f));
                arc.Image.color = c;
            }
        }
    }
}
