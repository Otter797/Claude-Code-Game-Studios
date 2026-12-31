using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Player;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Loot
{
    /// <summary>
    /// One go at the cursed relic, played on the thing itself: the player sets their candle down beside it, pours holy water over it if they
    /// have any, and takes it between both hands. It bites from then on, and twists in them to one side and the other. Held upright it rises off
    /// its altar, until the curse lets go of it. The rules are <see cref="RelicGame"/>'s, the relic is a <see cref="RelicRig"/>; these are the
    /// hands on it.
    /// </summary>
    internal sealed class RelicWork
    {
        private enum Step { Comes, Pours, Grasps, Holds, Yields, Takes, Over }

        // How long each takes, seconds: the holy water, the hands to the relic, the last of the curse, and to take it to oneself.
        private const float Pours = 1.35f, Grasps = 0.46f, YieldsFor = 0.75f, Takes = 0.5f;
        // How far the light is from the relic, or it would burn the metal white; where the candle's flame is held over the altar; and how much of a candle's light it is.
        private static readonly Vector3 LampAt = new Vector3(-0.62f, 0.52f, -0.62f), CandleAt = new Vector3(-0.35f, 0.115f, -0.1f);
        private const float LightShare = 0.8f;
        // A hand on the relic: where the middle of its palm is, which way its fingers point and its back faces, and where its thumb lies, seen from the relic's middle. All for the right one; the left is its mirror.
        private static readonly Vector2 PalmAt = new Vector2(0.15f, -0.018f);
        private static readonly Vector3 Fingers = new Vector3(-0.06f, 0.78f, 0.62f), Back = new Vector3(1f, 0.05f, -0.14f), ThumbLies = new Vector3(0.086f, 0.02f, -0.022f);
        private const float Gives = 0.002f;   // the palm gives way so much, metres
        // Before it closes, a hand is so far out from there, metres, its fingers bent by such a share; and it comes in from beside the picture, over the altar.
        private static readonly Vector3 Before = new Vector3(0.085f, -0.03f, -0.035f), Aside = new Vector3(0.31f, 0.07f, -0.56f);
        private const float OpenShare = 0.35f, HasCome = 0.62f;
        // Where the shoulder is, and how far the elbow hangs from the hand, in the frame of the eyes: the arm comes in over the altar, not through it.
        private static readonly Vector3 Shoulder = new Vector3(0.36f, -0.21f, -0.09f), Elbow = new Vector3(0.2f, -0.12f, -0.2f);
        private static readonly Vector3 Left = new Vector3(-1f, 1f, 1f);   // the left side is the right one's mirror
        private const float ShoulderRises = 2f;   // for each metre that the hand is lower than on an upright relic
        // The flask: where it is held at first and where it goes when it is empty; where its lip is as it pours; and how far it is tipped, degrees.
        private static readonly Vector3 FlaskSide = new Vector3(0.2f, 0.33f, -0.12f), FlaskGoes = new Vector3(0.42f, 0.02f, -0.3f), LipAt = new Vector3(0.014f, 0.35f, -0.03f), Knuckles = new Vector3(-0.35f, 0f, 1f);
        private const float Tipped = 118f, FlaskPlay = 40f;
        private static readonly Vector3 PouringShoulder = new Vector3(0.6f, -0.28f, 0.12f), PouringElbow = new Vector3(0.2f, -0.14f, -0.08f);
        // Meanwhile the eyes stay so much farther off, and look so much higher.
        private static readonly Vector3 PoursFrom = new Vector3(0.02f, 0.06f, -0.16f), PoursTo = new Vector3(0.01f, 0.07f, 0f);
        // When what happens, as shares of that time: it is over the crown, it runs, it has run out, and it goes.
        private const float IsOver = 0.24f, RunsFrom = 0.25f, RunsTo = 0.72f, Goes = 0.78f;
        private static readonly GrainPour.Kind Drops = new GrainPour.Kind { Large = 0.0017f, Long = 4.5f, Flat = 1f, PerSecond = 520f };
        // Its steam: how often, for each second, how wide, metres, for how long, seconds, and how much it hides.
        private const float SteamPerSecond = 11f, SteamWide = 0.32f, SteamStays = 1.2f, SteamCover = 0.4f;
        private static readonly Color Steam = new Color(3.3f, 3.15f, 3.1f);   // the picture of smoke is a dark one
        // How brightly it glows: under the holy water, when it is touched, held upright, and when it is not; and how much more with each beat of its heart.
        private const float Hissing = 1.5f, Touched = 2.4f, Upright = 0.5f, Writhing = 1.7f, Pulse = 0.55f;
        // From one beat to the next, seconds, held upright and not; how soon a beat is over, for each second; and how soon it may cry out again, seconds.
        private const float Beats = 0.95f, BeatsWild = 0.5f, BeatFades = 5f, CriesAgain = 1.1f;
        // How it trembles, held upright and not: degrees and metres, and how fast. And how soon it gets from the one to the other, for each second.
        private const float Trembles = 0.35f, TremblesWild = 2.6f, Jumps = 0.0004f, JumpsWild = 0.0028f, TrembleBeat = 13f, GetsWild = 7f;
        // About how long it takes to follow the curse and the hands, seconds: it is heavy. And how soon it rises after them.
        private const float Heavy = 0.045f, RisesAfter = 0.16f;
        // The view shakes when it is touched, and while it writhes, by a share of how it does for someone who is thrown back.
        private const float ShakesTouched = 0.4f, ShakesWild = 0.3f;
        // The eyes follow it up by such a share, and what they look at by such.
        private const float EyesRise = 0.25f, LookRises = 0.5f;
        // Taken to oneself it leaves the picture at its lower edge.
        private static readonly Vector3 TakenTo = new Vector3(0f, -0.14f, -0.46f);
        // How large and how far under the top of the screen the note is, pixels.
        private const int NoteSize = 21;
        private const float NoteDown = 118f;
        private static readonly Color NoteColor = new Color(0.85f, 0.79f, 0.63f);

        private sealed class Palm
        {
            internal float Side;
            internal Pose Wrist;   // on the relic, in its own frame
            internal readonly float[] Bends = new float[ArmRig.Fingers * ArmRig.FingerJoints], Fan = new float[ArmRig.Fingers], Now = new float[ArmRig.Fingers * ArmRig.FingerJoints];
        }

        private readonly RelicGame _game;
        private readonly RelicRig _rig;
        private readonly LootContext _ctx;
        private readonly LootConfig _config;
        private readonly MinigameView _view;
        private readonly CloseUp _eyes;
        private readonly Palm _left, _right;
        private readonly Text _note;
        private readonly Transform _flask;
        private readonly GrainPour _water;
        private Step _step = Step.Comes;
        private Pose _taken;
        private float _since, _lean, _leans, _lifted, _lifts, _wild, _beat, _pulse, _cries, _steams;
        private bool _hisses;
        private readonly bool _pours;

        /// <summary>It is decided, and what comes of it is still being shown.</summary>
        internal bool Lingers => _game.State == PuzzleState.Solved && _step != Step.Over;
        /// <summary>The hands have it, and the curse is at work.</summary>
        internal bool Ready => _step == Step.Holds;
        /// <summary>How many drops of holy water are falling now.</summary>
        internal int Falling => _water != null ? _water.Falling : 0;

        internal RelicWork(RelicGame game, RelicRig rig, LootContext ctx, MinigameView view)
        {
            (_game, _rig, _ctx, _config, _view) = (game, rig, ctx, ctx.Config, view);
            _note = UiKit.MakeText(view.UseWorld(), "Note", NoteSize, TextAnchor.MiddleCenter, NoteColor);
            UiKit.Anchor(_note.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -NoteDown), new Vector2(1200f, 60f), new Vector2(0.5f, 0.5f));
            _note.text = game.Note;
            _rig.Worked = true;
            _rig.Glow(Upright);
            _eyes = CloseUp.Of(ctx.Player);
            _pours = game.HolyWater && _config.HolyWaterModel != null;
            (Vector3 from, Vector3 to) = Sight();
            _eyes.Begin(from, to, _config.CloseUp, null, _rig.Candle, null, LightShare, wide: true);
            _eyes.CandleStays = _rig.Frame.TransformPoint(CandleAt);
            _eyes.CandleArm = (Vector3.Scale(Shoulder, Left), Vector3.Scale(Elbow, Left));   // over the altar too
            _eyes.ShinesFrom = _rig.Frame.TransformPoint(LampAt);
            (_left, _right) = (Cup(true), Cup(false));
            if (!_pours) return;
            _flask = _eyes.Take(_config.HolyWaterModel);
            _water = GrainPour.Under(_rig.Frame, _rig.GetComponentInChildren<Renderer>().renderingLayerMask);
            _water.Begin(_config.HolyWaterDrops, Drops);
            Pour(0f, 0f);
        }

        internal void Tick(float dt, MinigameInputFrame input)
        {
            _since += dt;
            switch (_step)
            {
                case Step.Comes:
                    if (_eyes.Arrived) Go(_pours ? Step.Pours : Step.Grasps);
                    break;
                case Step.Pours:
                    if (_since >= Pours) Go(Step.Grasps);
                    break;
                case Step.Grasps:
                    if (_since >= Grasps) Touch();
                    break;
                case Step.Holds:
                    Hold(dt, input);
                    break;
                case Step.Yields:
                    if (_since < YieldsFor) break;
                    _taken = new Pose(_rig.Held.localPosition, _rig.Held.localRotation);
                    Go(Step.Takes);
                    break;
                case Step.Takes:
                    if (_since >= Takes) Go(Step.Over);
                    break;
            }
            Move(dt);
            (Vector3 from, Vector3 to) = Sight();
            _eyes.Look(from, to);
        }

        private void Go(Step step)
        {
            (_step, _since) = (step, 0f);
            _eyes.CandleStands = step >= Step.Grasps;
            if (step != Step.Grasps || !_pours) return;
            _eyes.Drop(false);
            _flask.gameObject.SetActive(false);
        }

        // The hands close on it, and it wakes.
        private void Touch()
        {
            _rig.Flare(Touched);
            _eyes.Shake(ShakesTouched);
            _view.Sound(MinigameSound.RelicWakes);
            _beat = Beats;
            Go(Step.Holds);
        }

        private void Hold(float dt, MinigameInputFrame input)
        {
            bool was = _game.Model.Inside;
            _ctx.Hurt(_game.Model.Tick(dt, input.Pointer.x * _game.PerPixel));
            bool upright = _game.Model.Inside;
            _cries -= dt;
            if (was && !upright && _cries <= 0f)
            {
                _view.Sound(MinigameSound.RelicWrithes);
                _cries = CriesAgain;
            }
            _wild = Mathf.MoveTowards(_wild, upright ? 0f : 1f, dt * GetsWild);
            _beat = Mathf.Min(_beat, upright ? Beats : BeatsWild) - dt;
            _pulse = Mathf.MoveTowards(_pulse, 0f, dt * BeatFades);
            if (_beat <= 0f)
            {
                _view.Sound(MinigameSound.RelicBeats);
                (_beat, _pulse) = (upright ? Beats : BeatsWild, 1f);
            }
            _rig.Glow(Mathf.Lerp(Upright, Writhing, _wild) + Pulse * _pulse);
            _rig.Smoke(dt, _wild);
            if (!upright) _eyes.Shake(ShakesWild);
            if (_game.State != PuzzleState.Solved) return;
            _rig.Yield();
            _view.Sound(MinigameSound.RelicYields);
            _view.Flash("The curse lets go of it.", YieldsFor + Takes);
            Go(Step.Yields);
        }

        // ------------------------------------------------------------------ the relic, the hands and the eyes

        private (Vector3 from, Vector3 to) Sight()
        {
            float back = !_pours ? 0f : _step < Step.Grasps ? 1f : _step == Step.Grasps ? 1f - Mathf.SmoothStep(0f, 1f, _since / Grasps) : 0f;
            return (_rig.Frame.TransformPoint(_config.RelicEyes + Vector3.up * (_lifted * EyesRise) + PoursFrom * back), _rig.Frame.TransformPoint(_config.RelicLookAt + Vector3.up * (_lifted * LookRises) + PoursTo * back));
        }

        private void Move(float dt)
        {
            if (_step == Step.Pours || _step == Step.Comes && _pours) Pour(_step == Step.Pours ? _since / Pours : 0f, dt);
            if (_step < Step.Grasps) return;
            float share = _step == Step.Grasps ? _since / Grasps : 1f;
            if (_step >= Step.Holds) Writhe(dt);
            Lay(_left, share);
            Lay(_right, share);
        }

        // It leans as the curse and the hands have it, trembles, and rises.
        private void Writhe(float dt)
        {
            if (_step == Step.Over) return;
            if (_step == Step.Takes)
            {
                float share = Mathf.Clamp01(_since / Takes), nearer = Mathf.SmoothStep(0f, 1f, share), lower = share * share;
                _rig.Put(new Pose(new Vector3(0f, Mathf.Lerp(_taken.position.y, TakenTo.y, lower), Mathf.Lerp(_taken.position.z, TakenTo.z, nearer)), Quaternion.Slerp(_taken.rotation, Quaternion.identity, nearer)));
                return;
            }
            if (_step == Step.Yields) _wild = Mathf.MoveTowards(_wild, 0f, dt * GetsWild);
            if (dt > 0f)
            {
                _lean = Mathf.SmoothDamp(_lean, _step == Step.Yields ? 0f : _game.Model.Mark, ref _leans, _step == Step.Yields ? RisesAfter : Heavy, float.PositiveInfinity, dt);
                _lifted = Mathf.SmoothDamp(_lifted, RelicRig.Rises * Mathf.SmoothStep(0f, 1f, _game.Model.Progress), ref _lifts, RisesAfter, float.PositiveInfinity, dt);
            }
            float still = _step == Step.Yields ? 0f : 1f, turns = Mathf.Lerp(Trembles, TremblesWild, _wild) * still, jumps = Mathf.Lerp(Jumps, JumpsWild, _wild) * still, beat = Time.time * TrembleBeat;
            float Shiver(float row) => Mathf.PerlinNoise(beat, row) * 2f - 1f;
            Pose place = _rig.Leaned(_lean, _lifted);
            place.position += new Vector3(Shiver(0.3f), Mathf.Abs(Shiver(3.7f)), Shiver(7.1f)) * jumps;
            place.rotation = Quaternion.Euler(Shiver(11.3f) * turns, Shiver(15.9f) * turns, Shiver(19.1f) * turns * 0.5f) * place.rotation;
            _rig.Put(place);
        }

        // Where a hand lies on it: its palm goes in from the side until it is on the metal, and the fingers close.
        private Palm Cup(bool left)
        {
            ArmRig arm = _eyes.Arm(left);
            if (arm == null) return null;
            var palm = new Palm { Side = left ? -1f : 1f };
            Vector3 Mirrored(Vector3 of) => new Vector3(of.x * palm.Side, of.y, of.z);
            Quaternion turned = Quaternion.LookRotation(Mirrored(Fingers), Mirrored(Back));
            const float Outside = 0.16f, Nearer = 0.0005f;
            Vector3 at = new Vector3(Outside * palm.Side, PalmAt.x, PalmAt.y) - turned * arm.PalmAt;
            for (float gone = 0f; gone < Outside && arm.Clears(place => _rig.Off(at + turned * place)) > -Gives; gone += Nearer) at.x -= Nearer * palm.Side;
            palm.Wrist = new Pose(at, turned);
            Vector3 thumb = Mirrored(ThumbLies).normalized;
            Vector3 lies = RelicRig.Middle + thumb * (_rig.Skin(thumb) + arm.Thick[0]);
            arm.Cup(place => _rig.Off(at + turned * place), Quaternion.Inverse(turned) * (lies - at), palm.Bends, palm.Fan);
            return palm;
        }

        // On its way to the relic, or on it.
        private void Lay(Palm palm, float share)
        {
            if (palm == null) return;
            Vector3 Mirrored(Vector3 of) => new Vector3(of.x * palm.Side, of.y, of.z);
            float comes = Mathf.SmoothStep(0f, 1f, share / HasCome), closes = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(HasCome * 0.7f, 1f, share));
            Vector3 at = palm.Wrist.position + Mirrored(Before) * (1f - closes);
            if (palm.Side > 0f || _rig.Candle == null) at = Vector3.Lerp(Mirrored(Aside), at, comes);   // the left one comes from the candle
            for (int i = 0; i < palm.Now.Length; i++) palm.Now[i] = palm.Bends[i] * Mathf.Lerp(OpenShare, 1f, closes);
            Vector3 there = _rig.Held.TransformPoint(at);
            float lower = Mathf.Max(0f, at.y - _rig.Frame.InverseTransformPoint(there).y);
            _eyes.Lay(palm.Side < 0f, new Pose(there, _rig.Held.rotation * palm.Wrist.rotation), palm.Now, palm.Fan, Mirrored(Elbow), Mirrored(Shoulder) + Vector3.up * (lower * ShoulderRises));
        }

        private void Pour(float share, float dt)
        {
            float over = Mathf.SmoothStep(0f, 1f, share / IsOver), gone = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Goes, 1f, share));
            float tips = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(IsOver * 0.4f, IsOver * 1.15f, share)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RunsTo, Goes + 0.08f, share)));
            Quaternion tipped = Quaternion.AngleAxis(Tipped * tips, Vector3.forward);
            Vector3 along = tipped * Vector3.up, fist = Vector3.Lerp(Vector3.Lerp(FlaskSide, LipAt - along * RelicRig.FlaskLong, over), FlaskGoes, gone);
            Transform frame = _rig.Frame;
            Vector3 at = frame.TransformPoint(fist);
            _eyes.Grip(false, new HandGrip { At = at, Along = frame.TransformDirection(along), Edge = frame.TransformDirection(tipped * Knuckles), Radius = RelicRig.FlaskThick, Play = FlaskPlay }, _flask, PouringElbow, PouringShoulder);
            if (share < RunsFrom || share > Goes) return;
            if (share < RunsTo) _water.Leave(frame.TransformPoint(fist + along * RelicRig.FlaskLong), frame.TransformDirection(Vector3.forward) * 0.004f, frame.TransformDirection(along) * 0.16f, frame.TransformPoint(RelicRig.Crown).y);
            _rig.Flare(Hissing);
            if (!_hisses) _view.Sound(MinigameSound.RelicHisses);
            _hisses = true;
            for (_steams += dt * SteamPerSecond; _steams >= 1f; _steams -= 1f)
            {
                Vector2 beside = Random.insideUnitCircle * 0.05f;
                SmokePuff.Blow(frame.TransformPoint(RelicRig.Crown + new Vector3(beside.x, -0.02f, beside.y)), Vector3.up * Random.Range(0.18f, 0.34f), SteamWide, SteamStays, SteamCover, Steam);
            }
        }

        /// <summary>It is over. Let go before the curse did, it falls back to where it was.</summary>
        internal void End(bool thrown)
        {
            if (_water != null) Object.Destroy(_water.gameObject);
            bool held = _step >= Step.Holds;
            if (_game.State == PuzzleState.Solved) _rig.Worked = false;   // it is taken away in this same frame
            else
            {
                _rig.Rest();
                if (held) _view.Sound(MinigameSound.RelicFalls);
            }
            _eyes.End(thrown);
        }
    }
}
