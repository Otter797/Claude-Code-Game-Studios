using System.Collections.Generic;
using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    public class WizardModelTests
    {
        private const float Tolerance = 0.0001f;
        private const float WardAmount = 50f;
        private const float WardTime = 10f;

        [Test]
        public void Ward_AbsorbsUntilEmpty_ThenDamagePassesThrough()
        {
            var ward = new WardModel();
            ward.Raise(WardAmount, WardTime);
            Assert.AreEqual(0f, ward.Absorb(30f), Tolerance);
            Assert.AreEqual(20f, ward.Amount, Tolerance);
            Assert.AreEqual(10f, ward.Absorb(30f), Tolerance);
            Assert.IsFalse(ward.IsActive);
            Assert.AreEqual(30f, ward.Absorb(30f), Tolerance);
        }

        [Test]
        public void Ward_FadesWithTime()
        {
            var ward = new WardModel();
            ward.Raise(WardAmount, WardTime);
            ward.Tick(WardTime + 0.1f);
            Assert.IsFalse(ward.IsActive);
            Assert.AreEqual(30f, ward.Absorb(30f), Tolerance);
        }

        [Test]
        public void Chain_JumpsToNearestUnhit_WithinReach()
        {
            var points = new List<(float, float)> { (0f, 0f), (5f, 0f), (2f, 0f), (20f, 0f) };
            CollectionAssert.AreEqual(new[] { 0, 2, 1 }, ChainMath.Chain(points, 0, 3, 6f));
        }

        [Test]
        public void Chain_StopsWhenNoTargetInReach()
        {
            var points = new List<(float, float)> { (0f, 0f), (10f, 0f) };
            CollectionAssert.AreEqual(new[] { 0 }, ChainMath.Chain(points, 0, 3, 6f));
        }

        [Test]
        public void Chain_DamageFallsOffPerJump()
        {
            Assert.AreEqual(30f, ChainMath.DamageAt(30f, 0, 0.8f), Tolerance);
            Assert.AreEqual(24f, ChainMath.DamageAt(30f, 1, 0.8f), Tolerance);
            Assert.AreEqual(19.2f, ChainMath.DamageAt(30f, 2, 0.8f), Tolerance);
        }

        [Test]
        public void WizardPerks_SpellDamageEchoAndSight()
        {
            PerkTuningValues t = PerkTuningValues.Defaults;
            Assert.AreEqual(t.ElementalAttunementDamage, PerkModifiers.From(new[] { PerkId.ElementalAttunement }, t).SpellDamage, Tolerance);
            Assert.AreEqual(t.SpellEchoChance, PerkModifiers.From(new[] { PerkId.SpellEcho }, t).SpellEchoChance, Tolerance);
            Assert.AreEqual(t.ArcaneSightRange, PerkModifiers.From(new[] { PerkId.ArcaneSight }, t).ArcaneSightRange, Tolerance);
            PerkModifiers none = PerkModifiers.Identity;
            Assert.AreEqual(1f, none.SpellDamage);
            Assert.AreEqual(0f, none.SpellEchoChance);
            Assert.AreEqual(0f, none.ArcaneSightRange);
        }
    }
}
