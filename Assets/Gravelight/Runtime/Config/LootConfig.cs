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
        [Tooltip("The strongbox. Its front is +Z, and its part called \"Lid\" turns back about its own X once it is opened. The greybox cube stays as its collider, as large as the model.")]
        public GameObject SafeModel;
        [Tooltip("How high the strongbox is, metres.")]
        [Min(0.2f)] public float SafeHeight = 0.79f;
        [Tooltip("How far in front of its spot the strongbox stands, metres: its lid leans back over the ground behind it once it is open.")]
        [Min(0f)] public float SafeAhead = 0.08f;
        [Tooltip("The strongbox's lock as it is shown while it is worked: the front of the box close up, its dial, the handle that turns it, and that handle's shadow. Empty = a dark place.")]
        public Sprite SafeFront, SafeDial, SafeHandle, SafeShadow;
        [Tooltip("The alchemist's table under the seal.")]
        public GameObject AlchemyTableModel;
        public float AlchemyTableYaw = 90f;
        [Tooltip("How high the alchemist's table is, metres: high enough to work at standing.")]
        [Min(0.2f)] public float AlchemyTableHeight = 0.72f;
        [Tooltip("A skull for the ritual skulls (four are placed).")]
        public GameObject SkullModel;
        public float SkullYaw = 180f;
        [Tooltip("A bookcase for the hidden mechanism called a bookshelf (fitted to 2.3 m tall).")]
        public GameObject BookshelfModel;
        public string BookshelfPart = "^Victorian Bookcase Tall";
        public float BookshelfYaw;
        [Tooltip("A framed picture for the hidden mechanisms called portraits.")]
        public GameObject PortraitModel;
        [Tooltip("The one for a portrait that is nailed shut. Empty = the same as for the others.")]
        public GameObject NailedPortraitModel;
        public float PortraitYaw;
        [Tooltip("A cloth for the hidden mechanisms called tapestries, hung flat on the wall. Empty = they show the picture.")]
        public GameObject TapestryModel;
        [Tooltip("Turns the cloth from how it was modelled (a rug lying on the floor) to hanging, degrees.")]
        public Vector3 TapestryTilt = new Vector3(90f, 0f, 0f);
        public float TapestryYaw;
        [Tooltip("How tall the tapestry hangs, metres.")]
        [Min(0.3f)] public float TapestryHeight = 2.1f;
        [Tooltip("How high its bottom edge hangs off the floor, metres.")]
        [Min(0f)] public float TapestryBottom = 0.55f;
        [Tooltip("A heap of stones or bricks for the hidden mechanisms called loose stones. Empty = they show the picture.")]
        public GameObject LooseStonesModel;
        public float LooseStonesYaw;
        [Tooltip("How far the heap's model reaches along the wall, metres (a scan's own ground counts: what shows is narrower).")]
        [Min(0.2f)] public float LooseStonesWidth = 1.1f;
        [Tooltip("How much of the heap's height is set under the floor, 0..1: the stones a made heap beds under its own floor, or the patch of ground a scanned heap lies on.")]
        [Range(0f, 0.9f)] public float LooseStonesSink;
        [Tooltip("How much of the heap's depth is set into the wall, 0..1, so its back stones touch the wall. Half = its middle on the wall's face.")]
        [Range(0f, 0.6f)] public float LooseStonesInset = 0.12f;
        [Tooltip("What frames the hole in a stone wall that a hidden cache is hidden in. One in a framed wall has oak.")]
        public Material CacheStone;
        [Tooltip("The plinth the puzzle box stands on, and the box.")]
        public GameObject PedestalModel;
        public string PedestalPart = "#0";
        public GameObject PuzzleBoxModel;
        [Tooltip("How wide the shut box is, metres. Opened, its lid lies beside it: the pedestal's scrolls leave the two of them 24 cm by 17.")]
        [Min(0.05f)] public float PuzzleBoxSize = 0.157f;
        public float PuzzleBoxYaw;
        [Tooltip("The table the ritual skulls lie on. When the parts kept include its own skulls, no others are placed.")]
        public GameObject ShrineTableModel;
        public string ShrineTableParts = "Table_low,Bone,Jaw,Skull";
        public float ShrineTableYaw;
        [Tooltip("How wide the steps under the skulls' table are, metres. The skulls on it are life-size at 2.7.")]
        [Min(0.5f)] public float ShrineTableWidth = 2.7f;
        [Tooltip("The candle that is offered to the skulls, as the right hand holds it: the fist at 0, upright along +Y, its foot below. It is lit in the game. Null = they are heard in words on a panel.")]
        public GameObject RitualCandleModel;
        [Tooltip("How the skulls lie during a raid: how long their row is, from the middle of the first to that of the last, and how far before the table's own middle it is, metres.")]
        public Vector2 SkullsRow = new Vector2(1.02f, 0.25f);
        [Tooltip("Where the eyes go to hear the skulls and what they look at, metres from the middle of the table's foot.")]
        public Vector3 SkullsEyes = new Vector3(0f, 1.46f, 1.17f);
        public Vector3 SkullsLookAt = new Vector3(0f, 1.165f, 0.27f);
        [Tooltip("What the colour of the model's bone is multiplied with: these are not fresh.")]
        public Color SkullsBone = new Color(0.4f, 0.335f, 0.25f);
        [Tooltip("What glows in their sockets when they whisper and when they curse, and once the true flame burns in one.")]
        public Color SkullsColor = new Color(0.22f, 0.95f, 0.66f);
        public Color SkullsFire = new Color(1f, 0.56f, 0.17f);
        [Tooltip("The stone altar the cursed relic stands on.")]
        public GameObject RelicAltarModel;
        public string RelicAltarPart = "^altar_";
        [Tooltip("Materials of the altar's model to replace once it is placed (see ModelFit.Swap): its marble, dark with age. Empty = as imported.")]
        public MaterialSwap[] RelicAltarSwaps;
        public float RelicAltarYaw = 180f;
        [Tooltip("The trapped coffer.")]
        public GameObject TrapChestModel;
        public float TrapChestYaw;
        [Tooltip("One of the coffer's four trap cords, upright, its middle at 0 and the wood it lies on at z = 0. The part called \"Cord\" is dyed. Null = plain rods.")]
        public GameObject TrapCordModel;
        [Tooltip("How high the cords' middle is on the coffer, metres: half-way up the panel between its two ledges.")]
        public float TrapCordHeight = 0.38f;
        [Tooltip("The cords' dyes, from left to right.")]
        public Color[] TrapCordColors = { new Color(0.42f, 0.045f, 0.035f), new Color(0.05f, 0.1f, 0.38f), new Color(0.06f, 0.24f, 0.07f), new Color(0.5f, 0.34f, 0.05f) };
        [Tooltip("The trap's slow match, the staples that hold it and the pot of powder that it burns to, laid out about the middle of the coffer's foot, its front to +Z. Put on when a raid begins. Null = none is seen.")]
        public GameObject TrapMatchModel;
        [Tooltip("The shears that the cords are felt and cut with: the fist at 0, their points up +Y. Their parts whose names begin with \"Left\" and \"Right\" open about their own places. Null = no hand is seen.")]
        public GameObject ShearsModel;
        [Tooltip("Where the eyes go to work on the coffer and what they look at, metres from the middle of its foot. Who stands before it has +X on the left.")]
        public Vector3 TrapEyes = new Vector3(0f, 0.64f, 1.03f);
        public Vector3 TrapLooksAt = new Vector3(0f, 0.43f, 0.25f);
        [Tooltip("How the player goes up close to what they work on.")]
        public CloseUpLook CloseUp = new CloseUpLook();
        [Tooltip("A gate model with a grate and a winch: the grate becomes the portcullis, the winch the fighter's winch.")]
        public GameObject GateModel;
        public string GateGratePart = "GrateGate";
        public string GateWinchPart = "Winch1";
        public float GateGrateYaw = 90f;
        [Tooltip("The fighter's winch, standing on the floor (fitted to 0.9 m tall). Null uses the gate model's winch part.")]
        public GameObject WinchModel;
        public float WinchYaw = 90f;
        [Tooltip("What the winch is worked with, put on when a raid begins: the iron catch that lies across the spokes of its wheel, and the caps on the ends of those. Without them it is worked on a panel.")]
        public GameObject WinchCatchModel;
        public GameObject WinchCapsModel;
        [Tooltip("Where the eyes go to turn the winch and what they look at, from the middle of its wheel: to the right of who turns it, up, and away from them, metres.")]
        public Vector3 WinchEyes = new Vector3(-0.02f, 0.42f, -0.82f);
        public Vector3 WinchLookAt = new Vector3(0f, 0.2f, 0.1f);
        [Tooltip("How far the weight of the gate rocks its wheel to and fro, degrees.")]
        [Range(5f, 40f)] public float WinchRocks = 30f;
        [Tooltip("The lid of the puzzle box: \"Ring1\" to \"Ring3\" from the outer one in, each with its sun at the mark. See PuzzleRig for how it lies. And the gold that is in the box; it may be left empty.")]
        public GameObject PuzzleRingsModel;
        public GameObject PuzzleGoldModel;
        [Tooltip("Where the eyes go to turn the rings and what they look at, from the middle of the box where its lid lies on it: to the right of who opens it, up, and away from them, metres.")]
        public Vector3 PuzzleEyes = new Vector3(0f, 0.25f, -0.115f);
        public Vector3 PuzzleLookAt = new Vector3(0f, 0.01f, -0.004f);
        [Tooltip("The jars on the alchemist's table, in the order of the reagents: \"Jar\", \"Stuff\" (what is in it) and \"Heap\" (a little of that in the dish), standing on their foot; and the dish. See SealRig for how large they are.")]
        public GameObject[] SealJarModels = new GameObject[0];
        public GameObject SealDishModel;
        [Tooltip("What is left of the seal's lines when it has burnt out, and the signs that light up in it.")]
        public Material SealBurnt;
        public Material SealSigns;
        [Tooltip("The colours of those signs, in the order of the reagents.")]
        public Color[] SealColors = { new Color(0.72f, 0.88f, 1f), new Color(1f, 0.55f, 0.1f), new Color(0.72f, 0.56f, 1f), new Color(1f, 0.86f, 0.52f), new Color(0.72f, 1f, 0.2f) };
        [Tooltip("The light that the seal throws, the fire that breaks it, the fume of a wrong mixture, and the shine on the gold.")]
        public Color SealLight = new Color(0.45f, 1f, 0.5f);
        public Color SealFire = new Color(1f, 0.74f, 0.13f);
        public Color SealFume = new Color(0.42f, 0.9f, 0.2f);
        public Color SealShine = new Color(1f, 0.92f, 0.72f);
        [Tooltip("How far the jar that stands nearest to who breaks it is from the table's edge, metres. The seal lies behind the jars.")]
        [Range(0f, 0.2f)] public float SealFromEdge = 0.035f;
        [Tooltip("Where the eyes go to mix and what they look at, from the middle of the seal: to the right of who breaks it, up, and away from them, metres.")]
        public Vector3 SealEyes = new Vector3(0f, 0.5f, -0.565f);
        public Vector3 SealLookAt = new Vector3(0f, 0f, -0.115f);
        [Tooltip("What looks out of the cursed relic's sockets, and the smoke that comes off it.")]
        public Color RelicGlow = new Color(0.55f, 0.12f, 1f);
        public Color RelicSmoke = new Color(0.36f, 0.16f, 0.55f);
        [Tooltip("How far it leans in the hands when the curse has it as far as it goes, degrees.")]
        [Range(10f, 60f)] public float RelicLeans = 38f;
        [Tooltip("Where the eyes go to hold it and what they look at, from the middle of its foot: to the right of who takes it, up, and away from them, metres.")]
        public Vector3 RelicEyes = new Vector3(0f, 0.3f, -0.62f);
        public Vector3 RelicLookAt = new Vector3(0f, 0.17f, 0f);
        [Tooltip("The flask of holy water as the right hand holds it: the fist at 0, its lip up +Y. Null = none is seen. And what its water looks like.")]
        public GameObject HolyWaterModel;
        public Material HolyWaterDrops;
        [Tooltip("The purse on the belt of someone asleep, in its parts: where its ring hangs at 0, the bag down -Y, +Z away from the body. Put on when a raid begins. Null = none is seen, and the minigame is a dark panel.")]
        public GameObject PurseModel;
        [Tooltip("The dagger that its cord is cut with, as the left hand holds it: the fist at 0, its point up +Y. Null = none is seen.")]
        public GameObject PurseBlade;
        [Tooltip("Where it hangs: how far round the body from straight behind it, degrees, more than 0 to the sleeper's right; and how high the ring is, metres.")]
        public Vector2 PurseAt = new Vector2(-24f, 0.93f);
        [Tooltip("How far it swings to each side while someone tries for it, degrees.")]
        [Range(15f, 45f)] public float PurseSwings = 35f;
        [Tooltip("Where the eyes go to take it and what they look at, from where the ring hangs: to the right of who stands behind the sleeper, up, and away from them, metres.")]
        public Vector3 PurseEyes = new Vector3(0.02f, 0.2f, -0.52f);
        public Vector3 PurseLookAt = new Vector3(0f, -0.15f, 0f);
        [Tooltip("The warded vault's door: a frame with two leaves whose names end in _left and _right, each hinged at its own origin (fitted to 2.6 m tall). Null = a slab.")]
        public GameObject VaultDoorModel;
        public float VaultDoorYaw;
        [Tooltip("Drawn where the vault's leaves were once they swing open: the dark inside. Null repaints copies of the leaves black.")]
        public Material VaultDark;
        [Tooltip("The ward that is burnt into the vault's doors and glows there: a decal of its picture, one metre across. Put on when a raid begins. Null = a glowing disc before the doors.")]
        public Material WardMark;
        [Tooltip("The relic that opens it, as the right hand holds it: the fist at 0, its point up +Y, its broad side to +Z. Its part called \"Heart\" lights up. Null = no hand is seen.")]
        public GameObject HeldRelicModel;
        [Tooltip("How high the middle of the ward is, metres: half-way up the doors' barred windows.")]
        public float WardHeight = 1.4f;
        [Tooltip("Where the eyes go to watch the ward, metres from its middle: right, up, and out from the wood. And how near they come to touch its runes.")]
        public Vector3 WardEyes = new Vector3(0f, 0.05f, 1.14f);
        [Min(0.3f)] public float WardNear = 0.8f;
        [Tooltip("The ward's glow, how brightly a lit rune shines, and the light that each lit rune throws, candela.")]
        public Color WardColor = new Color(0.14f, 0.4f, 1f);
        [Min(0f)] public float WardGlow = 4.5f;
        [Min(0f)] public float WardCandela = 1.7f;
        [Tooltip("The cursed relic on its altar (fitted to 0.3 m tall). Null = a block.")]
        public GameObject RelicIdolModel;
        public float RelicIdolYaw;
        [Tooltip("The glowing ward on the vault's door, and the glowing seal on the alchemist's table. Null = flat coloured discs.")]
        public Material WardSigil;
        public Material SealSigil;
        [Tooltip("The clue note: a written sheet, lying on the floor. Null = a flat block.")]
        public GameObject CluePaper;
        [Tooltip("How long the sheet is, metres.")]
        [Min(0.05f)] public float CluePaperLength = 0.32f;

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
        [Tooltip("The same for a sleeper's purse: nobody has a chalice in one.")]
        public string[] PurseTreasures = { "jeweled_ring", "ruby_brooch", "ancient_coin" };

        [Header("How much room there is in each, cells across and down")]
        public Vector2Int SafeCells = new Vector2Int(5, 3);
        public Vector2Int PurseCells = new Vector2Int(3, 2);
        public Vector2Int TrappedChestCells = new Vector2Int(6, 4);
        public Vector2Int HiddenCells = new Vector2Int(4, 3);
        public Vector2Int SealCells = new Vector2Int(5, 3);
        public Vector2Int SkullsCells = new Vector2Int(5, 3);
        public Vector2Int PuzzleBoxCells = new Vector2Int(4, 2);
        public Vector2Int VaultCells = new Vector2Int(9, 5);
        public Vector2Int AltarCells = new Vector2Int(3, 3);

        /// <summary>What a thing of this kind is worth, gold from and to.</summary>
        public Vector2Int GoldOf(LootKind kind)
        {
            switch (kind)
            {
                case LootKind.Safe: return SafeGold;
                case LootKind.Pickpocket: return PickpocketGold;
                case LootKind.TrappedChest: return TrappedChestGold;
                case LootKind.HiddenMechanism: return HiddenGold;
                case LootKind.AlchemistSeal: return SealGold;
                case LootKind.RitualSkulls: return SkullsGold;
                case LootKind.PuzzleBox: return PuzzleBoxGold;
                case LootKind.RuneVault: return VaultGold;
                case LootKind.CursedRelic: return RelicGold;
                default: return Vector2Int.zero;
            }
        }

        /// <summary>How much room there is in a thing of this kind, cells across and down.</summary>
        public Vector2Int CellsOf(LootKind kind)
        {
            switch (kind)
            {
                case LootKind.Safe: return SafeCells;
                case LootKind.Pickpocket: return PurseCells;
                case LootKind.TrappedChest: return TrappedChestCells;
                case LootKind.HiddenMechanism: return HiddenCells;
                case LootKind.AlchemistSeal: return SealCells;
                case LootKind.RitualSkulls: return SkullsCells;
                case LootKind.PuzzleBox: return PuzzleBoxCells;
                case LootKind.RuneVault: return VaultCells;
                case LootKind.CursedRelic: return AltarCells;
                default: return Vector2Int.one;
            }
        }

        [Header("Strongbox (rogue)")]
        [Tooltip("How many numbers its dial has. The dial of the model is marked with 40.")]
        [Min(10)] public int SafeDialSize = 40;
        [Tooltip("How many numbers open it. The lock of the model has a pin for each of three.")]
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
        [Tooltip("How long it takes to press a place and take the hand back, seconds.")]
        [Min(0f)] public float LatchProbeTime = 0.6f;
        [Tooltip("How near to the catch it has to be pressed, metres.")]
        [Min(0.005f)] public float LatchReach = 0.045f;
        [Tooltip("How each kind of thing is felt. The first whose part a thing has is taken.")]
        public LatchPlace[] LatchPlaces =
        {
            new LatchPlace { Part = "Portrait", On = "Frame", Hint = "The catch is somewhere in the frame. Watch the flame.", Inside = new Vector2(0.025f, 0.025f), Light = 0.5f },
            new LatchPlace { Part = "Tapestry", Hint = "There is a catch somewhere under the cloth. Watch the flame.", Inside = new Vector2(0.1f, 0.1f), Heights = new Vector2(0.95f, 1.95f), Follow = new Vector2(0.5f, 0.55f), Light = 0.45f },
            new LatchPlace { Part = "BookcaseDoor", On = "Books", Hint = "One of these books is the catch. Watch the flame.", Inside = new Vector2(0.06f, 0.03f), Heights = new Vector2(1.08f, 1.76f), Eyes = new Vector3(0.03f, 0.05f, 0.9f), Follow = new Vector2(0.6f, 0.4f) },
            new LatchPlace { Part = "Heap", Hint = "One of these stones holds the others. Watch the flame.", EachGives = true, Slope = 38f, Inside = new Vector2(0.05f, 0.05f), Eyes = new Vector3(0.03f, 0.1f, 0.9f), Follow = new Vector2(0.4f, 0.3f) },
        };

        [Header("Alchemist's seal and ritual skulls (wizard)")]
        [Min(0f)] public float SealFailDamage = 12f;
        [Min(0f)] public float SkullsFailDamage = 10f;

        [Header("Winch and portcullis (fighter)")]
        [Min(1)] public int WinchCranks = 6;
        [Range(0f, 1f)] public float WinchSlip = 0.15f;
        [Range(0.05f, 0.6f)] public float WinchWindow = 0.22f;
        [Min(0.1f)] public float WinchSweeps = 1.3f;
        [Tooltip("Enemies within this many metres hear every crank.")]
        [Min(0f)] public float WinchNoiseRadius = 16f;

        [Header("Warded rune vault (anyone, legendary object)")]
        public int[] VaultRounds = { 4, 5, 6 };
        [Min(0.1f)] public float VaultRuneShowTime = 0.6f;
        [Tooltip("Seconds between two rounds, in which one of the ward's rings breaks.")]
        [Min(0f)] public float VaultRoundPause = 1.7f;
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
        [Tooltip("The spark's picture, shining. Null = a small ball.")]
        public Material GlintSpark;
        [Tooltip("How far the spark's rays reach across, metres.")]
        [Min(0.02f)] public float GlintSize = 0.3f;

        /// <summary>The tools <paramref name="playerClass"/> takes besides the common ones.</summary>
        public ItemCount[] ToolsFor(PlayerClass playerClass) =>
            playerClass == PlayerClass.Ranger ? RangerTools : playerClass == PlayerClass.Wizard ? WizardTools : new ItemCount[0];
    }
}
