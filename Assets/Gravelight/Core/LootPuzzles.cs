using System;
using System.Collections.Generic;

namespace Gravelight.Core
{
    /// <summary>How a loot minigame stands.</summary>
    public enum PuzzleState
    {
        Working,
        Solved,
        /// <summary>A mistake with a consequence (trap fired, victim woke, curse, ...). The caller applies it.</summary>
        Failed,
    }

    /// <summary>Who may attempt a loot interaction and what it needs (brief Reference B).</summary>
    public enum LockCheck
    {
        Ok,
        WrongClass,
        MissingItem,
    }

    /// <summary>The class lock and required item of a loot interaction.</summary>
    public static class LootLocks
    {
        /// <summary>
        /// Whether a <paramref name="playerClass"/> carrying <paramref name="hasItem"/> may attempt an
        /// interaction locked to <paramref name="requiredClass"/> (null = anyone) needing <paramref name="requiredItem"/>.
        /// </summary>
        public static LockCheck Check(PlayerClass playerClass, PlayerClass? requiredClass, string requiredItem, Func<string, bool> hasItem)
        {
            if (requiredClass.HasValue && requiredClass.Value != playerClass) return LockCheck.WrongClass;
            if (!string.IsNullOrEmpty(requiredItem) && (hasItem == null || !hasItem(requiredItem))) return LockCheck.MissingItem;
            return LockCheck.Ok;
        }
    }

    /// <summary>
    /// Cracking a strongbox (rogue): turn the dial; landing on the next number of the combination "clicks";
    /// confirming on it sets that number, confirming anywhere else resets the whole sequence.
    /// </summary>
    public sealed class SafeDialModel
    {
        private readonly int[] _combination;
        private float _dial;

        /// <summary>Creates a lock with <paramref name="combination"/> on a dial of <paramref name="dialSize"/> numbers.</summary>
        public SafeDialModel(int[] combination, int dialSize = 40)
        {
            if (combination == null || combination.Length == 0) throw new ArgumentException("A combination is required.", nameof(combination));
            DialSize = Math.Max(2, dialSize);
            _combination = (int[])combination.Clone();
            for (int i = 0; i < _combination.Length; i++) _combination[i] = Mod(_combination[i], DialSize);
        }

        public int DialSize { get; }
        /// <summary>How many numbers are set.</summary>
        public int Step { get; private set; }
        public int Length => _combination.Length;
        /// <summary>The number under the marker.</summary>
        public int Current => Mod((int)Math.Round(_dial), DialSize);
        /// <summary>Where the dial is, in numbers and fractions of a number (0 up to DialSize), for drawing it turning.</summary>
        public float Position => _dial;
        /// <summary>True when the marker sits on the next number (the "click").</summary>
        public bool OnTarget => State == PuzzleState.Working && Current == _combination[Step];
        public PuzzleState State { get; private set; }

        /// <summary>Turns the dial by <paramref name="numbers"/> (fractions allowed). Returns true when it lands on a click.</summary>
        public bool Turn(float numbers)
        {
            if (State != PuzzleState.Working) return false;
            int before = Current;
            _dial += numbers;
            if (_dial >= DialSize || _dial < 0f) _dial = ((_dial % DialSize) + DialSize) % DialSize;
            return Current != before && OnTarget;
        }

        /// <summary>Sets the number under the marker. Returns false (and resets the sequence) when it is wrong.</summary>
        public bool Confirm()
        {
            if (State != PuzzleState.Working) return false;
            if (!OnTarget)
            {
                Step = 0;
                return false;
            }
            Step++;
            if (Step >= _combination.Length) State = PuzzleState.Solved;
            return true;
        }

        private static int Mod(int v, int m) => ((v % m) + m) % m;
    }

    /// <summary>
    /// A timing bar (pickpocketing, the winch): a marker sweeps back and forth across 0..1; pressing
    /// while it is inside the window succeeds.
    /// </summary>
    public sealed class TimingBarModel
    {
        private float _direction = 1f;

        /// <summary>Creates a bar with the window centred at <paramref name="windowCentre"/>.</summary>
        public TimingBarModel(float windowCentre, float windowWidth, float sweepsPerSecond, float start = 0f)
        {
            WindowCentre = Clamp01(windowCentre);
            WindowWidth = Math.Max(0.01f, windowWidth);
            Speed = Math.Max(0.01f, sweepsPerSecond);
            Marker = Clamp01(start);
        }

