using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    public class RogueModelTests
    {
        private const float Tolerance = 0.0001f;
        private const float Dps = 5f;
        private const float Duration = 4f;

        [Test]
        public void Poison_DealsDpsTimesDuration_ThenEnds()
        {
            var poison = new PoisonModel();
            poison.Apply(Dps, Duration);
            float total = 0f;
            for (int i = 0; i < 100; i++) total += poison.Tick(0.1f);
            Assert.AreEqual(Dps * Duration, total, 0.001f);
            Assert.IsFalse(poison.IsActive);
        }

        [Test]
        public void Poison_NewDose_RefreshesDuration_DoesNotStack()
        {
            var poison = new PoisonModel();
            poison.Apply(Dps, Duration);
            poison.Tick(3f);
            poison.Apply(Dps, Duration);
            Assert.AreEqual(Duration, poison.Remaining, Tolerance);
            Assert.AreEqual(Dps, poison.DamagePerSecond, Tolerance);
            Assert.AreEqual(Dps * 1f, poison.Tick(1f), Tolerance);
        }

        [Test]
        public void Poison_StrongerDose_Wins()
        {
            var poison = new PoisonModel();
            poison.Apply(Dps, Duration);
            poison.Apply(Dps * 2f, 1f);
            Assert.AreEqual(Dps * 2f, poison.DamagePerSecond, Tolerance);
            Assert.AreEqual(Duration, poison.Remaining, Tolerance);
        }

        [Test]
        public void SegmentHitsSphere_ThroughAndPastSphere()
        {
            // A sphere of radius 1 at (5, 0, 0).
            Assert.IsTrue(ZoneMath.SegmentHitsSphere(0f, 0f, 0f, 10f, 0f, 0f, 5f, 0f, 0f, 1f), "straight through");
            Assert.IsFalse(ZoneMath.SegmentHitsSphere(0f, 2f, 0f, 10f, 2f, 0f, 5f, 0f, 0f, 1f), "passes above");
            Assert.IsFalse(ZoneMath.SegmentHitsSphere(0f, 0f, 0f, 3f, 0f, 0f, 5f, 0f, 0f, 1f), "stops short");
            Assert.IsTrue(ZoneMath.SegmentHitsSphere(5f, 0.5f, 0f, 20f, 0f, 0f, 5f, 0f, 0f, 1f), "starts inside");
        }

        [Test]
        public void InCircle_OnGroundPlane()
        {
            Assert.IsTrue(ZoneMath.InCircle(1f, 1f, 0f, 0f, 2f));
            Assert.IsFalse(ZoneMath.InCircle(2f, 2f, 0f, 0f, 2f));
        }

        [Test]
        public void BehindPoint_IsOppositeTheFacing()
        {
            (float x, float z) = ZoneMath.BehindPoint(10f, 10f, 0f, 2f, 1.5f);
            Assert.AreEqual(10f, x, Tolerance);
            Assert.AreEqual(8.5f, z, Tolerance);
            (x, z) = ZoneMath.BehindPoint(0f, 0f, -1f, 0f, 1f);
            Assert.AreEqual(1f, x, Tolerance);
            Assert.AreEqual(0f, z, Tolerance);
        }
    }
}
