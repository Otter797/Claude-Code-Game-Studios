using System.Collections;
using Gravelight.Game;
using Gravelight.Skills;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>Smoke, caltrops and the fireball are drawn with the effect library's pictures and models.</summary>
    public sealed class FxTests
    {
        [UnityTest]
        public IEnumerator SmokeAndCaltrops_UseTheLibrary()
        {
            FxLibrary fx = FxLibrary.Instance;
            Assume.That(fx, Is.Not.Null, "the effect library is written by the map builder");
            GroundZone smoke = GroundZone.Spawn(ZoneKind.Smoke, Vector3.zero, 3f, 5f, 1f, Color.grey);
            GroundZone caltrops = GroundZone.Spawn(ZoneKind.Caltrops, new Vector3(10f, 0f, 0f), 2f, 5f, 0.5f, Color.grey);
            yield return null;
            Assert.AreEqual(fx.SmokePuffs, smoke.Puffs);
            Assert.AreEqual(fx.SmokePuffs, smoke.GetComponentsInChildren<Flipbook>().Length);
            Assert.AreSame(fx.Smoke, smoke.GetComponentInChildren<Flipbook>().Material);
            Assert.AreEqual(fx.CaltropCount, caltrops.Puffs);
            Assert.Greater(caltrops.GetComponentsInChildren<MeshRenderer>().Length, 0);
            Object.Destroy(smoke.gameObject);
            Object.Destroy(caltrops.gameObject);
        }

        [UnityTest]
        public IEnumerator Fireball_FliesAsAFlame_AndAOneShotPictureEndsItself()
        {
            FxLibrary fx = FxLibrary.Instance;
            Assume.That(fx, Is.Not.Null, "the effect library is written by the map builder");
            FireballProjectile ball = FireballProjectile.Launch(null, new Vector3(0f, 50f, 0f), Vector3.forward, 0f, 100f, 0.2f, 2f, 10f, Color.red);
            Assert.IsNotNull(ball.Flame, "the flame picture");
            Assert.IsFalse(ball.GetComponent<Renderer>().enabled, "the plain ball is hidden");
            Object.Destroy(ball.gameObject);

            var holder = new GameObject("Burst").transform;
            Flipbook burst = Flipbook.Make(holder, fx.Explosion, 2, 2, 1f, 400f, false);
            Assert.AreEqual(4, burst.FrameCount);
            // 4 frames at 400 fps is 10 ms; batchmode frames can be shorter, so wait on time, not frames.
            float until = Time.realtimeSinceStartup + 1f;
            while (burst != null && Time.realtimeSinceStartup < until) yield return null;
            Assert.IsTrue(burst == null, "a picture that does not loop removes itself after its last frame");
            Object.Destroy(holder.gameObject);
        }
    }
}
