using System;
using System.Text;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Player;
using UnityEngine;

namespace Gravelight.Loot
{
    /// <summary>What a loot minigame may do to the world (display-free game rules call these).</summary>
    public sealed class LootContext
    {
        public FighterController Player;
        public RaidCarry Carry;
        public LootConfig Config;
        /// <summary>Shows a short message.</summary>
        public Action<string> Toast;
        /// <summary>The name an item is shown by, from its id. Not set = the id in plain words.</summary>
        public Func<string, string> ItemName;
        /// <summary>Makes noise at a point heard within a radius.</summary>
        public Action<Vector3, float> MakeNoise;
        /// <summary>The thing that is being worked on, to blame for what it does; null when it does not matter.</summary>
        public GameObject WorkedOn;
        /// <summary>
        /// Takes over what an opened thing holds, its gold and its treasure's id (or null), and returns what to say of it. Not set = all of
        /// it goes to what is carried at once.
        /// </summary>
        public Func<LootInteractable, int, string, string> Hoard;

        /// <summary>What <paramref name="itemId"/> is called in the middle of a sentence.</summary>
        public string Called(string itemId) => (ItemName != null ? ItemName(itemId) : itemId.Replace('_', ' ')).ToLowerInvariant();

        /// <summary>True when the raid carry holds <paramref name="itemId"/>.</summary>
        public bool Has(string itemId) => Carry != null && Carry.Gear.Count(itemId) > 0;

        /// <summary>Uses up one <paramref name="itemId"/>; false when there is none.</summary>
        public bool Consume(string itemId) => Carry != null && Carry.Gear.TryRemove(itemId);

        /// <summary>Hurts the player without a stagger (curses, traps, poison puffs).</summary>
        public void Hurt(float damage)
        {
            if (Player != null) Player.Suffer(damage * Player.Modifiers.DamageTaken, WorkedOn);
        }
    }

    /// <summary>A loot minigame: rules plus how it draws itself on the shared panel.</summary>
    public interface ILootGame
    {
        string Title { get; }
        string Help { get; }
        /// <summary>Working, Solved, or Failed (a consequence that ends the attempt).</summary>
        PuzzleState State { get; }
        /// <summary>Advances the game with this frame's input and draws it.</summary>
        void Tick(float deltaTime, MinigameInputFrame input, LootContext ctx, MinigameView view);
    }

    /// <summary>
    /// A loot minigame that is played on the thing itself, in the world. It may go on for a moment once it is decided, to show what comes of
    /// it; what it pays or costs follows when that is over, or at once when it is broken off.
    /// </summary>
    public interface IWorldGame : ILootGame
    {
        /// <summary>True while it is decided and its end is still being shown.</summary>
        bool Lingers { get; }
        /// <summary>It is over: what it moved is put back, and what was decided is so, shown or not. Called once.</summary>
        /// <param name="thrown">True when the player is torn away from it, not when they step back.</param>
        void End(bool thrown);
    }

    /// <summary>
    /// Cracking a strongbox (rogue): a lock with a dial, drawn full screen. The dial ticks past each number
    /// and catches (a heavier click, a jolt) on the one it wants; LMB sets it.
    /// </summary>
    public sealed class SafeGame : ILootGame
    {
        private readonly SafeDialModel _model;
        private readonly float _perPixel;
        private readonly SafeLockView.Pictures _shownWith;
        private SafeLockView _picture;
        private int _lastNumber;

        public SafeGame(SafeDialModel model, float numbersPerPixel, SafeLockView.Pictures shownWith = default)
        {
            _model = model;
            _perPixel = numbersPerPixel;
            _shownWith = shownWith;
            _lastNumber = model.Current;
        }

        public SafeDialModel Model => _model;
        /// <summary>The lock's picture, once the first frame has drawn it (for tests).</summary>
        public SafeLockView Picture => _picture;
        public string Title => "STRONGBOX";
        public string Help => "Mouse: turn the dial, and feel for the click   LMB: set the number   RMB: leave";
        public PuzzleState State => _model.State;

