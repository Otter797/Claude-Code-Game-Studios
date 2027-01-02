using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Player;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Loot
{
    /// <summary>
    /// One go at the alchemist's seal, played on its table: the player leans over it with a candle, takes one jar after another and pours a little
    /// out of each into the dish in the middle. The seal shows what it has taken in. After the third the mixture catches fire and breaks it, or
    /// boils over in a poisonous fume. The rules are <see cref="SequenceGame"/>'s, the table is a <see cref="SealRig"/>; this is the hand between them.
    /// </summary>
    internal sealed class SealWork
    {
        private enum Step { Chooses, Takes, Carries, Pours, Returns, LetsGo, Waits, Breaks, Spoils, Empty, Over }

        // How long the hand takes to close round a jar, to bring it over the dish, to pour, to take it back and to let go of it, seconds; and how much faster it is for each jar that is still asked for.
        private const float Takes = 0.24f, Carries = 0.34f, Pours = 0.56f, Returns = 0.34f, LetsGo = 0.1f, Hurries = 0.5f;
        // While it pours: from when to when it runs, and by when the jar is tipped and is up again, as shares of that; how far it is tipped on the way there and when it runs, degrees; and how it is shaken.
        private const float RunsFrom = 0.17f, RunsTo = 0.8f, IsTipped = 0.2f, IsUp = 0.84f, OnTheWay = 34f, Tipped = 113f, Shaken = 3.5f, ShakeBeat = 46f;
        // How long the mixture stands before it shows what it is; how long one sees the seal break and the gold, how long the fume, and that there is nothing left to try with, seconds.
        private const float Waits = 0.6f, BreaksFor = 2.5f, SpoilsFor = 1.35f, EmptySeen = 1.7f;
        // The hand waits over a jar and a little beside it, clear of the jars next to that, and takes it from there when it is as near to that place as this, metres.
        private static readonly Vector3 Beside = new Vector3(0.045f, 0.118f, -0.01f);
        private const float Near = 0.03f;
        // With a jar it goes up first and then across: by so much, metres, until this share of the way, across from that share on, and down from the last one on. Taking one, it waits for its arm for so long, as a share of that.
        private const float Rises = 0.115f, IsHigh = 0.42f, GoesAcross = 0.2f, GoesDown = 0.55f, ArmFirst = 0.3f;
        // How much faster than elsewhere the hand goes with the mouse; how far beyond the last jar it can go, and how far up and down, metres; and how far it is drawn to the jar that is meant.
        private const float Faster = 1.35f, Beyond = 0.05f, UpAndDown = 0.03f, DrawnTo = 0.78f;
        // About how long the hand takes after the mouse, and away from the table, seconds. Where it goes then: over the table's edge, which is there, and out of sight: in the frame of the eyes, metres.
        private const float Follows = 0.075f, Withdraws = 0.16f, Edge = -0.44f;
        private static readonly Vector3 OverEdge = new Vector3(0.3f, 0.2f, -0.58f), OutOfSight = new Vector3(0.36f, -0.62f, 0.5f);
        // The hand on a jar: which way its knuckles face, in the frame of the table; and how far it may turn round it, degrees.
        private static readonly Vector3 Knuckles = new Vector3(-0.35f, 0f, 1f);
        private const float Play = 40f;
        // The hand and the arm must not go through a jar. Over the jars, which it is from this height on (it goes up as if to a place that is somewhat higher), and over the dish the arm comes from the right: from that shoulder when the hand is at the row of jars, and from the other one when it is at the dish, in the frame of the table.
        private static readonly Vector3 ShoulderAtJars = new Vector3(0.2f, 0.32f, -0.62f), ShoulderAtDish = new Vector3(0.42f, 0.345f, -0.62f);
        private const float ClearFrom = 0.156f, Clear = 0.168f, Higher = 0.03f, AtJars = -0.16f, AsideLeast = 0.06f, BehindLeast = 0.35f;
        // Among them it comes from the front: at the first jar a little from the left, at the second straight from there, for the next jar stands nearer to who pours; at the others from the right, where none does. How long it takes to swing from the one to the other, seconds; how far off the shoulder is, metres (farther than the arm is long: so it is stretched out), and the elbow as a share of the way.
        private const float FromLeft = -0.2f, FromRight = 0.36f, FromAbove = 0.24f, FromBehind = -0.6f, SwingsFor = 0.12f, ArmLong = 0.7f, ElbowAt = 0.5f;
        // How far the eyes go and turn after the hand, as shares of its way across, and how fast, for each second; and how they lean over the dish when there is gold in it, metres, and how long that takes, seconds.
        private const float EyesGo = 0.12f, EyesTurn = 0.08f, EyesFollow = 4f, LeansFor = 0.9f;
        private static readonly Vector3 Closer = new Vector3(0f, -0.21f, 0.27f), SeesDish = new Vector3(0f, 0.02f, 0f);
        // The candle's light: how much of it, and where it comes from, in the frame of the table: from behind the candle, so that it falls on the painted side of the jars.
        private const float LightShare = 0.6f;
        private static readonly Vector3 LampAt = new Vector3(-0.34f, 0.42f, -0.68f);
        // The candle itself is held there, in the frame of the table, metres: before its edge, so that the hand does not lie in the wood.
        private static readonly Vector3 CandleAt = new Vector3(-0.245f, 0.053f, -0.39f);
        // How brightly the sign on a jar gleams that is meant, that is in the hand, and that is neither; and how fast that changes, for each second.
        private const float Meant = 1f, InHand = 0.4f, NotMeant = 0.3f, GleamFollows = 12f;
        // How large the names and the note are, pixels; where the name of a jar is, before its foot, metres; and how far under the top of the screen the note is, pixels.
        private const int NameSize = 25, NoteSize = 21;
        private const float NameBefore = 0.043f, NoteDown = 122f;
        private static readonly Color NoteColor = new Color(0.85f, 0.79f, 0.63f), NameMeant = new Color(1f, 0.86f, 0.5f);

        private readonly SequenceGame _game;
        private readonly SealRig _rig;
        private readonly LootContext _ctx;
        private readonly LootConfig _config;
        private readonly MinigameView _view;
        private readonly CloseUp _eyes;
        private readonly Text[] _names = new Text[SealRig.Jars];
        private readonly float[] _gleams = new float[SealRig.Jars];
        private readonly Text _note;
        private readonly Queue<int> _next = new Queue<int>();
        private Step _step = Step.Chooses;
        private Vector3 _hand, _goes, _from;   // where the fist is, in the frame of the table
        private Vector2 _aim;
        private Vector3 _eye;
        private float _since, _seen, _open = 1f, _tipped, _among;
        private int _jar = -1, _poured;
        private bool _handThere, _bites, _heard;

        /// <summary>It is decided, and what comes of it is still being shown.</summary>
        internal bool Lingers => _game.State == PuzzleState.Solved && _step != Step.Over || _step == Step.Empty && _since < EmptySeen;
        /// <summary>The jar that a click would take now.</summary>
        internal int Chosen { get; private set; } = SealRig.Jars / 2;
        /// <summary>The hand is free, and nothing is still to be poured.</summary>
        internal bool Ready => _step == Step.Chooses && _next.Count == 0 && _eyes.Arrived;
        /// <summary>The jar in the hand, or -1.</summary>
        internal int Held => _step >= Step.Carries && _step <= Step.Returns ? _jar : -1;

        internal SealWork(SequenceGame game, SealRig rig, LootContext ctx, MinigameView view)
        {
            (_game, _rig, _ctx, _config, _view) = (game, rig, ctx, ctx.Config, view);
            RectTransform screen = view.UseWorld();
            for (int i = 0; i < _names.Length; i++)
            {
                _names[i] = UiKit.MakeText(screen, "Jar" + (i + 1), NameSize, TextAnchor.UpperCenter, Color.clear);
                _names[i].text = game.NameOf(i);
            }
            _note = UiKit.MakeText(screen, "Note", NoteSize, TextAnchor.MiddleCenter, NoteColor);
            UiKit.Anchor(_note.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -NoteDown), new Vector2(1200f, 60f), new Vector2(0.5f, 0.5f));
            _rig.Worked = true;
            _aim = new Vector2(_rig.HomeOf(Chosen).x, 0f);
            _eyes = CloseUp.Of(ctx.Player);
            (Vector3 from, Vector3 to) = Sight();
            _eyes.Begin(from, to, _config.CloseUp, null, _rig.Candle, null, LightShare, wide: true);
            _eyes.CandleStays = _rig.Frame.TransformPoint(CandleAt);
            (_hand, _handThere) = (Hovering(), true);
            Move(0f);
            Write(0f);
        }

        internal void Tick(float dt, MinigameInputFrame input)
        {
            _since += dt * (_step >= Step.Takes && _step <= Step.LetsGo ? 1f + Hurries * _next.Count : 1f);
            if (_eyes.Arrived && _step <= Step.LetsGo) Hear(input);
            switch (_step)
            {
                case Step.Chooses:
                    if (_next.Count > 0 && (_hand - OverJar(_next.Peek())).magnitude < Near) Take();
                    break;
                case Step.Takes:
                    if (_since < Takes) break;
                    _view.Sound(MinigameSound.JarTaken);
                    Go(Step.Carries);
                    break;
                case Step.Carries:
                    if (_since < Carries) break;
                    if (_game.Pay(_ctx, _view)) Go(Step.Pours);
                    else
                    {
                        _rig.Stand(_jar);
                        Go(Step.Empty);
                    }
                    _heard = false;
                    break;
                case Step.Pours:
                    Pour();
                    break;
                case Step.Returns:
                    if (_since < Returns) break;
                    _view.Sound(MinigameSound.JarTaken);
                    _rig.Stand(_jar);
                    Go(Step.LetsGo);
                    break;
                case Step.LetsGo:
                    if (_since < LetsGo) break;
                    _jar = -1;
                    Go(_poured == SealRig.Places ? Step.Waits : Step.Chooses);
                    break;
                case Step.Waits:
                    if (_since >= Waits) Show();
                    break;
                case Step.Breaks:
                    if (_since >= BreaksFor) Go(Step.Over);
                    break;
                case Step.Spoils:
                    if (_since >= SpoilsFor) Anew();
                    break;
            }
            (Vector3 from, Vector3 to) = Sight(dt);
            if (dt > 0f) _eyes.Look(from, to);
            _eyes.ShinesFrom = _rig.Frame.TransformPoint(LampAt);
            Move(dt);
            Write(dt);
        }

        private void Go(Step step) => (_step, _since) = (step, 0f);

        // The mouse goes along the row of jars; a number goes straight to one. What is asked for while the hand is busy comes after that, but a second click on the jar that it holds is only a click too many.
        private void Hear(MinigameInputFrame input)
        {
            float most = _rig.HomeOf(SealRig.Jars - 1).x + Beyond;
            _aim += input.Pointer * (_config.CloseUp.MetresPerPixel * Faster);
            bool numbered = input.Number >= 1 && input.Number <= SealRig.Jars;
            if (numbered) _aim = new Vector2(_rig.HomeOf(input.Number - 1).x, 0f);
            _aim = new Vector2(Mathf.Clamp(_aim.x, -most, most), Mathf.Clamp(_aim.y, -UpAndDown, UpAndDown));
            for (int i = 0; i < SealRig.Jars; i++)
                if (Mathf.Abs(_aim.x - _rig.HomeOf(i).x) < Mathf.Abs(_aim.x - _rig.HomeOf(Chosen).x)) Chosen = i;
            if (!numbered && !input.Primary) return;
            int asked = _poured + _next.Count + (_step != Step.Chooses && _step < Step.Returns ? 1 : 0);
            if (asked < SealRig.Places && Chosen != _jar && !_next.Contains(Chosen)) _next.Enqueue(Chosen);
        }

        /// <summary>How far the mouse has to go to mean that jar, pixels.</summary>
        internal Vector2 WayTo(int jar) => new Vector2(_rig.HomeOf(jar).x - _aim.x, -_aim.y) / (_config.CloseUp.MetresPerPixel * Faster);

        private void Take()
        {
            (_jar, _from) = (_next.Dequeue(), _hand);
            Go(Step.Takes);
        }

        private void Pour()
        {
            float share = _since / Pours, ran = Mathf.InverseLerp(RunsFrom, RunsTo, share);
            if (ran > 0f)
            {
                if (!_heard) _view.Sound(MinigameSound.JarPours);
                _heard = true;
                _rig.Heap(_jar, _poured, Mathf.Clamp01(ran * 1.15f - 0.15f));
            }
            if (share < 1f) return;
            _rig.Heap(_jar, _poured, 1f);
            _bites = _game.Add(_jar) == PuzzleState.Failed;
            _rig.Take(_jar, _poured++);
            _view.Sound(MinigameSound.SealDrinks);
            Go(Step.Returns);
        }

        // The mixture has stood for a moment: now it shows what it is.
        private void Show()
        {
            if (!_bites)
            {
                _rig.Break();
                _eyes.Shake(0.3f);
                _view.Sound(MinigameSound.SealBreaks);
                _view.Flash("The mixture turns to gold, and the seal burns out.", BreaksFor);
                Go(Step.Breaks);
                return;
            }
            Bite();
            _rig.Spoil();
            _eyes.Shake(0.55f);
            _view.Sound(MinigameSound.SealFumes);
            Go(Step.Spoils);
        }

        private void Bite()
        {
            if (!_bites) return;
            _bites = false;
            _game.Poison(_ctx, _view);
        }

        private void Anew()
        {
            _poured = 0;
            if (_game.HasStuff(_ctx))
            {
                (_handThere, _hand, _goes, _open) = (true, Below(), Vector3.zero, 1f);
                Go(Step.Chooses);
                return;
            }
            _game.GiveUp(_view);
            Go(Step.Empty);
        }

        // ------------------------------------------------------------------ the hand, the eyes and the names

        private Vector3 OverJar(int jar) => _rig.HomeOf(jar) + Vector3.up * SealRig.Waist + Beside;

        // Over the jar that is taken next, or else over the one that is meant and a little on the way to where the mouse is.
        private Vector3 Hovering()
        {
            if (_next.Count > 0) return OverJar(_next.Peek());
            return OverJar(Chosen) + new Vector3(_aim.x - _rig.HomeOf(Chosen).x, _aim.y, 0f) * (1f - DrawnTo) + Vector3.up * (0.002f * Mathf.Sin(Time.time * 1.7f));
        }

        // Up from among the jars first, and only then along.
        private Vector3 ByAir(Vector3 goal) => Vector3.Lerp(new Vector3(_hand.x, goal.y + Higher, _hand.z), goal, Mathf.InverseLerp(ClearFrom, Clear, _hand.y));

        // With a jar between its place and where it is poured.
        private Vector3 Between(Vector3 stands, Vector3 pours, float share)
        {
            float high = Mathf.SmoothStep(0f, 1f, share / IsHigh) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(GoesDown, 1f, share)));
            return Vector3.Lerp(stands, pours, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(GoesAcross, 1f, share))) + Vector3.up * (Rises * high);
        }

        private Vector3 Below() => _rig.Frame.InverseTransformPoint(_eyes.Eye.transform.position + _eyes.Sight * OutOfSight);

        private void Move(float dt)
        {
            if (!_handThere) return;
            bool among = _hand.y < ClearFrom;   // the arm comes from the front
            float share = _since / (_step == Step.Takes ? Takes : _step == Step.Carries ? Carries : _step == Step.Pours ? Pours : _step == Step.Returns ? Returns : LetsGo), smooth = Mathf.SmoothStep(0f, 1f, share);
            float follows = Follows;
            Vector3? goal = null;   // where it goes by itself
            if (_step >= Step.Takes && _step <= Step.LetsGo)
            {
                Vector3 waist = _rig.HomeOf(_jar) + Vector3.up * SealRig.Waist, pours = _rig.Pouring(_step == Step.Returns ? _poured - 1 : _poured, Tipped);
                switch (_step)
                {
                    case Step.Takes:
                        _hand = Vector3.Lerp(_from, waist, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ArmFirst, 1f, share)));
                        (_open, among) = (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 1f, share)), true);
                        break;
                    case Step.Carries:
                        (_tipped, _hand, among) = (OnTheWay * share * share, Between(waist, pours, share), share < IsHigh);
                        break;
                    case Step.Pours:
                        float tips = Mathf.SmoothStep(0f, 1f, share / IsTipped) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(IsUp, 1f, share)));
                        bool runs = share > RunsFrom && share < RunsTo;
                        _tipped = Mathf.Lerp(OnTheWay, Tipped, tips) + (runs ? Shaken * Mathf.Sin(_since * ShakeBeat) : 0f);
                        (_hand, among) = (pours, false);
                        if (runs) _rig.Run(_jar, _poured, _hand, _tipped);
                        break;
                    case Step.Returns:
                        (_tipped, _hand, among) = (OnTheWay * (1f - smooth), Between(waist, pours, 1f - share), share > IsHigh);
                        break;
                    default:
                        (_tipped, _open, _hand, among) = (0f, share, waist, true);
                        break;
                }
                if (Held >= 0) _rig.Hold(_jar, _hand, _tipped);
                _goes = Vector3.zero;
            }
            else if (_step == Step.Chooses) goal = ByAir(Hovering());
            else (goal, follows) = (_hand.z > Edge ? ByAir(OverEdge) : Below(), Withdraws);
            _among = dt > 0f ? Mathf.MoveTowards(_among, among ? 1f : 0f, dt / SwingsFor) : among ? 1f : 0f;
            if (goal != null)
            {
                (_open, _tipped) = (1f, 0f);
                if (dt > 0f) _hand = Vector3.SmoothDamp(_hand, goal.Value, ref _goes, follows, float.PositiveInfinity, dt);
                if (_step != Step.Chooses && _hand.z <= Edge && (_hand - goal.Value).magnitude < 0.08f)
                {
                    _handThere = false;
                    _eyes.Drop(false);
                    return;
                }
            }
            Transform table = _rig.Frame;
            Quaternion turned = SealRig.Tipped(_tipped);
            Vector3 at = table.TransformPoint(_hand), arm = table.TransformVector(Arm());
            Quaternion toEyes = Quaternion.Inverse(_eyes.Sight);
            _eyes.Grip(false, new HandGrip
            {
                At = at, Along = table.TransformDirection(turned * Vector3.up), Edge = table.TransformDirection(turned * Knuckles), Radius = SealRig.Thick, Play = Play, Open = _open,
            }, null, toEyes * (arm * ElbowAt), toEyes * (at + arm - _eye));
        }

        // From the hand to its shoulder, in the frame of the table.
        private Vector3 Arm()
        {
            Vector3 shoulder = Vector3.Lerp(ShoulderAtJars, ShoulderAtDish, Mathf.InverseLerp(AtJars, 0f, _hand.z));
            (shoulder.x, shoulder.z) = (Mathf.Max(shoulder.x, _hand.x + AsideLeast), Mathf.Min(shoulder.z, _hand.z - BehindLeast));
            float first = _rig.HomeOf(0).x, second = _rig.HomeOf(1).x, third = _rig.HomeOf(2).x;
            float aside = _hand.x < second ? Mathf.Lerp(FromLeft, 0f, Mathf.InverseLerp(first, second, _hand.x)) : Mathf.Lerp(0f, FromRight, Mathf.InverseLerp(second, third, _hand.x));
            return Vector3.Slerp((shoulder - _hand).normalized, new Vector3(aside, FromAbove, FromBehind).normalized, Mathf.SmoothStep(0f, 1f, _among)) * ArmLong;
        }

        // Where the eyes are and what they look at, in the world.
        private (Vector3 from, Vector3 to) Sight(float dt = 0f)
        {
            _seen = Mathf.Lerp(_seen, _step == Step.Chooses ? _aim.x : _jar >= 0 ? _hand.x : 0f, 1f - Mathf.Exp(-EyesFollow * dt));
            Vector3 eyes = _config.SealEyes + Vector3.right * (_seen * EyesGo), at = _config.SealLookAt + Vector3.right * (_seen * EyesTurn);
            if (_step == Step.Breaks || _step == Step.Over)
            {
                float leans = _step == Step.Over ? 1f : Mathf.SmoothStep(0f, 1f, (_since - 0.35f) / LeansFor);
                (eyes, at) = (Vector3.Lerp(eyes, _config.SealEyes + Closer, leans), Vector3.Lerp(at, SeesDish, leans));
            }
            _eye = _rig.Frame.TransformPoint(eyes);
            return (_eye, _rig.Frame.TransformPoint(at));
        }

        private void Write(float dt)
        {
            bool chooses = _step <= Step.LetsGo;
            float seen = _eyes.Arrived ? 1f : 0f;
            for (int i = 0; i < _names.Length; i++)
            {
                bool meant = chooses && (i == Chosen || i == _jar), waits = _next.Contains(i);
                _gleams[i] = Mathf.Lerp(chooses && i == Chosen || waits ? Meant : i == _jar ? InHand : chooses ? NotMeant : 0f, _gleams[i], Mathf.Exp(-GleamFollows * dt));
                _rig.Mean(i, _gleams[i]);
                Color name = meant || waits ? NameMeant : UiSkin.Ivory;
                name.a = seen * (meant || waits ? 1f : chooses ? 0.8f : 0.35f);
                _names[i].color = name;
                if (_eyes.Eye == null) continue;
                // The name is before its jar; that of the one in the middle is beside it, for before that are the help line and the messages.
                bool beside = i == SealRig.Jars / 2;
                MinigameView.WriteAt(_names[i], _eyes.Eye, _rig.Frame.TransformPoint(_rig.HomeOf(i) + (beside ? Vector3.right : Vector3.back) * NameBefore), beside ? new Vector2(0f, 0.5f) : new Vector2(0.5f, 1f));
            }
            _note.text = _game.Note + "\n<color=#CFC6A6>" + (_poured > 0 ? InDish() : _game.StuffLeft(_ctx)) + "</color>";
            _note.enabled = _eyes.Arrived && _step < Step.Breaks;
        }

        private string InDish()
        {
            string all = "In the dish: ";
            for (int k = 0; k < _poured && _rig.SignIn(k) >= 0; k++) all += (k > 0 ? ", " : "") + _game.NameOf(_rig.SignIn(k));
            return all;
        }

        /// <summary>Leaves the table. What was decided and not shown yet is so all the same.</summary>
        internal void End(bool thrown)
        {
            Bite();
            if (_game.State == PuzzleState.Solved) _rig.Settle();
            else _rig.Rest();
            _eyes.End(thrown && _step != Step.Empty);   // who has nothing left to mix just steps back
        }
    }
}
