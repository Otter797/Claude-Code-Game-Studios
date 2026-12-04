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

        public TreasureItem(string itemId, string displayName, float height, PrimitiveType greybox)
        {
            ItemId = itemId;
            DisplayName = displayName;
            Model = null;
            Height = height;
            Greybox = greybox;
        }
    }

    /// <summary>A map the player can raid: its scene and the name shown on the stash screen.</summary>
    [Serializable]
    public struct MapEntry
    {
        public string SceneName;
        public string DisplayName;

        public MapEntry(string sceneName, string displayName)
        {
            SceneName = sceneName;
            DisplayName = displayName;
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

        [Header("Free loot: barrels and loose treasure (designer, 2026-12-03)")]
        [Tooltip("Gold in a barrel that is not empty (min, max inclusive). Kept very low on purpose.")]
        public Vector2Int BarrelGold = new Vector2Int(1, 6);
        [Tooltip("Chance a barrel holds nothing.")]
        [Range(0f, 1f)] public float BarrelEmptyChance = 0.35f;
        [Tooltip("How many loose treasure spots hold their item each raid. 0 = all of them.")]
        [Min(0)] public int ActiveLooseTreasures = 4;
        [Tooltip("A faint glint on each loose treasure so it can be found in the dark, lumens. 0 = none.")]
        [Min(0f)] public float TreasureGlintLumens = 30f;
        public Color TreasureGlintColor = new Color(1f, 0.86f, 0.55f);
        [Tooltip("Every treasure item that can lie in the open. Sale prices are in ShopConfig.")]
        public TreasureItem[] LooseTreasures =
        {
            new TreasureItem("bone_dice", "Bone dice", 0.05f, PrimitiveType.Cube),
            new TreasureItem("pewter_tankard", "Pewter tankard", 0.16f, PrimitiveType.Cylinder),
            new TreasureItem("bronze_bell", "Bronze bell", 0.14f, PrimitiveType.Sphere),
            new TreasureItem("ancient_coin", "Ancient coin", 0.03f, PrimitiveType.Cylinder),
            new TreasureItem("silver_goblet", "Silver goblet", 0.18f, PrimitiveType.Cylinder),
            new TreasureItem("silver_chalice", "Silver chalice", 0.22f, PrimitiveType.Cylinder),
            new TreasureItem("illuminated_book", "Illuminated book", 0.08f, PrimitiveType.Cube),
            new TreasureItem("gold_candlestick", "Gold candlestick", 0.3f, PrimitiveType.Cylinder),
            new TreasureItem("jeweled_ring", "Jeweled ring", 0.03f, PrimitiveType.Sphere),
            new TreasureItem("pearl_necklace", "Pearl necklace", 0.04f, PrimitiveType.Sphere),
            new TreasureItem("ruby_brooch", "Ruby brooch", 0.04f, PrimitiveType.Sphere),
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

        [Header("Exit")]
        public Vector3 ExitPosition = new Vector3(0f, 0f, 11.4f);
        public float ExitYaw = 180f;
        [Tooltip("How many exits are open each raid, picked at random (the brief: two of four).")]
        [Min(1)] public int OpenExitCount = 2;

        [Header("Maps")]
        [Tooltip("Scenes the stash screen can travel between (each must be in Build Settings).")]
        public MapEntry[] Maps =
        {
            new MapEntry("AshfordManorGreybox", "Ashford Manor"),
            new MapEntry("UndercityGreybox", "The Undercity"),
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
