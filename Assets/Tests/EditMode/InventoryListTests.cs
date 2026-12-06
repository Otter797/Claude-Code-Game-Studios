using System.Collections.Generic;
using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    /// <summary>What the inventory screen lists from the things carried in a raid.</summary>
    public sealed class InventoryListTests
    {
        private const int ChalicePrice = 60, DicePrice = 8, IdolPrice = 140;
        private static readonly Dictionary<string, int> Prices = new Dictionary<string, int>
        {
            { "silver_chalice", ChalicePrice }, { "bone_dice", DicePrice }, { "golden_idol", IdolPrice },
        };

        private static RaidCarry Carry()
        {
            var carry = new RaidCarry();
            carry.Gear.Add("longsword");
            carry.Gear.Add("lockpick", 3);
            return carry;
        }

        [Test]
        public void Gear_ListsWhatWasBrought_InNameOrder_WithNoValue()
        {
            List<InventoryEntry> gear = InventoryList.Gear(Carry());

            Assert.AreEqual(2, gear.Count);
            Assert.AreEqual("lockpick", gear[0].ItemId);
            Assert.AreEqual(3, gear[0].Count);
            Assert.AreEqual(0, gear[0].TotalValue);
            Assert.IsFalse(gear[0].IsLoot);
            Assert.AreEqual("longsword", gear[1].ItemId);
        }

        [Test]
        public void Loot_PutsTheMostValuableKindFirst()
        {
            RaidCarry carry = Carry();
            carry.LootItems.Add("bone_dice", 2);
            carry.LootItems.Add("golden_idol");
            carry.LootItems.Add("silver_chalice");

            List<InventoryEntry> loot = InventoryList.Loot(carry, Prices);

            CollectionAssert.AreEqual(new[] { "golden_idol", "silver_chalice", "bone_dice" }, loot.ConvertAll(e => e.ItemId));
            Assert.AreEqual(2 * DicePrice, loot[2].TotalValue);
            Assert.IsTrue(loot[0].IsLoot);
        }

        [Test]
        public void Loot_ItemTheShopDoesNotBuy_IsWorthNothing()
        {
            RaidCarry carry = Carry();
            carry.LootItems.Add("old_boot");

            List<InventoryEntry> loot = InventoryList.Loot(carry, Prices);

            Assert.AreEqual(0, loot[0].UnitValue);
        }

        [Test]
        public void HaulValue_IsGoldFoundPlusLootSaleValue_AndIgnoresGear()
        {
            RaidCarry carry = Carry();
            carry.AddLootGold(25);
            carry.LootItems.Add("bone_dice", 2);
            carry.LootItems.Add("silver_chalice");

            int worth = InventoryList.HaulValue(carry, Prices);

            Assert.AreEqual(25 + 2 * DicePrice + ChalicePrice, worth);
        }

        [Test]
        public void NothingCarried_GivesEmptyListsAndNoValue()
        {
            Assert.IsEmpty(InventoryList.Gear(null));
            Assert.IsEmpty(InventoryList.Loot(null, Prices));
            Assert.AreEqual(0, InventoryList.HaulValue(null, Prices));
        }
    }
}
