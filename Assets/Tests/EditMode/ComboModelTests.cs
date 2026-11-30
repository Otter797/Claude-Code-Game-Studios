using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    public class ComboModelTests
    {
        private const float Window = 0.5f;

        [Test]
        public void FirstAttack_IsStepZero()
        {
            var c = new ComboModel(3, Window);
            Assert.AreEqual(0, c.BeginAttack(0f));
        }

        [Test]
        public void AttacksWithinWindow_ChainThroughAllSteps_ThenWrap()
        {
            var c = new ComboModel(3, Window);
            Assert.AreEqual(0, c.BeginAttack(0f));
            c.EndAttack(0.5f);
            Assert.AreEqual(1, c.BeginAttack(0.7f));
            c.EndAttack(1.2f);
            Assert.AreEqual(2, c.BeginAttack(1.4f));
            c.EndAttack(2.0f);
            Assert.AreEqual(0, c.BeginAttack(2.1f));
        }

        [Test]
        public void AttackAfterWindow_ResetsToStepZero()
        {
            var c = new ComboModel(3, Window);
            c.BeginAttack(0f);
            c.EndAttack(0.5f);
            Assert.AreEqual(0, c.BeginAttack(0.5f + Window + 0.01f));
        }

        [Test]
        public void Reset_BreaksChain()
        {
            var c = new ComboModel(3, Window);
            c.BeginAttack(0f);
            c.EndAttack(0.5f);
            c.Reset();
            Assert.AreEqual(0, c.BeginAttack(0.6f));
        }
    }
}
