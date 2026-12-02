using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    public class HitDirectionTests
    {
        private const float Tolerance = 0.01f;

        [Test]
        public void FacingNorth_AheadRightBehindLeft()
        {
            Assert.AreEqual(0f, HitDirection.RelativeAngle(0f, 0f, 5f), Tolerance, "ahead");
            Assert.AreEqual(90f, HitDirection.RelativeAngle(0f, 5f, 0f), Tolerance, "right");
            Assert.AreEqual(180f, HitDirection.RelativeAngle(0f, 0f, -5f), Tolerance, "behind");
            Assert.AreEqual(-90f, HitDirection.RelativeAngle(0f, -5f, 0f), Tolerance, "left");
        }

        [Test]
        public void TurningThePlayer_TurnsTheAnswer()
        {
            // Facing east (yaw 90): something to the north is on the left.
            Assert.AreEqual(-90f, HitDirection.RelativeAngle(90f, 0f, 5f), Tolerance);
            // Facing south (yaw 180): something to the north is behind.
            Assert.AreEqual(180f, HitDirection.RelativeAngle(180f, 0f, 5f), Tolerance);
        }

        [Test]
        public void LargeYaws_WrapIntoRange()
        {
            Assert.AreEqual(90f, HitDirection.RelativeAngle(720f, 5f, 0f), Tolerance);
            Assert.AreEqual(-90f, HitDirection.RelativeAngle(-270f, 0f, 5f), Tolerance);
        }

        [Test]
        public void SourceOnThePlayer_IsStraightAhead()
        {
            Assert.AreEqual(0f, HitDirection.RelativeAngle(37f, 0f, 0f), Tolerance);
        }
    }
}
