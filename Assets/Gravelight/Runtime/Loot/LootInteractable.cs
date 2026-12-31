using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Player;
using UnityEngine;

namespace Gravelight.Loot
{
    /// <summary>
    /// One of the ten loot interactions (brief Reference B): who may try it, what it needs, the
    /// minigame it opens and what it gives. A faint glint shows only to the class that can open it.
    /// </summary>
    public sealed class LootInteractable : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly string[] Reagents = { "Salt", "Ember", "Mercury", "Bone ash", "Wormwood" };
        private static readonly string[] Skulls = { "Monk", "Knight", "Maiden", "King" };
        private int _skullsTruthful;

        [SerializeField] private LootKind _kind;
        [SerializeField] private string _displayName;
        [SerializeField] private bool _nailed;
        [SerializeField] private Renderer _glint;
        [SerializeField] private Portcullis _portcullis;
        [SerializeField] private BanditAI _victim;
        [SerializeField] private ClueNote _clue;
        [SerializeField] private Transform _visual;

        private int[] _answer;
        // The hint grows and shrinks this fast, radians a second, and sways by this much, degrees.
        private const float GlintBeat = 3f, GlintSway = 9f;
        private static Camera _camera;
        private float _glintPhase;
        private float _glintSize;
        private TrapRig _rig;   // the trap on a coffer, once a raid has begun
        private WardRig _ward;   // the ward on a vault's doors, once a raid has begun
        private LatchRig _latch;   // what a hidden mechanism is felt by, once someone has begun to
        private SkullsRig _skulls;   // the ritual skulls as they lie for a raid
        private WinchRig _winch;   // the winch with its catch, once a raid has begun
        private PuzzleRig _box;   // the puzzle box with its rings, once a raid has begun
        private SealRig _seal;   // the alchemist's table with its jars, likewise
        private RelicRig _relic;   // the cursed relic, likewise
        private PurseRig _purse;   // the purse on a sleeper's belt, likewise
        private Vector2? _catch;   // where its catch is: it stays there for as long as the raid lasts

        /// <summary>Which interaction.</summary>
        public LootKind Kind => _kind;
        /// <summary>Name shown in prompts.</summary>
        public string DisplayName => _displayName;
        /// <summary>True once looted (or spent: a fired trap, a woken victim).</summary>
        public bool Done { get; private set; }
        /// <summary>The bandit to pickpocket, or null.</summary>
        public BanditAI Victim => _victim;
        /// <summary>The clue note for the seal or skulls, or null.</summary>
        public ClueNote Clue => _clue;
        /// <summary>The portcullis the winch raises, or null.</summary>
        public Portcullis Portcullis => _portcullis;

        /// <summary>Point the player looks at to interact.</summary>
        public Vector3 InteractPoint => _kind == LootKind.Pickpocket && _victim != null
            ? _victim.transform.position + Vector3.up * 1.1f
            : transform.position + Vector3.up * 1.2f;

        /// <summary>The class this is locked to, or null for anyone.</summary>
        public PlayerClass? RequiredClass => LootRules.ClassOf(_kind);

        /// <summary>The item needed to try, or null.</summary>
        public string RequiredItem(LootConfig c)
        {
            switch (_kind)
            {
                case LootKind.TrappedChest: return c.DisarmKitId;
                case LootKind.HiddenMechanism: return _nailed ? c.PryBarId : null;
                case LootKind.AlchemistSeal: return c.ReagentsId;
                case LootKind.RitualSkulls: return c.CandlesId;
                case LootKind.RuneVault: return c.LegendaryId;
                default: return null;
            }
        }

        /// <summary>What the prompt says the player does.</summary>
        public string Verb
        {
            get
            {
                switch (_kind)
                {
                    case LootKind.Safe: return "Crack the strongbox";
                    case LootKind.Pickpocket: return "Pick their pocket";
                    case LootKind.TrappedChest: return "Disarm the trap";
                    case LootKind.HiddenMechanism: return "Search the " + _displayName.ToLowerInvariant();
                    case LootKind.AlchemistSeal: return "Break the alchemist's seal";
                    case LootKind.RitualSkulls: return "Hear the ritual skulls";
                    case LootKind.PuzzleBox: return "Open the puzzle box";
                    case LootKind.Winch: return "Crank the winch";
                    case LootKind.RuneVault: return "Open the warded vault";
                    default: return "Take the cursed relic";
                }
            }
        }