        public void Tick(float dt, MinigameInputFrame input, LootContext ctx, MinigameView view)
        {
            if (_picture == null) _picture = new SafeLockView(view.UseStage(), _model.DialSize, _model.Length, _shownWith);

            bool caught = Mathf.Abs(input.Pointer.x) > 0f && _model.Turn(input.Pointer.x * _perPixel);
            if (_model.Current != _lastNumber)
            {
                _lastNumber = _model.Current;
                view.Sound(caught ? MinigameSound.DialClick : MinigameSound.DialTick);
            }
            if (caught) _picture.Kick();

            if (input.Primary)
            {
                if (_model.Confirm())
                {
                    view.Sound(MinigameSound.Set);
                    view.Flash(_model.State == PuzzleState.Solved ? "The lid springs open." : "A pin pushes out.");
                }
                else
                {
                    view.Sound(MinigameSound.Reset);
                    view.Flash("Wrong number. The pins drop back.");
                }
            }
            _picture.Draw(_model.Position, _model.Step, dt);
        }
    }

    /// <summary>
    /// Pickpocketing (rogue): one timed lift; a miss wakes the victim. It is played on the purse at their belt where they have a
    /// <see cref="PurseRig"/>: it swings as the marker goes, and the hand waits where the window is. It is a bar on the panel where they have none.
    /// </summary>
    public sealed class PickpocketGame : IWorldGame
    {
        private readonly TimingBarModel _bar;
        private readonly PurseRig _rig;
        private PurseWork _work;
        private PuzzleState _state;

        public PickpocketGame(TimingBarModel bar, PurseRig rig = null) => (_bar, _rig) = (bar, rig);

        public TimingBarModel Bar => _bar;
        public string Title => "PICKPOCKET";
        public string Help => _rig != null ? "LMB: close your hand as the purse swings over it   RMB: back off" : "LMB: lift when the marker is in the green   RMB: back off";
        public PuzzleState State => _state;
        public bool Lingers => _work != null && _work.Lingers;
        /// <summary>The hand waits, and the purse swings over it. False on the plain panel.</summary>
        public bool Ready => _work != null && _work.Ready;

        internal const string Note = "One try: a clumsy hand wakes them.";

        // The one try.
        internal void Lift() => _state = _bar.InWindow ? PuzzleState.Solved : PuzzleState.Failed;

        public void End(bool thrown) => _work?.End(thrown);

        public void Tick(float dt, MinigameInputFrame input, LootContext ctx, MinigameView view)
        {
            if (_rig != null)
            {
                _work ??= new PurseWork(this, _rig, ctx, view);
                _work.Tick(dt, input);
                return;
            }
            if (_state == PuzzleState.Working)
            {
                _bar.Tick(dt);
                if (input.Primary) Lift();
            }
            view.Body("Ease the purse loose while they are not looking.\n<size=18>One try: a clumsy lift wakes them.</size>");
            view.Track(_bar.Marker, _bar.WindowCentre, _bar.WindowWidth, new Color(0.3f, 0.75f, 0.4f, 0.9f));
        }
    }

    /// <summary>
    /// Trap disarming (ranger, disarm kit): feel the cords for the slack one and cut it before the match has burnt down. It is played on the
    /// coffer where that has a <see cref="TrapRig"/>, and in words on the panel where it has none.
    /// </summary>
    public sealed class WireTrapGame : IWorldGame
    {
        private static readonly string[] Colors = { "Red", "Blue", "Green", "Yellow", "White", "Black" };
        private readonly WireTrapModel _model;
        private readonly StringBuilder _sb = new StringBuilder();
        private readonly TrapRig _rig;
        private TrapWork _work;
        private int _selected;

        public WireTrapGame(WireTrapModel model, TrapRig rig = null) => (_model, _rig) = (model, rig);

        public WireTrapModel Model => _model;
        public string Title => "TRAPPED CHEST";
        public string Help => _rig != null ? "Mouse: choose a cord   LMB: feel it   Space: cut it   RMB: leave" : "1-" + _model.Wires + ": choose a wire   LMB: probe it   Space: cut it   RMB: leave";
        public PuzzleState State => _model.State;
        public bool Lingers => _work != null && _work.Lingers;
        /// <summary>The cord that would be felt or cut now.</summary>
        public int Chosen => _work != null ? _work.Chosen : _selected;

