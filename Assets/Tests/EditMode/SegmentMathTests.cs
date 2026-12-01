using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    public class SegmentMathTests
    {
        private const float Tolerance = 0.0001f;
        private const float Height = 1.8f;
        private const float Radius = 0.35f;

        [Test]
        public void ParallelSegments_DistanceIsTheGap()
        {
            float d2 = SegmentMath.SegmentSegmentDistanceSq(0f, 0f, 0f, 10f, 0f, 0f, 0f, 2f, 0f, 10f, 2f, 0f, out _);
            Assert.AreEqual(4f, d2, Tolerance);
        }

        [Test]
        public void CrossingSegments_DistanceZero_AtTheCrossing()
        {
            float d2 = SegmentMath.SegmentSegmentDistanceSq(-5f, 1f, 0f, 5f, 1f, 0f, 0f, 0f, 0f, 0f, 2f, 0f, out float s);
            Assert.AreEqual(0f, d2, Tolerance);
            Assert.AreEqual(0.5f, s, Tolerance);
        }

        [Test]
        public void ShotAtHeadHeight_HitsAnUprightCapsule()
        {
            // An arrow at 1.76 m passing straight through a 1.8 m character standing at z = 5.
            Assert.IsTrue(SegmentMath.SweepHitsUprightCapsule(0f, 1.76f, 0f, 0f, 1.76f, 10f, 0.03f,
                0f, 0f, 5f, Height, Radius, out float along));
            Assert.AreEqual(0.5f, along, 0.05f);
        }

        [Test]
        public void ShotOverTheHead_Misses()
        {
            Assert.IsFalse(SegmentMath.SweepHitsUprightCapsule(0f, 2.3f, 0f, 0f, 2.3f, 10f, 0.03f,
                0f, 0f, 5f, Height, Radius, out _));
        }

        [Test]
        public void ShotPassingBeside_Misses_ShotGrazing_Hits()
        {
            Assert.IsFalse(SegmentMath.SweepHitsUprightCapsule(0.5f, 1f, 0f, 0.5f, 1f, 10f, 0.1f,
                0f, 0f, 5f, Height, Radius, out _));
            Assert.IsTrue(SegmentMath.SweepHitsUprightCapsule(0.4f, 1f, 0f, 0.4f, 1f, 10f, 0.1f,
                0f, 0f, 5f, Height, Radius, out _));
        }

        [Test]
        public void ShortStepBeforeTheTarget_Misses()
        {
            Assert.IsFalse(SegmentMath.SweepHitsUprightCapsule(0f, 1f, 0f, 0f, 1f, 4f, 0.03f,
                0f, 0f, 5f, Height, Radius, out _));
        }
    }
}
