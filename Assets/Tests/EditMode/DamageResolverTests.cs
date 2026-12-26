using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// The stamina-free block rule: a front block always holds and lets chip through
    /// (damage x ChipDamageFraction x ChipMultiplier); staggering on a block only when told to (Overwhelmed).
    /// </summary>
    public class DamageResolverTests
    {
        private const float Damage = 20f;
        private const float Chip = 0.1f;

        private static BlockTuning Tuning(float multiplier = 1f, bool staggers = false) => new BlockTuning(Chip, multiplier, staggers);

        [Test]
        public void Resolve_Unblocked_FullDamageAndStagger()
        {
            var r = DamageResolver.Resolve(Damage, new DefenseState(false, true), Tuning());
            Assert.AreEqual(HitOutcome.Hit, r.Outcome);
            Assert.AreEqual(Damage, r.HealthDamage);
            Assert.IsTrue(r.Staggers);
        }

        [Test]
        public void Resolve_BlockedFromFront_ChipOnlyNoStagger()
        {
            var r = DamageResolver.Resolve(Damage, new DefenseState(true, true), Tuning());
            Assert.AreEqual(HitOutcome.Blocked, r.Outcome);
            Assert.AreEqual(Damage * Chip, r.HealthDamage, 1e-4f);
            Assert.IsFalse(r.Staggers);
        }

        [Test]
        public void Resolve_BlockedHugeHit_StillHolds()
        {
            // No stamina means no guard break: even a huge blow only chips.
            var r = DamageResolver.Resolve(10000f, new DefenseState(true, true), Tuning());
            Assert.AreEqual(HitOutcome.Blocked, r.Outcome);
            Assert.AreEqual(10000f * Chip, r.HealthDamage, 1e-2f);
            Assert.IsFalse(r.Staggers);
        }

        [Test]
        public void Resolve_BlockingButHitFromSide_FullHit()
        {
            var r = DamageResolver.Resolve(Damage, new DefenseState(true, false), Tuning());
            Assert.AreEqual(HitOutcome.Hit, r.Outcome);
            Assert.AreEqual(Damage, r.HealthDamage);
            Assert.IsTrue(r.Staggers);
        }

        [Test]
        public void Resolve_ChipMultiplier_ScalesChip()
        {
            var r = DamageResolver.Resolve(Damage, new DefenseState(true, true), Tuning(3f));
            Assert.AreEqual(Damage * Chip * 3f, r.HealthDamage, 1e-4f);
        }

        [Test]
        public void Resolve_ChipMultiplierBelowOne_LetsLessThrough()
        {
            var r = DamageResolver.Resolve(Damage, new DefenseState(true, true), Tuning(0.5f));
            Assert.AreEqual(Damage * Chip * 0.5f, r.HealthDamage, 1e-4f);
        }

        [Test]
        public void Resolve_ChipNeverExceedsDamage()
        {
            var r = DamageResolver.Resolve(Damage, new DefenseState(true, true), Tuning(50f));
            Assert.AreEqual(Damage, r.HealthDamage, 1e-4f);
            Assert.AreEqual(HitOutcome.Blocked, r.Outcome);
        }

        [Test]
        public void Resolve_BlockStaggers_StaggersOnBlock()
        {
            var r = DamageResolver.Resolve(Damage, new DefenseState(true, true), Tuning(1f, true));
            Assert.AreEqual(HitOutcome.Blocked, r.Outcome);
            Assert.IsTrue(r.Staggers);
        }

        [Test]
        public void Resolve_NegativeDamage_TreatedAsZero()
        {
            var r = DamageResolver.Resolve(-10f, new DefenseState(false, true), Tuning());
            Assert.AreEqual(0f, r.HealthDamage);
        }

        [Test]
        public void None_HasNoEffect()
        {
            Assert.AreEqual(HitOutcome.NoEffect, DamageResult.None.Outcome);
            Assert.AreEqual(0f, DamageResult.None.HealthDamage);
            Assert.IsFalse(DamageResult.None.Staggers);
        }
    }
}