        public void End(bool thrown) => _work?.End(thrown);

        public void Tick(float dt, MinigameInputFrame input, LootContext ctx, MinigameView view)
        {
            if (_rig != null)
            {
                _work ??= new TrapWork(_model, _rig, ctx, view);
                _work.Tick(dt, input);
                return;
            }
            if (input.Number >= 1 && input.Number <= _model.Wires) _selected = input.Number - 1;
            if (input.Primary) _model.Probe(_selected);
            if (input.Alternate) _model.Cut(_selected);
            _model.Tick(dt);

            _sb.Clear();
            _sb.Append("Fuse: <color=#FF8866>").Append(Mathf.CeilToInt(_model.FuseLeft)).Append(" s</color>\n");
            for (int i = 0; i < _model.Wires; i++)
            {
                _sb.Append(i == _selected ? "<color=#FFD15A>> " : "   ");
                _sb.Append(i + 1).Append("  ").Append(Colors[i % Colors.Length]).Append(" wire  ");
                if (_model.IsProbed(i)) _sb.Append(_model.IsSlack(i) ? "<color=#7CE08F>slack</color>" : "<color=#FF8866>taut</color>");
                else if (_model.Probing == i) _sb.Append("probing...");
                else _sb.Append("?");
                if (i == _selected) _sb.Append("</color>");
                _sb.Append('\n');
            }
            _sb.Append("<size=18>Cut the slack wire. A taut one fires the trap.</size>");
            view.Body(_sb.ToString());
            if (_model.Probing >= 0) view.Progress(_model.ProbeProgress, new Color(0.6f, 0.8f, 1f));
        }
    }

    /// <summary>Hidden mechanisms (ranger): search the frame for the latch.</summary>
    public sealed class LatchGame : IWorldGame
    {
        private readonly LatchSearchModel _model;
        private readonly LatchRig _rig;
        private LatchWork _work;

        public LatchGame(LatchSearchModel model, LatchRig rig) => (_model, _rig) = (model, rig);

        public LatchSearchModel Model => _model;
        public string Title => "HIDDEN MECHANISM";
        public string Help => "Mouse: feel along it   LMB: press   RMB: leave";
        public PuzzleState State => _model.State;
        public bool Lingers => _work != null && _work.Lingers;
        /// <summary>Where the hand is, in the frame of the thing's front: across and up, metres.</summary>
        public Vector2 Hand => _work != null ? _work.Hand : Middle;
        /// <summary>The middle of where the hand can go.</summary>
        public Vector2 Middle => _rig.Area.center;
        /// <summary>How far the mouse has to go for the hand to go to a place, pixels. For tours and tests.</summary>
        public Vector2 WayTo(Vector2 place) => _work != null ? _work.WayTo(place) : Vector2.zero;

        public void End(bool thrown) => _work?.End(thrown);

        public void Tick(float dt, MinigameInputFrame input, LootContext ctx, MinigameView view)
        {
            _work ??= new LatchWork(_model, _rig, ctx, view);
            _work.Tick(dt, input);
        }
    }

    /// <summary>
    /// Alchemist's seal (wizard): three stuffs, each in its turn, go into the dish; the room's note says which. Each attempt uses up an item, and a
    /// wrong mixture poisons. It is played on the alchemist's table where that has a <see cref="SealRig"/>, and in words on the panel where it has none.
    /// </summary>
    public sealed class SequenceGame : IWorldGame
    {
        private readonly SequencePuzzleModel _model;
        private readonly string _title;
        private readonly string[] _options;
        private readonly string _itemId;
        private readonly string _itemName;
        private readonly float _failDamage;
        private readonly string _failText;
        private readonly Func<bool> _clueKnown;
        private readonly SealRig _rig;
        private readonly StringBuilder _sb = new StringBuilder();
        private SealWork _work;
        private bool _paidThisAttempt;
        private PuzzleState _state;

        public SequenceGame(SequencePuzzleModel model, string title, string[] options, string itemId, string itemName,
            float failDamage, string failText, Func<bool> clueKnown, SealRig rig = null)
        {
            _model = model;
            _title = title;
            _options = options;
            _itemId = itemId;
            _itemName = itemName;
            _failDamage = failDamage;
            _failText = failText;
            _clueKnown = clueKnown;
            _rig = rig;
        }

