using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>An item id and a count, for stash and loadout lists in the inspector.</summary>
    [Serializable]
    public struct ItemCount
    {
        public string ItemId;
        [Min(0)] public int Count;

        public ItemCount(string itemId, int count)
        {
            ItemId = itemId;
            Count = count;
        }
    }

    /// <summary>One treasure item that can lie in the open: its id, its name and what it looks like.</summary>
    [Serializable]
    public struct TreasureItem
    {
        public string ItemId;
        public string DisplayName;
        [Tooltip("The real model. Empty = a small gold greybox shape.")]
        public GameObject Model;
        [Tooltip("Height the model (or greybox shape) is fitted to, metres.")]
        [Min(0.02f)] public float Height;
        [Tooltip("Greybox shape used until the model arrives.")]
        public PrimitiveType Greybox;
        [Tooltip("Turns the model before fitting, degrees (x 90 lays an upright book or necklace flat).")]
        public Vector3 ModelTilt;
        [Tooltip("Fit the longest side (not the height) to Height: for things that lie flat.")]
        public bool FitLongestSide;
        [Tooltip("Replaces the model's base colour (its colour texture), keeping its shape detail and shine. Alpha 0 = as imported.")]
        public Color ModelTint;
        [Tooltip("Materials of the model to replace once it is placed (see ModelFit.Swap). Empty = as imported.")]
        public MaterialSwap[] Swaps;
        [Tooltip("How much of the glint's light this one goes without (0 = none, it gets it all). Metal wants it all; wood so close to it is drawn plain white.")]
        [Range(0f, 1f)] public float GlintCut;
        [Tooltip("The picture shown in the inventory. Empty = the item's first letters.")]
        public Sprite Icon;

        public TreasureItem(string itemId, string displayName, float height, PrimitiveType greybox)
        {
            ItemId = itemId;
            DisplayName = displayName;
            Model = null;
            Height = height;
            Greybox = greybox;
            ModelTilt = Vector3.zero;
            FitLongestSide = false;
            ModelTint = new Color(0f, 0f, 0f, 0f);
            Swaps = null;
            GlintCut = 0f;
            Icon = null;
        }
    }

    /// <summary>The inventory picture of an item that is not a loose treasure (gear, relics): a photo of its model.</summary>
    [Serializable]
    public struct ItemIcon
    {
        public string ItemId;
        public Sprite Icon;
        [Tooltip("The item's model, shown turning in the lobby. Empty = no showcase for it.")]
        public GameObject Model;
    }

    /// <summary>How many inventory cells an item takes, across and down. Items not listed take one.</summary>
    [Serializable]
    public struct ItemSize
    {
        public string ItemId;
        [Min(1)] public int Width;
        [Min(1)] public int Height;

        public ItemSize(string itemId, int width, int height)
        {
            ItemId = itemId;
            Width = width;
            Height = height;
        }
    }

    /// <summary>A map the player can raid: its scene, what the menus say and show of it, and where in it the player's figure stands behind them.</summary>
    [Serializable]
    public struct MapEntry
    {
        public string SceneName;
        public string DisplayName;
        [Tooltip("One line about the place, under its name.")]
        public string Line;
        [Tooltip("The picture on its card. Empty = none.")]
        public Sprite Picture;
        [Tooltip("Where the player's figure stands behind the menus while they are at this map.")]
        public Vector3 FigureAt;
        [Tooltip("Which way from there the menus look at them from. Zero = no figure here: the menus stand on plain dark.")]
        public Vector3 FigureFaces;

        public MapEntry(string sceneName, string displayName, string line = "", Vector3 figureAt = default, Vector3 figureFaces = default)
        {
            SceneName = sceneName;
            DisplayName = displayName;
            Line = line;
            Picture = null;
            FigureAt = figureAt;
            FigureFaces = figureFaces;
        }
    }

    /// <summary>A locked chest's place in the room.</summary>
    [Serializable]
    public struct ChestSpot
    {
        public Vector3 Position;
        [Tooltip("Degrees around Y. The lid faces local +Z.")]
        public float Yaw;

        public ChestSpot(Vector3 position, float yaw)
        {
            Position = position;
            Yaw = yaw;
        }
    }

    /// <summary>
    /// Tuning for the step-2 raid loop in the greybox room: the stash, the loadout taken
    /// into a raid, locked chests and their loot, and the exit.
    /// </summary>
    [CreateAssetMenu(menuName = "Gravelight/Raid Config", fileName = "RaidConfig")]
    public sealed class RaidConfig : ScriptableObject
    {
        [Header("Items")]
        public string LongswordId = "longsword";
        public string LockpickId = "lockpick";

        [Header("Stash")]
        [Tooltip("What a brand-new (or reset) stash holds.")]
        public ItemCount[] StarterItems = { new ItemCount("longsword", 3), new ItemCount("lockpick", 9) };
        [Tooltip("Gold a new (or reset) stash starts with, so the shop matters on the first visit (designer, 2026-11-30).")]
        [Min(0)] public int StarterGold = 150;
        [Tooltip("Saved under Application.persistentDataPath.")]
        public string StashFileName = "gravelight-stash.json";

        [Header("Loadout")]
        [Tooltip("Taken out of the stash when a raid starts. Lost on death, returned on extract.")]
        public ItemCount[] Loadout = { new ItemCount("longsword", 1), new ItemCount("lockpick", 3) };

        [Header("Armour")]
        [Tooltip("The armour there is to wear. Null = none.")]
        public ArmourConfig Armour;

        [Header("Chests")]
        public ChestSpot[] Chests =
        {
            new ChestSpot(new Vector3(-10.6f, 0f, 9.5f), 90f),
            new ChestSpot(new Vector3(10.6f, 0f, -10.5f), -90f),
            new ChestSpot(new Vector3(10.6f, 0f, 6f), -90f),
        };
        [Tooltip("Gold in each chest (min, max inclusive).")]
        public Vector2Int ChestGold = new Vector2Int(25, 70);
        [Tooltip("Chance a chest also holds a treasure item.")]
        [Range(0f, 1f)] public float TreasureChance = 0.35f;
        public string[] TreasureItems = { "silver_chalice", "jeweled_ring", "gold_candlestick" };

        [Header("What is found, and looking through it")]
        [Tooltip("How much room there is in a chest, cells across and down.")]
        public Vector2Int ChestCells = new Vector2Int(6, 4);
        [Tooltip("How much room there is on the floor before the player, for what is put down, cells across and down.")]
        public Vector2Int FloorCells = new Vector2Int(9, 6);
        [Tooltip("The part of a hoard's gold that is made into things worth as much, between these two. The rest lies there in coins.")]
        public Vector2 FindsShare = new Vector2(0.25f, 0.85f);
        [Tooltip("So many things are made of it at most.")]
        [Min(0)] public int MostFinds = 5;
        [Tooltip("Chance that something useful lies in a chest as well.")]
        [Range(0f, 1f)] public float SupplyChance = 0.2f;
        [Tooltip("What that can be, and how many of it at most.")]
        public ItemCount[] Supplies =
        {
            new ItemCount("lockpick", 2), new ItemCount("arrows", 6), new ItemCount("holy_water", 1), new ItemCount("ritual_candles", 1),
            new ItemCount("reagents", 1), new ItemCount("disarm_kit", 1),
        };
        [Tooltip("Seconds from one thing in it coming to light to the next.")]
        [Min(0f)] public float SearchSeconds = 0.35f;
        [Tooltip("Seconds in which a lid or a door is seen to open before what is behind it is looked through.")]
        [Min(0f)] public float LidOpens = 0.7f;
        [Tooltip("The sack in which things lie that were put down on the floor. Null = a round heap.")]
        public GameObject SackModel;
        [Tooltip("How high it is, and how far before the player it is put, metres.")]
        [Min(0.05f)] public float SackHeight = 0.32f;
        [Min(0.3f)] public float SackAhead = 0.75f;

        [Header("Free loot: barrels and loose treasure (designer, 2026-12-03)")]
        [Tooltip("Gold in a barrel that is not empty (min, max inclusive). Kept very low on purpose.")]
        public Vector2Int BarrelGold = new Vector2Int(1, 6);
        [Tooltip("Chance a barrel holds nothing.")]
        [Range(0f, 1f)] public float BarrelEmptyChance = 0.35f;
        [Tooltip("How many loose treasure spots hold their item each raid. 0 = all of them.")]
        [Min(0)] public int ActiveLooseTreasures = 4;
        [Tooltip("A faint glint on each loose treasure so it can be found in the dark. 0 = none. Drawn as candela, as all the game's lights are: 30 lit the ground under it like sunlight.")]
        [Min(0f)] public float TreasureGlintLumens = 10f;
        public Color TreasureGlintColor = new Color(1f, 0.86f, 0.55f);
        [Tooltip("Every treasure item that can lie in the open. Sale prices are in ShopConfig.")]
        public TreasureItem[] LooseTreasures =
        {
            new TreasureItem("bone_dice", "Bone dice", 0.05f, PrimitiveType.Cube),
            new TreasureItem("pewter_tankard", "Iron-bound tankard", 0.16f, PrimitiveType.Cylinder),
            new TreasureItem("bronze_bell", "Bronze bell", 0.14f, PrimitiveType.Sphere),
            new TreasureItem("ancient_coin", "Ancient coin", 0.03f, PrimitiveType.Cylinder),
            new TreasureItem("silver_goblet", "Silver goblet", 0.18f, PrimitiveType.Cylinder),
            new TreasureItem("silver_chalice", "Silver chalice", 0.22f, PrimitiveType.Cylinder),
            new TreasureItem("illuminated_book", "Illuminated book", 0.08f, PrimitiveType.Cube),
            new TreasureItem("gold_candlestick", "Gold candlestick", 0.3f, PrimitiveType.Cylinder),
            new TreasureItem("jeweled_ring", "Jeweled ring", 0.03f, PrimitiveType.Sphere),
            new TreasureItem("pearl_necklace", "Pearl necklace", 0.04f, PrimitiveType.Sphere),
            new TreasureItem("ruby_brooch", "Sapphire brooch", 0.04f, PrimitiveType.Sphere),
            new TreasureItem("golden_idol", "Golden idol", 0.26f, PrimitiveType.Capsule),
        };

        /// <summary>The loose treasure entry for an item id, or null when it is not in the list.</summary>
        public TreasureItem? LooseTreasure(string itemId)
        {
            if (LooseTreasures != null)
                foreach (TreasureItem t in LooseTreasures)
                    if (t.ItemId == itemId) return t;
            return null;
        }

        [Tooltip("Inventory pictures of gear and relics, by item id. Filled from Icons/Items by Gravelight > Models > Fill Empty Slots.")]
        public ItemIcon[] ItemIcons = { };

        [Header("Inventory grids")]
        [Tooltip("Cells each item takes in the bag and the stash while it stands upright. Unlisted items take 1 x 1. In the stash, and of supplies in the bag too, all of a kind are one block; in a raid every treasure has its own.")]
        public ItemSize[] ItemSizes =
        {
            new ItemSize("longsword", 4, 1),
            new ItemSize("staff", 4, 1),
            new ItemSize("longbow", 4, 1),
            new ItemSize("arrows", 3, 1),
            new ItemSize("pry_bar", 3, 1),
            new ItemSize("daggers", 2, 1),
            new ItemSize("disarm_kit", 2, 1),
            new ItemSize("lockpick", 2, 1),
            new ItemSize("pearl_necklace", 2, 1),
            new ItemSize("silver_goblet", 1, 2),
            new ItemSize("silver_chalice", 1, 2),
            new ItemSize("bronze_bell", 1, 2),
            new ItemSize("pewter_tankard", 2, 2),
            new ItemSize("gold_candlestick", 2, 2),
            new ItemSize("illuminated_book", 2, 2),
            new ItemSize("cursed_relic", 2, 2),
            new ItemSize("golden_idol", 2, 3),
            new ItemSize("leather_cap", 2, 2),
            new ItemSize("leather_jerkin", 2, 3),
            new ItemSize("leather_gloves", 2, 2),
            new ItemSize("leather_boots", 2, 2),
            new ItemSize("mail_coif", 2, 2),
            new ItemSize("mail_hauberk", 2, 3),
            new ItemSize("mail_gauntlets", 2, 2),
            new ItemSize("mail_chausses", 2, 2),
            new ItemSize("great_helm", 2, 2),
            new ItemSize("steel_cuirass", 2, 3),
            new ItemSize("steel_gauntlets", 2, 2),
            new ItemSize("steel_greaves", 2, 2),
        };
        [Tooltip("The bag taken into a raid, in cells. A new kind of item is refused when its block no longer fits.")]
        [Min(1)] public int BagColumns = 9;
        [Min(1)] public int BagRows = 5;
        [Tooltip("The stash grid on screen, in cells. It never refuses loot; what does not fit is listed under it.")]
        [Min(1)] public int StashColumns = 12;
        [Min(1)] public int StashRows = 14;

        /// <summary>The cells an item's block takes (1 x 1 when it is not listed).</summary>
        public void SizeOf(string itemId, out int width, out int height)
        {
            width = height = 1;
            if (ItemSizes == null || string.IsNullOrEmpty(itemId)) return;
            foreach (ItemSize s in ItemSizes)
            {
                if (s.ItemId != itemId) continue;
                width = Mathf.Max(1, s.Width);
                height = Mathf.Max(1, s.Height);
                return;
            }
        }

        /// <summary>The model of a gear item (for the lobby showcase), or null.</summary>
        public GameObject ModelFor(string itemId)
        {
            if (ItemIcons != null && !string.IsNullOrEmpty(itemId))
                foreach (ItemIcon i in ItemIcons)
                    if (i.ItemId == itemId && i.Model != null) return i.Model;
            return null;
        }

        /// <summary>The inventory picture for an item id (a treasure's own, else from <see cref="ItemIcons"/>), or null.</summary>
        public Sprite IconFor(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            if (LooseTreasures != null)
                foreach (TreasureItem t in LooseTreasures)
                    if (t.ItemId == itemId && t.Icon != null) return t.Icon;
            if (ItemIcons != null)
                foreach (ItemIcon i in ItemIcons)
                    if (i.ItemId == itemId && i.Icon != null) return i.Icon;
            return null;
        }

        [Header("Exit")]
        public Vector3 ExitPosition = new Vector3(0f, 0f, 11.4f);
        public float ExitYaw = 180f;
        [Tooltip("How many exits are open each raid, picked at random (the brief: two of four).")]
        [Min(1)] public int OpenExitCount = 2;

        [Header("Maps")]
        [Tooltip("Scenes the stash screen can travel between (each must be in Build Settings).")]
        public MapEntry[] Maps =
        {
            new MapEntry("AshfordManorGreybox", "Ashford Manor", "A townhouse with something under the crypt. Knights, cultists, hounds.",
                new Vector3(-30f, 0f, -6.7f), Vector3.right),
            new MapEntry("UndercityGreybox", "The Catacombs", "Bones, drowned vaults, smugglers. No daylight anywhere.",
                new Vector3(47.3f, 0f, 4f), Vector3.back),
        };

        [Header("Randomized raids (build step 7)")]
        [Tooltip("How many chest spots hold a chest each raid. 0 = all of them.")]
        [Min(0)] public int ActiveChests = 6;
        [Tooltip("Chance each enemy turns up (sleepers and the Grave Knight always do).")]
        [Range(0f, 1f)] public float EnemyChance = 0.75f;
        [Tooltip("Every room keeps at least this many of its enemies.")]
        [Min(0)] public int MinEnemiesPerRoom = 1;
        [Tooltip("Enemies stand up to this far from their usual spot, metres.")]
        [Min(0f)] public float EnemyJitter = 1.5f;
        [Tooltip("Seconds into a raid when the bells toll and the hunters are let loose. 0 = never.")]
        [Min(0f)] public float BellTime = 900f;
        [Tooltip("Seconds F must be held at the exit to extract. Taking a hit resets it.")]
        [Min(0f)] public float ExtractHoldTime = 3f;

        [Header("Interaction")]
        [Tooltip("Metres from the eyes to an interactable's centre.")]
        [Min(0.5f)] public float InteractRange = 2.4f;
        [Tooltip("Half-angle of the view cone an interactable must be inside, degrees.")]
        [Range(5f, 90f)] public float InteractMaxAngle = 35f;

        [Header("Greybox colours")]
        public Color ChestColor = new Color(0.36f, 0.24f, 0.14f);
        public Color GoldColor = new Color(1f, 0.78f, 0.25f);
        public Color ExitColor = new Color(0.35f, 0.85f, 0.5f);

        /// <summary>The loadout as a dictionary for <see cref="Core.RaidResolver.TryStartRaid"/>.</summary>
        public Dictionary<string, int> LoadoutDictionary()
        {
            var result = new Dictionary<string, int>();
            foreach (ItemCount item in Loadout)
            {
                if (string.IsNullOrEmpty(item.ItemId) || item.Count <= 0) continue;
                result.TryGetValue(item.ItemId, out int existing);
                result[item.ItemId] = existing + item.Count;
            }
            return result;
        }
    }
}
