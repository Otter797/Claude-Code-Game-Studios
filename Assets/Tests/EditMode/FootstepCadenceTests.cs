using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    public class FootstepCadenceTests
    {
        private const float Stride = 2f;

        private static int Steps(FootstepCadence c, float perFrame, int frames, bool grounded = true)
        {
            int steps = 0;
            for (int i = 0; i < frames; i++)
                if (c.Advance(perFrame, grounded)) steps++;
            return steps;
        }

        [Test]
        public void Walking_StepsOncePerStride_FirstAfterHalfAStride()
        {
            var c = new FootstepCadence(Stride);
            Assert.AreEqual(0, Steps(c, 0.1f, 9), "0.9 m: not yet half a stride");
            Assert.AreEqual(1, Steps(c, 0.1f, 2), "1.1 m: first step");
            Assert.AreEqual(4, Steps(c, 0.1f, 80), "8 more metres: four more steps");
        }

        [Test]
        public void Airborne_NeverSteps()
        {
            var c = new FootstepCadence(Stride);
            Assert.AreEqual(0, Steps(c, 0.5f, 20, grounded: false));
        }

        [Test]
        public void StandingStill_ResetsSoTheNextStepComesQuickly()
        {
            var c = new FootstepCadence(Stride);
            Steps(c, 0.1f, 25);   // mid-stride
            c.Advance(0f, true);
            Assert.AreEqual(0, Steps(c, 0.1f, 9));
            Assert.AreEqual(1, Steps(c, 0.1f, 2));
        }

        [Test]
        public void Teleport_IsOneStepNotMany()
        {
            var c = new FootstepCadence(Stride);
            Assert.IsTrue(c.Advance(30f, true));
            Assert.IsFalse(c.Advance(0.1f, true));
        }
    }
}
