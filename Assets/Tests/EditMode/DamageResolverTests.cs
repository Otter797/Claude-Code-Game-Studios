using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    public class DamageResolverTests
    {
        private const float Damage = 20f;
        private const float StaminaPerDamage = 1.5f;
        private const float Chip = 0.1f;

        private static BlockTuning Tuning(float guardMultiplier = 1f) => new BlockTuning(StaminaPerDamage, Chip, guardMultiplier);

        [Test]
        public void Resolve_Unblocked_FullDamageAndStagger()
        {
            var r = DamageResolver.Resolve(Damage, new DefenseState(false, false, true, 100f), Tuning());
            Assert.AreEqual(HitOutcome.Hit, r.Outcome);
            Assert.AreEqual(Damage, r.HealthDamage);
            Assert.AreEqual(0f, r.StaminaDamage);
            Assert.IsTrue(r.Staggers);
        }

        [Test]
        public void Resolve_BlockedFromFront_ChipDamageAndStaminaCost()
        {
            var r = DamageResolver.Resolve(Damage, new DefenseState(true, false, true, 100f), Tuning());
            Assert.AreEqual(HitOutcome.Blocked, r.Outcome);
            Assert.AreEqual(Damage * Chip, r.HealthDamage, 1e-4f);
            Assert.AreEqual(Damage * StaminaPerDamage, r.StaminaDamage, 1e-4f);
            Assert.IsFalse(r.Staggers);
        }

        [Test]
        public void Resolve_BlockingButHitFromBehind_FullHit()
        {
            var r = DamageResolver.Resolve(Damage, new DefenseState(true, false, false, 100f), Tuning());
            Assert.AreEqual(HitOutcome.Hit, r.Outcome);
            Assert.AreEqual(Damage, r.HealthDamage);
        }

        [Test]
        public void Resolve_BlockCostReachesStamina_GuardBreaks()
        {
            // cost = 20 x 1.5 = 30; stamina exactly 30 -> guard breaks (cost must be below stamina).
            var r = DamageResolver.Resolve(Damage, new DefenseState(true, false, true, 30f), Tuning());
            Assert.AreEqual(HitOutcome.GuardBroken, r.Outcome);
            Assert.AreEqual(Damage, r.HealthDamage);
            Assert.AreEqual(30f, r.StaminaDamage, 1e-4f);
            Assert.IsTrue(r.Staggers);
        }

        [Test]
        public void Resolve_GuardMultiplier_BreaksGuardThatWouldHold()
        {
            const float stamina = 40f; // holds against cost 30, breaks against cost 60
            var normal = DamageResolver.Resolve(Damage, new DefenseState(true, false, true, stamina), Tuning(1f));
            var doubled = DamageResolver.Resolve(Damage, new DefenseState(true, false, true, stamina), Tuning(2f));
            Assert.AreEqual(HitOutcome.Blocked, normal.Outcome);
            Assert.AreEqual(HitOutcome.GuardBroken, doubled.Outcome);
        }

        [Test]
        public void Resolve_Invulnerable_Dodged()
        {
            var r = DamageResolver.Resolve(Damage, new DefenseState(true, true, true, 100f), Tuning());
            Assert.AreEqual(HitOutcome.Dodged, r.Outcome);
            Assert.AreEqual(0f, r.HealthDamage);
            Assert.AreEqual(0f, r.StaminaDamage);
            Assert.IsFalse(r.Staggers);
        }

        [Test]
        public void Resolve_NegativeDamage_TreatedAsZero()
        {
            var r = DamageResolver.Resolve(-10f, new DefenseState(false, false, true, 100f), Tuning());
            Assert.AreEqual(0f, r.HealthDamage);
        }
    }
}