        public SequencePuzzleModel Model => _model;
        public string Title => _title;
        public string Help => _rig != null ? "Mouse: choose a jar   LMB: pour from it   1-" + _options.Length + ": a jar by its number   RMB: leave" : "1-" + _options.Length + ": choose in order   RMB: leave";
        public PuzzleState State => _state;
        public bool Lingers => _work != null && _work.Lingers;
        /// <summary>The jar that a click would take now, or -1.</summary>
        public int Chosen => _work != null ? _work.Chosen : -1;
        /// <summary>The hand is free: a click takes a jar at once. False on the plain panel.</summary>
        public bool Ready => _work != null && _work.Ready;
        /// <summary>The jar in the hand, or -1.</summary>
        public int Held => _work != null ? _work.Held : -1;
        /// <summary>How far the mouse has to go to choose a jar, pixels. For tours and tests.</summary>
        public Vector2 WayTo(int jar) => _work != null ? _work.WayTo(jar) : Vector2.zero;

        public void End(bool thrown) => _work?.End(thrown);

        internal string NameOf(int option) => _options[option];
        /// <summary>What is known about the mixture.</summary>
        internal string Note
        {
            get
            {
                if (_clueKnown == null || !_clueKnown()) return "You don't know the order. A note may lie somewhere in this room.";
                _sb.Clear().Append("Your note: ");
                for (int i = 0; i < _model.Answer.Count; i++) _sb.Append(i > 0 ? ", then " : "").Append(_options[_model.Answer[i]]);
                return _sb.ToString();
            }
        }
        internal bool HasStuff(LootContext ctx) => ctx.Has(_itemId);
        internal string StuffLeft(LootContext ctx) => (ctx.Carry != null ? ctx.Carry.Gear.Count(_itemId) : 0) + " " + _itemName + " left; each mixture uses one.";

        /// <summary>Uses up an item for the first stuff of a mixture; the other two come with it. False when there is none left: then it is over.</summary>
        internal bool Pay(LootContext ctx, MinigameView view)
        {
            if (_paidThisAttempt) return true;
            if (!ctx.Consume(_itemId))
            {
                GiveUp(view);
                return false;
            }
            return _paidThisAttempt = true;
        }

        /// <summary>A stuff goes into the mixture. Failed when that was the last one and the mixture is wrong: <see cref="Poison"/> is what follows.</summary>
        internal PuzzleState Add(int option)
        {
            PuzzleState came = _model.Choose(option);
            if (came == PuzzleState.Solved) _state = came;
            else if (came == PuzzleState.Failed) _paidThisAttempt = false;
            return came;
        }

        /// <summary>The fumes of a wrong mixture.</summary>
        internal void Poison(LootContext ctx, MinigameView view)
        {
            ctx.Hurt(_failDamage);
            view.Flash(_failText, _rig != null ? 2.6f : 1.4f);
        }

        /// <summary>There is nothing left to mix.</summary>
        internal void GiveUp(MinigameView view)
        {
            view.Flash("You have no " + _itemName + " left.", _rig != null ? 3f : 1.4f);
            _state = PuzzleState.Failed;
        }

        public void Tick(float dt, MinigameInputFrame input, LootContext ctx, MinigameView view)
        {
            if (_rig != null)
            {
                _work ??= new SealWork(this, _rig, ctx, view);
                _work.Tick(dt, input);
                return;
            }
            if (_state == PuzzleState.Working && input.Number >= 1 && input.Number <= _options.Length)
            {
                if (!Pay(ctx, view)) return;
                if (Add(input.Number - 1) == PuzzleState.Failed)
                {
                    Poison(ctx, view);
                    view.Shake(8f);
                }
            }

            string note = Note;
            bool known = _clueKnown != null && _clueKnown();
            _sb.Clear();
            for (int i = 0; i < _options.Length; i++) _sb.Append(i + 1).Append(". ").Append(_options[i]).Append("    ");
            _sb.Append("\n\nChosen: ");
            if (_model.Entered.Count == 0) _sb.Append("-");
            foreach (int e in _model.Entered) _sb.Append(_options[e]).Append("  ");
            _sb.Append("  (").Append(_model.Entered.Count).Append('/').Append(_model.Length).Append(")\n");
            _sb.Append(known ? "<color=#D9C9A0>" : "<size=18><color=#999999>").Append(note).Append(known ? "</color>" : "</color></size>");
            _sb.Append("\n<size=18>").Append(StuffLeft(ctx)).Append("</size>");
            view.Body(_sb.ToString());
        }
    }

