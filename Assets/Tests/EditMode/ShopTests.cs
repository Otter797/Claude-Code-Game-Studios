using System.Collections.Generic;
using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    public class ShopTests
    {
        private static StashModel StashWith(int gold)
        {
            var s = new StashModel();
            s.AddGold(gold);
            return s;
        }

        [Test]
        public void BuyItem_SpendsGoldAndAddsTheCount()
        {
            StashModel s = StashWith(100);
            Assert.AreEqual(Shop.Result.Ok, Shop.Buy(s, new ShopOffer(ShopKind.Item, "lockpick", 30, 3)));
            Assert.AreEqual(70, s.Gold);
            Assert.AreEqual(3, s.Items.Count("lockpick"));
        }

        [Test]
        public void BuyWithoutEnoughGold_ChangesNothing()
        {
            StashModel s = StashWith(20);
            Assert.AreEqual(Shop.Result.NotEnoughGold, Shop.Buy(s, new ShopOffer(ShopKind.Item, "lockpick", 30, 3)));
            Assert.AreEqual(20, s.Gold);
            Assert.AreEqual(0, s.Items.Count("lockpick"));
        }

        [Test]
        public void Unlock_IsBoughtOnce()
        {
            StashModel s = StashWith(500);
            var offer = new ShopOffer(ShopKind.Unlock, UnlockIds.Of(SkillId.WhirlwindCleave), 200);
            Assert.AreEqual(Shop.Result.Ok, Shop.Buy(s, offer));
            Assert.AreEqual(Shop.Result.AlreadyOwned, Shop.Buy(s, offer));
            Assert.AreEqual(300, s.Gold, "the second try costs nothing");
            Assert.IsTrue(s.Unlocks.Has("skill:WhirlwindCleave"));
        }

        [Test]
        public void InvalidOffer_IsRefused()
        {
            StashModel s = StashWith(100);
            Assert.AreEqual(Shop.Result.Invalid, Shop.Buy(s, new ShopOffer(ShopKind.Item, "", 10)));
            Assert.AreEqual(Shop.Result.Invalid, Shop.Buy(s, new ShopOffer(ShopKind.Item, "x", 10, 0)));
            Assert.AreEqual(100, s.Gold);
        }

        [Test]
        public void Sell_TurnsOneTreasureIntoGold()
        {
            StashModel s = StashWith(0);
            s.Items.Add("jeweled_ring", 2);
            Assert.IsTrue(Shop.TrySell(s, "jeweled_ring", 90));
            Assert.AreEqual(90, s.Gold);
            Assert.AreEqual(1, s.Items.Count("jeweled_ring"));
            Assert.IsFalse(Shop.TrySell(s, "ruby_brooch", 110), "nothing to sell");
        }

        [Test]
        public void SellAll_SellsOnlyPricedItems()
        {
            StashModel s = StashWith(10);
            s.Items.Add("jeweled_ring", 2);
            s.Items.Add("silver_chalice", 1);
            s.Items.Add("lockpick", 5);
            var prices = new Dictionary<string, int> { ["jeweled_ring"] = 90, ["silver_chalice"] = 60 };
            Assert.AreEqual(240, Shop.SellAll(s, prices));
            Assert.AreEqual(250, s.Gold);
            Assert.AreEqual(5, s.Items.Count("lockpick"), "tools are not treasure");
            Assert.AreEqual(0, s.Items.Count("jeweled_ring"));
        }

        [Test]
        public void LoanerWeapon_OnlyWhenBrokeAndUnarmed()
        {
            Assert.IsTrue(Shop.NeedsLoanerWeapon(StashWith(10), "longsword", 80));
            Assert.IsFalse(Shop.NeedsLoanerWeapon(StashWith(80), "longsword", 80), "can afford one");
            StashModel armed = StashWith(0);
            armed.Items.Add("longsword", 1);
            Assert.IsFalse(Shop.NeedsLoanerWeapon(armed, "longsword", 80), "already has one");
        }

        [Test]
        public void IsUnlocked_StartingPicksAndBoughtOnes()
        {
            var unlocks = new UnlockSet();
            var starting = new[] { SkillId.ShieldBash, SkillId.IronStance };
            Assert.IsTrue(Shop.IsUnlocked(unlocks, UnlockIds.Of(SkillId.ShieldBash), SkillId.ShieldBash, starting));
            Assert.IsFalse(Shop.IsUnlocked(unlocks, UnlockIds.Of(SkillId.Charge), SkillId.Charge, starting));
            unlocks.Add(UnlockIds.Of(SkillId.Charge));
            Assert.IsTrue(Shop.IsUnlocked(unlocks, UnlockIds.Of(SkillId.Charge), SkillId.Charge, starting));
        }

        [Test]
        public void Death_KeepsUnlocks()
        {
            StashModel s = StashWith(300);
            s.Items.Add("longsword", 1);
            Shop.TryBuy(s, new ShopOffer(ShopKind.Unlock, UnlockIds.Of(PerkId.HeavyHitter), 150));
            RaidResolver.TryStartRaid(s, new Dictionary<string, int> { ["longsword"] = 1 }, out RaidCarry carry);
            RaidResolver.Die(s, carry);
            Assert.AreEqual(0, s.Items.Count("longsword"), "the carried sword is lost");
            Assert.IsTrue(s.Unlocks.Has(UnlockIds.Of(PerkId.HeavyHitter)), "unlocks live in the stash");
        }
    }
}