        public float WindowCentre { get; private set; }
        public float WindowWidth { get; }
        public float Speed { get; }
        public float Marker { get; private set; }
        /// <summary>True while the marker is inside the window.</summary>
        public bool InWindow => Math.Abs(Marker - WindowCentre) <= WindowWidth * 0.5f;

        /// <summary>Moves the marker.</summary>
        public void Tick(float deltaTime)
        {
            Marker += _direction * Speed * deltaTime;
            while (Marker > 1f || Marker < 0f)
            {
                if (Marker > 1f) Marker = 2f - Marker;
                else Marker = -Marker;
                _direction = -_direction;
            }
        }

        /// <summary>Moves the window (a new crank for the winch).</summary>
        public void MoveWindow(float centre) => WindowCentre = Clamp01(centre);

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }

    /// <summary>
    /// Trap disarming (ranger, disarm kit): probe wires to read their tension (each probe takes time),
    /// then cut the slack one before the fuse runs out. Cutting a taut wire, or the fuse running out, fires the trap.
    /// </summary>
    public sealed class WireTrapModel
    {
        private readonly bool[] _probed;
        private int _probing = -1;
        private float _probeTimer;

        /// <summary>Creates a trap with <paramref name="wires"/> wires; <paramref name="slack"/> is the safe one.</summary>
        public WireTrapModel(int wires, int slack, float fuseSeconds, float probeSeconds)
        {
            Wires = Math.Max(2, wires);
            Slack = Math.Max(0, Math.Min(Wires - 1, slack));
            FuseLeft = Math.Max(0.1f, fuseSeconds);
            ProbeSeconds = Math.Max(0f, probeSeconds);
            _probed = new bool[Wires];
        }

        public int Wires { get; }
        public int Slack { get; }
        public float FuseLeft { get; private set; }
        public float ProbeSeconds { get; }
        public PuzzleState State { get; private set; }
        /// <summary>The wire being probed, or -1.</summary>
        public int Probing => _probing;
        /// <summary>Probe progress 0-1.</summary>
        public float ProbeProgress => _probing < 0 || ProbeSeconds <= 0f ? 0f : _probeTimer / ProbeSeconds;

        /// <summary>True once wire <paramref name="i"/> has been read.</summary>
        public bool IsProbed(int i) => i >= 0 && i < Wires && _probed[i];

        /// <summary>True when a read wire is slack.</summary>
        public bool IsSlack(int i) => IsProbed(i) && i == Slack;

        /// <summary>Starts reading wire <paramref name="i"/>.</summary>
        public void Probe(int i)
        {
            if (State != PuzzleState.Working || i < 0 || i >= Wires || _probed[i]) return;
            _probing = i;
            _probeTimer = 0f;
            if (ProbeSeconds <= 0f) FinishProbe();
        }

        /// <summary>Cuts wire <paramref name="i"/>.</summary>
        public PuzzleState Cut(int i)
        {
            if (State != PuzzleState.Working || i < 0 || i >= Wires) return State;
            State = i == Slack ? PuzzleState.Solved : PuzzleState.Failed;
            return State;
        }

        /// <summary>Burns the fuse and advances a probe.</summary>
        public void Tick(float deltaTime)
        {
            if (State != PuzzleState.Working || deltaTime <= 0f) return;
            FuseLeft -= deltaTime;
            if (FuseLeft <= 0f)
            {
                FuseLeft = 0f;
                State = PuzzleState.Failed;
                return;
            }
            if (_probing < 0) return;
            _probeTimer += deltaTime;
            if (_probeTimer >= ProbeSeconds) FinishProbe();
        }

        private void FinishProbe()
        {
            _probed[_probing] = true;
            _probing = -1;
            _probeTimer = 0f;
        }
    }

    /// <summary>
    /// Hidden mechanisms (ranger): somewhere on the thing is a catch that opens it when it is pressed. Pressed elsewhere the thing only
    /// gives, the more the nearer that is to the catch. It cannot fail. Places are told in metres, across and up, from wherever the caller
    /// measures.
    /// </summary>
    public sealed class LatchSearchModel
    {
        /// <summary>After this share of a press it is known what it did; for the rest of it the hand comes back.</summary>
        public const float Known = 0.45f;

        private float _timer;
        private bool _known;

        /// <summary>Hides the catch.</summary>
        /// <param name="reach">How near to it a press has to be.</param>
        /// <param name="far">So far from it the thing does not give at all.</param>
        /// <param name="pressSeconds">How long a press takes.</param>
        public LatchSearchModel(float latchAcross, float latchUp, float reach, float far, float pressSeconds)
        {
            LatchAcross = latchAcross;
            LatchUp = latchUp;
            Reach = Math.Max(0f, reach);
            Far = Math.Max(Reach + 0.001f, far);
            PressSeconds = Math.Max(0f, pressSeconds);
        }