    /// <summary>
    /// Ritual skulls (wizard): a truth-teller riddle. Each skull whispers where the true flame
    /// is; the room's note says how many speak true. Placing the offering uses a ritual candle;
    /// the wrong skull curses the wizard and the skulls whisper a new riddle. It is played on the skulls' table where that has a
    /// <see cref="SkullsRig"/>, and in words on the panel where it has none.
    /// </summary>
    public sealed class SkullRiddleGame : IWorldGame
    {
        private readonly Func<SkullRiddleModel> _newRiddle;
        private readonly string[] _names;
        private readonly string _itemId;
        private readonly float _failDamage;
        private readonly Func<bool> _clueKnown;
        private readonly SkullsRig _rig;
        private readonly StringBuilder _sb = new StringBuilder();
        private SkullsWork _work;
        private PuzzleState _state;

        public SkullRiddleGame(Func<SkullRiddleModel> newRiddle, string[] names, string itemId, float failDamage, Func<bool> clueKnown, SkullsRig rig = null)
        {
            _newRiddle = newRiddle;
            _names = names;
            _itemId = itemId;
            _failDamage = failDamage;
            _clueKnown = clueKnown;
            _rig = rig;
            Riddle = newRiddle();
        }

        /// <summary>The riddle on the altar now.</summary>
        public SkullRiddleModel Riddle { get; private set; }
        public string Title => "RITUAL SKULLS";
        public string Help => _rig != null ? "Mouse: choose a skull   LMB: set the candle on it   RMB: leave" : "1-" + _names.Length + ": place the offering in that skull   RMB: leave";
        public PuzzleState State => _state;
        public bool Lingers => _work != null && _work.Lingers;
        /// <summary>The skull that a click would set the candle on now, or -1.</summary>
        public int Chosen => _work != null ? _work.Chosen : -1;
        /// <summary>The skulls are still whispering: nothing can be chosen yet.</summary>
        public bool Whispering => _work != null && _work.Whispering;
        /// <summary>How far the mouse has to go to choose a skull, pixels. For tours and tests.</summary>
        public Vector2 WayTo(int skull) => _work != null ? _work.WayTo(skull) : Vector2.zero;

        public void End(bool thrown) => _work?.End(thrown);

        /// <summary>What the skulls are called; the first is on the left.</summary>
        internal System.Collections.Generic.IReadOnlyList<string> Names => _names;
        internal string NameOf(int skull, bool alone = true) => alone ? "The " + _names[skull] : _names[skull];
        /// <summary>What is known about how many of them lie.</summary>
        internal string Note => _clueKnown != null && _clueKnown() ? "Your note: " + TruthLine(Riddle.Truthful, _names.Length) : "How many of them lie? A note may lie somewhere in this room.";
        internal bool HasOffering(LootContext ctx) => ctx.Has(_itemId);
        internal string OfferingsLeft(LootContext ctx)
        {
            int left = ctx.Carry != null ? ctx.Carry.Gear.Count(_itemId) : 0;
            return left == 1 ? "1 ritual candle left" : left + " ritual candles left";
        }

        /// <summary>Uses up a candle for that skull. Solved when the true flame is in it; when not, <see cref="Curse"/> is what follows.</summary>
        internal PuzzleState Offer(int skull, LootContext ctx, MinigameView view)
        {
            if (!ctx.Consume(_itemId))
            {
                GiveUp(view);
                return _state;
            }
            PuzzleState came = Riddle.Choose(skull);
            if (came == PuzzleState.Solved) _state = came;
            return came;
        }

