using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Loot
{
    /// <summary>
    /// One go at a vault's ward, played on its doors: the player watches the runes light up one after another, and then touches them in the
    /// same order with the relic that opens it. The rules are <see cref="RuneMemoryModel"/>'s, the ward is a <see cref="WardRig"/>; this is
    /// the hand between them. After each round one of its rings breaks; after the last the doors swing open.
    /// </summary>
    internal sealed class WardWork
    {
        private static readonly int GlowId = Shader.PropertyToID("_EmissiveColor");
        // How brightly a rune glows: while others are shown, while it waits to be touched, when it is meant, once it was touched rightly, when
        // it is shown and when it is touched. And a ring that still holds.
        private const float Dim = 0.05f, Waits = 0.18f, Meant = 0.5f, Right = 0.32f, Lit = 1.15f, Struck = 1.7f, Holds = 0.26f;
        // From when the eyes have come up to the ward until its first rune lights up, seconds.
        private const float First = 0.7f;
        // How much faster than elsewhere the hand goes with the mouse: the eyes are further off. How far from the middle it can go, metres, and
        // from where on it means a rune.
        private const float Faster = 1.4f, Farthest = 0.34f, Means = 0.1f;
        // How far it is drawn to the rune that is meant; and about how long it takes, seconds: after the mouse, onto a rune, and between the
        // ward and its own side.
        private const float DrawnTo = 0.6f, Follows = 0.07f, Touches = 0.05f, Withdraws = 0.17f;
        // It touches when it is so near, metres, or after so long, seconds; stays for so long, and takes so long to lift off again. On the
        // last rune of a round it rests, while the ring breaks.
        private const float IsThere = 0.008f, Longest = 0.5f, Stays = 0.07f, Lifts = 0.09f, Rests = 0.35f;
        // It hovers so far before what stands out furthest, metres. While it watches it is at the hand's own side, further off.
        private const float Hovers = 0.035f;
        private static readonly Vector3 Watches = new Vector3(0.41f, -0.25f, 0.13f);
        // How far the eyes go with the hand, across and up, how far they turn after it, both as shares of its way, and how fast they do, for
        // each second. They go up with it far enough that the end of the sleeve is not seen when it reaches for the highest rune.
        private static readonly Vector2 EyesGo = new Vector2(0.2f, 0.4f);
        private const float EyesTurn = 0.12f, EyesFollow = 4.5f;
        // Of the light that the candle gives elsewhere, this is enough: the ward has its own.
        private const float CandleShare = 0.55f;
        // How warm the relic's heart is while it is only held, and how fast it cools, for each second; and how it blazes up at the end.
        private const float HeartHeld = 0.1f, HeartCools = 3.2f, HeartBlazes = 2.6f;
        // Once it is broken: when the player steps back, and when the doors begin to open; and how long it takes until a wrong touch throws them back, seconds.
        private const float StepsBack = 0.75f, DoorsAfter = 0.95f, Dread = 0.14f;

        // How many are touched is written beside the last of them, on the side away from the ward's middle: how large, how far from the middle
        // of the rune, metres, and for how long, seconds.
        private const int CountSize = 28;
        private const float CountBeside = 0.05f, CountStays = 1.2f;

        private readonly RuneMemoryModel _model;
        private readonly WardRig _rig;
        private readonly LootConfig _config;
        private readonly MinigameView _view;
        private readonly CloseUp _eyes;
        private readonly RectTransform _screen;
        private readonly Text _count;
        private readonly Renderer _heart;
        private readonly MaterialPropertyBlock _shows = new MaterialPropertyBlock();
        private readonly Queue<int> _next = new Queue<int>();
        private Vector2 _aim, _seen;   // where the mouse has the hand, and where the eyes are after it: from the ward's middle
        private Vector3 _tip, _goes;   // the relic's point, see WardRig.World, and how fast that goes
        private int _lit = -1, _meant = -1, _touches = -1, _counted, _rights, _round, _broken;
        private float _since, _pause, _counts, _warm = HeartHeld, _leans;
        private bool _began, _touched, _opens;

        /// <summary>It is decided, and what comes of it is still being shown.</summary>
        internal bool Lingers => _model.State == PuzzleState.Solved ? !_rig.Open : _model.State == PuzzleState.Failed && _since < Dread;
        /// <summary>The rune that a click would touch now, or -1.</summary>
        internal int Chosen => _meant;
        /// <summary>Where the relic's point is, in the world.</summary>
        internal Vector3 Tip => _rig.World(_tip);

        // It is the player's turn: all has been shown, and nothing breaks just now.
        private bool Answers => _model.State == PuzzleState.Working && !_model.Showing && _eyes.Arrived && _pause <= 0f;

        internal WardWork(RuneMemoryModel model, WardRig rig, LootContext ctx, MinigameView view)
        {
            (_model, _rig, _config, _view) = (model, rig, ctx.Config, view);
            _screen = view.UseWorld();
            _count = UiKit.MakeText(_screen, "Count", CountSize, TextAnchor.MiddleCenter, UiSkin.Ivory);
            _count.enabled = false;
            _rig.Worked = true;
            _tip = Watching();
            _eyes = CloseUp.Of(ctx.Player);
            (Vector3 from, Vector3 to) = Sight();
            _eyes.Begin(from, to, _config.CloseUp, _config.HeldRelicModel, _rig.Candle, null, CandleShare);
            _eyes.ShowsFace = true;
            Transform heart = _eyes.Tool != null ? _eyes.Tool.Find(HeldHeart) : null;
            _heart = heart != null ? heart.GetComponent<Renderer>() : null;
            Glow(0f);
        }

        /// <summary>The name of the relic's part that lights up.</summary>
        internal const string HeldHeart = "Heart";

        internal void Tick(float dt, MinigameInputFrame input)
        {
            _since += dt;
            if (_model.State == PuzzleState.Solved) Opens();
            else if (_model.State == PuzzleState.Working && _eyes.Arrived) Works(dt, input);
            Move(dt);
            Glow(dt);
            Count(dt);
        }

        private void Works(float dt, MinigameInputFrame input)
        {
            if (!_began)
            {
                (_began, _pause) = (true, First);
                _view.Flash("Watch the runes.", 2f);
            }
            if (_pause > 0f)
            {
                _pause -= dt;
                if (_since >= Rests || _pause <= 0f) _touches = -1;
            }
            else if (_model.Showing) Watch(dt);
            else Answer(input);
        }

        private void Watch(float dt)
        {
            _model.Tick(dt);
            int lit = _model.LitRune;
            if (lit != _lit && lit >= 0)
            {
                _rig.Strike(WardFigure.FirstRune + lit, Lit);
                _view.Sound(MinigameSound.Rune1 + lit);
            }
            _lit = lit;
            if (_model.Showing) return;
            (_lit, _aim, _round, _rights) = (-1, Vector2.zero, _model.Round, 0);
            _view.Flash("Now touch them in the same order.", 2.4f);
        }

        // The mouse chooses a rune by the side of the ward it is on; what is clicked while the hand is still at another comes after that.
        private void Answer(MinigameInputFrame input)
        {
            _aim = Vector2.ClampMagnitude(_aim + input.Pointer * (_config.CloseUp.MetresPerPixel * Faster), Farthest);
            _meant = MeantAt(_aim);
            int asked = _model.Entered + _next.Count + (_touches >= 0 && !_touched ? 1 : 0);
            if (input.Primary && _meant >= 0 && asked < _model.Sequence.Count) _next.Enqueue(_meant);

            if (_touches < 0 && _next.Count > 0 && _since >= Lifts) (_touches, _touched, _since) = (_next.Dequeue(), false, 0f);
            if (_touches < 0) return;
            if (_touched)
            {
                if (_since >= Stays) (_touches, _since) = (-1, 0f);
            }
            else if (_since >= Longest || (_tip - OnRune(_touches)).magnitude < IsThere) Touch(_touches);
        }

        private static int MeantAt(Vector2 aim)
        {
            if (aim.magnitude < Means) return -1;
            int nearest = 0;
            for (int rune = 1; rune < WardFigure.Runes; rune++)
                if (Vector2.Angle(aim, WardFigure.RuneAt(rune)) < Vector2.Angle(aim, WardFigure.RuneAt(nearest))) nearest = rune;
            return nearest;
        }

        /// <summary>How far the mouse has to go to mean that rune, pixels.</summary>
        internal Vector2 WayTo(int rune) => (WardFigure.RuneAt(rune) - _aim) / (_config.CloseUp.MetresPerPixel * Faster);

        private void Touch(int rune)
        {
            (_touched, _since, _warm) = (true, 0f, 1f);
            _view.Flash("", 0f);   // what to do is known now, and at the foot of the screen it is on the lowest rune
            if (_model.Press(rune) == PuzzleState.Failed)
            {
                _rig.Flare();
                _view.Sound(MinigameSound.WardFlares);
                return;
            }
            _rig.Strike(WardFigure.FirstRune + rune, Struck);
            _view.Sound(MinigameSound.Rune1 + rune);
            _rights |= 1 << rune;
            if (_model.State != PuzzleState.Working || _model.Round != _round) Break();
            else (_count.text, _counted, _counts) = ($"{_model.Entered} of {_model.Sequence.Count}", rune, CountStays);
        }

        // A round is done: one of the rings goes, or all that is left.
        private void Break()
        {
            (_meant, _rights, _counts) = (-1, 0, 0f);
            _next.Clear();
            bool solved = _model.State == PuzzleState.Solved;
            int broken = solved ? WardFigure.Rings : WardFigure.Rings * _model.Round / _model.Rounds;
            for (; _broken < broken; _broken++) _rig.Break(_broken);
            _view.Sound(MinigameSound.WardBreaks);
            _view.Flash(solved ? "The ward is broken. The relic has burnt out." : "A ring of the ward breaks. Watch again.", 2.6f);
            if (solved)
            {
                _rig.BurnOut();
                _warm = HeartBlazes;
            }
            else _pause = _config.VaultRoundPause;
        }

        // Once it is broken it all goes by itself.
        private void Opens()
        {
            if (_since >= Rests) _touches = -1;
            if (_since >= StepsBack) _eyes.End(false);
            if (_opens || _since < DoorsAfter) return;
            _opens = true;
            _rig.SwingOpen();
            _view.Sound(MinigameSound.SwingsOpen);
        }

        // ------------------------------------------------------------------ the hand, the eyes and the glow

        private Vector3 OnRune(int rune) => _rig.On(WardFigure.FootOf(rune));

        private Vector3 Watching() => new Vector3(Watches.x, Watches.y, _rig.Outmost + Watches.z);

        private Vector3 Hovering()
        {
            Vector2 at = _meant >= 0 ? Vector2.Lerp(_aim, WardFigure.FootOf(_meant), DrawnTo) : _aim;
            return new Vector3(at.x, at.y, _rig.Outmost + Hovers);
        }

        private void Move(float dt)
        {
            bool answers = Answers, near = answers || _touches >= 0;   // the eyes stay near for as long as the hand does
            Vector3 goal = _touches >= 0 ? OnRune(_touches) : answers ? Hovering() : Watching();
            if (dt > 0f) _tip = Vector3.SmoothDamp(_tip, goal, ref _goes, _touches >= 0 ? Touches : answers ? Mathf.Lerp(Withdraws, Follows, _leans) : Withdraws, float.PositiveInfinity, dt);
            float follow = 1f - Mathf.Exp(-EyesFollow * dt);
            _seen = Vector2.Lerp(_seen, near ? _aim : Vector2.zero, follow);
            _leans = Mathf.Lerp(_leans, near ? 1f : 0f, follow);
            (Vector3 from, Vector3 to) = Sight();
            _eyes.Look(from, to);
            _eyes.Reach(_rig.World(_tip));
        }

        // Where the eyes are and what they look at, in the world: from a little further off to watch, nearer to touch.
        private (Vector3 from, Vector3 to) Sight()
        {
            Vector3 eyes = _config.WardEyes;
            Vector2 at = (Vector2)eyes + Vector2.Scale(_seen, EyesGo), to = _seen * EyesTurn;
            return (_rig.World(new Vector3(at.x, at.y, _rig.Wood + Mathf.Lerp(eyes.z, _config.WardNear, _leans))), _rig.World(new Vector3(to.x, to.y, _rig.Wood)));
        }

        private void Glow(float dt)
        {
            bool answers = Answers;
            for (int ring = 0; ring < WardFigure.Rings; ring++) _rig.Glow(ring, Holds);
            for (int rune = 0; rune < WardFigure.Runes; rune++)
            {
                float level = rune == _lit ? Lit : Dim;
                if (answers) level = Mathf.Max((_rights & 1 << rune) != 0 ? Right : Waits, rune == _touches ? Lit : rune == _meant ? Meant : 0f);
                _rig.Glow(WardFigure.FirstRune + rune, level);
            }
            bool burnt = _model.State == PuzzleState.Solved;
            _warm = Mathf.Lerp(burnt ? 0f : HeartHeld, _warm, Mathf.Exp(-HeartCools * dt));
            if (_heart == null) return;
            _shows.SetColor(GlowId, _config.WardColor * (_config.WardGlow * _warm));
            _heart.SetPropertyBlock(_shows);
        }

        private void Count(float dt)
        {
            _counts -= dt;
            _count.enabled = _counts > 0f && _model.State == PuzzleState.Working;
            if (!_count.enabled) return;
            Vector2 at = WardFigure.RuneAt(_counted);
            float side = at.x < -CountBeside ? -1f : 1f;   // beside the highest and the lowest it is on the right
            Vector3 place = _eyes.Eye.WorldToScreenPoint(_rig.World(_rig.On(at) + Vector3.right * (side * CountBeside)));
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_screen, place, _count.canvas.worldCamera, out Vector2 there))
                UiKit.Anchor(_count.rectTransform, new Vector2(0.5f, 0.5f), there, new Vector2(_count.preferredWidth, _count.preferredHeight), new Vector2(side < 0f ? 1f : 0f, 0f));
        }

        /// <summary>Leaves the ward. What was decided and not shown yet is so all the same.</summary>
        internal void End(bool thrown)
        {
            if (_model.State == PuzzleState.Solved) _rig.Settle();
            else _rig.Rest();
            _eyes.End(thrown);
        }
    }
}