        public float LatchAcross { get; }
        public float LatchUp { get; }
        public float Reach { get; }
        public float Far { get; }
        public float PressSeconds { get; }
        public PuzzleState State { get; private set; }
        /// <summary>The hand is pressing, or coming back from it.</summary>
        public bool Pressing { get; private set; }
        /// <summary>How much of the press is over, 0 to 1.</summary>
        public float Progress => !Pressing || PressSeconds <= 0f ? 0f : Math.Min(1f, _timer / PressSeconds);
        /// <summary>How near to the catch the place is that is pressed or was last: 1 = right at it, 0 = so far off that nothing gives. -1 before the first.</summary>
        public float Warmth { get; private set; } = -1f;
        /// <summary>The place that is pressed, or was last, is the catch.</summary>
        public bool OnLatch { get; private set; }
        /// <summary>How often it was pressed so far.</summary>
        public int Presses { get; private set; }

        /// <summary>How near to the catch a place is, 0 to 1.</summary>
        public float WarmthAt(float across, float up) => Math.Max(0f, Math.Min(1f, 1f - (From(across, up) - Reach) / (Far - Reach)));

        /// <summary>Begins to press there. False while the hand is still at another place, or once the catch is found.</summary>
        public bool Press(float across, float up)
        {
            if (State != PuzzleState.Working || Pressing) return false;
            Warmth = WarmthAt(across, up);
            OnLatch = From(across, up) <= Reach;
            Pressing = true;
            _known = false;
            _timer = 0f;
            if (PressSeconds <= 0f) Tell();
            return true;
        }

        /// <summary>Goes on with a press.</summary>
        public void Tick(float deltaTime)
        {
            if (!Pressing || deltaTime <= 0f) return;
            _timer += deltaTime;
            if (_timer >= PressSeconds * Known) Tell();
            if (_timer >= PressSeconds) Pressing = false;
        }

        private void Tell()
        {
            if (_known) return;
            _known = true;
            Presses++;
            if (OnLatch) State = PuzzleState.Solved;
        }

        private float From(float across, float up)
        {
            float x = across - LatchAcross, y = up - LatchUp;
            return (float)Math.Sqrt(x * x + y * y);
        }
    }

    /// <summary>
    /// An ordered choice puzzle: the alchemist's seal (reagents) and the ritual skulls (candles).
    /// Pick options one by one; once as many as the answer are picked they are judged.
    /// </summary>
    public sealed class SequencePuzzleModel
    {
        private readonly int[] _answer;
        private readonly List<int> _entered = new List<int>();

        /// <summary>Creates a puzzle with <paramref name="options"/> choices and the given <paramref name="answer"/>.</summary>
        public SequencePuzzleModel(int options, int[] answer)
        {
            if (answer == null || answer.Length == 0) throw new ArgumentException("An answer is required.", nameof(answer));
            Options = Math.Max(1, options);
            _answer = (int[])answer.Clone();
        }

        public int Options { get; }
        public int Length => _answer.Length;
        public IReadOnlyList<int> Entered => _entered;
        public PuzzleState State { get; private set; }
        /// <summary>Wrong attempts so far.</summary>
        public int Mistakes { get; private set; }

        /// <summary>The answer (for the clue note).</summary>
        public IReadOnlyList<int> Answer => _answer;

        /// <summary>Picks option <paramref name="option"/>. Returns the state after it (Failed for one call after a wrong attempt).</summary>
        public PuzzleState Choose(int option)
        {
            if (State == PuzzleState.Solved || option < 0 || option >= Options) return State;
            State = PuzzleState.Working;
            _entered.Add(option);
            if (_entered.Count < _answer.Length) return State;
            bool right = true;
            for (int i = 0; i < _answer.Length; i++) right &= _entered[i] == _answer[i];
            _entered.Clear();
            if (right)
            {
                State = PuzzleState.Solved;
            }
            else
            {
                Mistakes++;
                State = PuzzleState.Failed;
            }
            return State;
        }
    }

    /// <summary>
    /// Puzzle box (fighter): rings each showing 0..positions-1; turning a ring also turns the rings it
    /// is linked to. Solved when every ring shows 0.
    /// </summary>
    public sealed class RingPuzzleModel
    {
        private readonly int[] _rings;
        private readonly int[][] _links;