        /// <summary>The skull lied: it bites, and all of them whisper a new riddle.</summary>
        internal void Curse(int skull, LootContext ctx, MinigameView view)
        {
            ctx.Hurt(_failDamage);
            view.Flash($"The {_names[skull]} lied. Its cold curse bites, and the skulls whisper anew.", _rig != null ? 3.2f : 1.4f);
            Riddle = _newRiddle();
        }

        /// <summary>There is nothing left to offer.</summary>
        internal void GiveUp(MinigameView view)
        {
            view.Flash("You have no ritual candles left.", _rig != null ? 3f : 1.4f);
            _state = PuzzleState.Failed;
        }

        public void Tick(float dt, MinigameInputFrame input, LootContext ctx, MinigameView view)
        {
            if (_rig != null)
            {
                _work ??= new SkullsWork(this, _rig, ctx, view);
                _work.Tick(dt, input);
                return;
            }
            if (_state == PuzzleState.Working && input.Number >= 1 && input.Number <= _names.Length)
            {
                PuzzleState came = Offer(input.Number - 1, ctx, view);
                if (_state == PuzzleState.Failed) return;
                if (came != PuzzleState.Solved)
                {
                    Curse(input.Number - 1, ctx, view);
                    view.Shake(8f);
                }
            }

            _sb.Clear();
            _sb.Append("<size=20><color=#9FC79A>The candles gutter. The skulls whisper:</color></size>\n\n");
            for (int i = 0; i < _names.Length && i < Riddle.Claims.Count; i++)
                _sb.Append(i + 1).Append(". <b>").Append(_names[i]).Append("</b>  ").Append(Riddle.Claims[i].Describe(_names)).Append('\n');
            _sb.Append('\n');
            if (_clueKnown != null && _clueKnown())
                _sb.Append("<color=#D9C9A0>").Append(Note).Append("</color>");
            else
                _sb.Append("<size=18><color=#999999>").Append(Note).Append("</color></size>");
            _sb.Append("\n<size=18>").Append(OfferingsLeft(ctx)).Append("; each offering uses one.</size>");
            view.Body(_sb.ToString());
        }

        /// <summary>What the clue note says.</summary>
        public static string TruthLine(int truthful, int skulls) =>
            truthful == 1 ? $"Of the {skulls} skulls, only one speaks true."
            : truthful == skulls - 1 ? $"Of the {skulls} skulls, only one lies."
            : $"Of the {skulls} skulls, {truthful} speak true.";
    }

    /// <summary>Puzzle box (fighter): linked rings.</summary>
    public sealed class PuzzleBoxGame : IWorldGame
    {
        private static readonly string[] Glyphs = { "SUN", "MOON", "STAR", "EYE", "KEY", "CROWN" };
        private readonly RingPuzzleModel _model;
        private readonly PuzzleRig _rig;
        private readonly StringBuilder _sb = new StringBuilder();
        private PuzzleWork _work;

        /// <summary>Plays <paramref name="model"/> on a real lid, or on the plain panel when there is none.</summary>
        public PuzzleBoxGame(RingPuzzleModel model, PuzzleRig rig = null) => (_model, _rig) = (model, rig);

        public RingPuzzleModel Model => _model;
        public string Title => "PUZZLE BOX";
        public string Help => _rig == null ? "1-" + _model.Count + ": turn a ring   Shift+1-" + _model.Count + ": turn it back   RMB: leave"
            : "Mouse: choose a ring   LMB: turn it   Space: turn it back   1-" + _model.Count + ": a ring by its number   RMB: leave";
        public PuzzleState State => _model.State;
        public bool Lingers => _work != null && _work.Lingers;
        /// <summary>Nothing is being turned just now. False on the plain panel.</summary>
        public bool Ready => _work != null && _work.Ready;
        internal PuzzleWork Work => _work;

        public void End(bool thrown) => _work?.End(thrown);

