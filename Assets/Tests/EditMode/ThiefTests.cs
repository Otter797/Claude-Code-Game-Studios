using Gravelight.Config;
using Gravelight.Enemies;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    /// <summary>The thief enemy: its kind's saved number and how its knife clips are timed.</summary>
    public class ThiefTests
    {
        private const float Tolerance = 0.0001f;

        [Test]
        public void ThiefKind_ComesAfterNone_SoSavedLayoutsKeepTheirNumbers()
        {
            // Layouts store kinds as numbers: putting Thief before None would turn every saved empty spawn into a thief.
            Assert.AreEqual(6, (int)EnemyKind.None);
            Assert.Greater((int)EnemyKind.Thief, (int)EnemyKind.None);
        }

        [Test]
        public void StrikeSpeed_LandsTheClipsBlowOnTheEndOfTheWindup()
        {
            // A stab that lands 0.6 s into its clip, on a 0.3 s windup, plays at double speed.
            Assert.AreEqual(2f, EnemyModel.StrikeSpeed(0.6f, 0.3f), Tolerance);
            Assert.AreEqual(0.6f / 0.5f, EnemyModel.StrikeSpeed(0.6f, 0.5f), Tolerance);
        }

        [Test]
        public void StrikeSpeed_UnknownTimes_PlayAtNormalSpeed()
        {
            Assert.AreEqual(1f, EnemyModel.StrikeSpeed(0f, 0.3f), Tolerance, "clip not measured");
            Assert.AreEqual(1f, EnemyModel.StrikeSpeed(0.6f, 0f), Tolerance, "no windup");
        }

        [Test]
        public void AnEnemySpawnedTurned_IsFittedToTheSameSizeAsOneFacingStraight()
        {
            // A body 1 m across the shoulders, 2 m tall, 0.4 m deep, fitted to 1 m across.
            var body = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cube);
            body.name = "Body_test";
            body.transform.localScale = new UnityEngine.Vector3(1f, 2f, 0.4f);
            var config = UnityEngine.ScriptableObject.CreateInstance<BanditConfig>();
            config.Model = body;
            config.ModelLength = 1f;
            config.ModelMeasurePart = "Body_";
            var straight = new UnityEngine.GameObject("Straight").transform;
            var turned = new UnityEngine.GameObject("Turned").transform;
            turned.rotation = UnityEngine.Quaternion.Euler(0f, 45f, 0f);
            try
            {
                float a = EnemyModel.Place(config, straight).transform.localScale.x;
                float b = EnemyModel.Place(config, turned).transform.localScale.x;
                Assert.AreEqual(a, b, 0.001f, "turned 45 degrees, it was measured wider and shrunk");
                Assert.AreEqual(45f, turned.eulerAngles.y, 0.01f, "the spawn keeps its facing");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(straight.gameObject);
                UnityEngine.Object.DestroyImmediate(turned.gameObject);
                UnityEngine.Object.DestroyImmediate(body);
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void StrikeSpeed_IsHeldBetweenHalfAndFourTimes()
        {
            Assert.AreEqual(4f, EnemyModel.StrikeSpeed(3f, 0.2f), Tolerance, "a very late blow on a short windup");
            Assert.AreEqual(0.5f, EnemyModel.StrikeSpeed(0.1f, 1f), Tolerance, "a very early blow on a long windup");
        }
    }
}
