using System;
using System.Linq;
using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    public class RaidRandomizerTests
    {
        private const int Seed = 1234;

        [Test]
        public void PickSubset_PicksExactlyK()
        {
            for (int seed = 0; seed < 50; seed++)
                Assert.AreEqual(6, RaidRandomizer.PickSubset(new Random(seed), 9, 6).Count(b => b));
        }

        [Test]
        public void PickSubset_SameSeedSameRaid_DifferentSeedsDiffer()
        {
            bool[] a = RaidRandomizer.PickSubset(new Random(Seed), 9, 5);
            bool[] b = RaidRandomizer.PickSubset(new Random(Seed), 9, 5);
            CollectionAssert.AreEqual(a, b);
            bool anyDifferent = false;
            for (int seed = 0; seed < 20 && !anyDifferent; seed++)
                anyDifferent = !RaidRandomizer.PickSubset(new Random(seed), 9, 5).SequenceEqual(a);
            Assert.IsTrue(anyDifferent);
        }

        [Test]
        public void PickSubset_ClampsToCount()
        {
            Assert.AreEqual(3, RaidRandomizer.PickSubset(new Random(Seed), 3, 10).Count(b => b));
            Assert.AreEqual(0, RaidRandomizer.PickSubset(new Random(Seed), 3, -1).Count(b => b));
        }

        [Test]
        public void EnemyPresence_EveryRoomKeepsItsMinimum_EvenAtZeroChance()
        {
            string[] rooms = { "hall", "hall", "hall", "crypt", "crypt", "gate" };
            bool[] present = RaidRandomizer.EnemyPresence(new Random(Seed), rooms, null, 0f, 1);
            Assert.AreEqual(1, present.Take(3).Count(b => b));
            Assert.AreEqual(1, present.Skip(3).Take(2).Count(b => b));
            Assert.IsTrue(present[5]);
        }

        [Test]
        public void EnemyPresence_KeptEnemiesAlwaysAppear()
        {
            string[] rooms = { "treasury", "hall", "hall" };
            bool[] keep = { true, false, false };
            for (int seed = 0; seed < 30; seed++)
                Assert.IsTrue(RaidRandomizer.EnemyPresence(new Random(seed), rooms, keep, 0f, 0)[0]);
        }

        [Test]
        public void EnemyPresence_FullChance_EveryoneAppears()
        {
            string[] rooms = { "a", "a", "b" };
            Assert.IsTrue(RaidRandomizer.EnemyPresence(new Random(Seed), rooms, null, 1f, 0).All(b => b));
        }

        [Test]
        public void Jitter_StaysInsideTheRadius()
        {
            var rng = new Random(Seed);
            for (int i = 0; i < 200; i++)
            {
                (float x, float z) = RaidRandomizer.Jitter(rng, 1.5f);
                Assert.LessOrEqual(Math.Sqrt(x * x + z * z), 1.5001);
            }
        }

        [Test]
        public void RaidClock_TollsOnceAtTheBellTime()
        {
            var clock = new RaidClock(900f);
            Assert.IsFalse(clock.Tick(899f));
            Assert.AreEqual(1f, clock.UntilBells, 0.0001f);
            Assert.IsTrue(clock.Tick(1f), "tolls at 900 s");
            Assert.IsFalse(clock.Tick(1f), "only once");
            Assert.IsTrue(clock.BellsTolled);
            Assert.AreEqual(0f, clock.UntilBells);
        }
    }
}