        /// <summary>Creates the box at <paramref name="start"/>; <paramref name="links"/>[i] lists the rings that turn with ring i.</summary>
        public RingPuzzleModel(int positions, int[] start, int[][] links)
        {
            Positions = Math.Max(2, positions);
            _rings = (int[])start.Clone();
            for (int i = 0; i < _rings.Length; i++) _rings[i] = Mod(_rings[i]);
            _links = links ?? new int[_rings.Length][];
            UpdateState();
        }

        public int Positions { get; }
        public int Count => _rings.Length;
        public PuzzleState State { get; private set; }
        /// <summary>Turns made so far.</summary>
        public int Turns { get; private set; }

        public int RingAt(int i) => _rings[i];

        /// <summary>What every ring shows now.</summary>
        public int[] Values() => (int[])_rings.Clone();

        /// <summary>Turns ring <paramref name="ring"/> by <paramref name="direction"/> (+1 or -1); linked rings turn too.</summary>
        public void Turn(int ring, int direction)
        {
            if (State == PuzzleState.Solved || ring < 0 || ring >= _rings.Length) return;
            int d = direction >= 0 ? 1 : -1;
            _rings[ring] = Mod(_rings[ring] + d);
            if (ring < _links.Length && _links[ring] != null)
                foreach (int other in _links[ring])
                    if (other >= 0 && other < _rings.Length && other != ring) _rings[other] = Mod(_rings[other] + d);
            Turns++;
            UpdateState();
        }

        /// <summary>A start that is always solvable: the solved box turned backwards by <paramref name="moves"/>.</summary>
        public static int[] Scramble(int count, int positions, int[][] links, IList<(int ring, int dir)> moves)
        {
            var box = new RingPuzzleModel(positions, new int[count], links);
            box.State = PuzzleState.Working;
            foreach ((int ring, int dir) in moves) box.TurnRaw(ring, -dir);
            return (int[])box._rings.Clone();
        }

        private void TurnRaw(int ring, int d)
        {
            _rings[ring] = Mod(_rings[ring] + d);
            if (ring < _links.Length && _links[ring] != null)
                foreach (int other in _links[ring])
                    if (other >= 0 && other < _rings.Length && other != ring) _rings[other] = Mod(_rings[other] + d);
        }

        private void UpdateState()
        {
            bool solved = true;
            foreach (int r in _rings) solved &= r == 0;
            State = solved ? PuzzleState.Solved : PuzzleState.Working;
        }

        private int Mod(int v) => ((v % Positions) + Positions) % Positions;
    }

    /// <summary>
    /// Winch and portcullis (fighter): crank when the sweeping marker is in the window to raise the
    /// gate; a mistimed crank slips it back. Each crank makes noise (the caller's job).
    /// </summary>
    public sealed class WinchModel
    {
        private readonly Random _rng;

        /// <summary>Creates a winch needing <paramref name="cranks"/> good cranks.</summary>
        public WinchModel(int cranks, float slipBack, TimingBarModel bar, int seed)
        {
            NeededCranks = Math.Max(1, cranks);
            SlipBack = Math.Max(0f, slipBack);
            Bar = bar ?? throw new ArgumentNullException(nameof(bar));
            _rng = new Random(seed);
        }

        public int NeededCranks { get; }
        public float SlipBack { get; }
        public TimingBarModel Bar { get; }
        /// <summary>How far the gate is up, 0-1.</summary>
        public float Progress { get; private set; }
        public PuzzleState State { get; private set; }

        /// <summary>Moves the marker.</summary>
        public void Tick(float deltaTime) => Bar.Tick(deltaTime);

        /// <summary>Cranks now. Returns true for a good crank.</summary>
        public bool Crank()
        {
            if (State == PuzzleState.Solved) return false;
            bool good = Bar.InWindow;
            Progress = good ? Math.Min(1f, Progress + 1f / NeededCranks) : Math.Max(0f, Progress - SlipBack);
            if (good) Bar.MoveWindow(0.2f + (float)_rng.NextDouble() * 0.6f);
            if (Progress >= 1f - 1e-4f)
            {
                Progress = 1f;
                State = PuzzleState.Solved;
            }
            return good;
        }
    }

    /// <summary>
    /// Warded rune vault (anyone, legendary object): rounds of rune sequences are shown one rune at a
    /// time, then repeated from memory. A wrong rune fails the attempt.
    /// </summary>
    public sealed class RuneMemoryModel
    {
        private readonly int[] _rounds;
        private readonly Random _rng;
        private readonly List<int> _sequence = new List<int>();
        private int _round;
        private int _shown;
        private float _timer;
        private int _entered;

