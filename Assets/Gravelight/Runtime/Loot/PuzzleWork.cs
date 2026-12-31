using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Loot
{
    /// <summary>
    /// One go at the puzzle box, played on its lid: the player leans over it with a candle, lays a fingertip on one of its rings and pushes that
    /// round by a sign; a ring that hangs on it goes along. When the suns of all three are at the mark, the lid springs open. The rules are
    /// <see cref="RingPuzzleModel"/>'s, the box is a <see cref="PuzzleRig"/>; this is the hand between them.
    /// </summary>
    internal sealed class PuzzleWork
    {
        private enum Step { Feels, Takes, Pushes, LetsGo, Gleams, Springs, Over }

        // How long the finger takes to a stud of the ring, to push it round by a sign, and to let go of it, seconds; and how much faster it is for each turn that is still asked for.
        private const float Takes = 0.09f, Pushes = 0.3f, LetsGo = 0.06f, Hurries = 0.45f;
        private const int Remembered = 6;
        // Where the finger takes hold of a ring and how far it goes with it, degrees from the mark as the hands of a clock go. It pushes from behind the stud, metres.
        private const float From = 90f, To = From + PuzzleRig.Step, Behind = 0.0045f;
        // Where the mouse can have the finger: degrees from the mark, and metres from the middle. So far it is drawn to the middle of the ring that it is over.
        private const float FirstAngle = 82f, LastAngle = 172f, Nearest = 0.018f, Farthest = 0.076f, DrawnTo = 0.6f;
        // How far the hand goes with the mouse, as a share of what it does elsewhere: the eyes are nearer. How far over a ring it hovers, metres, and how fast it follows, for each second.
        private const float Finer = 0.36f, Hovers = 0.011f, Follows = 18f, Firmly = 70f;
        // Which way the finger points, and which way the back of the hand faces, in the frame of the box; and where the arm comes from.
        private static readonly Vector3 Along = new Vector3(-0.44f, -0.5f, 0.75f), Back = new Vector3(0.25f, 0.86f, 0.3f), Elbow = new Vector3(0.16f, -0.2f, -0.1f);
        private const float ArmAside = 0.35f;
        // The eyes go a little with the finger, as a share of its way. When the lid opens they go back to see what is in it: how much further out and up, metres, and how long that takes, seconds.
        private const float EyesGo = 0.1f, StandsBack = 0.7f;
        private static readonly Vector3 Further = new Vector3(0f, 0.09f, -0.15f), SeesInto = new Vector3(0f, 0.005f, 0.02f);
        // How a sun gleams at the mark, and when all three are there; how long that lasts, and how long it takes until the hand is gone, seconds, and where it goes, metres.
        private const float AtMark = 0.42f, AllThere = 1.5f, GleamsFor = 0.42f, HandGoes = 0.34f;
        private static readonly Vector3 Gone = new Vector3(0.12f, 0.03f, -0.32f);
        // The lid: how long it takes to spring open, how often it swings, and how soon that dies down; and how long one sees what is in the box, seconds.
        private const float SpringsFor = 0.22f, Swings = 13f, SwingsDie = 6.5f, SeenFor = 1.5f;
        private const float LightShare = 0.6f;
        // How large and how far under the top of the screen the note is, pixels.
        private const int NoteSize = 21;
        private const float NoteDown = 118f;
        private static readonly Color NoteColor = new Color(0.85f, 0.79f, 0.63f);

        private readonly RingPuzzleModel _model;
        private readonly PuzzleRig _rig;
        private readonly LootConfig _config;
        private readonly MinigameView _view;
        private readonly CloseUp _eyes;
        private readonly Text _note;
        private readonly Queue<(int ring, int way)> _next = new Queue<(int, int)>();
        private readonly float[] _from = new float[PuzzleRig.Rings], _gleams = new float[PuzzleRig.Rings];
        private readonly int[] _goes = new int[PuzzleRig.Rings];   // which rings are being turned, and which way
        private Step _step = Step.Feels;
        private float _since, _angle = (From + To) * 0.5f, _far;   // where the mouse has the finger
        private int _ring, _way;
        private Vector3 _tip;   // where the finger is, in the frame of the box

        /// <summary>It is done, and what comes of it is still being shown.</summary>
        internal bool Lingers => _model.State == PuzzleState.Solved && _step != Step.Over;
        /// <summary>The ring that a click would turn now: 0 is the outer one.</summary>
        internal int Chosen => PuzzleRig.RingAt(_far);
        /// <summary>Nothing is being turned, and nothing is still to be.</summary>
        internal bool Ready => _step == Step.Feels && _next.Count == 0 && _eyes.Arrived;
        /// <summary>Where the fingertip is, in the world.</summary>
        internal Vector3 Tip => _rig.Frame.TransformPoint(_tip);

        internal PuzzleWork(RingPuzzleModel model, PuzzleRig rig, LootContext ctx, MinigameView view)
        {
            (_model, _rig, _config, _view) = (model, rig, ctx.Config, view);
            RectTransform screen = view.UseWorld();
            _note = UiKit.MakeText(screen, "Note", NoteSize, TextAnchor.MiddleCenter, NoteColor);
            _note.text = "Turn every ring until its sun is at the mark.   <color=#CFC6A6>Each of them drags another one along.</color>";
            UiKit.Anchor(_note.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -NoteDown), new Vector2(1200f, 30f), new Vector2(0.5f, 0.5f));
            _rig.Worked = true;
            _far = PuzzleRig.On(0, 0f).z;
            _tip = Hovering();
            _eyes = CloseUp.Of(ctx.Player);
            (Vector3 from, Vector3 to) = Sight();
            _eyes.Begin(from, to, _config.CloseUp, null, _rig.Candle, null, LightShare);
            for (int i = 0; i < PuzzleRig.Rings; i++) _gleams[i] = _model.RingAt(i) == 0 ? AtMark : 0f;
            Move(0f);
        }

        internal void Tick(float dt, MinigameInputFrame input)
        {
            _since += dt * (_step == Step.Takes || _step == Step.Pushes || _step == Step.LetsGo ? 1f + Hurries * _next.Count : 1f);
            if (_eyes.Arrived && _model.State == PuzzleState.Working) Hear(input);
            switch (_step)
            {
                case Step.Feels:
                    if (_next.Count > 0) Take();
                    break;
                case Step.Takes:
                    if (_since >= Takes) Push();
                    break;
                case Step.Pushes:
                    if (_since >= Pushes) Pushed();
                    break;
                case Step.LetsGo:
                    if (_since >= LetsGo) Go(_model.State == PuzzleState.Solved ? Step.Gleams : Step.Feels);
                    break;
                case Step.Gleams:
                    if (_since < GleamsFor) break;
                    _view.Sound(MinigameSound.BoxOpens);
                    Go(Step.Springs);
                    break;
                case Step.Springs:
                    if (_since >= SeenFor) Go(Step.Over);
                    break;
            }
            Turn(dt);
            Move(dt);
            _note.enabled = _eyes.Arrived && _model.State == PuzzleState.Working;
        }

        private void Go(Step step) => (_step, _since) = (step, 0f);

        // The mouse has the finger on the side of the box that is nearest to the hand. What is asked for while it still turns a ring comes after that.
        private void Hear(MinigameInputFrame input)
        {
            Vector2 aim = new Vector2(Mathf.Sin(_angle * Mathf.Deg2Rad), Mathf.Cos(_angle * Mathf.Deg2Rad)) * _far + input.Pointer * (_config.CloseUp.MetresPerPixel * Finer);
            float angle = Mathf.Atan2(aim.x, aim.y) * Mathf.Rad2Deg;
            if (angle < (FirstAngle + LastAngle) * 0.5f - 180f) angle += 360f;
            (_angle, _far) = (Mathf.Clamp(angle, FirstAngle, LastAngle), Mathf.Clamp(aim.magnitude, Nearest, Farthest));
            bool back = input.Shift || input.Alternate;
            int ring = input.Number >= 1 && input.Number <= _model.Count ? input.Number - 1 : input.Primary || input.Alternate ? Chosen : -1;
            if (ring < 0 || _next.Count >= Remembered) return;
            _next.Enqueue((ring, back ? -1 : 1));
            if (input.Number > 0) _far = PuzzleRig.On(ring, 0f).z;   // the hand goes there
        }

        /// <summary>How far the mouse has to go to have the finger in the middle of that ring, pixels.</summary>
        internal Vector2 WayTo(int ring)
        {
            var out_ = new Vector2(Mathf.Sin(_angle * Mathf.Deg2Rad), Mathf.Cos(_angle * Mathf.Deg2Rad));
            return out_ * ((PuzzleRig.On(ring, 0f).z - _far) / (_config.CloseUp.MetresPerPixel * Finer));
        }

        private void Take()
        {
            (_ring, _way) = _next.Dequeue();
            Go(Step.Takes);
        }

        private void Push()
        {
            int[] was = _model.Values();
            _model.Turn(_ring, _way);
            for (int i = 0; i < _goes.Length; i++) (_goes[i], _from[i]) = (_model.RingAt(i) == was[i] ? 0 : _way, _rig.Turned(i));
            _view.Sound(MinigameSound.BoxTurns);
            Go(Step.Pushes);
        }

        private void Pushed()
        {
            bool sun = false;
            for (int i = 0; i < _goes.Length; i++)
            {
                _rig.Turn(i, _model.RingAt(i) * PuzzleRig.Step);
                sun |= _goes[i] != 0 && _model.RingAt(i) == 0;
            }
            if (sun) _view.Sound(MinigameSound.BoxSun);
            Go(Step.LetsGo);
        }

        // ------------------------------------------------------------------ the rings, the lid, the hand and the eyes

        private float Pushing => Mathf.SmoothStep(0f, 1f, _since / Pushes);

        private void Turn(float dt)
        {
            for (int i = 0; i < _goes.Length; i++)
            {
                bool turns = _step == Step.Pushes && _goes[i] != 0;
                if (turns) _rig.Turn(i, _from[i] + _goes[i] * PuzzleRig.Step * Pushing);
                float level = _step == Step.Springs || _step == Step.Over ? 0f : _step == Step.Gleams ? AllThere : !turns && _model.RingAt(i) == 0 ? AtMark : 0f;
                _gleams[i] = Mathf.Lerp(level, _gleams[i], Mathf.Exp(-12f * dt));
                _rig.Gleam(i, _gleams[i]);
            }
            if (_step == Step.Springs) _rig.Open(Springing(_since));
        }

        // It flies open, goes a little too far, and comes to rest.
        private static float Springing(float t) =>
            t < SpringsFor ? Mathf.Sin(Mathf.PI * 0.5f * t / SpringsFor) : 1f + 0.05f * Mathf.Sin((t - SpringsFor) * Swings) * Mathf.Exp(-(t - SpringsFor) * SwingsDie);

        private Vector3 Hovering() => PuzzleRig.At(_angle, Mathf.Lerp(_far, PuzzleRig.On(Chosen, 0f).z, DrawnTo)) + Vector3.up * Hovers;

        // On the ring that is turned, behind one of its studs.
        private Vector3 OnStud(float pushed)
        {
            Vector3 stud = PuzzleRig.On(_ring, (_way > 0 ? From : To) + _way * PuzzleRig.Step * pushed);
            return Quaternion.AngleAxis(-_way * Behind / new Vector2(stud.x, stud.z).magnitude * Mathf.Rad2Deg, Vector3.up) * stud;
        }

        private void Move(float dt)
        {
            (Vector3 from, Vector3 to) = Sight();
            _eyes.Look(from, to);
            bool holds = _step == Step.Takes || _step == Step.Pushes;
            if (_step == Step.Pushes) _tip = OnStud(Pushing);
            else if (_step != Step.Gleams && _step != Step.Springs && _step != Step.Over)
                _tip = Vector3.Lerp(_tip, holds ? OnStud(0f) : Hovering(), dt > 0f ? 1f - Mathf.Exp(-(holds ? Firmly : Follows) * dt) : 1f);
            else
            {
                float t = (_step == Step.Gleams ? _since : GleamsFor + _since) / HandGoes;
                if (t >= 1f)
                {
                    _eyes.Drop(false);
                    return;
                }
                if (dt > 0f) _tip = Vector3.Lerp(_tip, OnStud(1f) + Gone, t * t);
            }
            Transform box = _rig.Frame;
            Vector3 at = box.TransformPoint(_tip);
            _eyes.Point(false, at, Vector3.up, box.TransformDirection(Along), box.TransformDirection(Back), Elbow, _eyes.Under(at, ArmAside));
        }

        // Where the eyes are and what they look at, in the world.
        private (Vector3 from, Vector3 to) Sight()
        {
            Vector3 with = new Vector3(_tip.x, 0f, _tip.z) * EyesGo, eyes = _config.PuzzleEyes + with, at = _config.PuzzleLookAt + with * 0.5f;
            if (_step == Step.Springs || _step == Step.Over)
            {
                float back = _step == Step.Over ? 1f : Mathf.SmoothStep(0f, 1f, _since / StandsBack);
                (eyes, at) = (Vector3.Lerp(eyes, _config.PuzzleEyes + Further, back), Vector3.Lerp(at, SeesInto, back));
            }
            return (_rig.Frame.TransformPoint(eyes), _rig.Frame.TransformPoint(at));
        }

        /// <summary>Leaves the box: open when it is solved, and otherwise with its rings as they are.</summary>
        internal void End(bool thrown)
        {
            if (_model.State == PuzzleState.Solved) _rig.Settle();
            else _rig.Rest(_model.Values());
            _eyes.End(thrown);
        }
    }
}
