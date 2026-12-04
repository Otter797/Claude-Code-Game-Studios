using System;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>The ten loot interactions of build step 4 (brief Reference B), besides lockpicked chests.</summary>
    public enum LootKind
    {
        Safe,
        Pickpocket,
        TrappedChest,
        HiddenMechanism,
        AlchemistSeal,
        RitualSkulls,
        PuzzleBox,
        Winch,
        RuneVault,
        CursedRelic,
    }

    /// <summary>A loot interaction placed in a level.</summary>
    [Serializable]
    public struct LootSpot
    {
        public LootKind Kind;
        public string Name;
        public Vector3 Position;
        [Tooltip("Degrees around Y; the object's front faces local +Z.")]
        public float Yaw;
        [Tooltip("Hidden mechanism: a nailed frame that needs a pry bar.")]
        public bool Nailed;
        [Tooltip("Alchemist's seal and ritual skulls: where the clue note lies (zero = no note).")]
        public Vector3 CluePosition;

        public LootSpot(LootKind kind, string name, Vector3 position, float yaw, bool nailed = false, Vector3 clue = default)
        {
            Kind = kind;
            Name = name;
            Position = position;
            Yaw = yaw;
            Nailed = nailed;
            CluePosition = clue;
        }
    }

    /// <summary>Tools the classes carry, rewards and minigame tuning for the loot interactions.</summary>
    [CreateAssetMenu(menuName = "Gravelight/Loot Config", fileName = "LootConfig")]
    public sealed class LootConfig : ScriptableObject
    {
        [Header("Models (build step 6). Null = greybox shapes")]
        [Tooltip("The safe's model, fitted to 1.1 m tall; the greybox cube stays as its collider.")]
        public GameObject SafeModel;
        [Tooltip("Turns the safe model so its door faces out of the wall, degrees.")]
        public float SafeModelYaw;
        [Tooltip("The alchemist's table under the seal.")]
        public GameObject AlchemyTableModel;
        public float AlchemyTableYaw = 90f;
        [Tooltip("A skull for the ritual skulls (four are placed).")]
        public GameObject SkullModel;
        public float SkullYaw = 180f;
        [Tooltip("A gate model with a grate and a winch: the grate becomes the portcullis, the winch the fighter's winch.")]
        public GameObject GateModel;
        public string GateGratePart = "GrateGate";
        public string GateWinchPart = "Winch1";
        public float GateGrateYaw = 90f;

        [Header("Items")]
        public string DisarmKitId = "disarm_kit";
        public string PryBarId = "pry_bar";
        public string ReagentsId = "reagents";
        public string CandlesId = "ritual_candles";
        public string LegendaryId = "legendary_relic";
        public string HolyWaterId = "holy_water";

        [Header("Stash and loadout")]
        [Tooltip("Tools a new (or upgraded) stash gets once.")]
        public ItemCount[] StarterItems =
        {
            new ItemCount("disarm_kit", 3), new ItemCount("pry_bar", 2), new ItemCount("reagents", 9),
            new ItemCount("ritual_candles", 9), new ItemCount("holy_water", 3), new ItemCount("legendary_relic", 1),
        };
        [Tooltip("Every class takes these into a raid.")]
        public ItemCount[] CommonTools = { new ItemCount("holy_water", 1) };
        [Tooltip("Taken into a raid only when the stash holds them (rare things you risk).")]
        public ItemCount[] TakeIfOwned = { new ItemCount("legendary_relic", 1) };
        public ItemCount[] RangerTools = { new ItemCount("disarm_kit", 1), new ItemCount("pry_bar", 1) };
        public ItemCount[] WizardTools = { new ItemCount("reagents", 3), new ItemCount("ritual_candles", 3) };

        [Header("Rewards (gold min, max) and treasure")]
        public Vector2Int SafeGold = new Vector2Int(80, 160);
        public Vector2Int PickpocketGold = new Vector2Int(15, 40);
        public Vector2Int TrappedChestGold = new Vector2Int(60, 110);
        public Vector2Int HiddenGold = new Vector2Int(50, 100);
        public Vector2Int SealGold = new Vector2Int(70, 130);
        public Vector2Int SkullsGold = new Vector2Int(70, 130);
        public Vector2Int PuzzleBoxGold = new Vector2Int(60, 120);
        public Vector2Int VaultGold = new Vector2Int(250, 400);
        public Vector2Int RelicGold = new Vector2Int(120, 200);
        [Range(0f, 1f)] public float TreasureChance = 0.5f;
        public string[] Treasures = { "silver_chalice", "jeweled_ring", "gold_candlestick", "ruby_brooch", "ancient_coin" };

        [Header("Safe (rogue)")]
        [Min(10)] public int SafeDialSize = 40;
        [Min(1)] public int SafeNumbers = 3;
        [Tooltip("Dial numbers per pixel of mouse movement.")]
        [Min(0.001f)] public float SafeDialPerPixel = 0.08f;

        [Header("Pickpocketing (rogue)")]
        [Range(0.02f, 0.5f)] public float PickpocketWindow = 0.14f;
        [Min(0.1f)] public float PickpocketSweeps = 1.1f;
        [Tooltip("The rogue must be at least this many degrees round from the victim's facing.")]
        [Range(0f, 180f)] public float PickpocketBehindAngle = 100f;

        [Header("Trapped chest (ranger)")]
        [Min(2)] public int TrapWires = 4;
        [Min(1f)] public float TrapFuse = 14f;
        [Min(0f)] public float TrapProbeTime = 1.2f;
        [Min(0f)] public float TrapDamage = 30f;

        [Header("Hidden mechanism (ranger)")]
        [Min(0f)] public float LatchProbeTime = 0.6f;

        [Header("Alchemist's seal and ritual skulls (wizard)")]
        [Min(0f)] public float SealFailDamage = 12f;
        [Min(0f)] public float SkullsFailDamage = 10f;

        [Header("Winch and portcullis (fighter)")]
        [Min(1)] public int WinchCranks = 6;
        [Range(0f, 1f)] public float WinchSlip = 0.15f;
        [Range(0.05f, 0.6f)] public float WinchWindow = 0.22f;
        [Min(0.1f)] public float WinchSweeps = 1.3f;
        [Min(0f)] public float WinchStaminaPerCrank = 12f;
        [Tooltip("Enemies within this many metres hear every crank.")]
        [Min(0f)] public float WinchNoiseRadius = 16f;

        [Header("Warded rune vault (anyone, legendary object)")]
        public int[] VaultRounds = { 4, 5, 6 };
        [Min(0.1f)] public float VaultRuneShowTime = 0.6f;
        [Min(0f)] public float VaultFailDamage = 15f;

        [Header("Cursed relic (anyone)")]
        [Min(0.5f)] public float RelicSeconds = 5f;
        [Range(0.05f, 0.9f)] public float RelicCircle = 0.25f;
        [Min(0f)] public float RelicDrift = 0.55f;
        [Min(0f)] public float RelicDrainPerSecond = 6f;
        [Tooltip("Drain multiplier with holy water.")]
        [Range(0f, 1f)] public float HolyWaterDrain = 0.4f;
        [Tooltip("Mark movement per pixel of mouse movement.")]
        [Min(0.0001f)] public float RelicPerPixel = 0.004f;

        [Header("Glint (the right class notices)")]
        public Color GlintColor = new Color(1f, 0.85f, 0.4f);

        /// <summary>The tools <paramref name="playerClass"/> takes besides the common ones.</summary>
        public ItemCount[] ToolsFor(PlayerClass playerClass) =>
            playerClass == PlayerClass.Ranger ? RangerTools : playerClass == PlayerClass.Wizard ? WizardTools : new ItemCount[0];
    }
}
