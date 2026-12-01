using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    public class EnemyDefenseTests
    {
        private const float Tolerance = 0.0001f;
        private const float Hit = 20f;

        private static EnemyDefense Skeleton() => new EnemyDefense
        {
            BlockChance = 0.6f, BlockArcHalfAngle = 70f, ArmorDamageTaken = 1f, FireDamageTaken = 1f,
        };

        [Test]
        public void Shield_BlocksFromTheFront_OnASuccessfulRoll()
        {
            EnemyHitResult r = EnemyDamage.Resolve(Hit, DamageKind.Physical, 10f, 0.3f, Skeleton(), 1f, true);
            Assert.IsTrue(r.Blocked);
            Assert.AreEqual(0f, r.Damage);
            Assert.IsFalse(r.Staggers);
        }

        [Test]
        public void Shield_DoesNotCoverTheBack_OrAFailedRoll_OrABusyEnemy()
        {
            Assert.IsFalse(EnemyDamage.Resolve(Hit, DamageKind.Physical, 150f, 0.1f, Skeleton(), 1f, true).Blocked, "from behind");
            Assert.IsFalse(EnemyDamage.Resolve(Hit, DamageKind.Physical, 10f, 0.9f, Skeleton(), 1f, true).Blocked, "failed roll");
            Assert.IsFalse(EnemyDamage.Resolve(Hit, DamageKind.Physical, 10f, 0.1f, Skeleton(), 1f, false).Blocked, "mid-swing");
        }

        [Test]
        public void Shield_DoesNotStopSpells()
        {
            Assert.IsFalse(EnemyDamage.Resolve(Hit, DamageKind.Fire, 0f, 0f, Skeleton(), 1f, true).Blocked);
        }

        [Test]
        public void Armour_HalvesDamage_AndLightHitsDoNotStagger()
        {
            var knight = new EnemyDefense { ArmorDamageTaken = 0.5f, FireDamageTaken = 1f, MinDamageToStagger = 15f };
            EnemyHitResult light = EnemyDamage.Resolve(Hit, DamageKind.Physical, 0f, 1f, knight, 1f, true);
            Assert.AreEqual(10f, light.Damage, Tolerance);
            Assert.IsFalse(light.Staggers);
            Assert.IsTrue(EnemyDamage.Resolve(40f, DamageKind.Physical, 0f, 1f, knight, 1f, true).Staggers);
        }

        [Test]
        public void Ghoul_TakesDoubleFire_AndMarkStacks()
        {
            var ghoul = new EnemyDefense { ArmorDamageTaken = 1f, FireDamageTaken = 2f };
            Assert.AreEqual(Hit * 2f, EnemyDamage.Resolve(Hit, DamageKind.Fire, 0f, 1f, ghoul, 1f, true).Damage, Tolerance);
            Assert.AreEqual(Hit, EnemyDamage.Resolve(Hit, DamageKind.Physical, 0f, 1f, ghoul, 1f, true).Damage, Tolerance);
            Assert.AreEqual(Hit * 2f * 1.3f, EnemyDamage.Resolve(Hit, DamageKind.Fire, 0f, 1f, ghoul, 1.3f, true).Damage, Tolerance);
        }

        [Test]
        public void NoDefences_FullDamage_AlwaysStaggers()
        {
            EnemyHitResult r = EnemyDamage.Resolve(Hit, DamageKind.Physical, 0f, 0f, EnemyDefense.None, 1f, true);
            Assert.AreEqual(Hit, r.Damage, Tolerance);
            Assert.IsTrue(r.Staggers);
            Assert.IsFalse(r.Blocked);
        }

        [Test]
        public void Grab_DrainsUntilItRunsOut()
        {
            var grab = new GrabModel(2f, 10f, 4);
            float total = 0f;
            for (int i = 0; i < 30; i++) total += grab.Tick(0.1f);
            Assert.AreEqual(20f, total, 0.01f);
            Assert.IsFalse(grab.Holding);
            Assert.IsFalse(grab.BrokeFree);
        }

        [Test]
        public void Grab_MashingBreaksFree()
        {
            var grab = new GrabModel(5f, 10f, 3);
            Assert.IsFalse(grab.Struggle());
            Assert.IsFalse(grab.Struggle());
            Assert.IsTrue(grab.Struggle());
            Assert.IsFalse(grab.Holding);
            Assert.AreEqual(0f, grab.Tick(1f));
        }
    }
}