        /// <summary>Sets up the interaction (used by the level builder).</summary>
        public void Configure(LootKind kind, string displayName, bool nailed, Renderer glint, Transform visual,
            Portcullis portcullis = null, BanditAI victim = null, ClueNote clue = null)
        {
            _kind = kind;
            _displayName = displayName;
            _nailed = nailed;
            _glint = glint;
            _visual = visual;
            _portcullis = portcullis;
            _victim = victim;
            _clue = clue;
        }

        /// <summary>True when the interaction can be offered at all right now (pickpocketing needs an unaware back).</summary>
        public bool IsOffered(FighterController player, LootConfig config)
        {
            if (Done) return false;
            if (_kind != LootKind.Pickpocket) return true;
            if (IsLost) return false;
            Vector3 fromVictim = player.transform.position - _victim.transform.position;
            fromVictim.y = 0f;
            return Vector3.Angle(_victim.transform.forward, fromVictim) >= config.PickpocketBehindAngle;
        }

        /// <summary>It cannot be gone on with: the one whose pocket is being picked has woken, or is dead.</summary>
        public bool IsLost => _kind == LootKind.Pickpocket && (_victim == null || _victim.IsDead || !_victim.IsAsleep && _victim.IsAware);

        /// <summary>Rolls this raid's hidden values (the seal's order, how many skulls lie) and writes the clue note.</summary>
        public void Roll()
        {
            Done = false;
            _catch = null;
            if (_kind == LootKind.RitualSkulls)
            {
                _skullsTruthful = Random.value < 0.5f ? 1 : Skulls.Length - 1;
                if (_clue != null) _clue.SetText(SkullRiddleGame.TruthLine(_skullsTruthful, Skulls.Length));
                return;
            }
            if (_kind == LootKind.AlchemistSeal)
            {
                string[] options = _kind == LootKind.AlchemistSeal ? Reagents : Skulls;
                int length = _kind == LootKind.AlchemistSeal ? 3 : 4;
                var pool = new List<int>();
                for (int i = 0; i < options.Length; i++) pool.Add(i);
                _answer = new int[length];
                for (int i = 0; i < length; i++)
                {
                    int pick = Random.Range(0, pool.Count);
                    _answer[i] = pool[pick];
                    pool.RemoveAt(pick);
                }
                if (_clue != null)
                {
                    var text = new System.Text.StringBuilder(_kind == LootKind.AlchemistSeal ? "Mix " : "Light the ");
                    for (int i = 0; i < _answer.Length; i++)
                        text.Append(i > 0 ? ", then " : "").Append(options[_answer[i]]).Append(_kind == LootKind.RitualSkulls ? "" : "");
                    text.Append(_kind == LootKind.RitualSkulls ? " skulls, in that order." : ".");
                    _clue.SetText(text.ToString());
                }
            }
        }

        /// <summary>Puts on what a thing has only during a raid and that no map holds: a trap's slow match and its powder, the ward on a vault's doors, what glows in the ritual skulls, the catch on the winch, the rings on the puzzle box, what stands on the alchemist's table, what looks out of the cursed relic, and the purse on a sleeper's belt.</summary>
        public void Ready(LootConfig config)
        {
            if (_kind == LootKind.Pickpocket) _purse = PurseRig.Fit(_victim, config);
            if (_visual == null || config == null) return;
            if (_kind == LootKind.TrappedChest) _rig = TrapRig.Fit(_visual, config, FindCandle());
            if (_kind == LootKind.RitualSkulls) _skulls = SkullsRig.Fit(_visual, config);
            if (_kind == LootKind.Winch) _winch = WinchRig.Fit(_visual, config, _portcullis);
            if (_kind == LootKind.AlchemistSeal) _seal = SealRig.Fit(_visual, config, FindCandle());
            if (_kind == LootKind.CursedRelic) _relic = RelicRig.Fit(_visual, _visual.Find(RelicName), config, FindCandle());
            if (_kind == LootKind.PuzzleBox && _box == null)
            {
                _box = PuzzleRig.Fit(_visual, config, FindCandle());
                if (_box != null) _box.Show(Scrambled());
            }
            if (_kind != LootKind.RuneVault) return;
            _ward = WardRig.Fit(_visual, config, FindCandle());
            if (_ward != null) Hide(_visual.Find("Sigil"));   // older maps have a glowing disc before the doors
        }

