using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Player;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Loot
{
    /// <summary>
    /// One go at a purse, played on the sleeper themself: it swings on its cord, and the player's right hand waits under its path with the palm up.
    /// Closed as the purse is over it, the hand has it; the left one cuts the cord with the dagger, and it is gone. Closed on nothing, it wakes them.
    /// The rules are <see cref="PickpocketGame"/>'s, the purse is a <see cref="PurseRig"/>; these are the hands on it.
    /// </summary>
    internal sealed class PurseWork
    {
        private enum Step { Comes, Waits, Catches, Cuts, Takes, Misses, Over }

        // How long each takes, seconds: to close the hand on it, to cut the cord, to take it to oneself, and what one sees of a hand that missed.
        private const float Catches = 0.17f, Cuts = 0.42f, Takes = 0.48f, Misses = 0.34f;
        // How much of a candle's light there is, and where it comes from: a thief brings none.
        private const float LightShare = 1.2f;
        private static readonly Vector3 LampAt = new Vector3(-0.3f, 0.75f, -0.42f);
        // The right hand on the bag, as it hangs: which way the fingers point and the back of the hand faces, where the palm comes from, and where the thumb lies, seen from the bag's middle.
        private static readonly Vector3 Fingers = new Vector3(-0.74f, 0.1f, 0.66f), Back = new Vector3(0.18f, -1f, 0.12f), PalmFrom = new Vector3(0.012f, -0.36f, -0.024f), ThumbLies = new Vector3(0.8f, -0.05f, -0.42f);
        private const float Gives = 0.003f;   // leather and palm give way so much, metres
        // While it waits it is so much lower and nearer, metres, its fingers bent by such a share; and the bag is drawn so far out from the body for the fingers to go behind it, degrees.
        private static readonly Vector3 Before = new Vector3(0.004f, -0.05f, -0.016f);
        private const float OpenShare = 0.22f, Drawn = 9f;
        // The dagger: where on it, from the fist, it cuts, metres; how it points and which way its edge faces while it does, and how far through the cord it goes.
        // Until then it is held upright beside the purse's path: how it points then, which way its edge faces, and where the fist is, seen from where the cord is cut.
        private const float CutsAt = 0.17f, HiltThick = 0.0125f, HiltPlay = 40f;
        private static readonly Vector3 Points = new Vector3(0.92f, 0.36f, 0.08f), Edge = new Vector3(-0.1f, 0.55f, 0.75f), GoesThrough = new Vector3(0.035f, 0.03f, 0.007f);
        private static readonly Vector3 WaitsUp = new Vector3(0.24f, 0.86f, 0.45f), WaitsEdge = new Vector3(0.93f, -0.3f, 0.1f), WaitsAt = new Vector3(-0.275f, -0.15f, -0.15f);
        private const float BladeMetal = 0.5f, BladeRough = 1.5f;   // how much of a metal and how rough it is, as shares of what its own picture says
        private static readonly int MetalShare = Shader.PropertyToID("metallicFactor"), RoughShare = Shader.PropertyToID("roughnessFactor");
        private const float Reaches = 0.55f, HasCut = 0.68f;   // when it is at the cord, and through it, as shares of that time
        // How far to the side of each hand its arm comes from, metres for each that it is long.
        private const float RightAside = 0.42f, LeftAside = -0.5f;
        // Taken, it goes to who took it, and out of the picture; a hand that misses stays under the purse, and that is knocked aside, so fast, metres a second.
        private static readonly Vector3 TakenTo = new Vector3(0.1f, -0.42f, -0.34f);
        private const float KnocksIt = 0.55f;
        // The sleeper breathes so often, seconds.
        private const float Breathes = 3.4f;
        // How large the note is, and how far above the foot of the screen, pixels: at its head there is a pale sash, and at its foot are the help line and the messages.
        private const int NoteSize = 21;
        private const float NoteUp = 110f;
        private static readonly Color NoteColor = new Color(0.85f, 0.79f, 0.63f);

        private readonly PickpocketGame _game;
        private readonly PurseRig _rig;
        private readonly LootConfig _config;
        private readonly MinigameView _view;
        private readonly CloseUp _eyes;
        private readonly Text _note;
        private readonly Transform _dagger;
        private readonly Pose _palm;   // where the wrist is on the bag, in the frame that hangs with it
        private readonly float[] _bends = new float[ArmRig.Fingers * ArmRig.FingerJoints], _fan = new float[ArmRig.Fingers], _now = new float[ArmRig.Fingers * ArmRig.FingerJoints];
        private readonly float _began;
        private Step _step = Step.Comes;
        private float _since, _caught, _marker, _way = 1f, _breath;
        private Pose _hand;

        /// <summary>It is decided, and what comes of it is still being shown.</summary>
        internal bool Lingers => _game.State != PuzzleState.Working && _step != Step.Over;
        /// <summary>The hand waits, and the purse swings as the bar goes.</summary>
        internal bool Ready => _step == Step.Waits;

        internal PurseWork(PickpocketGame game, PurseRig rig, LootContext ctx, MinigameView view)
        {
            (_game, _rig, _config, _view) = (game, rig, ctx.Config, view);
            _note = UiKit.MakeText(view.UseWorld(), "Note", NoteSize, TextAnchor.MiddleCenter, NoteColor);
            UiKit.Anchor(_note.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, NoteUp), new Vector2(1200f, 60f), new Vector2(0.5f, 0.5f));
            _note.text = PickpocketGame.Note;
            _began = _rig.Swing;
            _marker = _game.Bar.Marker;
            _breath = Breathes * 0.35f;
            _eyes = CloseUp.Of(ctx.Player);
            _eyes.Begin(_rig.Frame.TransformPoint(_config.PurseEyes), _rig.Frame.TransformPoint(_config.PurseLookAt), _config.CloseUp, null, null, null, LightShare, wide: true);
            _eyes.ShinesFrom = _rig.Frame.TransformPoint(LampAt);
            _palm = Cup(_eyes.Arm(false));
            if (_config.PurseBlade != null) _dagger = Made(_eyes.Take(_config.PurseBlade));
            Move(0f);
        }

        internal void Tick(float dt, MinigameInputFrame input)
        {
            _since += dt;
            switch (_step)
            {
                case Step.Comes:
                    if (_eyes.Arrived) Go(Step.Waits);
                    break;
                case Step.Waits:
                    Swing(dt);
                    if (input.Primary) Close();
                    break;
                case Step.Catches:
                    if (_since >= Catches) Go(Step.Cuts);
                    break;
                case Step.Cuts:
                    if (!_rig.IsCut && _since >= Cuts * HasCut) Cut();
                    if (_since >= Cuts) Go(Step.Takes);
                    break;
                case Step.Takes:
                    if (_since >= Takes) Go(Step.Over);
                    break;
                case Step.Misses:
                    if (_since >= Misses) Go(Step.Over);
                    break;
            }
            if (_step <= Step.Waits && (_breath -= dt) <= 0f)
            {
                _view.Sound(MinigameSound.SleeperBreathes);
                _breath = Breathes;
            }
            Move(dt);
        }

        private void Go(Step step) => (_step, _since) = (step, 0f);

        // The bar goes to and fro, and the purse with it: it rings softly where it turns.
        private void Swing(float dt)
        {
            _game.Bar.Tick(dt);
            float way = Mathf.Sign(_game.Bar.Marker - _marker);
            if (_game.Bar.Marker != _marker && way != _way)
            {
                _view.Sound(MinigameSound.PurseSwings);
                _way = way;
            }
            _marker = _game.Bar.Marker;
        }

        private void Close()
        {
            _caught = At(_game.Bar.Marker);
            _game.Lift();
            _note.enabled = false;
            if (_game.State == PuzzleState.Solved)
            {
                _view.Sound(MinigameSound.PurseCaught);
                Go(Step.Catches);
                return;
            }
            _view.Sound(MinigameSound.PurseMissed);
            _rig.Knock(KnocksIt * Mathf.Sign(_game.Bar.Marker - _game.Bar.WindowCentre));
            Go(Step.Misses);
        }

        private void Cut()
        {
            _rig.Cut();
            _view.Sound(MinigameSound.PurseCut);
            _view.Flash("The purse drops into your hand.", Cuts + Takes);
        }

        // ------------------------------------------------------------------ the purse and the hands

        // How far the purse has swung when the marker is there, degrees: slowest where it turns.
        private float At(float marker) => _config.PurseSwings * Mathf.Sin((marker - 0.5f) * Mathf.PI);

        private float Waits => At(_game.Bar.WindowCentre);

        private void Move(float dt)
        {
            float closed = _step == Step.Catches ? Mathf.SmoothStep(0f, 1f, _since / Catches) : _step >= Step.Cuts && _step != Step.Misses ? 1f : 0f;
            if (_step == Step.Comes) _rig.Tell(Mathf.Lerp(_began, At(_game.Bar.Marker), Mathf.SmoothStep(0f, 1f, _eyes.Near)));
            else if (_step == Step.Waits) _rig.Tell(At(_game.Bar.Marker));
            else if (!_rig.IsCut && _step != Step.Misses && _step != Step.Over) _rig.Tell(Mathf.Lerp(_caught, Waits, closed), Drawn * closed);
            Hold(closed);
            Blade();
        }

        // The right hand: it waits under the path of the purse, closes on it, and takes it away.
        private void Hold(float closed)
        {
            float shut = _step == Step.Misses || _step == Step.Over && _game.State == PuzzleState.Failed ? Mathf.SmoothStep(0f, 1f, _since / (Misses * 0.4f)) : closed;
            Quaternion hung = _rig.Hanging(Waits, Drawn);
            Transform frame = _rig.Frame;
            for (int i = 0; i < _now.Length; i++) _now[i] = _bends[i] * Mathf.Lerp(OpenShare, 1f, shut);
            if (_step != Step.Takes) _hand = new Pose(frame.TransformPoint(hung * (_palm.position + Before * (1f - closed))), frame.rotation * hung * _palm.rotation);
            Pose hand = _hand;
            if (_step >= Step.Takes && _step != Step.Misses && _game.State == PuzzleState.Solved)
            {
                float gone = Mathf.Clamp01(_since / Takes);
                hand.position += frame.TransformDirection(TakenTo) * (gone * gone);
                hand.rotation = Quaternion.Slerp(_hand.rotation, frame.rotation * _palm.rotation, Mathf.SmoothStep(0f, 1f, gone * 1.6f));   // upright again
            }
            _eyes.Lay(false, hand, _now, _fan, default, _eyes.Under(hand.position, RightAside));
            if (!_rig.IsCut) return;
            // The bag goes where the hand goes.
            Quaternion turned = hand.rotation * Quaternion.Inverse(_palm.rotation);
            _rig.Put(hand.position - turned * _palm.position, turned);
        }

        // Bright steel shows what is round it, and here that is the dark: one would see a black shape. So it is seen as a worn and duller blade.
        // And it is made with its flat to the knuckles: turned so that its edge is there.
        private static Transform Made(Transform blade)
        {
            foreach (Transform piece in blade) piece.localRotation = Quaternion.AngleAxis(90f, Vector3.up) * piece.localRotation;
            foreach (Renderer part in blade.GetComponentsInChildren<Renderer>())
            {
                var worn = new MaterialPropertyBlock();
                part.GetPropertyBlock(worn);
                worn.SetFloat(MetalShare, BladeMetal);
                worn.SetFloat(RoughShare, BladeRough);
                part.SetPropertyBlock(worn);
            }
            return blade;
        }

        // The left hand with the dagger.
        private void Blade()
        {
            if (_dagger == null) return;
            Transform frame = _rig.Frame;
            Vector3 cord = _rig.Hanging(Waits, Drawn) * (Vector3.down * PurseRig.CutAt), cuts = cord - Points.normalized * CutsAt, waits = cord + WaitsAt;
            float there = 0f;
            Vector3 further = Vector3.zero;
            if (_step == Step.Cuts)
            {
                float share = _since / Cuts;
                there = Mathf.SmoothStep(0f, 1f, share / Reaches);
                further = GoesThrough * Mathf.Lerp(-0.4f, 1f, Mathf.InverseLerp(Reaches, HasCut + 0.08f, share));
            }
            else if (_step == Step.Takes || _step == Step.Over && _game.State == PuzzleState.Solved)
            {
                there = 1f - Mathf.SmoothStep(0f, 1f, _since / Takes);
                further = GoesThrough * there;
            }
            Vector3 along = Vector3.Slerp(WaitsUp.normalized, Points.normalized, there), edge = Vector3.Slerp(WaitsEdge, Edge, there), fist = frame.TransformPoint(Vector3.Lerp(waits, cuts, there) + further);
            _eyes.Grip(true, new HandGrip { At = fist, Along = frame.TransformDirection(along), Edge = frame.TransformDirection(edge), Radius = HiltThick, Play = HiltPlay }, _dagger, default, _eyes.Under(fist, LeftAside));
        }

        // Where the right hand lies on the bag: it comes up from under it until the palm is on the leather, and the fingers close.
        private Pose Cup(ArmRig arm)
        {
            Quaternion turned = Quaternion.LookRotation(Fingers, Back);
            if (arm == null) return new Pose(PalmFrom, turned);
            const float Nearer = 0.0005f, Most = 0.2f;
            Vector3 at = PalmFrom - turned * arm.PalmAt;
            for (float gone = 0f; gone < Most && arm.Clears(place => PurseRig.Off(at + turned * place)) > -Gives; gone += Nearer) at.y += Nearer;
            Vector3 thumb = ThumbLies.normalized, lies = PurseRig.Middle;
            while (PurseRig.Off(lies) < arm.Thick[0]) lies += thumb * Nearer;
            arm.Cup(place => PurseRig.Off(at + turned * place), Quaternion.Inverse(turned) * (lies - at), _bends, _fan);
            return new Pose(at, turned);
        }

        /// <summary>It is over. Left or missed, the purse swings on by itself; cut off, it goes with whoever took it.</summary>
        internal void End(bool thrown) => _eyes.End(thrown);
    }
}
