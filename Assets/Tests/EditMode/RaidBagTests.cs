using System.Collections.Generic;
using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    /// <summary>The bag in a raid: what fits comes along, and what is carried and what lies in it are always the same.</summary>
    public class RaidBagTests
    {
        private const string Sword = "sword", Lockpick = "lockpick", Arrows = "arrows", Idol = "idol", Ring = "ring", Candlestick = "candlestick";

        private RaidCarry _carry;
        private RaidBag _bag;

        [SetUp]
        public void SetUp()
        {
            _carry = new RaidCarry();
            _carry.Gear.Add(Sword);
            _carry.Gear.Add(Lockpick, 3);
            _bag = new RaidBag(_carry, 4, 3, Size, id => id == Sword || id == Lockpick || id == Arrows, Sword);
            _bag.Follow();
        }

        private static void Size(string id, out int wide, out int high)
        {
            (wide, high) = id == Sword ? (4, 1) : id == Arrows ? (3, 1) : id == Lockpick ? (2, 1) : id == Idol ? (2, 3) : id == Candlestick ? (1, 3) : (1, 1);
        }

        // What lies in the bag, block by block, is what is carried.
        private void TheyAgree()
        {
            var lying = new Dictionary<string, int>();
            foreach (GridStore.Block b in _bag.Store.Blocks) lying[b.Id] = (lying.TryGetValue(b.Id, out int n) ? n : 0) + b.Count;
            foreach (KeyValuePair<string, int> c in _carry.Gear.Counts) Assert.AreEqual(c.Value - (c.Key == Sword ? 1 : 0), lying.TryGetValue(c.Key, out int n) ? n : 0, c.Key);
            foreach (KeyValuePair<string, int> c in _carry.LootItems.Counts) Assert.AreEqual(c.Value, lying.TryGetValue(c.Key, out int n) ? n : 0, c.Key);
            foreach (string id in lying.Keys) Assert.Greater(_carry.Gear.Count(id) + _carry.LootItems.Count(id), 0, id + " is not carried");
        }

        [Test]
        public void TheWeaponInHand_IsNotInTheBag_ButASecondOneIs()
        {
            Assert.IsNull(_bag.Store.Find(Sword));
            Assert.AreEqual(3, _bag.Store.Find(Lockpick).Count);
            _carry.Gear.Add(Sword);
            _bag.Follow();
            Assert.AreEqual(1, _bag.Store.Find(Sword).Count);
            TheyAgree();
        }

        [Test]
        public void EachTreasure_HasItsOwnBlock_AndSuppliesShareOne()
        {
            Assert.AreEqual(1, _bag.Take(Ring, 1));
            Assert.AreEqual(1, _bag.Take(Ring, 1));
            Assert.AreEqual(3, _bag.Store.Blocks.Count, "the lockpicks and two rings");
            Assert.AreEqual(2, _bag.Take(Lockpick, 2));
            Assert.AreEqual(3, _bag.Store.Blocks.Count);
            Assert.AreEqual(5, _carry.Gear.Count(Lockpick));
            TheyAgree();
        }

        [Test]
        public void WhatFindsNoRoom_StaysOut_AndIsNotCarried()
        {
            _bag.PutOut(_bag.Store.Find(Lockpick), 3);
            Assert.AreEqual(2, _bag.Take(Idol, 3), "two of them fill it");
            Assert.AreEqual(2, _carry.LootItems.Count(Idol));
            Assert.IsFalse(_bag.HasRoomFor(Ring));
            Assert.AreEqual(0, _bag.Take(Ring, 1));
            Assert.AreEqual(0, _bag.Take(Arrows, 10));
            Assert.AreEqual(0, _carry.Gear.Count(Arrows));
            TheyAgree();
        }

        [Test]
        public void IntoAFullBag_StillGo_CoinsAndMoreOfASupplyThatIsThere()
        {
            _bag.Take(Idol, 1);
            for (int i = 0; i < 12 && _bag.Take(Ring, 1) > 0; i++) { }
            Assert.IsTrue(_bag.HasRoomFor(Lockpick));
            Assert.AreEqual(1, _bag.Take(Lockpick, 1));
            Assert.IsTrue(_bag.HasRoomFor(LootBox.Coins));
            Assert.AreEqual(40, _bag.Take(LootBox.Coins, 40));
            Assert.AreEqual(40, _carry.LootGold);
            Assert.AreEqual(0, _bag.TakeTo(Ring, 1, 0, 0, false));
            TheyAgree();
        }

        [Test]
        public void TakeTo_PutsItWhereItIsToLie_OneOfATreasureAtATime()
        {
            Assert.AreEqual(1, _bag.TakeTo(Candlestick, 2, 1, 2, true));
            GridStore.Block lying = _bag.Store.Find(Candlestick);
            Assert.AreEqual((1, 2, true), (lying.Column, lying.Row, lying.Turned));
            Assert.AreEqual(0, _bag.TakeTo(Ring, 1, 3, 2, false), "there it lies");
            Assert.AreEqual(1, _bag.TakeTo(Ring, 1, 0, 2, false));
            TheyAgree();
        }

        [Test]
        public void PutOut_IsNotCarriedAnyMore()
        {
            _bag.Take(Ring, 2);
            Assert.AreEqual(1, _bag.PutOut(_bag.Store.Find(Ring), 1));
            Assert.AreEqual(1, _carry.LootItems.Count(Ring));
            Assert.AreEqual(2, _bag.PutOut(_bag.Store.Find(Lockpick), 2));
            Assert.AreEqual(1, _bag.Store.Find(Lockpick).Count);
            Assert.AreEqual(0, _bag.PutOut(null, 1));
            TheyAgree();
        }

        [Test]
        public void Follow_LetsGoOfWhatIsUsedUp_AndGivesNewThingsAPlace()
        {
            _bag.Take(Ring, 1);
            _carry.Gear.TryRemove(Lockpick, 3);          // the last one broke in a lock
            _carry.LootItems.Add(Idol);                  // and this came in by another way
            _bag.Follow();
            Assert.IsNull(_bag.Store.Find(Lockpick));
            Assert.AreEqual(0, _bag.Left);
            TheyAgree();
            _carry.LootItems.TryRemove(Ring);
            _bag.Follow();
            TheyAgree();
        }

        [Test]
        public void Follow_LeavesWhatIsThereWhereItIs()
        {
            GridStore.Block picks = _bag.Store.Find(Lockpick);
            _bag.Store.Move(picks, 2, 1, false);
            _carry.Gear.TryRemove(Lockpick);
            _bag.Take(Ring, 1);
            _bag.Follow();
            Assert.AreSame(picks, _bag.Store.Find(Lockpick));
            Assert.AreEqual((2, 1, 2), (picks.Column, picks.Row, picks.Count));
        }

        [Test]
        public void Follow_PutsSuppliesWhereTheyWerePacked_AndElsewhereWhenThatIsTaken()
        {
            var packed = new RaidBag(_carry, 4, 3, Size, id => id != Ring, Sword);
            packed.Follow(id => (2, 2, false));
            Assert.AreEqual((2, 2), (packed.Store.Find(Lockpick).Column, packed.Store.Find(Lockpick).Row));
            _carry.Gear.Add(Arrows, 5);
            packed.Follow(id => (2, 2, false));
            Assert.AreEqual((0, 0), (packed.Store.Find(Arrows).Column, packed.Store.Find(Arrows).Row), "three wide from there is over the edge");
        }

        [Test]
        public void Follow_CountsWhatFindsNoRoom()
        {
            _carry.LootItems.Add(Idol, 2);
            _bag.Follow();
            Assert.AreEqual(1, _bag.Left, "the second one");
            Assert.AreEqual(1, _bag.Store.Blocks.Count - 1);
        }
    }
}
