using Gravelight.Config;
using Gravelight.Core;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>Overwhelmed: from the 4th engaged enemy, blocks let 3x the chip through and every blocked hit staggers.</summary>
    public class OverwhelmedRuleTests
    {
        private const int Threshold = 4;
        private const float ChipMultiplier = 3f;
        private const float Chip = 0.1f;
        private const float Damage = 20f;

        private static OverwhelmedRule Create() => new OverwhelmedRule(Threshold, ChipMultiplier, true);

        private static DamageResult BlockedHit(OverwhelmedRule rule, int engaged) =>
            DamageResolver.Resolve(Damage, new DefenseState(true, true),
                new BlockTuning(Chip, rule.ChipMultiplier(engaged), rule.BlockStaggers(engaged)));

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void IsOverwhelmed_OneToThreeEnemies_False(int engaged)
        {
            var rule = Create();
            Assert.IsFalse(rule.IsOverwhelmed(engaged));
            Assert.AreEqual(1f, rule.ChipMultiplier(engaged));
            Assert.IsFalse(rule.BlockStaggers(engaged));
        }

        [TestCase(4)]
        [TestCase(6)]
        public void IsOverwhelmed_FourthEnemy_TrueWithPenalties(int engaged)
        {
            var rule = Create();
            Assert.IsTrue(rule.IsOverwhelmed(engaged));
            Assert.AreEqual(ChipMultiplier, rule.ChipMultiplier(engaged));
            Assert.IsTrue(rule.BlockStaggers(engaged));
        }

        [Test]
        public void ZeroThreshold_DisablesRule()
        {
            var rule = new OverwhelmedRule(0, ChipMultiplier, true);
            Assert.IsFalse(rule.IsOverwhelmed(10));
            Assert.AreEqual(1f, rule.ChipMultiplier(10));
            Assert.IsFalse(rule.BlockStaggers(10));
        }

        [Test]
        public void StaggerSwitchedOff_BlocksDoNotStagger()
        {
            var rule = new OverwhelmedRule(Threshold, ChipMultiplier, false);
            Assert.IsFalse(rule.BlockStaggers(Threshold));
        }

        [Test]
        public void FairFight_BlockedHitChipsWithoutStagger()
        {
            DamageResult r = BlockedHit(Create(), 3);
            Assert.AreEqual(HitOutcome.Blocked, r.Outcome);
            Assert.AreEqual(Damage * Chip, r.HealthDamage, 1e-4f);
            Assert.IsFalse(r.Staggers);
        }

        [Test]
        public void Overwhelmed_BlockedHitTripleChipAndStaggers()
        {
            DamageResult r = BlockedHit(Create(), 4);
            Assert.AreEqual(HitOutcome.Blocked, r.Outcome);
            Assert.AreEqual(Damage * Chip * ChipMultiplier, r.HealthDamage, 1e-4f);
            Assert.IsTrue(r.Staggers, "Surrounded: even a held guard is knocked about.");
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
                Assert.AreEqual(3f, rule.ChipMultiplier(4), "Blocks let three times the chip through.");
                Assert.IsTrue(rule.BlockStaggers(4), "Blocked hits stagger.");
                Assert.Greater(config.BlockStaggerDuration, 0f);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }
    }
}
