using Gravelight.Config;
using Gravelight.Core;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    public class OverwhelmedRuleTests
    {
        private const int Threshold = 4;
        private const float RegenWhenOverwhelmed = 0f;
        private const float GuardMultiplier = 2f;

        private static OverwhelmedRule Create() => new OverwhelmedRule(Threshold, RegenWhenOverwhelmed, GuardMultiplier);

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void IsOverwhelmed_OneToThreeEnemies_False(int engaged)
        {
            var rule = Create();
            Assert.IsFalse(rule.IsOverwhelmed(engaged));
            Assert.AreEqual(1f, rule.RegenMultiplier(engaged));
            Assert.AreEqual(1f, rule.GuardCostMultiplier(engaged));
        }

        [TestCase(4)]
        [TestCase(6)]
        public void IsOverwhelmed_FourthEnemy_TrueWithPenalties(int engaged)
        {
            var rule = Create();
            Assert.IsTrue(rule.IsOverwhelmed(engaged));
            Assert.AreEqual(RegenWhenOverwhelmed, rule.RegenMultiplier(engaged));
            Assert.AreEqual(GuardMultiplier, rule.GuardCostMultiplier(engaged));
        }

        [Test]
        public void ZeroThreshold_DisablesRule()
        {
            var rule = new OverwhelmedRule(0, 0f, 2f);
            Assert.IsFalse(rule.IsOverwhelmed(10));
        }

        [Test]
        public void Overwhelmed_StopsStaminaRegen()
        {
            var rule = Create();
            var stamina = new StaminaModel(100f, 30f, 0.5f);
            stamina.Drain(60f);
            stamina.Tick(3f, rule.RegenMultiplier(4));
            Assert.AreEqual(40f, stamina.Current, 1e-4f);
            stamina.Tick(1f, rule.RegenMultiplier(3));
            Assert.Greater(stamina.Current, 40f, "Regen resumes when an enemy drops out.");
        }

        [Test]
        public void Overwhelmed_GuardBreaksFaster()
        {
            var rule = Create();
            var tuning3 = new BlockTuning(1.5f, 0.1f, rule.GuardCostMultiplier(3));
            var tuning4 = new BlockTuning(1.5f, 0.1f, rule.GuardCostMultiplier(4));
            var defense = new DefenseState(true, false, true, 40f);
            Assert.AreEqual(HitOutcome.Blocked, DamageResolver.Resolve(20f, defense, tuning3).Outcome);
            Assert.AreEqual(HitOutcome.GuardBroken, DamageResolver.Resolve(20f, defense, tuning4).Outcome);
        }

        [Test]
        public void OverwhelmedConfig_Defaults_MatchBrief()
        {
            var config = ScriptableObject.CreateInstance<OverwhelmedConfig>();
            try
            {
                var rule = config.CreateRule();
                Assert.IsFalse(rule.IsOverwhelmed(3), "1-3 enemies is a fair fight.");
                Assert.IsTrue(rule.IsOverwhelmed(4), "The 4th enemy overwhelms.");
                Assert.AreEqual(0f, rule.RegenMultiplier(4), "Stamina regen stops.");
                Assert.Greater(rule.GuardCostMultiplier(4), 1f, "Guard breaks faster.");
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }
    }
}
