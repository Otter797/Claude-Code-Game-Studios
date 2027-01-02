using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Player;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Loot
{
    /// <summary>
    /// One go at the ritual skulls, played on their table: they whisper one after another, and the player sets a lit candle on the one that
    /// they take to hold the true flame. If it does, the flame leaps up; if not, it turns cold, eats up the candle and bites, and the skulls
    /// whisper anew. The rules are <see cref="SkullRiddleGame"/>'s, the skulls are a <see cref="SkullsRig"/>; this is the hand between them.
    /// </summary>
    internal sealed class SkullsWork
    {
        private enum Step { Hears, Chooses, Sets, Dreads, Burns, Cursed, Empty, Over }

        // From when the eyes are there until the first skull whispers, from one whisper to the next, and until the hand comes after the last, seconds.
        private const float First = 0.35f, Between = 0.75f, AfterLast = 0.35f;
        // How long it takes until a candle that has been set shows what it does; how long the true flame is seen; and how long a curse until the next candle comes, or until it is over when there is none, seconds.
        private const float Dread = 0.55f, FlameSeen = 1.9f, CurseSeen = 1.25f, EmptySeen = 1.7f;
        // How brightly a skull glows: while it waits to be chosen, when it is meant, when it whispers.
        private const float Waits = 0.22f, Meant = 0.62f, Whispers = 1.35f;
        // How much faster than elsewhere the hand goes with the mouse, how far to either side it can go beyond the last skull, and how far up and down, metres.
        private const float Faster = 1.6f, Beyond = 0.07f, UpAndDown = 0.03f;
        // How high over a crown the candle's foot hovers, metres, and how far it is drawn to the one that is meant.
        private const float Hovers = 0.045f, DrawnTo = 0.75f;
        // About how long the hand takes, seconds: after the mouse, onto a crown, and to and from its own side. It is there when it is so near, metres, or after so long, seconds.
        private const float Follows = 0.09f, Settles = 0.075f, Withdraws = 0.2f, IsThere = 0.004f, Longest = 0.7f;
        // Where the fist is while the skulls whisper, and where it goes for a new candle, in the frame of the eyes, metres.
        private static readonly Vector3 AtSide = new Vector3(0.44f, -0.2f, 0.66f), OutOfSight = new Vector3(0.36f, -0.62f, 0.5f);
        // The hand that holds a candle: which way its knuckles face and how far the elbow hangs from it, in the frame of the eyes; half the candle's thickness, metres, how far the hand may turn round it, degrees, and how far from the right the arm comes.
        private static readonly Vector3 Knuckles = new Vector3(-0.35f, 0f, 1f), Elbow = new Vector3(0.17f, -0.17f, -0.13f);
        private const float Thick = 0.0125f, Play = 40f, ArmAside = 0.22f;
        // It lets go within so long, seconds, and then goes back a little before it is taken away, metres.
        private const float LetsGo = 0.14f;
        private static readonly Vector3 GoesBack = new Vector3(0.05f, 0.012f, -0.09f);
        // How far the eyes go and turn after the hand, as shares of its way, and how fast, for each second; on a screen as narrow as this they stay, or what is said at the other end would be out of the picture.
        private const float EyesGo = 0.16f, EyesTurn = 0.1f, EyesFollow = 4f, Narrow = 1.34f, WideEnough = 1.7f;
        // The light is the candle's in the hand. It comes from so much nearer to the eyes and so far higher than the flame, metres, or it would burn the bone white; and it is so much of what a candle gives elsewhere.
        private const float LightBack = 0.55f, LightOver = 0.1f, LightShare = 0.4f, LightFollows = 7f, InTheDark = 0.12f;
        // How large the names and the words are, how wide a line may be, and how large and how far under the top of the screen the note is, pixels.
        private const int NameSize = 26, WordSize = 23, NoteSize = 21;
        private const float WordsWide = 372f, NameHigh = 34f, NoteDown = 118f;
        private const float WordsCome = 3.2f, WordsGo = 5f;   // for each second
        private static readonly Color NoteColor = new Color(0.85f, 0.79f, 0.63f);

        private readonly SkullRiddleGame _game;
        private readonly SkullsRig _rig;
        private readonly LootContext _ctx;
        private readonly LootConfig _config;
        private readonly MinigameView _view;
        private readonly CloseUp _eyes;
        private readonly Text[] _names = new Text[SkullsRig.Skulls], _words = new Text[SkullsRig.Skulls];
        private readonly float[] _shown = new float[SkullsRig.Skulls];
        private readonly Text _note;
        private RitualCandle _candle;   // the one that is burning, in the hand or on a skull
        private Step _step = Step.Hears;
        private Vector3 _hand, _goes, _light;
        private Quaternion _sight = Quaternion.identity;
        private Vector3 _eye;
        private Vector2 _aim;
        private float _seen, _since, _open;
        private int _heard, _meant = -1, _sets = -1;
        private bool _handThere, _bites;

        /// <summary>It is decided, and what comes of it is still being shown.</summary>
        internal bool Lingers => _step == Step.Dreads || _step == Step.Burns || _step == Step.Empty && _since < EmptySeen;
        /// <summary>The skull that a click would set the candle on now, or -1.</summary>
        internal int Chosen => _step == Step.Chooses ? _meant : -1;
        /// <summary>They are still whispering.</summary>
        internal bool Whispering => _step == Step.Hears;
        /// <summary>The candle in the hand or on a skull, for tests.</summary>
        internal RitualCandle Candle => _candle;

        internal SkullsWork(SkullRiddleGame game, SkullsRig rig, LootContext ctx, MinigameView view)
        {
            (_game, _rig, _ctx, _config, _view) = (game, rig, ctx, ctx.Config, view);
            RectTransform screen = view.UseWorld();
            for (int i = 0; i < SkullsRig.Skulls; i++)
            {
                _words[i] = UiKit.MakeText(screen, "Whisper" + i, WordSize, TextAnchor.UpperCenter, Color.clear);
                _names[i] = UiKit.MakeText(screen, "Name" + i, NameSize, TextAnchor.UpperCenter, Color.clear);
                _names[i].text = game.NameOf(i);
            }
            _note = UiKit.MakeText(screen, "Note", NoteSize, TextAnchor.MiddleCenter, NoteColor);
            UiKit.Anchor(_note.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -NoteDown), new Vector2(1200f, 30f), new Vector2(0.5f, 0.5f));
            _rig.Worked = true;
            _eyes = CloseUp.Of(ctx.Player);
            Look(0f);
            _eyes.Begin(_eye, _rig.transform.TransformPoint(_config.SkullsLookAt), _config.CloseUp, null, null, null, LightShare, wide: true);
            TakeCandle(AtSide);
            Write(0f);
        }

        private void TakeCandle(Vector3 from)
        {
            _candle = RitualCandle.Light(_eyes.Take(_config.RitualCandleModel));
            (_hand, _goes, _open, _handThere) = (InSight(from), Vector3.zero, 0f, true);
            if (_light == Vector3.zero) _light = LightAt();
        }

        private bool HasCandle => _candle != null && !_candle.IsOut && _step <= Step.Sets;

        internal void Tick(float dt, MinigameInputFrame input)
        {
            _since += dt;
            switch (_step)
            {
                case Step.Hears: Hear(input); break;
                case Step.Chooses: Choose(input); break;
                case Step.Sets: Set(); break;
                case Step.Dreads:
                    if (_since >= Dread) Show();
                    break;
                case Step.Burns:
                    if (_since >= FlameSeen) Go(Step.Over);
                    break;
                case Step.Cursed:
                    if (_since >= CurseSeen) Anew();
                    break;
            }
            Look(dt);
            Move(dt);
            Shine(dt);
            Glow();
            Write(dt);
        }

        private void Go(Step step) => (_step, _since) = (step, 0f);

        // They whisper one after another. Whoever clicks has read them all at once.
        private void Hear(MinigameInputFrame input)
        {
            if (!_eyes.Arrived)
            {
                _since = 0f;
                return;
            }
            bool all = input.Primary || input.Number > 0;
            while (_heard < SkullsRig.Skulls && (all || _since >= First + Between * _heard))
            {
                _rig.Speak(_heard, Whispers);
                _view.Sound(MinigameSound.Skull1 + _heard);
                _heard++;
            }
            if (_heard < SkullsRig.Skulls || !all && _since < First + Between * (SkullsRig.Skulls - 1) + AfterLast) return;
            Go(Step.Chooses);
            Aim(input);
        }

        private void Choose(MinigameInputFrame input)
        {
            Aim(input);
            if (!input.Primary || _meant < 0) return;
            _sets = _meant;
            Go(Step.Sets);
        }

        // The mouse goes along the row; a number goes straight to a skull.
        private void Aim(MinigameInputFrame input)
        {
            float most = _rig.AcrossOf(SkullsRig.Skulls - 1) + Beyond;
            _aim += input.Pointer * (_config.CloseUp.MetresPerPixel * Faster);
            if (input.Number >= 1 && input.Number <= SkullsRig.Skulls) _aim = new Vector2(_rig.AcrossOf(input.Number - 1), 0f);
            _aim = new Vector2(Mathf.Clamp(_aim.x, -most, most), Mathf.Clamp(_aim.y, -UpAndDown, UpAndDown));
            _meant = 0;
            for (int i = 1; i < SkullsRig.Skulls; i++)
                if (Mathf.Abs(_aim.x - _rig.AcrossOf(i)) <= Mathf.Abs(_aim.x - _rig.AcrossOf(_meant))) _meant = i;
        }

        /// <summary>How far the mouse has to go to mean that skull, pixels.</summary>
        internal Vector2 WayTo(int skull) => new Vector2(_rig.AcrossOf(skull) - _aim.x, -_aim.y) / (_config.CloseUp.MetresPerPixel * Faster);

        private void Set()
        {
            if ((_hand - OnCrown(_sets)).magnitude > IsThere && _since < Longest) return;
            _rig.Stand(_candle, _sets, _eyes);
            _view.Sound(MinigameSound.CandleSet);
            _view.Flash("", 0f);
            _bites = _game.Offer(_sets, _ctx, _view) != PuzzleState.Solved;
            Go(Step.Dreads);
        }

        // The candle has stood there for a moment: now it shows whether it was the right one.
        private void Show()
        {
            if (!_bites)
            {
                _candle.Leap(_config.SkullsFire);
                _rig.Burn(_sets);
                _view.Sound(MinigameSound.FlameLeaps);
                _view.Flash("The true flame burns in the " + _game.NameOf(_sets, false) + ".", FlameSeen);
                Go(Step.Burns);
                return;
            }
            Bite();
            _candle.Die(_config.SkullsColor);
            _rig.Curse(_sets);
            _eyes.Shake(0.55f);
            _view.Sound(MinigameSound.FlameDies);
            Go(Step.Cursed);
        }

        private void Bite()
        {
            if (!_bites) return;
            _bites = false;
            _game.Curse(_sets, _ctx, _view);
        }

        private void Anew()
        {
            (_heard, _sets, _meant) = (0, -1, -1);
            if (!_game.HasOffering(_ctx))
            {
                _game.GiveUp(_view);
                Go(Step.Empty);
                return;
            }
            for (int i = 0; i < SkullsRig.Skulls; i++) _shown[i] = 0f;
            TakeCandle(OutOfSight);
            Go(Step.Hears);
        }

        // ------------------------------------------------------------------ the hand, the eyes, the light and the words

        private Vector3 InSight(Vector3 place) => _eye + _sight * place;

        // The fist, when the candle's foot is there.
        private Vector3 OnCrown(int skull) => _rig.FootOn(skull) + Vector3.up * _candle.Foot;

        private Vector3 Hovering()
        {
            Vector3 over = OnCrown(_meant), mouse = _rig.transform.TransformVector(new Vector3(_rig.AcrossOf(_meant) - _aim.x, _aim.y, 0f));
            return over + mouse * (1f - DrawnTo) + Vector3.up * (Hovers + 0.003f * Mathf.Sin(Time.time * 1.7f));
        }

        private void Move(float dt)
        {
            if (!_handThere) return;
            Vector3 goal = _step == Step.Hears ? InSight(AtSide) : _step == Step.Chooses ? Hovering() : _step == Step.Sets ? OnCrown(_sets) : Leaving();
            float takes = _step == Step.Chooses ? Mathf.Lerp(Withdraws, Follows, _since * 3f) : _step == Step.Sets ? Settles : Withdraws;
            if (dt > 0f) _hand = Vector3.SmoothDamp(_hand, goal, ref _goes, takes, float.PositiveInfinity, dt);
            bool holds = HasCandle;
            _open = holds ? 0f : Mathf.MoveTowards(_open, 1f, dt / LetsGo);
            var grip = new HandGrip { At = _hand, Along = Vector3.up, Edge = _sight * Knuckles, Radius = Thick, Play = Play, Open = _open };
            _eyes.Grip(false, grip, holds ? _candle.transform : null, Elbow, _eyes.Under(_hand, ArmAside));
            if (holds || (_hand - InSight(OutOfSight)).magnitude > 0.08f) return;
            _handThere = false;
            _eyes.Drop(false);
        }

        // It opens, draws back from the candle, and is gone.
        private Vector3 Leaving() => _open < 1f ? OnCrown(_sets) : _since < LetsGo * 2.5f ? OnCrown(_sets) + _sight * GoesBack : InSight(OutOfSight);

        private void Look(float dt)
        {
            float follows = _step == Step.Hears ? 0f : _step == Step.Chooses ? _aim.x : _sets >= 0 ? _rig.AcrossOf(_sets) : 0f;
            if (_eyes.Eye != null) follows *= Mathf.InverseLerp(Narrow, WideEnough, _eyes.Eye.aspect);
            _seen = Mathf.Lerp(_seen, follows, 1f - Mathf.Exp(-EyesFollow * dt));
            Vector3 aside = -_rig.transform.right * _seen, at = _rig.transform.TransformPoint(_config.SkullsLookAt) + aside * EyesTurn;
            _eye = _rig.transform.TransformPoint(_config.SkullsEyes) + aside * EyesGo;
            _sight = Quaternion.LookRotation(at - _eye);
            if (dt > 0f) _eyes.Look(_eye, at);
        }

        private Vector3 LightAt()
        {
            Vector3 flame = _candle.Flame;
            return flame + (_eye - flame) * LightBack + Vector3.up * LightOver;
        }

        private void Shine(float dt)
        {
            float follow = 1f - Mathf.Exp(-LightFollows * dt);
            bool burns = _candle != null && !_candle.IsOut;
            if (burns) _light = Vector3.Lerp(_light, LightAt(), follow);
            float bright = burns ? Mathf.Clamp(_candle.Bright, InTheDark, 1.05f) : InTheDark;   // a flame that has leapt up has a light of its own
            bool cold = _step == Step.Cursed || _step == Step.Empty && _game.State == PuzzleState.Failed;
            Color color = cold ? _config.SkullsColor : _step == Step.Burns ? Color.Lerp(_config.CloseUp.LampColor, _config.SkullsFire, 0.5f) : _config.CloseUp.LampColor;
            _eyes.ShinesFrom = _light;
            _eyes.Shine = Mathf.Lerp(_eyes.Shine, cold ? bright * 0.6f : bright, follow);
            _eyes.ShineColor = Color.Lerp(_eyes.ShineColor ?? color, color, follow);
        }

        private void Glow()
        {
            if (_step >= Step.Burns && _step != Step.Cursed) return;   // it burns, or it is over
            for (int i = 0; i < SkullsRig.Skulls; i++) _rig.Glow(i, _step == Step.Hears && i >= _heard ? 0.06f : i == _sets || _step == Step.Chooses && i == _meant ? Meant : Waits);
        }

        private void Write(float dt)
        {
            bool old = _step == Step.Cursed || _step == Step.Empty;
            for (int i = 0; i < SkullsRig.Skulls; i++)
            {
                bool there = !old && i < _heard;
                _shown[i] = Mathf.MoveTowards(_shown[i], there ? 1f : 0f, dt * (there ? WordsCome : WordsGo));
                if (there) _words[i].text = _game.Riddle.Claims[i].Describe(_game.Names);
                bool meant = i == _sets || _step == Step.Chooses && i == _meant;
                Color name = Color.Lerp(UiSkin.Brass, new Color(1f, 0.86f, 0.5f), meant ? 1f : 0f), word = meant ? Color.white : UiSkin.Ivory;
                (name.a, word.a) = (_shown[i], _shown[i] * (meant || _step == Step.Hears ? 1f : 0.86f));
                (_names[i].color, _words[i].color) = (name, word);
                if (_shown[i] <= 0f || _eyes.Eye == null) continue;
                Vector3 place = _rig.UnderOf(i);
                MinigameView.WriteAt(_names[i], _eyes.Eye, place, new Vector2(0.5f, 1f));
                MinigameView.WriteAt(_words[i], _eyes.Eye, place, new Vector2(0.5f, 1f), WordsWide);
                _words[i].rectTransform.anchoredPosition += Vector2.down * NameHigh;
                // Near a side of the screen the words move inward; the name stays over them.
                RectTransform over = _names[i].rectTransform;
                over.anchoredPosition = new Vector2(_words[i].rectTransform.anchoredPosition.x, over.anchoredPosition.y);
            }
            _note.text = _game.Note + $"   <color=#CFC6A6>{_game.OfferingsLeft(_ctx)}</color>";
            _note.enabled = _eyes.Arrived;
        }

        /// <summary>Leaves the skulls. What was decided and not shown yet is so all the same.</summary>
        internal void End(bool thrown)
        {
            Bite();
            if (_game.State == PuzzleState.Solved)
            {
                if (_rig.Burning < 0)   // before it was seen
                {
                    _candle.Leap(_config.SkullsFire);
                    _rig.Burn(_sets);
                }
                _rig.Settle();
            }
            else _rig.Rest();
            _eyes.End(thrown && _step != Step.Empty);   // who has no candle left just steps back
        }
    }
}