        public void Tick(float dt, MinigameInputFrame input, LootContext ctx, MinigameView view)
        {
            if (_rig != null)
            {
                _work ??= new PuzzleWork(_model, _rig, ctx, view);
                _work.Tick(dt, input);
                return;
            }
            if (input.Number >= 1 && input.Number <= _model.Count) _model.Turn(input.Number - 1, input.Shift ? -1 : 1);
            _sb.Clear();
            _sb.Append("<size=34>");
            for (int i = 0; i < _model.Count; i++)
            {
                int v = _model.RingAt(i);
                _sb.Append(v == 0 ? "<color=#FFD15A>" : "<color=#BBBBBB>").Append(Glyphs[v % Glyphs.Length]).Append("</color>   ");
            }
            _sb.Append("</size>\n<size=18>Turn every ring to the sun. Some rings drag their neighbour with them.\nTurns: ")
                .Append(_model.Turns).Append("</size>");
            view.Body(_sb.ToString());
        }
    }

    /// <summary>
    /// Winch and portcullis (fighter): crank in time; each crank makes noise. It is played on the winch itself; where that has no wheel and no
    /// catch, on a panel.
    /// </summary>
    public sealed class WinchGame : IWorldGame
    {
        private readonly WinchModel _model;
        private readonly Vector3 _noiseAt;
        private readonly WinchRig _rig;
        private WinchWork _work;

        public WinchGame(WinchModel model, Vector3 noiseAt, WinchRig rig = null)
        {
            _model = model;
            _noiseAt = noiseAt;
            _rig = rig;
        }

        public WinchModel Model => _model;
        public string Title => "WINCH";
        public string Help => _rig != null ? "LMB: haul when a spoke lifts the catch   RMB: let go" : "LMB: crank when the marker is in the green   RMB: let go";
        public PuzzleState State => _model.State;
        public bool Lingers => _work != null && _work.Lingers;
        /// <summary>The hands have hold of the wheel: a click cranks. For tours and tests.</summary>
        public bool Ready => _rig == null || _work != null && _work.Ready;

        public void End(bool thrown) => _work?.End(thrown);

        /// <summary>Cranks now, for all to hear. Returns true for a good crank.</summary>
        internal bool Crank(LootContext ctx, MinigameView view)
        {
            bool good = _model.Crank();
            ctx.MakeNoise?.Invoke(_noiseAt, ctx.Config.WinchNoiseRadius);
            view.Flash(good ? "The chain clanks up." : "The handle slips!");
            return good;
        }

        public void Tick(float dt, MinigameInputFrame input, LootContext ctx, MinigameView view)
        {
            if (_rig != null)
            {
                _work ??= new WinchWork(this, _rig, ctx, view);
                _work.Tick(dt, input);
                return;
            }
            _model.Tick(dt);
            if (input.Primary && !Crank(ctx, view)) view.Shake(6f);
            view.Body("Raise the portcullis.\n<size=18>Every crank rings through the halls. Something may come to look.</size>");
            view.Track(_model.Bar.Marker, _model.Bar.WindowCentre, _model.Bar.WindowWidth, new Color(0.3f, 0.75f, 0.4f, 0.9f));
            view.Progress(_model.Progress, new Color(0.8f, 0.8f, 0.85f));
        }
    }

    /// <summary>
    /// Warded rune vault (anyone, legendary object): repeat the runes from memory. It is played on the vault's doors where those have a
    /// <see cref="WardRig"/>, and in words on the panel where they have none.
    /// </summary>
    public sealed class RuneVaultGame : IWorldGame
    {
        private static readonly string[] Runes = { "Ω", "Δ", "Σ", "Φ", "Ψ", "Λ" };
        private readonly RuneMemoryModel _model;
        private readonly WardRig _rig;
        private readonly StringBuilder _sb = new StringBuilder();
        private WardWork _work;

        public RuneVaultGame(RuneMemoryModel model, WardRig rig = null) => (_model, _rig) = (model, rig);

        public RuneMemoryModel Model => _model;
        public string Title => "WARDED RUNE VAULT";
        public string Help => _rig != null ? "Watch the runes, then touch them in the same order   Mouse: choose one   LMB: touch it   RMB: leave"
            : "Watch the runes, then press 1-" + _model.Runes + " in the same order   RMB: leave";
        public PuzzleState State => _model.State;
        public bool Lingers => _work != null && _work.Lingers;
        /// <summary>The rune that would be touched now, or -1.</summary>
        public int Chosen => _work != null ? _work.Chosen : -1;
        /// <summary>Where the point of the relic in the player's hand is, in the world.</summary>
        public Vector3 Tip => _work != null ? _work.Tip : Vector3.zero;
        /// <summary>How far the mouse has to go to choose a rune, pixels. For tours and tests.</summary>
        public Vector2 WayTo(int rune) => _work != null ? _work.WayTo(rune) : Vector2.zero;

