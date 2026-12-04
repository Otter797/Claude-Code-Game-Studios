using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    /// <summary>What a free barrel search gives: nothing, or a few coins inside the range.</summary>
    public class BarrelLootTests
    {
        private const float EmptyChance = 0.35f;
        private const int Min = 1;
        private const int Max = 6;

        [Test]
        public void EmptyRollBelowTheChance_GivesNothing()
        {
            Assert.AreEqual(0, BarrelLoot.Gold(0.34, 0.99, EmptyChance, Min, Max));
        }

        [Test]
        public void GoldRoll_SpansTheRangeInclusive()
        {
            Assert.AreEqual(Min, BarrelLoot.Gold(0.9, 0.0, EmptyChance, Min, Max));
            Assert.AreEqual(Max, BarrelLoot.Gold(0.9, 0.999999, EmptyChance, Min, Max));
            Assert.AreEqual(4, BarrelLoot.Gold(0.9, 0.5, EmptyChance, Min, Max));
        }

        [Test]
        public void BadRange_IsClamped_NeverNegative()
        {
            Assert.AreEqual(0, BarrelLoot.Gold(0.9, 0.5, 0f, -5, -2));
            Assert.AreEqual(3, BarrelLoot.Gold(0.9, 0.9, 0f, 3, 1));
        }
    }
}
