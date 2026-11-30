using System.Collections.Generic;
using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    public class SkillModelTests
    {
        private const float VanishCooldown = 20f;
        private const float Tolerance = 0.0001f;

        [Test]
        public void Cooldown_StartsReady_CountsDownToReady()
        {
            var cd = new CooldownTimer(10f);
            Assert.IsTrue(cd.IsReady);
            cd.Start();
            cd.Tick(4f);
            Assert.AreEqual(6f, cd.Remaining, Tolerance);
            Assert.AreEqual(0.6f, cd.Normalized, Tolerance);
            cd.Tick(10f);
            Assert.IsTrue(cd.IsReady);
            Assert.AreEqual(0f, cd.Remaining);
        }

        [Test]
        public void Vanish_Cast_HidesWithNoTimeLimit()
        {
            var vanish = new VanishModel(VanishCooldown);
            Assert.IsTrue(vanish.TryCast());
            vanish.Tick(10000f);
            Assert.IsTrue(vanish.IsHidden);
        }

        [Test]
        public void Vanish_Attack_RevealsAndStartsCooldown()
        {
            var vanish = new VanishModel(VanishCooldown);
            vanish.TryCast();
            Assert.IsTrue(vanish.Reveal(RevealReason.Attacked));
            Assert.IsFalse(vanish.IsHidden);
            Assert.AreEqual(RevealReason.Attacked, vanish.LastReveal);
            Assert.AreEqual(VanishCooldown, vanish.Cooldown.Remaining, Tolerance);
        }

        [Test]
        public void Vanish_OnCooldown_CannotCastUntilItEnds()
        {
            var vanish = new VanishModel(VanishCooldown);
            vanish.TryCast();
            vanish.Reveal(RevealReason.Looted);
            Assert.IsFalse(vanish.TryCast());
            vanish.Tick(VanishCooldown - 1f);
            Assert.IsFalse(vanish.TryCast());
            vanish.Tick(1f);
            Assert.IsTrue(vanish.TryCast());
        }

        [Test]
        public void Vanish_RevealWhileVisible_DoesNothing()
        {
            var vanish = new VanishModel(VanishCooldown);
            Assert.IsFalse(vanish.Reveal(RevealReason.Attacked));
            Assert.IsTrue(vanish.Cooldown.IsReady);
        }

        [Test]
        public void Blink_Clear_TravelsFullRange_Blocked_StopsShortOfWall()
        {
            Assert.AreEqual(8f, BlinkMath.Distance(8f, false, 0f, 0.4f));
            Assert.AreEqual(4.6f, BlinkMath.Distance(8f, true, 5f, 0.4f), Tolerance);
            Assert.AreEqual(0f, BlinkMath.Distance(8f, true, 0.2f, 0.4f));
        }

        [Test]
        public void Loadout_TakesTwoOwnSkills_InOrder()
        {
            List<SkillId> equipped = LoadoutRules.EquipSkills(PlayerClass.Rogue,
                new[] { SkillId.Vanish, SkillId.Vanish, SkillId.Blink, SkillId.SmokeBomb, SkillId.Caltrops });
            CollectionAssert.AreEqual(new[] { SkillId.Vanish, SkillId.SmokeBomb }, equipped);
        }

        [Test]
        public void Loadout_SkipsSkillsNotUsable()
        {
            List<SkillId> equipped = LoadoutRules.EquipSkills(PlayerClass.Wizard,
                new[] { SkillId.Fireball, SkillId.Blink }, s => s == SkillId.Blink);
            CollectionAssert.AreEqual(new[] { SkillId.Blink }, equipped);
        }

        [Test]
        public void ClassKits_EachClassHasFiveSkillsAndPerks_NoneShared()
        {
            var seen = new HashSet<SkillId>();
            foreach (PlayerClass c in System.Enum.GetValues(typeof(PlayerClass)))
            {
                Assert.AreEqual(5, ClassKits.SkillsOf(c).Count);
                Assert.AreEqual(5, ClassKits.PerksOf(c).Count);
                foreach (SkillId s in ClassKits.SkillsOf(c)) Assert.IsTrue(seen.Add(s), $"{s} is in two classes");
            }
            Assert.IsTrue(ClassKits.Owns(PlayerClass.Rogue, SkillId.Vanish));
            Assert.IsTrue(ClassKits.Owns(PlayerClass.Wizard, SkillId.Blink));
            Assert.AreEqual("Hunters Mark", ClassKits.DisplayName(SkillId.HuntersMark));
        }

        [Test]
        public void Mana_TrySpendFull_NeverOverdraws()
        {
            var mana = new StaminaModel(100f, 10f, 1f);
            Assert.IsTrue(mana.TrySpendFull(70f));
            Assert.IsFalse(mana.TrySpendFull(40f));
            Assert.AreEqual(30f, mana.Current, Tolerance);
        }
    }
}