        private Transform FindCandle() => GameObject.Find(CandleName + _displayName) is GameObject candle && candle != null ? candle.transform : null;

        /// <summary>What the name of the candle that stands before a loot spot begins with; the spot's own name follows.</summary>
        public const string CandleName = "Candle_";

        /// <summary>The minigame for this attempt.</summary>
        public ILootGame CreateGame(LootContext ctx)
        {
            LootConfig c = ctx.Config;
            int seed = Random.Range(0, int.MaxValue);
            switch (_kind)
            {
                case LootKind.Safe:
                {
                    var combo = new int[c.SafeNumbers];
                    for (int i = 0; i < combo.Length; i++) combo[i] = Random.Range(1, c.SafeDialSize);
                    return new SafeGame(new SafeDialModel(combo, c.SafeDialSize), c.SafeDialPerPixel, new SafeLockView.Pictures(c.SafeFront, c.SafeDial, c.SafeHandle, c.SafeShadow));
                }
                case LootKind.Pickpocket:
                    return new PickpocketGame(new TimingBarModel(Random.Range(0.25f, 0.75f), c.PickpocketWindow, c.PickpocketSweeps), _purse != null && _purse.Placed ? _purse : null);
                case LootKind.TrappedChest:
                    return new WireTrapGame(new WireTrapModel(c.TrapWires, Random.Range(0, c.TrapWires), c.TrapFuse, c.TrapProbeTime), _rig != null && _rig.Cords == c.TrapWires ? _rig : null);
                case LootKind.HiddenMechanism:
                {
                    _latch = LatchRig.Fit(_visual, c, FindCandle());
                    Vector2 at = _catch ??= _latch.Hide();
                    return new LatchGame(new LatchSearchModel(at.x, at.y, c.LatchReach, _latch.Far, c.LatchProbeTime), _latch);
                }
                case LootKind.AlchemistSeal:
                    if (_answer == null) Roll();
                    return new SequenceGame(new SequencePuzzleModel(Reagents.Length, _answer), "ALCHEMIST'S SEAL", Reagents,
                        c.ReagentsId, "reagents", c.SealFailDamage, "A wrong mix! Poison fumes sting you.", () => _clue != null && _clue.IsRead, _seal);
                case LootKind.RitualSkulls:
                {
                    if (_skullsTruthful <= 0) Roll();
                    var rng = new System.Random(seed);
                    int truthful = _skullsTruthful;
                    return new SkullRiddleGame(() => SkullRiddleModel.Generate(rng, Skulls.Length, truthful), Skulls,
                        c.CandlesId, c.SkullsFailDamage, () => _clue != null && _clue.IsRead, _skulls);
                }
                case LootKind.PuzzleBox:
                {
                    return new PuzzleBoxGame(new RingPuzzleModel(PuzzleRig.Signs, _box != null ? _box.Values : Scrambled(), RingLinks), _box);   // its rings are as one sees them on it, and stay as they were left
                }
                case LootKind.Winch:
                    return new WinchGame(new WinchModel(c.WinchCranks, c.WinchSlip,
                        new TimingBarModel(Random.Range(0.3f, 0.7f), c.WinchWindow, c.WinchSweeps), seed), transform.position, _winch);
                case LootKind.RuneVault:
                    return new RuneVaultGame(new RuneMemoryModel(WardFigure.Runes, c.VaultRounds, c.VaultRuneShowTime, seed), _ward);
                default:
                {
                    bool holy = ctx.Consume(c.HolyWaterId);
                    return new RelicGame(new CursedRelicModel(c.RelicSeconds, c.RelicCircle, c.RelicDrift, c.RelicDrainPerSecond,
                        holy ? c.HolyWaterDrain : 1f, seed), c.RelicPerPixel, holy, _relic);
                }
            }
        }

