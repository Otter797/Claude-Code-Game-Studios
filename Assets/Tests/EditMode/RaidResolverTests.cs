using System.Collections.Generic;
using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    public class RaidResolverTests
    {
        private const string Sword = "longsword";
        private const string Lockpick = "lockpick";
        private const string Chalice = "silver_chalice";
        private const int StashSwords = 2;
        private const int StashPicks = 6;
        private const int StashGold = 40;
        private const int LoadoutPicks = 3;
        private const int FoundGold = 75;

        private static StashModel Stash()
        {
            var stash = new StashModel();
            stash.Items.Add(Sword, StashSwords);
            stash.Items.Add(Lockpick, StashPicks);
            stash.AddGold(StashGold);
            return stash;
        }

        private static Dictionary<string, int> Loadout() => new Dictionary<string, int>
        {
            { Sword, 1 },
            { Lockpick, LoadoutPicks },
        };

        private static RaidCarry StartRaid(StashModel stash)
        {
            Assert.IsTrue(RaidResolver.TryStartRaid(stash, Loadout(), out RaidCarry carry));
            return carry;
        }

        [Test]
        public void StartRaid_MovesLoadoutFromStashToCarry()
        {
            StashModel stash = Stash();
            RaidCarry carry = StartRaid(stash);
            Assert.AreEqual(StashSwords - 1, stash.Items.Count(Sword));
            Assert.AreEqual(StashPicks - LoadoutPicks, stash.Items.Count(Lockpick));
            Assert.AreEqual(1, carry.Gear.Count(Sword));
            Assert.AreEqual(LoadoutPicks, carry.Gear.Count(Lockpick));
        }

        [Test]
        public void StartRaid_MissingItem_FailsAndLeavesStashUnchanged()
        {
            StashModel stash = Stash();
            var loadout = new Dictionary<string, int> { { Sword, 1 }, { Lockpick, StashPicks + 1 } };
            Assert.IsFalse(RaidResolver.TryStartRaid(stash, loadout, out RaidCarry carry));
            Assert.IsNull(carry);
            Assert.AreEqual(StashSwords, stash.Items.Count(Sword));
            Assert.AreEqual(StashPicks, stash.Items.Count(Lockpick));
        }

        [Test]
        public void Extract_BanksLootAndReturnsSurvivingGear()
        {
            StashModel stash = Stash();
            RaidCarry carry = StartRaid(stash);
            carry.AddLootGold(FoundGold);
            carry.LootItems.Add(Chalice);
            carry.Gear.TryRemove(Lockpick);

            RaidSummary summary = RaidResolver.Extract(stash, carry);

            Assert.IsTrue(summary.Extracted);
            Assert.AreEqual(FoundGold, summary.Gold);
            Assert.AreEqual(1, summary.LootItems);
            Assert.AreEqual(StashGold + FoundGold, stash.Gold);
            Assert.AreEqual(StashSwords, stash.Items.Count(Sword));
            Assert.AreEqual(StashPicks - 1, stash.Items.Count(Lockpick));
            Assert.AreEqual(1, stash.Items.Count(Chalice));
            Assert.AreEqual(0, carry.Gear.TotalCount);
        }

        [Test]
        public void Die_LosesLootAndCarriedGear_StashIsSafe()
        {
            StashModel stash = Stash();
            RaidCarry carry = StartRaid(stash);
            carry.AddLootGold(FoundGold);
            carry.LootItems.Add(Chalice);

            RaidSummary summary = RaidResolver.Die(stash, carry);

            Assert.IsFalse(summary.Extracted);
            Assert.AreEqual(FoundGold, summary.Gold);
            Assert.AreEqual(1 + LoadoutPicks, summary.GearItems);
            Assert.AreEqual(1, summary.LootItems);
            Assert.AreEqual(StashGold, stash.Gold);
            Assert.AreEqual(StashSwords - 1, stash.Items.Count(Sword));
            Assert.AreEqual(StashPicks - LoadoutPicks, stash.Items.Count(Lockpick));
            Assert.AreEqual(0, stash.Items.Count(Chalice));
            Assert.AreEqual(0, carry.Gear.TotalCount);
            Assert.AreEqual(0, carry.LootGold);
        }

        [Test]
        public void ResolvedRaid_CannotBeResolvedAgain_OrGainLoot()
        {
            StashModel stash = Stash();
            RaidCarry carry = StartRaid(stash);
            RaidResolver.Die(stash, carry);
            carry.AddLootGold(FoundGold);
            Assert.AreEqual(0, carry.LootGold);
            Assert.Throws<System.InvalidOperationException>(() => RaidResolver.Extract(stash, carry));
            Assert.AreEqual(StashGold, stash.Gold);
        }

        [Test]
        public void Stash_TrySpendGold_OnlyWhenAffordable()
        {
            StashModel stash = Stash();
            Assert.IsFalse(stash.TrySpendGold(StashGold + 1));
            Assert.AreEqual(StashGold, stash.Gold);
            Assert.IsTrue(stash.TrySpendGold(StashGold));
            Assert.AreEqual(0, stash.Gold);
        }

        [Test]
        public void Ledger_TryRemove_MoreThanHeld_FailsWithoutChange()
        {
            var ledger = new ItemLedger();
            ledger.Add(Lockpick, LoadoutPicks);
            Assert.IsFalse(ledger.TryRemove(Lockpick, LoadoutPicks + 1));
            Assert.AreEqual(LoadoutPicks, ledger.Count(Lockpick));
            Assert.IsTrue(ledger.TryRemove(Lockpick, LoadoutPicks));
            Assert.AreEqual(0, ledger.TotalCount);
        }
    }
}
