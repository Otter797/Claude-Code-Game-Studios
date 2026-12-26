using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    /// <summary>Attacks are committed: only an interrupting blow stops one, except the ranged enemy's.</summary>
    public sealed class AttackCommitTests
    {
        [Test]
        public void SomeoneNotAttacking_IsStaggeredByAnyHit()
        {
            Assert.IsTrue(AttackCommit.Interrupts(attacking: false, victimIsRanged: false, interruptingBlow: false));
        }

        [Test]
        public void AStartedAttack_CarriesOnThroughAnOrdinaryHit()
        {
            Assert.IsFalse(AttackCommit.Interrupts(attacking: true, victimIsRanged: false, interruptingBlow: false));
        }

        [Test]
        public void AStartedAttack_IsStoppedByAnInterruptingBlow()
        {
            Assert.IsTrue(AttackCommit.Interrupts(attacking: true, victimIsRanged: false, interruptingBlow: true));
        }

        [Test]
        public void TheRangedEnemysCast_BreaksToAnyHit()
        {
            Assert.IsTrue(AttackCommit.Interrupts(attacking: true, victimIsRanged: true, interruptingBlow: false));
        }
    }
}
