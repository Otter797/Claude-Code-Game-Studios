using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Player;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Loot
{
    /// <summary>
    /// One go at the winch, played on the winch itself: the player has hold of a spoke at each end of its wheel, and the weight of the gate rocks
    /// that to and fro. Whoever hauls while a spoke lifts the iron catch turns the wheel on by one, and the catch holds it there; at any other
    /// moment nothing does, and the spokes tear out of their hands. The rules are <see cref="WinchGame"/>'s, the wheel is a
    /// <see cref="WinchRig"/>; these are the hands between them.
    /// </summary>
    internal sealed class WinchWork
    {
        private enum Step { Takes, Rocks, Hauls, Slips, Up, Over }

        // How long it takes to get hold of the next spokes, until the wheel rocks as far as it does, to haul it on by a spoke, and to be torn off it, and how long one sees that the gate is up, seconds. The right hand is a little later than the left.
        private const float Takes = 0.3f, Wakes = 0.16f, HaulTakes = 0.36f, SlipTakes = 0.52f, UpSeen = 1.35f, Later = 0.035f;
        // So softly the wheel turns about at either end of its way, as a share of that.
        private const float Soft = 0.08f;
        // How far a spoke is from the middle of the catch, as a share of how far it may be: where it has lifted it, and where it begins to.
        private const float Lifts = 0.8f, Touches = 1.25f;
        // A haul goes a little too far, degrees, before the catch takes the weight. A slip goes on so far at first, degrees, until the hands are torn off, as a share of its time; the wheel is back after so much of the rest, and jumps once more, degrees.
        private const float TooFar = 2.6f, SlipsOn = 11f, TornAt = 0.24f, BackAt = 0.7f, Jumps = 6f;
        // The hands on their way: the bend round the wheel to the next spokes, where they fly when they are torn off, and where they go when it is done; outwards, up and away from who turns it, metres.
        private static readonly Vector3 Round = new Vector3(0.01f, 0.012f, -0.05f), Torn = new Vector3(0.045f, 0.03f, -0.1f), Gone = new Vector3(0.05f, -0.4f, -0.16f);
        private const float Opens = 0.22f, Closes = 0.66f, GoneAfter = 0.42f;
        // The arms: how far each elbow hangs from its fist, outwards, up and ahead in the frame of the eyes, and how far from outside they come.
        private static readonly Vector3 Elbow = new Vector3(0.15f, -0.18f, -0.12f);
        private const float ArmAside = 0.24f;
        // The eyes go with the work: at a haul, when the hands are torn off, and for each degree that the wheel rocks, metres in the frame of the winch.
        private static readonly Vector3 AtHaul = new Vector3(0f, -0.026f, -0.022f), WhenTorn = new Vector3(0f, 0.012f, -0.05f), WithWheel = new Vector3(0f, 0.00022f, 0.00012f);
        // When it is done they look so far over to the gate, and take so long for it, seconds.
        private const float ToGate = 0.8f, ToGateTakes = 0.6f;
        private const float LightShare = 0.5f;
        // How large and how far under the top of the screen the note is, pixels.
        private const int NoteSize = 21;
        private const float NoteDown = 118f;
        private static readonly Color NoteColor = new Color(0.85f, 0.79f, 0.63f);

        private readonly WinchGame _game;
        private readonly WinchRig _rig;
        private readonly LootContext _ctx;
        private readonly LootConfig _config;
        private readonly MinigameView _view;
        private readonly CloseUp _eyes;
        private readonly Text _note;
        private Step _step = Step.Takes;
        private float _since, _rock, _turned;   // how far the spoke that is held stands over the catch, and how far the wheel was hauled since it was there
        private int _spokes;
        private bool _under, _torn, _loses, _handsThere = true;
        private float _fromHigh = WinchRig.Catches, _fromOpen;   // where the hands were before they took hold
        private Vector3 _fromOff;

        /// <summary>It is done, and what comes of it is still being shown.</summary>
        internal bool Lingers => _game.State == PuzzleState.Solved && (_step == Step.Hauls || _step == Step.Up);
        /// <summary>The hands have hold of it: a click hauls.</summary>
        internal bool Ready => _step == Step.Rocks && _since >= Wakes;

        internal WinchWork(WinchGame game, WinchRig rig, LootContext ctx, MinigameView view)
        {
            (_game, _rig, _ctx, _config, _view) = (game, rig, ctx, ctx.Config, view);
            RectTransform screen = view.UseWorld();
            _note = UiKit.MakeText(screen, "Note", NoteSize, TextAnchor.MiddleCenter, NoteColor);
            UiKit.Anchor(_note.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -NoteDown), new Vector2(1200f, 30f), new Vector2(0.5f, 0.5f));
            _rig.Worked = true;
            _rig.Turn(0f);
            _eyes = CloseUp.Of(ctx.Player);
            _eyes.Begin(_rig.Frame.TransformPoint(_config.WinchEyes), _rig.Frame.TransformPoint(_config.WinchLookAt), _config.CloseUp, null, null, null, LightShare);
            Move();
            Write();
        }

        internal void Tick(float dt, MinigameInputFrame input)
        {
            _since += dt;
            switch (_step)
            {
                case Step.Takes:
                    if (!_eyes.Arrived) _since = Takes + Later;   // they come up with their hands on it
                    else if (_since >= Takes + Later) Go(Step.Rocks);
                    break;
                case Step.Rocks: Rock(dt, input); break;
                case Step.Hauls:
                    if (_since >= HaulTakes) Hauled();
                    break;
                case Step.Slips: Slip(); break;
                case Step.Up:
                    if (_since >= UpSeen) Go(Step.Over);
                    break;
            }
            Turn();
            Look();
            Move();
            Write();
        }

        private void Go(Step step) => (_step, _since) = (step, 0f);

        private void Rock(float dt, MinigameInputFrame input)
        {
            TimingBarModel bar = _game.Model.Bar;
            _game.Model.Tick(dt);
            _rock = Mathf.SmoothStep(0f, 1f, _since / Wakes) * (Way(bar.Marker) - Way(bar.WindowCentre)) * _config.WinchRocks;
            if (bar.InWindow && !_under) _view.Sound(MinigameSound.WinchTicks);
            _under = bar.InWindow;
            if (!Ready || !input.Primary) return;
            _loses = _spokes > 0;
            if (_game.Crank(_ctx, _view))
            {
                _rig.Raise(_game.Model.Progress);
                _view.Sound(MinigameSound.WinchHauls);
                Go(Step.Hauls);
                return;
            }
            _torn = false;
            Go(Step.Slips);
        }

        // Where the wheel is on its way from one end (0) to the other (1).
        private static float Way(float marker) =>
            marker < Soft ? Soft * 0.5f + marker * marker / (2f * Soft)
            : marker > 1f - Soft ? 1f - Soft * 0.5f - (1f - marker) * (1f - marker) / (2f * Soft)
            : marker;

        private void Hauled()
        {
            _spokes++;
            (_rock, _under) = (0f, true);
            (_fromHigh, _fromOff, _fromOpen) = (WinchRig.Catches - WinchRig.Step, Vector3.zero, 0f);
            bool up = _game.State == PuzzleState.Solved;
            if (up) _view.Sound(MinigameSound.GateUp);
            Go(up ? Step.Up : Step.Takes);
        }

        private void Slip()
        {
            if (!_torn && _since >= SlipTakes * TornAt)
            {
                _torn = true;
                _fromHigh = WinchRig.Catches - _turned;
                _rig.Raise(_game.Model.Progress);
                _view.Sound(MinigameSound.WinchSlips);
                _eyes.Shake(0.4f);
            }
            if (_since < SlipTakes) return;
            if (_loses) _spokes--;
            (_rock, _under) = (0f, true);
            (_fromOff, _fromOpen) = (Torn, 1f);
            Go(Step.Takes);
        }

        // ------------------------------------------------------------------ the wheel, the eyes, the hands and the words

        private void Turn()
        {
            float lifted = 1f, shine = 0f;
            _turned = 0f;
            if (_step == Step.Rocks)
            {
                TimingBarModel bar = _game.Model.Bar;
                _turned = -_rock;
                lifted = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Lifts, Touches, Mathf.Abs(bar.Marker - bar.WindowCentre) / (bar.WindowWidth * 0.5f)));
                shine = Ready ? lifted : 0f;
            }
            else if (_step == Step.Hauls)
            {
                float t = Mathf.Clamp01(_since / HaulTakes), s = Mathf.SmoothStep(0f, 1f, t);
                _turned = Mathf.Lerp(-_rock, WinchRig.Step, s) + TooFar * Mathf.Sin(Mathf.PI * Mathf.InverseLerp(0.55f, 1f, t));
                lifted = Mathf.Clamp01(Mathf.Abs(s - 0.5f) * 2.8f - 0.4f);
            }
            else if (_step == Step.Slips)
            {
                float t = Mathf.Clamp01(_since / SlipTakes), on = -_rock + SlipsOn * Mathf.Sin(Mathf.PI * 0.5f * Mathf.Min(1f, t / TornAt)), free = Mathf.InverseLerp(TornAt, 1f, t);
                float back = Mathf.Min(1f, free * free / (BackAt * BackAt));
                _turned = Mathf.Lerp(on, _loses ? -WinchRig.Step : 0f, back) + Jumps * Mathf.Abs(Mathf.Sin(Mathf.PI * Mathf.InverseLerp(BackAt, 1f, free)));
                lifted = free > 0f && back < 1f ? Mathf.Abs(Mathf.Sin(free * 11f)) : 1f;
            }
            _rig.Turn(_spokes * WinchRig.Step + _turned);
            _rig.Catch(lifted, shine);
        }

        private void Look()
        {
            float haul = _step == Step.Hauls ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(_since / HaulTakes)) : 0f;
            float torn = _step == Step.Slips && _torn ? Mathf.Sin(Mathf.PI * Mathf.InverseLerp(SlipTakes * TornAt, SlipTakes, _since)) : 0f;
            Vector3 with = AtHaul * haul + WhenTorn * torn + WithWheel * (_step == Step.Rocks ? _rock : 0f);
            Vector3 eye = _rig.Frame.TransformPoint(_config.WinchEyes + with), at = _rig.Frame.TransformPoint(_config.WinchLookAt + with * 0.5f);
            if (_step == Step.Up || _step == Step.Over) at = Vector3.Lerp(at, _rig.Gateway, ToGate * (_step == Step.Over ? 1f : Mathf.SmoothStep(0f, 1f, _since / ToGateTakes)));
            _eyes.Look(eye, at);
        }

        private void Move()
        {
            if (!_handsThere) return;
            if (_step == Step.Over || _step == Step.Up && _since >= GoneAfter)
            {
                _handsThere = false;
                _eyes.Drop(true);
                _eyes.Drop(false);
                return;
            }
            Hand(true);
            Hand(false);
        }

        private void Hand(bool left)
        {
            float high = WinchRig.Catches - _turned, open = 0f, since = left ? _since : _since - Later;
            Vector3 off = Vector3.zero;
            if (_step == Step.Takes)
            {
                float t = Mathf.Clamp01(since / Takes), s = Mathf.SmoothStep(0f, 1f, t);
                high = Mathf.Lerp(_fromHigh, WinchRig.Catches, s);
                off = Vector3.Lerp(_fromOff, Vector3.zero, s) + Round * Mathf.Sin(Mathf.PI * t);
                open = t < Opens ? Mathf.Lerp(_fromOpen, 1f, t / Opens) : t < Closes ? 1f : Mathf.InverseLerp(1f, Closes, t);
            }
            else if (_step == Step.Slips && _torn)
            {
                float t = Mathf.InverseLerp(SlipTakes * TornAt, SlipTakes, _since);
                high = _fromHigh;
                off = Torn * (1f - (1f - t) * (1f - t));
                open = Mathf.Clamp01(t * 6f);
            }
            else if (_step == Step.Up)
            {
                float t = Mathf.Clamp01(since / GoneAfter);
                high = _fromHigh;
                off = Gone * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 1f, t));
                open = Mathf.Clamp01(t * 5f);
            }
            float side = left ? -1f : 1f;
            HandGrip grip = _rig.Held(left, high, new Vector3(off.x * side, off.y, off.z), open);
            _eyes.Grip(left, grip, null, new Vector3(Elbow.x * side, Elbow.y, Elbow.z), _eyes.Under(grip.At, ArmAside * side));
        }

        private void Write()
        {
            _note.text = $"The gate is {HowHigh(_game.Model.Progress)}.   <color=#CFC6A6>Every turn rings through the halls: something may come to look.</color>";
            _note.enabled = _eyes.Arrived;
        }

        private static string HowHigh(float share)
        {
            switch (Mathf.RoundToInt(share * 6f))
            {
                case 0: return share > 0.01f ? "hardly up" : "down";
                case 1: return "a little way up";
                case 2: return "a third of the way up";
                case 3: return "half way up";
                case 4: return "two thirds of the way up";
                case 5: return "nearly up";
                default: return "up";
            }
        }

        /// <summary>Lets go of it. A gate that is not all the way up falls shut again.</summary>
        internal void End(bool thrown)
        {
            if (_game.State == PuzzleState.Solved) _rig.Settle();
            else
            {
                if (_game.Model.Progress > 0.01f) _view.Sound(MinigameSound.WinchSlips);
                _rig.Rest();
            }
            _eyes.End(thrown);
        }
    }
}
