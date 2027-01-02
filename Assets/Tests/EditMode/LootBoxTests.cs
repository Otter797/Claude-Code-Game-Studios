using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.UI;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>What lies in a chest, how it is looked through, and what it is made of.</summary>
    public class LootBoxTests
    {
        private static void Size(string id, out int wide, out int high)
        {
            (wide, high) = id == "idol" ? (2, 3) : id == "book" ? (2, 2) : id == "candlestick" ? (1, 3) : id == "spear" ? (5, 1) : (1, 1);
        }

        private static List<(string, int)> Things(params string[] ids)
        {
            var things = new List<(string, int)>();
            foreach (string id in ids) things.Add((id, 1));
            return things;
        }

        [Test]
        public void Filled_HoldsAllThatIsPutIn_AndCoinsAsOneBlock()
        {
            LootBox chest = LootBox.Filled("Chest", 6, 4, 31, Things("ring", "idol", "book"), Size);
            Assert.AreEqual(4, chest.Store.Blocks.Count);
            Assert.AreEqual(31, chest.Store.Find(LootBox.Coins).Count);
            Assert.AreEqual((0, 0), (chest.Store.Find("idol").Column, chest.Store.Find("idol").Row), "the biggest is stowed first");
            Assert.AreEqual((6, 4), (chest.Store.Columns, chest.Store.Rows));
            Assert.IsNull(LootBox.Filled("Chest", 6, 4, 0, Things("ring"), Size).Store.Find(LootBox.Coins), "no coins, no heap of them");
        }

        [Test]
        public void Filled_WithMoreThanItHolds_IsBigger_AndLosesNothing()
        {
            LootBox box = LootBox.Filled("Box", 3, 2, 5, Things("idol", "idol", "idol", "book"), Size);
            Assert.AreEqual(5, box.Store.Blocks.Count);
            Assert.Greater(box.Store.Columns * box.Store.Rows, 3 * 2);
            Assert.LessOrEqual(Mathf.Abs(box.Store.Columns - box.Store.Rows), 1, "it does not become a well");
            Assert.AreEqual(1, LootBox.Filled("Box", 2, 1, 0, Things("spear"), Size).Store.Blocks.Count, "nor one that is longer than the box is wide");
        }

        // A chest that is filled beyond its size grows: the page has to have room for it all the same. A puzzle box was seven rows deep at first (2026-12-31).
        [Test]
        public void WhateverIsRolled_ThePageHasRoomForIt([Values(-1, (int)LootKind.Safe, (int)LootKind.TrappedChest, (int)LootKind.HiddenMechanism,
            (int)LootKind.AlchemistSeal, (int)LootKind.RitualSkulls, (int)LootKind.PuzzleBox, (int)LootKind.RuneVault)] int kind)
        {
            var raid = UnityEditor.AssetDatabase.LoadAssetAtPath<RaidConfig>("Assets/Gravelight/Config/RaidConfig.asset");
            var loot = UnityEditor.AssetDatabase.LoadAssetAtPath<LootConfig>("Assets/Gravelight/Config/LootConfig.asset");
            var shop = UnityEditor.AssetDatabase.LoadAssetAtPath<ShopConfig>("Assets/Gravelight/Config/ShopConfig.asset");
            var wares = new List<Ware>();
            foreach (KeyValuePair<string, int> price in shop.TreasurePrices()) wares.Add(new Ware(price.Key, price.Value));
            Vector2Int cells = kind < 0 ? raid.ChestCells : loot.CellsOf((LootKind)kind);
            var locks = UnityEditor.AssetDatabase.LoadAssetAtPath<LockpickConfig>("Assets/Gravelight/Config/LockpickConfig.asset");
            var perks = UnityEditor.AssetDatabase.LoadAssetAtPath<PerkConfig>("Assets/Gravelight/Config/PerkConfig.asset");
            // The richest of them: a chest with a master's lock, or the best of the riddles of this kind, each opened by a scavenger.
            float most = kind < 0 ? raid.ChestGold.y * locks.Tuning(LockTier.Master).GoldMultiplier : loot.GoldOf((LootKind)kind).y;
            int gold = Mathf.CeilToInt(most * perks.ScavengerGold);
            var chance = new System.Random(5);
            int deepest = 0;
            for (int i = 0; i < 400; i++)
            {
                var found = new List<string>();
                int coins = FindRoll.Split(gold, raid.FindsShare.y, wares, raid.MostFinds, chance.NextDouble, found);
                // And the biggest treasure it can have besides. In a chest there are supplies too: what lies in it by chance, and the scavenger's arrows.
                var things = new List<(string, int)> { ("gold_candlestick", 1) };
                if (kind < 0) things.AddRange(new[] { ("lockpick", 2), ("arrows", 4) });
                foreach (string id in found) things.Add((id, 1));
                LootBox box = LootBox.Filled("It", cells.x, cells.y, coins, things, raid.SizeOf);
                deepest = Mathf.Max(deepest, box.Store.Rows);
                Assert.LessOrEqual(box.Store.Columns, InventoryScreen.MostColumns);
            }
            Assert.LessOrEqual(deepest, InventoryScreen.MostRows, $"{cells.x} by {cells.y}, at most {gold} gold");
        }

        [Test]
        public void Uncover_ShowsOneAfterAnother_FromTheTopLeft()
        {
            LootBox chest = LootBox.Filled("Chest", 6, 4, 10, Things("ring", "idol", "book"), Size);
            Assert.IsTrue(chest.HasUnseen);
            var seen = new List<string>();
            for (GridStore.Block b = chest.Uncover(); b != null; b = chest.Uncover())
            {
                Assert.IsTrue(b.Seen);
                seen.Add(b.Id);
            }
            Assert.AreEqual("idol book coins ring", string.Join(" ", seen));
            Assert.IsFalse(chest.HasUnseen);
        }

        [Test]
        public void WhatIsPutIn_IsKnown()
        {
            var floor = new LootBox("On the floor", 9, 6);
            Assert.IsTrue(floor.IsEmpty);
            floor.Store.Add("book", 1, 2, 2);
            Assert.IsFalse(floor.HasUnseen);
            Assert.IsFalse(floor.IsEmpty);
        }

        private static readonly Ware[] Wares = { new Ware("dice", 8), new Ware("tankard", 15), new Ware("bell", 30), new Ware("coin", 50), new Ware("ring", 90), new Ware("idol", 140) };

        private static int PriceOf(string id) => System.Array.Find(Wares, w => w.Id == id).Price;

        [Test]
        public void Split_IsWorthWhatTheHoardWas_WhateverTheChance([Values(3, 12, 47, 90, 325)] int worth, [Values(0.0, 0.3, 0.55, 1.0)] double share)
        {
            var rng = new System.Random(7);
            for (int round = 0; round < 200; round++)
            {
                var things = new List<string>();
                int coins = FindRoll.Split(worth, share, Wares, 5, rng.NextDouble, things), sum = coins;
                foreach (string id in things) sum += PriceOf(id);
                Assert.AreEqual(worth, sum);
                Assert.GreaterOrEqual(coins, worth * (1.0 - share) - 0.001, "no more than that part of it is things");
                Assert.LessOrEqual(things.Count, 5);
            }
        }

        [Test]
        public void Split_ARichHoard_IsNotFullOfTrifles()
        {
            var rng = new System.Random(7);
            for (int round = 0; round < 200; round++)
            {
                var things = new List<string>();
                FindRoll.Split(325, 0.6, Wares, 5, rng.NextDouble, things);
                Assert.IsNotEmpty(things);
                foreach (string thing in things) Assert.GreaterOrEqual(PriceOf(thing), 32, "a tenth of what it is worth");
            }
        }

        [Test]
        public void Split_PicksAllThatItCanPay_NotAlwaysTheSame()
        {
            var rng = new System.Random(7);
            var found = new HashSet<string>();
            for (int round = 0; round < 200; round++)
            {
                var things = new List<string>();
                FindRoll.Split(60, 0.9, Wares, 5, rng.NextDouble, things);
                found.UnionWith(things);
            }
            Assert.AreEqual(4, found.Count, "dice, a tankard, a bell and a coin, and no ring or idol: " + string.Join(" ", found));
        }

        [Test]
        public void Split_OfNothing_OrWithNothingToPick_IsOnlyCoins()
        {
            var things = new List<string>();
            Assert.AreEqual(0, FindRoll.Split(0, 1.0, Wares, 5, () => 0.5, things));
            Assert.AreEqual(40, FindRoll.Split(40, 1.0, new Ware[0], 5, () => 0.5, things));
            Assert.AreEqual(40, FindRoll.Split(40, 1.0, null, 5, () => 0.5, things));
            Assert.AreEqual(7, FindRoll.Split(7, 1.0, Wares, 5, () => 0.5, things), "too little for the cheapest");
            Assert.AreEqual(0, things.Count);
        }
    }
}
