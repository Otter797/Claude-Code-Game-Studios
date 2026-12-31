using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Loot
{
    /// <summary>
    /// One go at a hidden mechanism, played on the thing itself: the player leans in, feels along it with a bare hand, and presses where they
    /// think that its catch is. The rules are <see cref="LatchSearchModel"/>'s, the thing is a <see cref="LatchRig"/>; this is the hand between
    /// them. Two things tell how near it is: how far the thing gives when it is pressed, and the candle's flame in the draught of the gap.
    /// </summary>
    internal sealed class LatchWork
    {
        // How fast the hand follows the mouse, and the eyes the hand, for each second; and how near it has to be to a place to press it, metres.
        private const float Follows = 15f, EyesFollow = 5f, IsThere = 0.012f;
        // How far the thing gives, metres: hardly, far from its catch, and most right beside that; and how far the catch itself goes in.
        private const float GivesLeast = 0.0006f, GivesMost = 0.009f, CatchGoes = 0.013f;
        // From when the catch springs until the player steps back, seconds.
        private const float StepsBack = 0.42f;
        // The draught is felt from so far, metres, and the flame is as far to its side from the catch when it leans that way altogether.
        private const float DraughtFrom = 0.34f, LeansFrom = 0.12f;
        // How far the fingers point to the hand's own side when they reach over to the other one, degrees, and from how far under it the arm comes, metres.
        private const float Aslant = 0.72f, ArmUnder = 0.6f, ArmBeside = 0.27f;
        // After so much of a way the fingertips are heard on it, metres.
        private const float HeardEvery = 0.12f;
        // What is written where it was pressed: from how warm on, how large, how high over the place, metres, and how many of them.
        private const float Loose = 0.8f, Gives = 0.52f, GivesALittle = 0.22f, WordOver = 0.035f;
        private const int WordSize = 26, MostWords = 7;
        private static readonly Color Cold = new Color(0.72f, 0.72f, 0.7f), Warm = new Color(1f, 0.78f, 0.3f);

        private readonly LatchSearchModel _model;
        private readonly LatchRig _rig;
        private readonly CloseUpLook _look;
        private readonly MinigameView _view;
        private readonly RectTransform _screen;
        private readonly CloseUp _eyes;
        private readonly List<(Text text, Vector2 at)> _words = new List<(Text, Vector2)>();
        private Vector2 _aim, _hand, _seen, _presses;   // where the mouse, the hand and the eyes are, and where it is pressed
        private Vector2? _next;
        private float _way, _since;
        private bool _goes, _told, _began, _opens;

        /// <summary>It is found, and one still sees it open.</summary>
        internal bool Lingers => _model.State == PuzzleState.Solved && !_rig.Open;
        /// <summary>Where the hand is, in the frame of the thing's front.</summary>
        internal Vector2 Hand => _hand;

        internal LatchWork(LatchSearchModel model, LatchRig rig, LootContext ctx, MinigameView view)
        {
            (_model, _rig, _look, _view) = (model, rig, ctx.Config.CloseUp, view);
            _screen = view.UseWorld();
            _rig.Worked = true;
            _aim = _seen = _rig.Area.center;
            _hand = _rig.Front.Nearest(_aim);
            _eyes = CloseUp.Of(ctx.Player);
            (Vector3 from, Vector3 to) = Sight();
            _eyes.Begin(from, to, _look, null, _rig.Candle, _rig.Front, _rig.Place.Light);
            Touch(0f);
        }

        internal void Tick(float dt, MinigameInputFrame input)
        {
            _model.Tick(dt);
            if (_model.State == PuzzleState.Working)
            {
                Aim(input);
                if (_eyes.Arrived && !_began)
                {
                    _began = true;
                    _view.Flash(_rig.Place.Hint, 3f);
                }
            }
            Vector2 was = _hand;
            _hand = Vector2.Lerp(_hand, _goes || _model.Pressing ? _presses : _rig.Front.Nearest(_aim), 1f - Mathf.Exp(-Follows * dt));
            if (_goes && _eyes.Arrived && (_hand - _presses).magnitude < IsThere)
            {
                _goes = _told = false;
                _model.Press(_presses.x, _presses.y);
            }
            Press();
            if (_model.State == PuzzleState.Solved) Opens(dt);
            else
            {
                if (!_goes && !_model.Pressing && _next is Vector2 next) (_presses, _next, _goes) = (next, null, true);
                Hear((_hand - was).magnitude);
                _seen = Vector2.Lerp(_seen, _rig.Area.center + Vector2.Scale(_hand - _rig.Area.center, _rig.Place.Follow), 1f - Mathf.Exp(-EyesFollow * dt));
                (Vector3 from, Vector3 to) = Sight();
                _eyes.Look(from, to);
            }
            Feel();
            Write();
        }

        // The mouse, and what it asks for.
        private void Aim(MinigameInputFrame input)
        {
            float far = _look.MetresPerPixel;
            Rect area = _rig.Area;
            _aim.x = Mathf.Clamp(_aim.x - input.Pointer.x * far, area.xMin, area.xMax);   // who stands before it has +X on the left
            _aim.y = Mathf.Clamp(_aim.y + input.Pointer.y * far, area.yMin, area.yMax);
            if (!input.Primary) return;
            Vector2 there = _rig.Front.Nearest(_aim);
            if (_goes || _model.Pressing) _next = there;   // the hand is still at another place: this one is next
            else (_presses, _goes) = (there, true);
        }

        /// <summary>How far the mouse has to go for the hand to go there, pixels.</summary>
        internal Vector2 WayTo(Vector2 place) => new Vector2(_aim.x - place.x, place.y - _aim.y) / _look.MetresPerPixel;

        // Where the eyes are and what they look at, in the world.
        private (Vector3 from, Vector3 to) Sight()
        {
            Vector3 eyes = _rig.Place.Eyes, at = new Vector3(_seen.x, _seen.y, _rig.Front.Out(_rig.Area.center));
            return (_rig.Front.World(at + new Vector3(-eyes.x, eyes.y, eyes.z)), _rig.Front.World(at));
        }

        // The hand goes in until it is known what that did, and then lets go.
        private void Press()
        {
            float firm = 0f;
            if (_model.Pressing)
            {
                float on = _model.Progress;
                firm = on < LatchSearchModel.Known ? Mathf.SmoothStep(0f, 1f, on / LatchSearchModel.Known) : 1f - Mathf.SmoothStep(0f, 1f, (on - LatchSearchModel.Known) / (1f - LatchSearchModel.Known));
                float warm = _model.Warmth;
                if (!_told && on >= LatchSearchModel.Known)
                {
                    _told = true;
                    Tell(warm);
                }
                if (!_told) _rig.Press(_presses, firm * (_model.OnLatch ? CatchGoes : Mathf.Lerp(GivesLeast, GivesMost, warm * warm)));
            }
            Touch(firm);
        }

        private void Tell(float warm)
        {
            if (_model.State == PuzzleState.Solved)
            {
                _view.Sound(MinigameSound.CatchSprings);
                _rig.Spring();
                return;
            }
            _rig.LetGo(warm >= GivesALittle ? warm : 0f);
            _view.Sound(warm >= Loose ? MinigameSound.PressLoose : warm >= GivesALittle ? MinigameSound.PressGives : MinigameSound.PressSolid);
            string word = warm >= Loose ? "loose" : warm >= Gives ? "gives" : warm >= GivesALittle ? "gives a little" : "solid";
            Text text = UiKit.MakeText(_screen, "Pressed", WordSize, TextAnchor.LowerCenter, Color.Lerp(Cold, Warm, Mathf.InverseLerp(GivesALittle, 1f, warm)));
            text.text = word;
            _words.Add((text, _presses));
            if (_words.Count <= MostWords) return;
            Object.Destroy(_words[0].text.gameObject);
            _words.RemoveAt(0);
        }

        private void Touch(float firm)
        {
            float over = _rig.Front.Here(_eyes.Eye.transform.position).y - ArmUnder, beside = _rig.Front.Here(_eyes.Eye.transform.position).x - ArmBeside;
            float aside = Mathf.Atan2(Mathf.Max(0f, _hand.x - beside), Mathf.Max(0.2f, _hand.y - over)) * Mathf.Rad2Deg * Aslant;
            _eyes.Touch(_hand, _rig.Moved(_hand), firm, aside);
        }

        // Once the catch has sprung it all goes by itself.
        private void Opens(float dt)
        {
            _since += dt;
            if (_since >= StepsBack) _eyes.End(false);
            if (_opens || _since < LatchRig.OpensAfter) return;
            _opens = true;
            _view.Sound(_rig.Slides ? MinigameSound.StonesSlide : MinigameSound.SwingsOpen);
        }

        // The flame leans to the catch, the more the nearer the hand is to it.
        private void Feel()
        {
            var latch = new Vector2(_model.LatchAcross, _model.LatchUp);
            float near = Mathf.Clamp01(1f - ((_hand - latch).magnitude - _model.Reach) / DraughtFrom), side = -1f;
            if (_rig.Candle != null) side = Mathf.Clamp((_rig.Front.Here(_rig.Candle.position).x - latch.x) / LeansFrom, -1f, 1f);   // +X is on the left
            _eyes.Draught = _eyes.Arrived ? side * Mathf.Pow(near, 1.4f) : 0f;
        }

        private void Hear(float way)
        {
            if (!_eyes.Arrived) return;
            _way += way;
            if (_way < HeardEvery) return;
            _way = 0f;
            _view.Sound(MinigameSound.HandSlides);
        }

        // What was felt stays written where it was felt; the last is the plainest.
        private void Write()
        {
            Camera eye = _eyes.Eye;
            for (int i = 0; i < _words.Count; i++)
            {
                (Text text, Vector2 at) = _words[i];
                text.enabled = _eyes.Arrived && _model.State == PuzzleState.Working;
                if (!text.enabled) continue;
                Color c = text.color;
                c.a = i == _words.Count - 1 ? 1f : 0.6f;
                text.color = c;
                Vector3 place = eye.WorldToScreenPoint(_rig.At(at) + _rig.Front.Frame.rotation * Vector3.up * WordOver);
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_screen, place, text.canvas.worldCamera, out Vector2 there)) UiKit.Anchor(text.rectTransform, new Vector2(0.5f, 0.5f), there, new Vector2(240f, 40f), new Vector2(0.5f, 0f));
            }
        }

        /// <summary>Leaves the thing. What was decided and not shown yet is so all the same.</summary>
        internal void End(bool thrown)
        {
            _rig.Worked = false;
            if (_model.State == PuzzleState.Solved) _rig.Settle();
            else _rig.Leave();
            _eyes.End(thrown);
        }
    }
}
