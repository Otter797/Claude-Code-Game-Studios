using Gravelight.Game;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>Which of the six pictures of a torch's shadow somebody is in: those are drawn anew first (<see cref="TorchShadows"/>).</summary>
    public sealed class TorchShadowFaceTests
    {
        // The renderer's order.
        private static readonly Vector3[] Ways = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        // The picture that shows what lies that way.
        private static int Shows(Vector3 to)
        {
            int best = 0;
            for (int i = 1; i < Ways.Length; i++)
                if (Vector3.Dot(to, Ways[i]) > Vector3.Dot(to, Ways[best])) best = i;
            return best;
        }

        [Test]
        public void ABodyStraightAhead_IsInThatPictureAlone([Values(0, 1, 2, 3, 4, 5)] int way) =>
            Assert.AreEqual(1 << way, TorchShadows.FacesOf(Ways[way] * 5f, 1.3f));

        [Test]
        public void ABodyWhereTwoPicturesMeet_IsInBoth() =>
            Assert.AreEqual(1 << 0 | 1 << 4, TorchShadows.FacesOf(new Vector3(4f, 0f, 4f), 1.3f));

        [Test]
        public void EveryPictureABodyShowsIn_IsNamed()
        {
            const float Radius = 1.3f;
            for (float x = -6f; x <= 6f; x += 1.5f)
                for (float y = -2f; y <= 2f; y += 1f)
                    for (float z = -6f; z <= 6f; z += 1.5f)
                    {
                        var middle = new Vector3(x, y, z);
                        int named = TorchShadows.FacesOf(middle, Radius);
                        for (int turn = 0; turn < 12; turn++)
                            for (int tilt = -2; tilt <= 2; tilt++)
                            {
                                Vector3 edge = middle + Quaternion.Euler(tilt * 40f, turn * 30f, 0f) * Vector3.forward * (Radius * 0.99f);
                                Assert.AreNotEqual(0, named >> Shows(edge) & 1, $"a body at {middle} reaches {edge}, into picture {Shows(edge)}");
                            }
                    }
        }
    }
}
