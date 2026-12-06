using System.Collections.Generic;
using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    /// <summary>Choosing what to bring on a raid, and the trader's quests.</summary>
    public sealed class PackAndQuestTests
    {
        private const string Weapon = "longsword";

        private static StashModel Stash(params (string id, int count)[] items)
        {
            var stash = new StashModel();
            foreach ((string id, int count) in items) stash.Items.Add(id, count);
            return stash;
        }

        // ---------- pack ----------

        [Test]
        public void Add_PacksOneMore_UntilTheStashRunsOut()
        {
            StashModel stash = Stash(("holy_water", 2));
            var plan = new PackPlan();

            Assert.IsTrue(plan.Add("holy_water", stash.Items));
            Assert.IsTrue(plan.Add("holy_water", stash.Items));
            Assert.IsFalse(plan.Add("holy_water", stash.Items), "the stash has only two");

            Assert.AreEqual(2, plan.Count("holy_water"));
        }

        [Test]
        public void Remove_PutsOneBack_ButNeverTheLastWeapon()
        {
            var plan = new PackPlan(new Dictionary<string, int> { { Weapon, 1 }, { "lockpick", 2 } });

            Assert.IsTrue(plan.Remove("lockpick", Weapon));
            Assert.IsFalse(plan.Remove(Weapon, Weapon), "a raid needs the weapon");
            Assert.IsFalse(plan.Remove("pry_bar", Weapon), "none packed");

            Assert.AreEqual(1, plan.Count("lockpick"));
            Assert.AreEqual(1, plan.Count(Weapon));
        }

        [Test]
        public void Resolve_TakesOnlyWhatTheStashHas_AndAlwaysOneWeapon()
        {
            StashModel stash = Stash(("lockpick", 1));
            var plan = new PackPlan(new Dictionary<string, int> { { "lockpick", 3 }, { "pry_bar", 1 }, { Weapon, 2 } });

            Dictionary<string, int> taken = plan.Resolve(stash.Items, Weapon);

            Assert.AreEqual(1, taken["lockpick"]);
            Assert.IsFalse(taken.ContainsKey("pry_bar"), "the stash has none");
            Assert.AreEqual(1, taken[Weapon], "asked for even when missing, so the raid cannot start without it");
        }

        [Test]
        public void EncodeThenDecode_GivesTheSamePlan()
        {
            var plan = new PackPlan(new Dictionary<string, int> { { "lockpick", 3 }, { "holy_water", 1 } });

            PackPlan back = PackPlan.Decode(plan.Encode());

            Assert.AreEqual("holy_water=1,lockpick=3", plan.Encode());
            Assert.AreEqual(3, back.Count("lockpick"));
            Assert.AreEqual(1, back.Count("holy_water"));
        }

        [Test]
        public void Decode_SkipsBadEntries()
        {
            PackPlan plan = PackPlan.Decode("lockpick=2,nonsense,=4,pry_bar=zero,arrows=-1");

            Assert.AreEqual(1, plan.Wanted.Count);
            Assert.AreEqual(2, plan.Count("lockpick"));
        }

        // ---------- quests ----------

        private static readonly QuestDef Chalices = new QuestDef("chaplain_cup", "silver_chalice", 2, 250);

        [Test]
        public void TurnIn_WithEnoughItems_TakesThemPaysAndFinishesTheQuest()
        {
            StashModel stash = Stash(("silver_chalice", 3));

            Assert.IsTrue(Quests.TryTurnIn(stash, Chalices));

            Assert.AreEqual(1, stash.Items.Count("silver_chalice"));
            Assert.AreEqual(Chalices.RewardGold, stash.Gold);
            Assert.IsTrue(Quests.IsDone(stash, Chalices.Id));
        }

        [Test]
        public void TurnIn_WithTooFewItems_ChangesNothing()
        {
            StashModel stash = Stash(("silver_chalice", 1));

            Assert.IsFalse(Quests.TryTurnIn(stash, Chalices));

            Assert.AreEqual(1, stash.Items.Count("silver_chalice"));
            Assert.AreEqual(0, stash.Gold);
            Assert.IsFalse(Quests.IsDone(stash, Chalices.Id));
        }

        [Test]
        public void TurnIn_ASecondTime_IsRefused()
        {
            StashModel stash = Stash(("silver_chalice", 4));
            Quests.TryTurnIn(stash, Chalices);

            Assert.IsFalse(Quests.TryTurnIn(stash, Chalices));

            Assert.AreEqual(2, stash.Items.Count("silver_chalice"));
            Assert.AreEqual(Chalices.RewardGold, stash.Gold);
        }
    }
}