        /// <summary>
        /// Applies the result of an attempt and returns the message for the player.
        /// <paramref name="state"/> is Solved, Failed, or Working (left early).
        /// </summary>
        public string Resolve(PuzzleState state, LootContext ctx)
        {
            LootConfig c = ctx.Config;
            if (state == PuzzleState.Solved)
            {
                if (_kind == LootKind.Winch)
                {
                    if (_portcullis != null) _portcullis.Open();
                    MarkDone();
                    return "The portcullis grinds up. The treasury is open.";
                }
                if (_kind == LootKind.RuneVault) ctx.Consume(c.LegendaryId);
                return GiveLoot(ctx, 1f);
            }

            if (state == PuzzleState.Failed)
            {
                switch (_kind)
                {
                    case LootKind.TrappedChest:
                        ctx.Hurt(c.TrapDamage);
                        string half = GiveLoot(ctx, 0.5f);
                        return "The trap fires! Half the loot is ruined. " + half;
                    case LootKind.Pickpocket:
                        MarkDone(taken: false);
                        if (_victim != null)
                        {
                            _victim.Wake();
                            _victim.Alert();
                        }
                        return "They wake up!";
                    case LootKind.RuneVault:
                        ctx.Hurt(c.VaultFailDamage);
                        return "The ward flares and throws you back. Your relic is still in hand.";
                    default:
                        return "";
                }
            }
            return "";
        }

        private string GiveLoot(LootContext ctx, float share)
        {
            LootConfig c = ctx.Config;
            Vector2Int range = GoldRange(c);
            int gold = Mathf.RoundToInt(Random.Range(range.x, range.y + 1) * share * ctx.Player.Modifiers.ChestGold);
            string item = null;
            if (share >= 1f && c.Treasures.Length > 0 && (Random.value < c.TreasureChance || _kind == LootKind.RuneVault || _kind == LootKind.CursedRelic))
                item = _kind == LootKind.CursedRelic ? "cursed_relic" : c.Treasures[Random.Range(0, c.Treasures.Length)];
            ctx.Carry.AddLootGold(gold);
            if (item != null) ctx.Carry.LootItems.Add(item);
            ctx.Player.NotifyLooted();
            MarkDone();
            return "+" + gold + " gold" + (item != null ? ", " + ctx.Called(item) : "");
        }

        private Vector2Int GoldRange(LootConfig c)
        {
            switch (_kind)
            {
                case LootKind.Safe: return c.SafeGold;
                case LootKind.Pickpocket: return c.PickpocketGold;
                case LootKind.TrappedChest: return c.TrappedChestGold;
                case LootKind.HiddenMechanism: return c.HiddenGold;
                case LootKind.AlchemistSeal: return c.SealGold;
                case LootKind.RitualSkulls: return c.SkullsGold;
                case LootKind.PuzzleBox: return c.PuzzleBoxGold;
                case LootKind.RuneVault: return c.VaultGold;
                case LootKind.CursedRelic: return c.RelicGold;
                default: return Vector2Int.zero;
            }
        }

        /// <summary>Shows the glint only to a class that can open this.</summary>
        public void ShowGlintFor(PlayerClass playerClass)
        {
            if (_glint == null) return;
            PlayerClass? need = RequiredClass;
            _glint.enabled = !Done && (!need.HasValue || need.Value == playerClass);
        }

        /// <summary>
        /// Shows the thing as it stands once it is opened (its door, picture, rug, heap or lid moved aside, or what lay on it
        /// taken) and closes it, paying nothing out. For tours and tests: play opens it through <see cref="Resolve"/>.
        /// </summary>
        public void ShowOpened() => MarkDone();

        // Which rings go along with each of the puzzle box's.
        private static readonly int[][] RingLinks = { new[] { 1 }, new[] { 2 }, new[] { 0 } };

        // The rings after five turns from where the box opens: so it can be opened, and it is not open yet, for no five turns lead back there.
        private static int[] Scrambled()
        {
            var moves = new List<(int, int)>();
            for (int i = 0; i < 5; i++) moves.Add((Random.Range(0, PuzzleRig.Rings), Random.value < 0.5f ? 1 : -1));
            return RingPuzzleModel.Scramble(PuzzleRig.Rings, PuzzleRig.Signs, RingLinks, moves);
        }

