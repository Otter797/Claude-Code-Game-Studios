using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    public class HealthModelTests
    {
        private const float Max = 100f;

        [Test]
        public void TakeDamage_ReducesHealth()
        {
            var h = new HealthModel(Max);
            Assert.AreEqual(30f, h.TakeDamage(30f));
            Assert.AreEqual(70f, h.Current);
        }

        [Test]
        public void TakeDamage_Overkill_ClampsAtZeroAndReportsApplied()
        {
            var h = new HealthModel(Max);
            h.TakeDamage(90f);
            Assert.AreEqual(10f, h.TakeDamage(50f));
            Assert.AreEqual(0f, h.Current);
            Assert.IsTrue(h.IsDead);
        }

        [Test]
        public void TakeDamage_Negative_IsIgnored()
        {
            var h = new HealthModel(Max);
            Assert.AreEqual(0f, h.TakeDamage(-5f));
            Assert.AreEqual(Max, h.Current);
        }

        [Test]
        public void OnDied_FiresExactlyOnce()
        {
            var h = new HealthModel(Max);
            int deaths = 0;
            h.OnDied += () => deaths++;
            h.TakeDamage(Max);
            h.TakeDamage(10f);
            Assert.AreEqual(1, deaths);
        }

        [Test]
        public void Heal_CapsAtMax_AndDoesNotReviveDead()
        {
            var h = new HealthModel(Max);
            h.TakeDamage(20f);
            h.Heal(50f);
            Assert.AreEqual(Max, h.Current);
            h.TakeDamage(Max);
            h.Heal(50f);
            Assert.IsTrue(h.IsDead);
        }
    }
}
