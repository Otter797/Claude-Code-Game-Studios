using System;
using System.Collections.Generic;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>One item stack the shop sells.</summary>
    [Serializable]
    public struct ItemOffer
    {
        public string ItemId;
        [Min(0)] public int Price;
        [Min(1)] public int Count;

        public ItemOffer(string itemId, int price, int count = 1)
        {
            ItemId = itemId;
            Price = price;
            Count = count;
        }
    }

    /// <summary>What the shop pays for one treasure.</summary>
    [Serializable]
    public struct TreasurePrice
    {
        public string ItemId;
        [Min(0)] public int Price;

        public TreasurePrice(string itemId, int price)
        {
            ItemId = itemId;
            Price = price;
        }
    }

    /// <summary>
    /// The shop between raids (build step 7): prices for tools, ammo and replacement weapons, what
    /// treasure sells for, and the cost of unlocking a skill or perk. Rationale for every number:
    /// design/balance/economy.md.
    /// </summary>
    [CreateAssetMenu(menuName = "Gravelight/Shop Config", fileName = "ShopConfig")]
    public sealed class ShopConfig : ScriptableObject
    {
        [Header("Items")]
        public ItemOffer[] Items =
        {
            new ItemOffer("lockpick", 30, 3),
            new ItemOffer("arrows", 25, 20),
            new ItemOffer("holy_water", 25),
            new ItemOffer("disarm_kit", 40),
            new ItemOffer("pry_bar", 35),
            new ItemOffer("reagents", 30, 3),
            new ItemOffer("ritual_candles", 30, 3),
            new ItemOffer("legendary_relic", 220),
            new ItemOffer("longsword", 80),
            new ItemOffer("daggers", 80),
            new ItemOffer("staff", 80),
            new ItemOffer("longbow", 90),
        };

        [Header("Treasure the shop buys")]
        public TreasurePrice[] Treasures =
        {
            new TreasurePrice("silver_chalice", 60),
            new TreasurePrice("gold_candlestick", 75),
            new TreasurePrice("jeweled_ring", 90),
            new TreasurePrice("ruby_brooch", 110),
            new TreasurePrice("ancient_coin", 50),
        };

        [Header("Unlocks")]
        [Min(0)] public int SkillUnlockPrice = 200;
        [Min(0)] public int PerkUnlockPrice = 150;

        /// <summary>The offer for an item, if the shop sells it.</summary>
        public bool TryGetItem(string itemId, out ItemOffer offer)
        {
            foreach (ItemOffer o in Items)
                if (o.ItemId == itemId)
                {
                    offer = o;
                    return true;
                }
            offer = default;
            return false;
        }

        /// <summary>Treasure prices by item id.</summary>
        public Dictionary<string, int> TreasurePrices()
        {
            var d = new Dictionary<string, int>();
            foreach (TreasurePrice t in Treasures)
                if (!string.IsNullOrEmpty(t.ItemId)) d[t.ItemId] = t.Price;
            return d;
        }

        /// <summary>The Core offer for an item stack.</summary>
        public static ShopOffer ToOffer(ItemOffer o) => new ShopOffer(ShopKind.Item, o.ItemId, o.Price, o.Count);
    }
}