        /// <summary>Creates a vault with rounds of the given lengths drawn from <paramref name="runes"/> runes.</summary>
        public RuneMemoryModel(int runes, int[] roundLengths, float showSeconds, int seed)
        {
            Runes = Math.Max(2, runes);
            _rounds = roundLengths != null && roundLengths.Length > 0 ? (int[])roundLengths.Clone() : new[] { 4 };
            ShowSeconds = Math.Max(0.05f, showSeconds);
            _rng = new Random(seed);
            StartRound();
        }

        public int Runes { get; }
        public float ShowSeconds { get; }
        public int Round => _round;
        public int Rounds => _rounds.Length;
        public IReadOnlyList<int> Sequence => _sequence;
        public PuzzleState State { get; private set; }
        /// <summary>True while the sequence is being shown (input is ignored).</summary>
        public bool Showing => _shown < _sequence.Count;
        /// <summary>The rune lit right now while showing, else -1.</summary>
        public int LitRune => Showing && _timer < ShowSeconds * 0.75f ? _sequence[_shown] : -1;
        /// <summary>Runes repeated correctly this round.</summary>
        public int Entered => _entered;

        /// <summary>Advances the showing.</summary>
        public void Tick(float deltaTime)
        {
            if (State != PuzzleState.Working || !Showing || deltaTime <= 0f) return;
            _timer += deltaTime;
            while (Showing && _timer >= ShowSeconds)
            {
                _timer -= ShowSeconds;
                _shown++;
            }
        }

        /// <summary>Enters rune <paramref name="rune"/>.</summary>
        public PuzzleState Press(int rune)
        {
            if (State != PuzzleState.Working || Showing) return State;
            if (rune != _sequence[_entered])
            {
                State = PuzzleState.Failed;
                return State;
            }
            _entered++;
            if (_entered < _sequence.Count) return State;
            _round++;
            if (_round >= _rounds.Length) State = PuzzleState.Solved;
            else StartRound();
            return State;
        }

        private void StartRound()
        {
            _sequence.Clear();
            for (int i = 0; i < _rounds[_round]; i++) _sequence.Add(_rng.Next(Runes));
            _shown = 0;
            _timer = 0f;
            _entered = 0;
        }
    }

    /// <summary>
    /// Cursed relic (anyone; holy water makes it safer): a mark drifts off centre; hold it inside the
    /// circle while the curse drains health. Progress fills while inside.
    /// </summary>
    public sealed class CursedRelicModel
    {
        private readonly Random _rng;
        private float _drift;
        private float _driftTimer;

        /// <summary>Creates a relic attempt.</summary>
        public CursedRelicModel(float secondsToTake, float circleRadius, float driftSpeed, float drainPerSecond, float drainMultiplier, int seed)
        {
            SecondsToTake = Math.Max(0.1f, secondsToTake);
            CircleRadius = Math.Max(0.01f, circleRadius);
            DriftSpeed = Math.Max(0f, driftSpeed);
            DrainPerSecond = Math.Max(0f, drainPerSecond) * Math.Max(0f, drainMultiplier);
            _rng = new Random(seed);
            _drift = 1f;
        }

        public float SecondsToTake { get; }
        public float CircleRadius { get; }
        public float DriftSpeed { get; }
        /// <summary>Health per second the curse drains (after holy water).</summary>
        public float DrainPerSecond { get; }
        /// <summary>The mark's offset from centre, -1..1.</summary>
        public float Mark { get; private set; }
        public float Progress { get; private set; }
        public PuzzleState State { get; private set; }
        public bool Inside => Math.Abs(Mark) <= CircleRadius;

        /// <summary>Advances time with the player's correction; returns the health drained this tick.</summary>
        public float Tick(float deltaTime, float correction)
        {
            if (State != PuzzleState.Working || deltaTime <= 0f) return 0f;
            _driftTimer -= deltaTime;
            if (_driftTimer <= 0f)
            {
                _drift = _rng.NextDouble() < 0.5 ? -1f : 1f;
                _driftTimer = 0.4f + (float)_rng.NextDouble() * 0.8f;
            }
            Mark = Math.Max(-1f, Math.Min(1f, Mark + _drift * DriftSpeed * deltaTime + correction));
            if (Inside) Progress = Math.Min(1f, Progress + deltaTime / SecondsToTake);
            if (Progress >= 1f - 1e-4f)
            {
                Progress = 1f;
                State = PuzzleState.Solved;
            }
            return DrainPerSecond * deltaTime;
        }
    }
}
