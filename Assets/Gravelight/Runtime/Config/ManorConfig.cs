using System;
using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>A rectangular greybox room. Centre and size are on the ground plane (x east, y = world z north).</summary>
    [Serializable]
    public struct ManorRoom
    {
        public string Name;
        public Vector2 Center;
        public Vector2 Size;

        public ManorRoom(string name, Vector2 center, Vector2 size)
        {
            Name = name;
            Center = center;
            Size = size;
        }
    }

    /// <summary>What a room made of kit pieces is built of: each kind has its own walls and vaults, floor, and piers and ribs.</summary>
    public enum StoneKind
    {
        /// <summary>Old stones with moss between them: the tunnels.</summary>
        Mossy,
        /// <summary>The same over wet cobbles: where the drain comes in.</summary>
        Sewer,
        /// <summary>Red brick, black with soot, over earth: a wine cellar.</summary>
        Brick,
        /// <summary>Squared blocks over flagstones: what a keep stands on.</summary>
        Blocks,
        /// <summary>Grey rubble: a gaol.</summary>
        Rubble,
        /// <summary>Plaster to hold the water, green with damp: a cistern.</summary>
        Plaster,
        /// <summary>Wet stones, black with water: a flooded vault.</summary>
        Drowned,
        /// <summary>Limewashed rubble over earth: a bone house.</summary>
        Limewashed,
        /// <summary>Thin slates in pale mortar over earth: burial galleries.</summary>
        Slates,
        /// <summary>Pale squared stone: a shrine.</summary>
        PaleBlocks,
    }

    /// <summary>One modular kit piece standing on the grid (maps built from a kit, such as the undercity).</summary>
    [Serializable]
    public struct KitTile
    {
        public GameObject Prefab;
        public Vector3 Position;
        public float Yaw;
        public bool Hall;
        public Gravelight.Core.PieceShape Shape;
        [Tooltip("What it is built of.")]
        public StoneKind Stone;

        public KitTile(GameObject prefab, Vector3 position, float yaw, bool hall, Gravelight.Core.PieceShape shape, StoneKind stone = StoneKind.Mossy)
        {
            Prefab = prefab;
            Position = position;
            Yaw = yaw;
            Hall = hall;
            Shape = shape;
            Stone = stone;
        }
    }

    /// <summary>A gap in a wall (x, world z), for a door between rooms or an exit to the outside.</summary>
    [Serializable]
    public struct ManorOpening
    {
        public string Name;
        public Vector2 Position;
        [Min(0.5f)] public float Width;

        public ManorOpening(string name, Vector2 position, float width)
        {
            Name = name;
            Position = position;
            Width = width;
        }
    }

    /// <summary>What is seen behind the gate of an exit (see <see cref="Gravelight.Game.WaysOut"/>).</summary>
    public enum WayOut
    {
        /// <summary>Whatever the map itself has there.</summary>
        None,
        /// <summary>A brick cellar with a ladder up to an open hatch.</summary>
        Hatch,
        /// <summary>A stair that half a vault has fallen on.</summary>
        FallenStair,
        /// <summary>A drain with its bars sawn through.</summary>
        Drain,
        /// <summary>Broad steps up to a door that stands ajar.</summary>
        Steps,
        /// <summary>A back lane with houses across it.</summary>
        Lane,
        /// <summary>A passage with the dead in its walls, and a stair up into the moonlight.</summary>
        Tunnel,
        /// <summary>A churchyard, with the city over its wall.</summary>
        Churchyard,
        /// <summary>A terrace over the roofs of the lower town.</summary>
        Terrace,
    }

    /// <summary>How a room is roofed over on the inside.</summary>
    public enum CeilingStyle
    {
        /// <summary>Rough planks on close-set joists, one beam down the middle: plain rooms.</summary>
        Joists,
        /// <summary>Planks on heavy cross beams; main girders ride the room's pillars: halls.</summary>
        Beams,
        /// <summary>A grid of deep wooden coffers: rich rooms.</summary>
        Coffered,
        /// <summary>Pale plaster panels in a dark timber grid: show rooms.</summary>
        Plaster,
        /// <summary>A stone barrel vault along the room's length, with transverse ribs: cellars, crypts.</summary>
        Barrel,
        /// <summary>Two crossing stone barrels with ribs on the groins and a boss: chapels.</summary>
        Groin,
    }

    /// <summary>The ceiling of one room (by name). Rooms without one get <see cref="ManorConfig.DefaultCeiling"/>.</summary>
    [Serializable]
    public struct RoomCeiling
    {
        public string Room;
        public CeilingStyle Style;
        [Tooltip("Vaults: how far the crown rises above the springing, metres. Timber: ignored.")]
        [Min(0f)] public float Rise;
        [Tooltip("Gap between beams, joists, coffer ribs or vault ribs, metres.")]
        [Min(0.3f)] public float Spacing;

        public RoomCeiling(string room, CeilingStyle style, float rise, float spacing)
        {
            Room = room;
            Style = style;
            Rise = rise;
            Spacing = spacing;
        }
    }

    /// <summary>A room under a stone vault, built of stone from the floor up.</summary>
    [Serializable]
    public struct StoneRoom
    {
        public string Room;
        [Tooltip("The pale stone of a chapel instead of the dark stone of cellars.")]
        public bool Pale;

        public StoneRoom(string room, bool pale)
        {
            Room = room;
            Pale = pale;
        }
    }

    /// <summary>
    /// Layout of the greybox Ashford Manor (brief Reference D, first pass): rooms, the doors
    /// between them, the four candidate exits (RaidConfig.OpenExitCount are open each raid),
    /// chests, pillars and bandit groups. Encounters stay at 1-3 bandits per room.
    /// </summary>
    [CreateAssetMenu(menuName = "Gravelight/Manor Config", fileName = "ManorConfig")]
    public sealed class ManorConfig : ScriptableObject
    {
        [Header("Structure")]
        [Min(1f)] public float WallHeight = 4.5f;
        [Min(0.1f)] public float WallThickness = 0.5f;
        [Tooltip("How far inside a room's edge the face of its walls stands, metres: what hangs on them is placed by it. Less than 0 = half the walls' thickness, for walls that stand on the line between two rooms.")]
        public float WallFace = -1f;
        /// <summary>How far inside a room's edge the face of its walls stands, metres.</summary>
        public float WallInset => WallFace >= 0f ? WallFace : WallThickness * 0.5f;
        [Tooltip("A townhouse: lime-plastered walls with an oak frame (posts, rails, door frames), board floors, cobbles in rooms open to the sky. Off = the dungeon kit's bricks.")]
        public bool TimberFramed = true;
        [Tooltip("Height of a doorway's head; the wall above it is filled in. Metres.")]
        [Min(2f)] public float DoorHeight = 2.5f;
        [Tooltip("Gap between the frame's upright posts, metres.")]
        [Min(0.8f)] public float StudSpacing = 1.6f;
        [Tooltip("Rooms of a townhouse with walls, door frames and floors of stone, as the vaults over them need. Empty = plaster, oak and boards everywhere.")]
        public StoneRoom[] StoneRooms = { new StoneRoom("Crypt", false), new StoneRoom("Chapel", true), new StoneRoom("Treasury", false) };

        /// <summary>Whether a room is built of stone, and then whether of the pale one.</summary>
        public bool IsStone(string room, out bool pale)
        {
            pale = false;
            if (!TimberFramed || StoneRooms == null) return false;
            foreach (StoneRoom s in StoneRooms)
                if (s.Room == room)
                {
                    pale = s.Pale;
                    return true;
                }
            return false;
        }

        public ManorRoom[] Rooms =
        {
            new ManorRoom("Gatehouse", new Vector2(0f, -36f), new Vector2(12f, 12f)),
            new ManorRoom("Great Hall", new Vector2(0f, -18f), new Vector2(24f, 24f)),
            new ManorRoom("Portrait Gallery", new Vector2(22f, -22f), new Vector2(20f, 8f)),
            new ManorRoom("Library", new Vector2(22f, -10f), new Vector2(20f, 16f)),
            new ManorRoom("Servants' Wing", new Vector2(-22f, -20f), new Vector2(20f, 12f)),
            new ManorRoom("Crypt", new Vector2(-22f, -6f), new Vector2(20f, 16f)),
            new ManorRoom("Chapel", new Vector2(0f, 2f), new Vector2(16f, 16f)),
            new ManorRoom("Treasury", new Vector2(20f, 6f), new Vector2(16f, 16f)),
        };

        [Tooltip("When above zero, every door, postern, exit and the portcullis is this wide instead of its own width "
                 + "(set by the map builder when the walls are clad with a kit whose doorway has one size).")]
        [Min(0f)] public float UniformOpeningWidth;

        /// <summary>How wide an opening is cut: <see cref="UniformOpeningWidth"/> when set, else its own width.</summary>
        public float WidthOf(ManorOpening opening) => UniformOpeningWidth > 0f ? UniformOpeningWidth : opening.Width;

        /// <summary>How wide the portcullis doorway is.</summary>
        public float PortcullisOpening => UniformOpeningWidth > 0f ? UniformOpeningWidth : PortcullisWidth;

        public ManorOpening[] Doors =
        {
            new ManorOpening("Gatehouse - Great Hall", new Vector2(0f, -30f), 3f),
            new ManorOpening("Great Hall - Gallery", new Vector2(12f, -22f), 2.5f),
            new ManorOpening("Gallery - Library", new Vector2(26f, -18f), 2.5f),
            new ManorOpening("Great Hall - Library", new Vector2(12f, -10f), 2.5f),
            new ManorOpening("Great Hall - Servants' Wing", new Vector2(-12f, -20f), 2.5f),
            new ManorOpening("Servants' Wing - Crypt", new Vector2(-26f, -14f), 2.5f),
            new ManorOpening("Great Hall - Chapel", new Vector2(0f, -6f), 3f),
            new ManorOpening("Library - Treasury", new Vector2(20f, -2f), 2.5f),
        };

        [Tooltip("Candidate exits on outer walls. RaidConfig.OpenExitCount of them, picked at random, are open each raid.")]
        public ManorOpening[] Exits =
        {
            new ManorOpening("Servants' Gate", new Vector2(-32f, -20f), 2.2f),
            new ManorOpening("Crypt Tunnel", new Vector2(-32f, -4f), 2.2f),
            new ManorOpening("Chapel Door", new Vector2(0f, 10f), 2.2f),
            new ManorOpening("Gallery Window", new Vector2(32f, -22f), 2.2f),
        };
        /// <summary>What lies behind the manor's own exits, in their order.</summary>
        public static WayOut[] OutOfTheManor => new[] { WayOut.Lane, WayOut.Tunnel, WayOut.Churchyard, WayOut.Terrace };
        [Tooltip("What is seen behind the gate of each exit, in the order of Exits. Empty = what the map itself has there.")]
        public WayOut[] WaysOut = new WayOut[0];

        [Header("Contents")]
        [Tooltip("Kit pieces that make up the structure. Empty = walls and a floor are generated from the rooms (the manor).")]
        public KitTile[] KitTiles = new KitTile[0];
        [Tooltip("Straight tunnel pieces are squeezed by this (across, up, along) so their surfaces never lie exactly on a room's at a doorway, which flickers.")]
        public Vector3 KitHallSeamScale = new Vector3(0.985f, 0.992f, 1f);
        [Tooltip("Tunnel pieces sit this much higher than rooms, metres, so thresholds do not flicker against floors.")]
        [Min(0f)] public float KitHallLift = 0.004f;
        [Tooltip("On a kit map, enemies are moved to the nearest spot with this much clear space around them, metres.")]
        [Min(0.3f)] public float KitSpawnClearance = 0.9f;
        [Tooltip("Rooms (by name) that get no wall torches, such as tunnels.")]
        public string[] UnlitRooms = new string[0];

        public Vector2[] Pillars = { new Vector2(-6f, -22f), new Vector2(6f, -22f), new Vector2(-6f, -12f), new Vector2(6f, -12f) };
        public Vector3 PillarSize = new Vector3(1.2f, 4.5f, 1.2f);

        [Header("Ceilings (rooms open to the sky get none; kit maps keep their own)")]
        [Tooltip("Each room's ceiling, chosen to suit what the room is.")]
        public RoomCeiling[] Ceilings =
        {
            new RoomCeiling("Great Hall", CeilingStyle.Beams, 0f, 2f),
            new RoomCeiling("Portrait Gallery", CeilingStyle.Plaster, 0f, 1.6f),
            new RoomCeiling("Library", CeilingStyle.Coffered, 0f, 1.6f),
            new RoomCeiling("Servants' Wing", CeilingStyle.Joists, 0f, 0.7f),
            new RoomCeiling("Crypt", CeilingStyle.Barrel, 2.2f, 2.6f),
            new RoomCeiling("Chapel", CeilingStyle.Groin, 2.4f, 0f),
            new RoomCeiling("Treasury", CeilingStyle.Barrel, 1.5f, 1.6f),
        };
        [Tooltip("The ceiling of any room not listed above.")]
        public RoomCeiling DefaultCeiling = new RoomCeiling("", CeilingStyle.Joists, 0f, 0.7f);
        [Tooltip("Height the ceiling starts at when the walls are clad with the kit: the top of the kit wall's curved brick, metres.")]
        [Min(1f)] public float KitCeilingSpring = 4.6f;
        [Tooltip("How round a vault's arch is: 0.2 is a shallow segment, 1 a half ellipse.")]
        [Range(0.1f, 1f)] public float VaultFullness = 0.6f;

        /// <summary>The ceiling for <paramref name="room"/>: its own entry, or the default.</summary>
        public RoomCeiling CeilingFor(string room)
        {
            if (Ceilings != null)
                foreach (RoomCeiling c in Ceilings)
                    if (c.Room == room) return c;
            RoomCeiling d = DefaultCeiling;
            d.Room = room;
            return d;
        }

        public ChestSpot[] Chests =
        {
            new ChestSpot(new Vector3(-4.5f, 0f, -41.2f), 0f),
            new ChestSpot(new Vector3(-11.3f, 0f, -28f), 90f),
            new ChestSpot(new Vector3(31.3f, 0f, -24.8f), -90f),
            new ChestSpot(new Vector3(30f, 0f, -2.7f), 180f),
            new ChestSpot(new Vector3(-20f, 0f, -25.3f), 0f),
            new ChestSpot(new Vector3(-14f, 0f, 1.3f), 180f),
            new ChestSpot(new Vector3(6f, 0f, 9.3f), 180f),
            new ChestSpot(new Vector3(16f, 0f, 13.3f), 180f),
            new ChestSpot(new Vector3(24f, 0f, 13.3f), 180f),
        };

        [Tooltip("Bandit start positions. Keep each room to 1-3 (the brief's fair fight).")]
        public Vector3[] Bandits =
        {
            new Vector3(2f, 0f, -33f),
            new Vector3(-5f, 0f, -16f), new Vector3(5f, 0f, -16f),
            new Vector3(24f, 0f, -22f), new Vector3(28f, 0f, -21f),
            new Vector3(22f, 0f, -8f),
            new Vector3(-24f, 0f, -18f), new Vector3(-20f, 0f, -22f), new Vector3(-27f, 0f, -22f),
            new Vector3(-22f, 0f, -6f), new Vector3(-18f, 0f, -2f),
            new Vector3(-3f, 0f, 4f), new Vector3(3f, 0f, 4f),
            new Vector3(17f, 0f, 8f), new Vector3(21f, 0f, 10f), new Vector3(25f, 0f, 6f),
        };

        [Header("Loot interactions (build step 4)")]
        [Tooltip("No room holds two interactions locked to the same class (LootRules.SameClassClashes); the map builder puts these defaults back if it does.")]
        public LootSpot[] LootSpots =
        {
            new LootSpot(LootKind.Safe, "Strongbox", new Vector3(20f, 0f, -18.7f), 180f),                 // gallery (the sleeper is the servants' wing's)
            new LootSpot(LootKind.Pickpocket, "Sleeping servant", Vector3.zero, 0f),
            new LootSpot(LootKind.TrappedChest, "Trapped coffer", new Vector3(12.92f, 0f, 6f), 90f),     // treasury (its lid swings back: it needs the room behind it)
            new LootSpot(LootKind.HiddenMechanism, "Portrait", new Vector3(17f, 0f, -25.6f), 0f),        // gallery
            new LootSpot(LootKind.HiddenMechanism, "Nailed portrait", new Vector3(6.75f, 0f, -6.4f), 180f, true),   // great hall, between two uprights: the hole behind it needs the room
            new LootSpot(LootKind.HiddenMechanism, "Bookshelf", new Vector3(31.6f, 0f, -10f), -90f),     // library
            new LootSpot(LootKind.AlchemistSeal, "Alchemist's seal", new Vector3(-28f, 0f, 1.6f), 180f, false, new Vector3(-15f, 0f, -12f)),   // crypt
            new LootSpot(LootKind.RitualSkulls, "Ritual skulls", new Vector3(7.15f, 0f, 2.7f), -90f, false, new Vector3(-30f, 0f, -2f)),       // chapel, beside the last pew
            new LootSpot(LootKind.PuzzleBox, "Puzzle box", new Vector3(-9f, 0f, -8f), 0f),
            new LootSpot(LootKind.Winch, "Winch", new Vector3(23.5f, 0f, -3.2f), 180f),
            new LootSpot(LootKind.RuneVault, "Warded vault", new Vector3(20f, 0f, 13.4f), 180f),
            new LootSpot(LootKind.CursedRelic, "Cursed relic", new Vector3(-4f, 0f, 8.6f), 180f),
        };
        /// <summary>Raised whenever the default loot spots above change.</summary>
        public const int LootSpotsVersion = 4;
        [Tooltip("The map builder puts the default loot spots back when this is behind ManorConfig.LootSpotsVersion.")]
        public int LootVersion;
        [Tooltip("Indices into Bandits that start asleep (pickpocketing victims, in LootSpots order).")]
        public int[] SleepingBandits = { 6 };
        [Tooltip("The doorway the winch's portcullis closes (on a wall running along x).")]
        public Vector3 PortcullisDoor = new Vector3(20f, 0f, -2f);
        [Min(0.5f)] public float PortcullisWidth = 2.5f;

        [Header("Room dressing (barrels and crates; built only when the prop models exist)")]
        [Tooltip("Treasure items lying in the open. They rest on whatever is under them (a crate, the floor).")]
        public TreasureSpot[] TreasureSpots =
        {
            new TreasureSpot("gold_candlestick", new Vector3(-5.0f, 0f, -31.0f), 0f),     // gatehouse crate
            new TreasureSpot("silver_goblet", new Vector3(10.6f, 0f, -7.2f), 30f),        // great hall crate
            new TreasureSpot("pewter_tankard", new Vector3(-30.6f, 0f, -24.9f), 0f),      // servants' wing crate
            new TreasureSpot("illuminated_book", new Vector3(13.2f, 0f, -16.8f), 25f),    // library crate
            new TreasureSpot("golden_idol", new Vector3(13.0f, 0f, 12.9f), 0f),           // treasury crates
            new TreasureSpot("pearl_necklace", new Vector3(13.2f, 0f, 11.6f), 0f),
        };

        [Tooltip("Furniture and decor, by catalogue id (PropModels.Decor). The map builder puts the defaults back when DecorVersion is behind ManorDecor.Version.")]
        public DecorSpot[] Decor = ManorDecor.Default();
        [Tooltip("Which set of default decor this layout holds.")]
        public int DecorVersion = ManorDecor.Version;
        [Tooltip("Water that stands on the floors (drawn with the decor catalogue's Water).")]
        public PuddleSpot[] Puddles = new PuddleSpot[0];

        public DressingSpot[] Dressing =
        {
            new DressingSpot(DressingKind.Barrel, new Vector3(5.0f, 0f, -41.0f), 0f),      // gatehouse
            new DressingSpot(DressingKind.Barrel, new Vector3(4.1f, 0f, -41.2f), 40f),
            new DressingSpot(DressingKind.Crate, new Vector3(-5.0f, 0f, -31.0f), 15f),
            new DressingSpot(DressingKind.Barrel, new Vector3(-10.9f, 0f, -7.1f), 0f),     // great hall (north-west corner, clear of the chest)
            new DressingSpot(DressingKind.Barrel, new Vector3(-10.0f, 0f, -7.0f), 70f),
            new DressingSpot(DressingKind.Crate, new Vector3(10.6f, 0f, -7.2f), 20f),
            new DressingSpot(DressingKind.Barrel, new Vector3(-13.0f, 0f, -15.0f), 0f),    // servants' wing
            new DressingSpot(DressingKind.Crate, new Vector3(-30.6f, 0f, -24.9f), -10f),
            new DressingSpot(DressingKind.Crate, new Vector3(13.2f, 0f, -16.8f), 10f),     // library
            new DressingSpot(DressingKind.Barrel, new Vector3(30.8f, 0f, -16.9f), 0f),
            new DressingSpot(DressingKind.Barrel, new Vector3(-13.0f, 0f, -12.8f), 30f),   // crypt
            new DressingSpot(DressingKind.Barrel, new Vector3(-7.0f, 0f, 9.0f), 0f),       // chapel
            new DressingSpot(DressingKind.Crate, new Vector3(13.0f, 0f, 12.9f), 5f),       // treasury
            new DressingSpot(DressingKind.Crate, new Vector3(13.2f, 0f, 11.6f), 80f),
            new DressingSpot(DressingKind.Barrel, new Vector3(26.9f, 0f, -0.9f), 0f),
        };

        [Header("Locked postern doors (anyone with a lockpick)")]
        [Tooltip("Doorways closed by a locked door that any class can pick. The postern is the way into the treasury "
                 + "(and its warded vault) for everyone who cannot work the fighter's winch.")]
        public ManorOpening[] PosternDoors = { new ManorOpening("Library - Treasury postern", new Vector2(14.5f, -2f), 1.6f) };
        [Tooltip("The lock on every postern door.")]
        public Gravelight.Core.LockTier PosternTier = Gravelight.Core.LockTier.Master;

        /// <summary>Every doorway between rooms: the open doors, then the postern doors.</summary>
        public ManorOpening[] AllDoors()
        {
            int posterns = PosternDoors != null ? PosternDoors.Length : 0;
            var all = new ManorOpening[Doors.Length + posterns];
            Doors.CopyTo(all, 0);
            if (posterns > 0) PosternDoors.CopyTo(all, Doors.Length);
            return all;
        }

        [Tooltip("The type of each entry in Bandits (same order). Missing entries are bandits; None leaves a spawn empty.")]
        public EnemyKind[] BanditKinds =
        {
            EnemyKind.Hound,                                         // gatehouse
            EnemyKind.Bandit, EnemyKind.Bandit,                      // great hall
            EnemyKind.Cultist, EnemyKind.Bandit,                     // portrait gallery
            EnemyKind.Cultist,                                       // library
            EnemyKind.Bandit, EnemyKind.Bandit, EnemyKind.Bandit,    // servants' wing (the first sleeps)
            EnemyKind.Ghoul, EnemyKind.Skeleton,                     // crypt
            EnemyKind.Cultist, EnemyKind.Skeleton,                   // chapel
            EnemyKind.GraveKnight, EnemyKind.None, EnemyKind.None,   // treasury: a one-on-one duel
        };

        [Tooltip("Where the hunters wait, unseen, until the bells toll (build step 7).")]
        public Vector3[] HunterSpawns = { new Vector3(-3f, 0f, -38f), new Vector3(3f, 0f, -38f) };
        [Tooltip("The type of every hunter.")]
        public EnemyKind HunterKind = EnemyKind.Hound;

        [Header("Player")]
        public Vector3 PlayerSpawn = new Vector3(0f, 0f, -40f);
        public float PlayerYaw = 0f;
        [Tooltip("Where the B debug key spawns extra bandits (relative to nothing: world positions).")]
        public Vector3[] ExtraBanditSpawns = { new Vector3(-9f, 0f, -26f), new Vector3(9f, 0f, -26f) };

        [Header("Enemy steering")]
        [Tooltip("How close to a door an enemy gets before it aims through it.")]
        [Min(0.2f)] public float DoorPassThroughDistance = 1.2f;
        [Tooltip("How far past a door the through-point is.")]
        [Min(0.5f)] public float DoorExitDepth = 2f;

        [Header("Greybox colours")]
        public Color FloorColor = new Color(0.30f, 0.29f, 0.28f);
        public Color WallColor = new Color(0.45f, 0.44f, 0.42f);
        public Color ClosedExitColor = new Color(0.25f, 0.25f, 0.27f);
    }
}
