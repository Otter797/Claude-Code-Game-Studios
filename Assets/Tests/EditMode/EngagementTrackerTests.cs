using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    public class EngagementTrackerTests
    {
        [Test]
        public void Engage_SameEnemyTwice_CountsOnce()
        {
            var t = new EngagementTracker();
            var a = new object();
            t.Engage(a);
            t.Engage(a);
            Assert.AreEqual(1, t.EngagedCount);
        }

        [Test]
        public void Disengage_RemovesEnemyAndItsToken()
        {
            var t = new EngagementTracker();
            var a = new object();
            t.Engage(a);
            Assert.IsTrue(t.TryTakeAttackToken(a, 1));
            t.Disengage(a);
            Assert.AreEqual(0, t.EngagedCount);
            Assert.AreEqual(0, t.TokensHeld);
        }

        [Test]
        public void AttackTokens_LimitedToMax()
        {
            var t = new EngagementTracker();
            object a = new object(), b = new object();
            Assert.IsTrue(t.TryTakeAttackToken(a, 1));
            Assert.IsFalse(t.TryTakeAttackToken(b, 1));
            Assert.IsTrue(t.TryTakeAttackToken(a, 1), "A holder keeps its token.");
            t.ReleaseAttackToken(a);
            Assert.IsTrue(t.TryTakeAttackToken(b, 1));
        }

        [Test]
        public void FourEngaged_FeedsOverwhelmedRule()
        {
            var t = new EngagementTracker();
            var rule = new OverwhelmedRule(4, 3f, true);
            for (int i = 0; i < 3; i++) t.Engage(new object());
            Assert.IsFalse(rule.IsOverwhelmed(t.EngagedCount));
            t.Engage(new object());
            Assert.IsTrue(rule.IsOverwhelmed(t.EngagedCount));
        }
    }
}