        // What was in it or on it is taken, or it is spent and stays as it is.
        private void MarkDone(bool taken = true)
        {
            Done = true;
            if (_glint != null) _glint.enabled = false;
            if (taken && _purse != null) _purse.Settle();
            if (_visual == null) return;
            switch (_kind)
            {
                case LootKind.Safe:
                    RaiseLid(_visual);   // the box stays put; only its lid opens (playtest 2026-12-04)
                    break;
                case LootKind.RuneVault:
                    if (_ward != null) _ward.Settle();
                    else if (!SwingLeaves(_visual)) SwingOpen(_visual);   // a real door: its two leaves open
                    break;
                case LootKind.HiddenMechanism:
                    if (!_visual.TryGetComponent(out LatchRig felt) || !felt.Open) OpenHidden(_visual);   // one that has opened before one's eyes stays as it is
                    Hide(_visual.Find(PlugName));
                    break;
                case LootKind.TrappedChest:
                    if (_rig == null || !_rig.Safe) CutCords(_visual);   // one that was drawn before one's eyes stays as it was left
                    if (_rig != null) _rig.Spend();
                    RaiseLid(_visual);
                    break;
                case LootKind.RitualSkulls:
                    if (_skulls != null) _skulls.Settle();
                    break;
                case LootKind.Winch:
                    if (_winch != null) _winch.Settle();
                    break;
                case LootKind.PuzzleBox:
                    if (_box != null) _box.Settle();
                    else TakeLidOff(_visual);
                    break;
                case LootKind.AlchemistSeal:
                    if (_seal != null) _seal.Settle();
                    break;
                case LootKind.CursedRelic:
                    if (_relic != null) _relic.Settle();
                    Hide(_visual.Find(RelicName));   // it is in their pack now
                    break;
            }
            Hide(_visual.Find("Sigil"));   // the ward or the seal is broken
        }

        // Opens a hidden mechanism: loose stones are dragged aside, of bookcases one is a door, and a picture or a cloth swings.
        internal static void OpenHidden(Transform visual)
        {
            if (!SlideHeap(visual) && !SwingCase(visual)) SwingOpen(visual);
        }

        private static void SwingOpen(Transform visual) => visual.localRotation = Quaternion.Euler(0f, -100f, 0f);

        private static void Hide(Transform thing)
        {
            if (thing != null) thing.gameObject.SetActive(false);
        }

        /// <summary>The name of what is taken from the altar of a cursed relic.</summary>
        public const string RelicName = "Relic";
        /// <summary>What the names of a trap's cords begin with. The cord itself is a part of each called "Cord"; the rest is what holds it.</summary>
        public const string CordName = "TrapCord";

        // The cords of a trap are gone once it is drawn. The staples that held them stay in the wood.
        private static void CutCords(Transform visual)
        {
            foreach (Transform cord in visual)
                if (cord.name.StartsWith(CordName, System.StringComparison.Ordinal))
                    Hide(cord.Find("Cord") is Transform itself && itself != null ? itself : cord);
        }

        /// <summary>The name of the lid of a coffer or a puzzle box.</summary>
        public const string LidName = "Lid";
        /// <summary>The name of the bowl of a puzzle box.</summary>
        public const string BowlName = "Bowl";
        /// <summary>How far the lid of an opened coffer is turned back, degrees: just past upright, so that it stays up.</summary>
        public const float LidTurn = 97f;

        /// <summary>
        /// Opens a coffer or a strongbox: the lid under <paramref name="visual"/> turns back about its own X, which is its hinge along
        /// the back (the front is +Z). Returns false, moving nothing, when it has no lid of its own.
        /// </summary>
        public static bool RaiseLid(Transform visual)
        {
            Transform lid = PartOf(visual, LidName);
            if (lid == null) return false;
            lid.localRotation = Quaternion.Euler(-LidTurn, 0f, 0f);
            return true;
        }

        /// <summary>
        /// Opens a puzzle box: its bowl and its lid are laid side by side, each where it lies when it is at its place 0.
        /// Returns false, moving nothing, when the box under <paramref name="visual"/> is not made of the two.
        /// </summary>
        public static bool TakeLidOff(Transform visual)
        {
            Transform bowl = PartOf(visual, BowlName), lid = PartOf(visual, LidName);
            if (bowl == null || lid == null) return false;
            bowl.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            lid.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            return true;
        }

        internal static Transform PartOf(Transform visual, string name)
        {
            foreach (Transform t in visual.GetComponentsInChildren<Transform>())
                if (t.name == name) return t;
            return null;
        }

        /// <summary>The name of the part a heap of loose stones is built under (see <see cref="SlideHeap"/>).</summary>
        public const string HeapName = "Heap";
        /// <summary>The name of the stones that stop up the hole behind a heap (see <see cref="Game.WallNiche"/>). They go when it is opened.</summary>
        public const string PlugName = "Plug";
        /// <summary>How far an opened heap is dragged along its wall, as a share of its own width.</summary>
        public const float HeapSlide = 0.8f;
        /// <summary>How far an opened heap is turned as it is dragged, degrees.</summary>
        public const float HeapTurn = 20f;

