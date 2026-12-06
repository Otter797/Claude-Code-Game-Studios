using System;
using System.Collections.Generic;

namespace Gravelight.Core
{
    /// <summary>One kind of item the player is carrying, as the inventory screen shows it.</summary>
    public readonly struct InventoryEntry
    {
        /// <summary>Creates an entry.</summary>
        public InventoryEntry(string itemId, int count, int unitValue, bool isLoot)
        {
            ItemId = itemId;
            Count = count;
            UnitValue = unitValue;
            IsLoot = isLoot;
        }

        /// <summary>The item's id.</summary>
        public string ItemId { get; }
        /// <summary>How many are carried.</summary>
        public int Count { get; }
        /// <summary>What the shop pays for one (0 = it does not buy it).</summary>
        public int UnitValue { get; }
        /// <summary>True = found this raid; false = gear brought from the stash.</summary>
        public bool IsLoot { get; }
        /// <summary>What the shop pays for all of them.</summary>
        public int TotalValue => Count * UnitValue;
    }

    /// <summary>
    /// Turns what the player carries in a raid into the lists the inventory screen shows.
    /// <example><code>
    /// List&lt;InventoryEntry&gt; loot = InventoryList.Loot(carry, shopConfig.TreasurePrices());
    /// int worth = InventoryList.HaulValue(carry, shopConfig.TreasurePrices());
    /// </code></example>
    /// </summary>
    public static class InventoryList
    {
        /// <summary>The gear brought from the stash, by name order. Gear has no sale value.</summary>
        public static List<InventoryEntry> Gear(RaidCarry carry)
        {
            var list = new List<InventoryEntry>();
            if (carry == null) return list;
            foreach (KeyValuePair<string, int> pair in carry.Gear.Counts)
                if (pair.Value > 0) list.Add(new InventoryEntry(pair.Key, pair.Value, 0, false));
            list.Sort((a, b) => string.CompareOrdinal(a.ItemId, b.ItemId));
            return list;
        }

        /// <summary>The items found this raid, most valuable kind first (ties by name).</summary>
        /// <param name="prices">What the shop pays per item; a missing item is worth 0. May be null.</param>
        public static List<InventoryEntry> Loot(RaidCarry carry, IReadOnlyDictionary<string, int> prices)
        {
            var list = new List<InventoryEntry>();
            if (carry == null) return list;
            foreach (KeyValuePair<string, int> pair in carry.LootItems.Counts)
            {
                if (pair.Value <= 0) continue;
                int price = prices != null && prices.TryGetValue(pair.Key, out int p) ? Math.Max(0, p) : 0;
                list.Add(new InventoryEntry(pair.Key, pair.Value, price, true));
            }
            list.Sort((a, b) => a.UnitValue != b.UnitValue ? b.UnitValue.CompareTo(a.UnitValue) : string.CompareOrdinal(a.ItemId, b.ItemId));
            return list;
        }

        /// <summary>What the raid is worth if the player gets out now: the gold found plus the loot's sale value.</summary>
        public static int HaulValue(RaidCarry carry, IReadOnlyDictionary<string, int> prices)
        {
            if (carry == null) return 0;
            int total = carry.LootGold;
            foreach (InventoryEntry entry in Loot(carry, prices)) total += entry.TotalValue;
            return total;
        }
    }
}
