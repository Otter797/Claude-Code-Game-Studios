using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Loot
{
    /// <summary>
    /// One go at a coffer's trap, played on the coffer: the player leans in, feels the cords with a pair of shears, and cuts one. The rules
    /// are <see cref="WireTrapModel"/>'s, the trap is a <see cref="TrapRig"/>; this is the hand between them.
    /// </summary>
    internal sealed class TrapWork
    {
        // Feeling a cord: the shears have hold of it by this share of the time that it takes, and let go of it again by that one.
        private const float Holds = 0.34f, LetsGo = 0.7f;
        // How far a tight and a slack cord give, metres, and which way they are drawn: to the hand's side (-X) and out from the wood.
        private const float TautGives = 0.005f, SlackGives = 0.036f;
        private static readonly Vector3 Drawn = new Vector3(-0.82f, 0f, 0.57f);
        // Cutting one, seconds: the blades go round it, they shut; and from there until the powder goes off, if it was a tight one.
        private const float GoesRound = 0.16f, Shuts = 0.05f, Dread = 0.32f;
        // How far each half of the shears is turned, degrees: idle, about a cord that it holds, and open; and how fast, degrees a second.
        private const float Idle = 1.5f, Closed = 2.7f, Open = 4.6f, Opens = 28f, Bites = 100f;
        // The points go so far past a cord. With nothing to do they hang before it, a little to the hand's side; metres.
        private const float Past = 0.017f, Before = 0.04f, Beside = 0.012f;
        // How far they are drawn to the cord that is nearest, and how fast they follow, for each second.
        private const float DrawnTo = 0.6f, Follows = 17f, Firmly = 60f;
        // How far the hand may go beyond the outer cords, and up and down a cord from its middle, metres.
        private const float Beyond = 0.07f, Along = 0.07f;
        // The number of a cord is written over its upper end, which is so far over its middle, on the coffer's upper ledge where the hand does not
        // hide it: so high over the cord's middle, and so far out, metres. And how large: the number, and what is known of the cord.
        private const float UpperEnd = 0.13f, NumberOver = 0.186f, NumberOut = 0.07f;
        private const int NumberSize = 32, WordSize = 26;
        // The match hisses again after so long, seconds.
        private const float HissEvery = 0.55f;

        private readonly WireTrapModel _model;
        private readonly TrapRig _rig;
        private readonly LootConfig _config;
        private readonly MinigameView _view;
        private readonly RectTransform _screen;
        private readonly CloseUp _eyes;
        private readonly Text[] _numbers;
        private readonly List<(Transform part, float side)> _halves = new List<(Transform, float)>();   // of the shears, and which way each opens
        private readonly float _fuse;
        private Vector3 _tip;    // the shears' points, in the frame of the coffer
        private Vector2 _aim;    // where the mouse has them, in the same: across and up
        private int _chosen, _felt = -1, _next = -1, _cut = -1;
        private float _height, _open = Idle, _opens = Idle, _since, _hiss;
        private bool _lit, _letGo, _parted, _rising;

        /// <summary>It is decided, and what comes of it is still being shown.</summary>
        internal bool Lingers { get; private set; }
        /// <summary>The cord that would be felt or cut now.</summary>
        internal int Chosen => _chosen;

        internal TrapWork(WireTrapModel model, TrapRig rig, LootContext ctx, MinigameView view)
        {
            (_model, _rig, _config, _view, _fuse) = (model, rig, ctx.Config, view, model.FuseLeft);
            _screen = view.UseWorld();
            _numbers = new Text[model.Wires];
            for (int i = 0; i < _numbers.Length; i++)
            {
                _numbers[i] = UiKit.MakeText(_screen, "Cord" + (i + 1), NumberSize, TextAnchor.MiddleCenter, UiSkin.Ivory);
                _numbers[i].text = (i + 1).ToString();
            }
            _rig.Set();
            _rig.Worked = true;
            Transform coffer = _rig.transform;
            _eyes = CloseUp.Of(ctx.Player);
            _eyes.Begin(coffer.TransformPoint(_config.TrapEyes), coffer.TransformPoint(_config.TrapLooksAt), _config.CloseUp, _config.ShearsModel, _rig.Candle);
            if (_eyes.Tool != null)
                foreach (Transform part in _eyes.Tool)
                    if (part.name.StartsWith("Left", System.StringComparison.Ordinal)) _halves.Add((part, 1f));
                    else if (part.name.StartsWith("Right", System.StringComparison.Ordinal)) _halves.Add((part, -1f));
            Vector3 first = _rig.CordAt(model.Wires / 2);
            _aim = new Vector2(first.x, first.y);
            _chosen = model.Wires / 2;
            _tip = Idling();
        }

        internal void Tick(float dt, MinigameInputFrame input)
        {
            if (_cut < 0) Choose(input);
            if (_eyes.Arrived && _model.State == PuzzleState.Working) Burn(dt);
            float bites = Opens, follows = Follows;
            Vector3 goal = _cut >= 0 ? Cutting(dt, ref follows, ref bites) : _felt >= 0 ? Feeling(ref follows) : Idling();
            _tip = Vector3.Lerp(_tip, goal, 1f - Mathf.Exp(-follows * dt));
            _open = Mathf.MoveTowards(_open, _opens, bites * dt);
            foreach ((Transform part, float side) in _halves) part.localRotation = Quaternion.Euler(0f, 0f, side * _open);
            _eyes.Reach(_rig.transform.TransformPoint(_tip));
            Number();
        }

        // The mouse goes from cord to cord, or a number does; the one that is nearest is meant.
        private void Choose(MinigameInputFrame input)
        {
            float far = _config.CloseUp.MetresPerPixel;
            Vector3 left = _rig.CordAt(0), right = _rig.CordAt(_model.Wires - 1);
            _aim.x = Mathf.Clamp(_aim.x - input.Pointer.x * far, right.x - Beyond, left.x + Beyond);   // who stands before it has +X on the left
            _aim.y = Mathf.Clamp(_aim.y + input.Pointer.y * far, left.y - Along, left.y + Along);
            if (input.Number >= 1 && input.Number <= _model.Wires) _aim.x = _rig.CordAt(input.Number - 1).x;
            for (int i = 0; i < _model.Wires; i++)
                if (Mathf.Abs(_rig.CordAt(i).x - _aim.x) < Mathf.Abs(_rig.CordAt(_chosen).x - _aim.x)) _chosen = i;

            if (input.Primary)
            {
                if (_felt < 0) Feel(_chosen);
                else _next = _chosen;   // the hand is still at another: this one is next
            }
            if (!input.Alternate) return;
            if (_felt >= 0 && !_letGo) _rig.LetGo(_felt, _felt == _model.Slack);
            (_felt, _cut, _height, _since, Lingers) = (-1, _chosen, _aim.y, 0f, true);
            _model.Cut(_cut);
        }

        private void Feel(int cord)
        {
            _next = -1;
            if (_model.IsProbed(cord))
            {
                Tell(cord);
                return;
            }
            _model.Probe(cord);
            (_felt, _height, _letGo) = (cord, _aim.y, false);
        }

        private void Burn(float dt)
        {
            if (!_lit)
            {
                _lit = true;
                _rig.Kindle();
                _view.Sound(MinigameSound.MatchLit);
                _view.Flash("The match is burning. Find the slack cord.", 2.6f);
            }
            _model.Tick(dt);
            _rig.Burn(1f - _model.FuseLeft / _fuse);
            _hiss -= dt;
            if (_hiss > 0f) return;
            _hiss = HissEvery;
            _view.Sound(MinigameSound.MatchBurns);
        }

        private void Tell(int cord) => _view.Flash(_model.IsSlack(cord) ? "Slack." : "Taut.", 1.1f);

        private Vector3 Idling()
        {
            _opens = Idle;
            Vector3 cord = _rig.CordAt(_chosen);
            return new Vector3(Mathf.Lerp(_aim.x, cord.x - Beside, DrawnTo), _aim.y, cord.z + Before);
        }

        // Where the points are when the blades are about a cord at this place.
        private Vector3 About(Vector3 place) => place + _rig.transform.InverseTransformDirection(_eyes.Pointing(_rig.transform.TransformPoint(place))) * Past;

        private Vector3 Feeling(ref float follows)
        {
            bool slack = _felt == _model.Slack;
            float share = _model.Probing == _felt ? _model.ProbeProgress : 1f;
            Vector3 cord = _rig.CordAt(_felt), place = new Vector3(cord.x, _height, cord.z);
            if (share < Holds)
            {
                _opens = share < Holds * 0.7f ? Open : Closed;
                return About(place);
            }
            if (share < LetsGo)
            {
                Vector3 off = Drawn * (Mathf.SmoothStep(0f, 1f, (share - Holds) / (LetsGo - Holds)) * (slack ? SlackGives : TautGives));
                _rig.Hold(_felt, off, _height - cord.y);
                (_opens, follows) = (Closed, Firmly);
                return About(place + off);
            }
            if (!_letGo)
            {
                _letGo = true;
                _rig.LetGo(_felt, slack);
                _view.Sound(slack ? MinigameSound.SlackCord : MinigameSound.TautCord);
            }
            if (share >= 1f)
            {
                Tell(_felt);
                _numbers[_felt].text = $"{_felt + 1}  <size={WordSize}>{(slack ? "slack" : "taut")}</size>";
                int felt = _felt;
                _felt = -1;
                if (_next >= 0 && _next != felt) Feel(_next);
                _next = -1;
            }
            Vector3 away = Idling();
            _opens = Open;
            return away;
        }

        private Vector3 Cutting(float dt, ref float follows, ref float bites)
        {
            if (_eyes.Arrived) _since += dt;
            Vector3 cord = _rig.CordAt(_cut), place = new Vector3(cord.x, _height, cord.z);
            _opens = _since < GoesRound ? Open : 0f;
            (follows, bites) = (Firmly * 0.5f, Bites);
            if (_since < GoesRound + Shuts) return About(place + (_parted ? Vector3.zero : _rig.CordOff(_cut)));
            if (!_parted)
            {
                _parted = true;
                _rig.Cut(_cut, _height - cord.y);
                _view.Sound(MinigameSound.Snip);
                if (_model.State == PuzzleState.Solved)
                {
                    _rig.Disarm();
                    _view.Sound(MinigameSound.CoverFalls);
                    _view.Flash("The cover falls on the powder. The match is out.", 2f);
                }
                else _rig.Rush(Dread);
            }
            if (_model.State == PuzzleState.Solved)
            {
                if (!_rising && _since > GoesRound + Shuts + TrapRig.LidAfter)
                {
                    _rising = true;
                    _view.Sound(MinigameSound.LidRises);
                }
                Lingers = !_rig.LidUp;
            }
            else Lingers = _since < GoesRound + Shuts + Dread;
            // The hand gets out of the way.
            _opens = Idle;
            follows = Follows * 0.4f;
            return place + new Vector3(-0.09f, -0.1f, 0.14f);
        }

        // Each cord's number stands over it, and what is known of it.
        private void Number()
        {
            Camera eye = _eyes.Eye;
            for (int i = 0; i < _numbers.Length; i++)
            {
                Text number = _numbers[i];
                number.enabled = _eyes.Arrived && _cut < 0;
                if (!number.enabled) continue;
                Color ivory = UiSkin.Ivory;
                number.color = i == _chosen ? new Color(1f, 0.82f, 0.36f) : new Color(ivory.r, ivory.g, ivory.b, 0.85f);
                Vector3 cord = _rig.CordAt(i), at = eye.WorldToScreenPoint(_rig.transform.TransformPoint(cord + new Vector3(0f, NumberOver, NumberOut)));
                at.x = eye.WorldToScreenPoint(_rig.transform.TransformPoint(cord + Vector3.up * UpperEnd)).x;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_screen, at, number.canvas.worldCamera, out Vector2 place)) UiKit.Anchor(number.rectTransform, new Vector2(0.5f, 0.5f), place, new Vector2(180f, 44f), new Vector2(0.5f, 0.5f));
            }
        }

        /// <summary>Leaves the coffer. What was decided and not shown yet is so all the same.</summary>
        internal void End(bool thrown)
        {
            _rig.Worked = false;
            bool fired = _model.State == PuzzleState.Failed;
            if (_model.State == PuzzleState.Solved)
            {
                if (!_parted) _rig.Cut(_cut, 0f);
                _rig.Settle();
            }
            else if (fired)
            {
                _rig.Burst();
                _view.Sound(MinigameSound.Bang);
            }
            else _rig.Quench();
            _eyes.End(thrown || fired);
        }
    }
}
