using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    public class RangerModelTests
    {
        private const float Tolerance = 0.0001f;

        private static BowSettings Bow() => new BowSettings
        {
            DrawTime = 1f, MinDraw = 0.25f, MinSpeed = 20f, MaxSpeed = 60f, MinDamage = 10f, MaxDamage = 40f,
        };

        [Test]
        public void Draw_GrowsWithHoldTime_CapsAtFull()
        {
            Assert.AreEqual(0.5f, BowMath.Draw(0.5f, 1f), Tolerance);
            Assert.AreEqual(1f, BowMath.Draw(3f, 1f), Tolerance);
            Assert.AreEqual(0.5f, BowMath.Draw(0.35f, 0.7f), Tolerance, "Steady Aim's shorter draw");
        }

        [Test]
        public void Loose_OnlyAboveTheMinimumDraw()
        {
            Assert.IsFalse(BowMath.CanLoose(Bow(), 0.2f));
            Assert.IsTrue(BowMath.CanLoose(Bow(), 0.25f));
        }

        [Test]
        public void SpeedAndDamage_RunFromMinimumDrawToFullDraw()
        {
            BowSettings b = Bow();
            Assert.AreEqual(b.MinSpeed, BowMath.Speed(b, b.MinDraw), Tolerance);
            Assert.AreEqual(b.MaxSpeed, BowMath.Speed(b, 1f), Tolerance);
            Assert.AreEqual(b.MinDamage, BowMath.Damage(b, b.MinDraw), Tolerance);
            Assert.AreEqual(b.MaxDamage, BowMath.Damage(b, 1f), Tolerance);
            Assert.AreEqual(25f, BowMath.Damage(b, 0.625f), Tolerance, "halfway between minimum and full draw");
        }

        [Test]
        public void RangerPerks_ApplyTheirEffects()
        {
            PerkTuningValues t = PerkTuningValues.Defaults;
            Assert.AreEqual(t.EagleEyeArrowSpeed, PerkModifiers.From(new[] { PerkId.EagleEye }, t).ArrowSpeed, Tolerance);
            Assert.AreEqual(t.SteadyAimDrawTime, PerkModifiers.From(new[] { PerkId.SteadyAim }, t).DrawTime, Tolerance);
            Assert.AreEqual(t.LightStepDetection, PerkModifiers.From(new[] { PerkId.LightStep }, t).DetectionRadius, Tolerance);
            Assert.AreEqual(t.TrackerRange, PerkModifiers.From(new[] { PerkId.Tracker }, t).ArcaneSightRange, Tolerance);
            PerkModifiers scavenger = PerkModifiers.From(new[] { PerkId.Scavenger }, t);
            Assert.AreEqual(t.ScavengerArrows, scavenger.ChestArrows);
            Assert.AreEqual(t.ScavengerGold, scavenger.ChestGold, Tolerance);
        }

        [Test]
        public void NoRangerPerks_ChangeNothing()
        {
            PerkModifiers m = PerkModifiers.Identity;
            Assert.AreEqual(1f, m.ArrowSpeed);
            Assert.AreEqual(1f, m.DrawTime);
            Assert.AreEqual(1f, m.DetectionRadius);
            Assert.AreEqual(0, m.ChestArrows);
            Assert.AreEqual(1f, m.ChestGold);
        }
    }
}
