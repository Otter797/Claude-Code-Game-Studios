using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    public class StaminaModelTests
    {
        private const float Max = 100f;
        private const float Regen = 30f;
        private const float Delay = 1f;

        private static StaminaModel Create() => new StaminaModel(Max, Regen, Delay);

        [Test]
        public void New_StartsFull()
        {
            var s = Create();
            Assert.AreEqual(Max, s.Current);
            Assert.AreEqual(1f, s.Normalized);
            Assert.IsFalse(s.IsExhausted);
        }

        [Test]
        public void TrySpend_WithEnoughStamina_SubtractsCost()
        {
            var s = Create();
            Assert.IsTrue(s.TrySpend(25f));
            Assert.AreEqual(75f, s.Current, 1e-4f);
        }

        [Test]
        public void TrySpend_MoreThanRemaining_SucceedsAndClampsAtZero()
        {
            var s = Create();
            s.Drain(90f);
            Assert.IsTrue(s.TrySpend(25f), "Any stamina left lets an action start.");
            Assert.AreEqual(0f, s.Current);
            Assert.IsTrue(s.IsExhausted);
        }

        [Test]
        public void TrySpend_WhenEmpty_FailsWithoutChange()
        {
            var s = Create();
            s.Drain(Max);
            Assert.IsFalse(s.TrySpend(10f));
            Assert.AreEqual(0f, s.Current);
        }

        [Test]
        public void Tick_BeforeDelay_DoesNotRegenerate()
        {
            var s = Create();
            s.Drain(50f);
            s.Tick(Delay * 0.5f);
            Assert.AreEqual(50f, s.Current, 1e-4f);
        }

        [Test]
        public void Tick_AfterDelay_RegeneratesAtRate()
        {
            var s = Create();
            s.Drain(90f);        // 10 left, so two seconds of regen stay below Max
            s.Tick(Delay);       // delay elapses; regen begins this tick
            float afterDelay = s.Current;
            s.Tick(1f);
            Assert.AreEqual(afterDelay + Regen, s.Current, 1e-3f);
        }

        [Test]
        public void Tick_NeverExceedsMax()
        {
            var s = Create();
            s.Drain(10f);
            s.Tick(Delay);
            s.Tick(10f);
            Assert.AreEqual(Max, s.Current);
        }

        [Test]
        public void Tick_WithZeroMultiplier_DoesNotRegenerate()
        {
            var s = Create();
            s.Drain(50f);
            s.Tick(Delay + 5f, 0f);
            Assert.AreEqual(50f, s.Current, 1e-4f);
        }

        [Test]
        public void Drain_RestartsRegenDelay()
        {
            var s = Create();
            s.Drain(50f);
            s.Tick(Delay * 0.9f);
            s.Drain(1f);
            s.Tick(Delay * 0.9f);
            Assert.AreEqual(49f, s.Current, 1e-4f);
        }

        [Test]
        public void Refill_RestoresMax()
        {
            var s = Create();
            s.Drain(70f);
            s.Refill();
            Assert.AreEqual(Max, s.Current);
        }

        [Test]
        public void Constructor_NonPositiveMax_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new StaminaModel(0f, Regen, Delay));
        }
    }
}