        public void End(bool thrown) => _work?.End(thrown);

        public void Tick(float dt, MinigameInputFrame input, LootContext ctx, MinigameView view)
        {
            if (_rig != null)
            {
                _work ??= new WardWork(_model, _rig, ctx, view);
                _work.Tick(dt, input);
                return;
            }
            _model.Tick(dt);
            if (input.Number >= 1 && input.Number <= _model.Runes)
            {
                PuzzleState s = _model.Press(input.Number - 1);
                if (s == PuzzleState.Failed) view.Flash("The ward flares!");
            }
            _sb.Clear();
            _sb.Append("<size=44>");
            for (int i = 0; i < _model.Runes; i++)
                _sb.Append(i == _model.LitRune ? "<color=#9FD8FF>" : "<color=#555566>").Append(Runes[i]).Append("</color>  ");
            _sb.Append("</size>\n<size=18>");
            for (int i = 0; i < _model.Runes; i++) _sb.Append(i + 1).Append("     ");
            _sb.Append("\nRound ").Append(_model.Round + 1).Append(" of ").Append(_model.Rounds).Append(":  ")
                .Append(_model.Showing ? "watch..." : "repeat (" + _model.Entered + "/" + _model.Sequence.Count + ")").Append("</size>");
            view.Body(_sb.ToString());
        }
    }

    /// <summary>
    /// Cursed relic (anyone): it bites whoever holds it and writhes in their hands; held upright for long enough, the curse lets go of it. With
    /// a <see cref="RelicRig"/> it is played on the relic itself; without one a mark is kept inside a circle on the panel.
    /// </summary>
    public sealed class RelicGame : IWorldGame
    {
        private readonly CursedRelicModel _model;
        private readonly float _perPixel;
        private readonly bool _holyWater;
        private readonly RelicRig _rig;
        private RelicWork _work;

        public RelicGame(CursedRelicModel model, float perPixel, bool holyWater, RelicRig rig = null)
        {
            _model = model;
            _perPixel = perPixel;
            _holyWater = holyWater;
            _rig = rig;
        }

        public CursedRelicModel Model => _model;
        public string Title => "CURSED RELIC";
        public string Help => _rig != null ? "Mouse left, right: hold it upright   RMB: let go" : "Mouse: keep the mark inside the circle   RMB: let go";
        public PuzzleState State => _model.State;
        public bool Lingers => _work != null && _work.Lingers;
        /// <summary>The hands have it, and the curse is at work. False on the plain panel.</summary>
        public bool Ready => _work != null && _work.Ready;
        /// <summary>How many drops of holy water are falling on it now.</summary>
        public int Falling => _work != null ? _work.Falling : 0;

        internal bool HolyWater => _holyWater;
        internal float PerPixel => _perPixel;
        internal string Note => _holyWater ? "The holy water hisses on it: the curse bites less." : "The curse gnaws at whoever holds it. Holy water would make it safer.";

        public void End(bool thrown) => _work?.End(thrown);

        public void Tick(float dt, MinigameInputFrame input, LootContext ctx, MinigameView view)
        {
            if (_rig != null)
            {
                _work ??= new RelicWork(this, _rig, ctx, view);
                _work.Tick(dt, input);
                return;
            }
            float drained = _model.Tick(dt, input.Pointer.x * _perPixel);
            ctx.Hurt(drained);
            if (!_model.Inside) view.Shake(3f);
            view.Body(_holyWater
                ? "The holy water hisses on the relic. The curse bites less.\n<size=18>Hold steady.</size>"
                : "The curse gnaws at you while you hold it.\n<size=18>Hold steady. Holy water would make this safer.</size>");
            view.Track((_model.Mark + 1f) * 0.5f, 0.5f, _model.CircleRadius, new Color(0.55f, 0.3f, 0.75f, 0.9f));
            view.Progress(_model.Progress, new Color(0.75f, 0.55f, 1f));
        }
    }
}
