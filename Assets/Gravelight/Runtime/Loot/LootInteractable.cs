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
        private float _glintPhase;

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
        public PlayerClass? RequiredClass
        {
            get
            {
                switch (_kind)
                {
                    case LootKind.Safe:
                    case LootKind.Pickpocket: return PlayerClass.Rogue;
                    case LootKind.TrappedChest:
                    case LootKind.HiddenMechanism: return PlayerClass.Ranger;
                    case LootKind.AlchemistSeal:
                    case LootKind.RitualSkulls: return PlayerClass.Wizard;
                    case LootKind.PuzzleBox:
                    case LootKind.Winch: return PlayerClass.Fighter;
                    default: return null;
                }
            }
        }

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
                    case LootKind.Safe: return "Crack the safe";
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
            if (_victim == null || _victim.IsDead) return false;
            if (!_victim.IsAsleep && _victim.IsAware) return false;
            Vector3 fromVictim = player.transform.position - _victim.transform.position;
            fromVictim.y = 0f;
            return Vector3.Angle(_victim.transform.forward, fromVictim) >= config.PickpocketBehindAngle;
        }

        /// <summary>Rolls this raid's hidden values (the seal's order, how many skulls lie) and writes the clue note.</summary>
        public void Roll()
        {
            Done = false;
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
                    return new SafeGame(new SafeDialModel(combo, c.SafeDialSize), c.SafeDialPerPixel);
                }
                case LootKind.Pickpocket:
                    return new PickpocketGame(new TimingBarModel(Random.Range(0.25f, 0.75f), c.PickpocketWindow, c.PickpocketSweeps));
                case LootKind.TrappedChest:
                    return new WireTrapGame(new WireTrapModel(c.TrapWires, Random.Range(0, c.TrapWires), c.TrapFuse, c.TrapProbeTime));
                case LootKind.HiddenMechanism:
                    return new LatchGame(new LatchSearchModel(3, 3, Random.Range(0, 9), c.LatchProbeTime), _displayName.ToLowerInvariant());
                case LootKind.AlchemistSeal:
                    if (_answer == null) Roll();
                    return new SequenceGame(new SequencePuzzleModel(Reagents.Length, _answer), "ALCHEMIST'S SEAL", Reagents,
                        c.ReagentsId, "reagents", c.SealFailDamage, "A wrong mix! Poison fumes sting you.", () => _clue != null && _clue.IsRead);
                case LootKind.RitualSkulls:
                {
                    if (_skullsTruthful <= 0) Roll();
                    var rng = new System.Random(seed);
                    int truthful = _skullsTruthful;
                    return new SkullRiddleGame(() => SkullRiddleModel.Generate(rng, Skulls.Length, truthful), Skulls,
                        c.CandlesId, c.SkullsFailDamage, () => _clue != null && _clue.IsRead);
                }
                case LootKind.PuzzleBox:
                {
                    int[][] links = { new[] { 1 }, new[] { 2 }, new[] { 0 } };
                    var moves = new List<(int, int)>();
                    for (int i = 0; i < 5; i++) moves.Add((Random.Range(0, 3), Random.value < 0.5f ? 1 : -1));
                    int[] start = RingPuzzleModel.Scramble(3, 6, links, moves);
                    if (start[0] == 0 && start[1] == 0 && start[2] == 0) start[0] = 1;
                    return new PuzzleBoxGame(new RingPuzzleModel(6, start, links));
                }
                case LootKind.Winch:
                    return new WinchGame(new WinchModel(c.WinchCranks, c.WinchSlip,
                        new TimingBarModel(Random.Range(0.3f, 0.7f), c.WinchWindow, c.WinchSweeps), seed), transform.position);
                case LootKind.RuneVault:
                    return new RuneVaultGame(new RuneMemoryModel(6, c.VaultRounds, c.VaultRuneShowTime, seed));
                default:
                {
                    bool holy = ctx.Consume(c.HolyWaterId);
                    return new RelicGame(new CursedRelicModel(c.RelicSeconds, c.RelicCircle, c.RelicDrift, c.RelicDrainPerSecond,
                        holy ? c.HolyWaterDrain : 1f, seed), c.RelicPerPixel, holy);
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
                        MarkDone();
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
            return "+" + gold + " gold" + (item != null ? ", " + item.Replace('_', ' ') : "");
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

        private void MarkDone()
        {
            Done = true;
            if (_glint != null) _glint.enabled = false;
            if (_visual == null) return;
            if (_kind == LootKind.Safe)
                SwingSafeDoor(_visual);   // the safe stays put; only its door opens (playtest 2026-12-04)
            else if (_kind == LootKind.HiddenMechanism || _kind == LootKind.RuneVault)
                _visual.localRotation = Quaternion.Euler(0f, -100f, 0f);   // swings open
        }

        /// <summary>
        /// Opens the safe model's "Door" part 100 degrees about its "Hinge", outward (the way that
        /// takes the door away from the safe's middle). A safe without those parts does not move.
        /// </summary>
        public static void SwingSafeDoor(Transform visual)
        {
            Transform door = null, hinge = null;
            foreach (Transform t in visual.GetComponentsInChildren<Transform>())
            {
                if (door == null && t.name == "Door") door = t;
                else if (hinge == null && t.name == "Hinge") hinge = t;
            }
            if (door == null || hinge == null) return;
            Vector3 pivot = Centre(hinge);
            Vector3 middle = visual.position;
            Vector3 before = door.position;
            Quaternion rotBefore = door.rotation;
            float best = float.MinValue, angle = 100f;
            foreach (float a in new[] { 100f, -100f })
            {
                door.SetPositionAndRotation(before, rotBefore);
                door.RotateAround(pivot, Vector3.up, a);
                Vector3 c = Centre(door) - middle;
                float away = new Vector2(c.x, c.z).sqrMagnitude;
                if (away > best) { best = away; angle = a; }
            }
            door.SetPositionAndRotation(before, rotBefore);
            door.RotateAround(pivot, Vector3.up, angle);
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
            float s = 0.08f + 0.04f * Mathf.Sin(_glintPhase * 4f);
            _glint.transform.localScale = Vector3.one * s;
        }
    }
}
