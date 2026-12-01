using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    public class LockTierTests
    {
        private static readonly LockTierTuning[] Tiers =
        {
            new LockTierTuning { SweetSpotHalfWidth = 18f, PickDurability = 1.4f, GoldMultiplier = 1f, Weight = 1f },
            new LockTierTuning { SweetSpotHalfWidth = 12f, PickDurability = 1.1f, GoldMultiplier = 1.2f, Weight = 1f },
            new LockTierTuning { SweetSpotHalfWidth = 8f, PickDurability = 0.9f, GoldMultiplier = 1.5f, Weight = 1f },
            new LockTierTuning { SweetSpotHalfWidth = 5f, PickDurability = 0.7f, GoldMultiplier = 1.9f, Weight = 1f },
            new LockTierTuning { SweetSpotHalfWidth = 3f, PickDurability = 0.5f, GoldMultiplier = 2.5f, Weight = 0f },
        };

        private static LockpickSettings Base() => new LockpickSettings
        {
            MaxAngle = 180f, SweetSpotHalfWidth = 6f, FalloffRange = 45f, MaxPartialTurn = 0.85f,
            TurnSpeed = 0.9f, ReturnSpeed = 2.5f, PickDurability = 0.9f,
        };

        [Test]
        public void Apply_UsesTheTiersSweetSpotAndDurability()
        {
            LockpickSettings s = LockTiers.Apply(Base(), Tiers[(int)LockTier.Expert]);
            Assert.AreEqual(5f, s.SweetSpotHalfWidth);
            Assert.AreEqual(0.7f, s.PickDurability);
            Assert.AreEqual(45f, s.FalloffRange, "the rest is unchanged");
        }

        [Test]
        public void HarderTier_NeedsAPreciserPick()
        {
            var novice = new LockpickModel(LockTiers.Apply(Base(), Tiers[0]), 90f);
            var expert = new LockpickModel(LockTiers.Apply(Base(), Tiers[3]), 90f);
            Assert.AreEqual(1f, novice.AllowedTurn(100f), "10 degrees off opens a novice lock");
            Assert.Less(expert.AllowedTurn(100f), 1f, "but not an expert one");
        }

        [Test]
        public void Roll_FollowsTheWeights_AndSkipsZeroWeightTiers()
        {
            Assert.AreEqual(LockTier.Novice, LockTiers.Roll(Tiers, 0.0));
            Assert.AreEqual(LockTier.Apprentice, LockTiers.Roll(Tiers, 0.3));
            Assert.AreEqual(LockTier.Adept, LockTiers.Roll(Tiers, 0.6));
            Assert.AreEqual(LockTier.Expert, LockTiers.Roll(Tiers, 0.99));
            for (int i = 0; i < 100; i++) Assert.AreNotEqual(LockTier.Master, LockTiers.Roll(Tiers, i / 100.0), "Master has weight 0");
        }

        [Test]
        public void Roll_WithNoTiers_IsNovice()
        {
            Assert.AreEqual(LockTier.Novice, LockTiers.Roll(null, 0.5));
            Assert.AreEqual(LockTier.Novice, LockTiers.Roll(new LockTierTuning[0], 0.5));
        }
    }
}