        /// <summary>
        /// Opens a hidden mechanism that is a heap of stones: the "Heap" part under <paramref name="visual"/> is
        /// dragged along the wall by most of its own width and turned a little, where a picture would swing on
        /// a hinge (a heap swung round would end up inside the wall). Its back stays where it was, so the turn
        /// does not push a corner into the wall behind. Returns false, moving nothing, without a heap.
        /// </summary>
        public static bool SlideHeap(Transform visual)
        {
            Transform heap = visual != null ? visual.Find(HeapName) : null;
            if (heap == null) return false;
            Bounds before = Game.ModelFit.LocalBounds(visual, heap.gameObject);
            heap.localPosition += Vector3.right * (before.size.x * HeapSlide);
            heap.localRotation = Quaternion.Euler(0f, HeapTurn, 0f) * heap.localRotation;
            Bounds after = Game.ModelFit.LocalBounds(visual, heap.gameObject);
            heap.localPosition += Vector3.forward * (before.min.z - after.min.z);
            return true;
        }

        /// <summary>The name of the bookcase that is a door (see <see cref="SwingCase"/>). Its origin is its hinge, on its right-hand side.</summary>
        public const string CaseDoorName = "BookcaseDoor";

        /// <summary>
        /// Opens a hidden mechanism that is a bookcase: the one under <paramref name="visual"/> that is a door turns 100
        /// degrees on its hinge, out into the room, and whatever stands beside it stays. Returns false, moving nothing, when
        /// none of it is a door.
        /// </summary>
        public static bool SwingCase(Transform visual)
        {
            Transform door = visual != null ? visual.Find(CaseDoorName) : null;
            if (door == null) return false;
            door.localRotation = Quaternion.Euler(0f, 100f, 0f);
            return true;
        }

        /// <summary>The leaves of a double door under <paramref name="visual"/>: every part whose name ends in "_left" or "_right".</summary>
        public static IEnumerable<Transform> Leaves(Transform visual)
        {
            foreach (Transform t in visual.GetComponentsInChildren<Transform>())
                if (t.name.EndsWith("_left", System.StringComparison.OrdinalIgnoreCase) || t.name.EndsWith("_right", System.StringComparison.OrdinalIgnoreCase))
                    yield return t;
        }

        /// <summary>
        /// Opens a double door under <paramref name="visual"/>: each of its <see cref="Leaves"/> turns 100 degrees about
        /// its own upright axis (a leaf's origin is its hinge), the way that brings it out in front of the door.
        /// Returns false, moving nothing, when there are no leaves.
        /// </summary>
        public static bool SwingLeaves(Transform visual)
        {
            bool any = false;
            foreach (Transform leaf in Leaves(visual))
            {
                Quaternion shut = leaf.localRotation;
                float best = float.MinValue, angle = 100f;
                foreach (float a in new[] { 100f, -100f })
                {
                    leaf.localRotation = shut * Quaternion.Euler(0f, a, 0f);
                    float outward = Vector3.Dot(Centre(leaf) - visual.position, visual.forward);
                    if (outward > best) { best = outward; angle = a; }
                }
                leaf.localRotation = shut * Quaternion.Euler(0f, angle, 0f);
                any = true;
            }
            return any;
        }

        private static Vector3 Centre(Transform t)
        {
            Renderer[] rs = t.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return t.position;
            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs) b.Encapsulate(r.bounds);
            return b.center;
        }

        private void Update()
        {
            if (_glint == null || !_glint.enabled) return;
            _glintPhase += Time.deltaTime;
            Transform glint = _glint.transform;
            if (_glintSize <= 0f) _glintSize = glint.localScale.x;   // as large as it was built is as large as it grows
            float beat = Mathf.Sin(_glintPhase * GlintBeat);
            bool worked = (_rig != null && _rig.Worked) || (_latch != null && _latch.Worked) || (_ward != null && _ward.Worked)
                || (_skulls != null && _skulls.Worked) || (_winch != null && _winch.Worked) || (_box != null && _box.Worked) || (_seal != null && _seal.Worked)
                || (_relic != null && _relic.Worked);
            glint.localScale = worked ? Vector3.zero : Vector3.one * (_glintSize * (0.75f + 0.25f * beat));   // nobody needs the hint who is at work on it
            if (_camera == null) _camera = Camera.main;
            if (_camera != null) glint.rotation = _camera.transform.rotation * Quaternion.Euler(0f, 0f, GlintSway * beat);
        }
    }
}
