using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    public class PerkTests
    {
        private const float Tolerance = 0.0001f;
        private static readonly PerkTuningValues T = PerkTuningValues.Defaults;

        private static PerkModifiers With(params PerkId[] perks) => PerkModifiers.From(perks, T);

        [Test]
        public void NoPerks_ChangeNothing()
        {
            PerkModifiers m = With();
            Assert.AreEqual(1f, m.DamageDealt);
            Assert.AreEqual(1f, m.DamageTaken);
            Assert.AreEqual(1f, m.MoveSpeed);
            Assert.AreEqual(1f, m.SwingRecovery);
            Assert.AreEqual(1f, m.BlockChip);
            Assert.AreEqual(1f, m.CombatMoveSpeed);
            Assert.AreEqual(1f, m.BackstabFor(180f));
            Assert.IsFalse(m.SecondWind);
            Assert.IsFalse(m.BloodMagic);
        }

        [Test]
        public void FighterPerks_ApplyTheirMultipliers()
        {
            Assert.AreEqual(T.HeavyHitterDamage, With(PerkId.HeavyHitter).DamageDealt, Tolerance);
            Assert.AreEqual(T.ThickHideDamageTaken, With(PerkId.ThickHide).DamageTaken, Tolerance);
            Assert.AreEqual(T.RelentlessRecovery, With(PerkId.Relentless).SwingRecovery, Tolerance);
            Assert.Less(T.RelentlessRecovery, 1f, "Relentless: attacks recover faster.");
            Assert.AreEqual(T.BulwarkBlockChip, With(PerkId.Bulwark).BlockChip, Tolerance);
            Assert.Less(T.BulwarkBlockChip, 1f, "Bulwark: less chip through the guard.");
            Assert.IsTrue(With(PerkId.SecondWind).SecondWind);
        }

        [Test]
        public void TwoPerks_BothApply()
        {
            PerkModifiers m = With(PerkId.ThickHide, PerkId.HeavyHitter);
            Assert.AreEqual(T.ThickHideDamageTaken, m.DamageTaken, Tolerance);
            Assert.AreEqual(T.HeavyHitterDamage, m.DamageDealt, Tolerance);
        }

        [Test]
        public void RoguePerks_ApplyTheirMultipliers()
        {
            Assert.AreEqual(T.FleetFootSpeed, With(PerkId.FleetFoot).MoveSpeed, Tolerance);
            Assert.AreEqual(T.LightFingersPickDurability, With(PerkId.LightFingers).PickDurability, Tolerance);
            PerkModifiers escape = With(PerkId.EscapeArtist);
            Assert.AreEqual(T.EscapeArtistFootwork, escape.CombatMoveSpeed, Tolerance);
            Assert.Greater(T.EscapeArtistFootwork, 1f, "Escape Artist: faster footwork while blocking or swinging.");
            Assert.AreEqual(1f, escape.MoveSpeed, Tolerance, "Plain walking is unchanged.");
            Assert.AreEqual(T.AmbusherDamage, With(PerkId.Ambusher).AmbushDamage, Tolerance);
        }

        [Test]
        public void Backstab_OnlyFromBehind()
        {
            PerkModifiers m = With(PerkId.Backstab);
            Assert.AreEqual(T.BackstabDamage, m.BackstabFor(180f), Tolerance);
            Assert.AreEqual(T.BackstabDamage, m.BackstabFor(T.BackstabMinAngle), Tolerance);
            Assert.AreEqual(1f, m.BackstabFor(T.BackstabMinAngle - 1f));
            Assert.AreEqual(1f, m.BackstabFor(0f));
        }

        [Test]
        public void WizardPerks_ManaFontAndBloodMagic()
        {
            PerkModifiers font = With(PerkId.ManaFont);
            Assert.AreEqual(T.ManaFontMana, font.ManaMax, Tolerance);
            Assert.AreEqual(T.ManaFontMana, font.ManaRegen, Tolerance);
            Assert.IsTrue(With(PerkId.BloodMagic).BloodMagic);
        }

        [Test]
        public void SecondWind_FiresOnceAtThreshold()
        {
            const float max = 100f;
            var model = new SecondWindModel();
            PerkModifiers m = With(PerkId.SecondWind);
            Assert.AreEqual(0f, model.Check(m, max * T.SecondWindThreshold + 1f, max));
            Assert.AreEqual(max * T.SecondWindHeal, model.Check(m, max * T.SecondWindThreshold, max), Tolerance);
            Assert.AreEqual(0f, model.Check(m, 5f, max), "only once per raid");
        }

        [Test]
        public void SecondWind_WithoutThePerk_NeverFires()
        {
            var model = new SecondWindModel();
            Assert.AreEqual(0f, model.Check(With(), 1f, 100f));
            Assert.IsFalse(model.Used);
        }

        [Test]
        public void Picker_ThirdChoice_DropsTheOldest()
        {
            var picker = new LoadoutPicker<SkillId>(2);
            picker.Toggle(SkillId.ShieldBash);
            picker.Toggle(SkillId.Charge);
            picker.Toggle(SkillId.BattleCry);
            CollectionAssert.AreEqual(new[] { SkillId.Charge, SkillId.BattleCry }, picker.Chosen);
        }

        [Test]
        public void Picker_ToggleChosen_RemovesIt_UnavailableIsRefused()
        {
            var picker = new LoadoutPicker<SkillId>(2);
            picker.Toggle(SkillId.ShieldBash);
            Assert.IsTrue(picker.Toggle(SkillId.ShieldBash));
            Assert.AreEqual(0, picker.Chosen.Count);
            Assert.IsFalse(picker.Toggle(SkillId.Volley, s => s != SkillId.Volley));
            Assert.AreEqual(0, picker.Chosen.Count);
        }
    }
}
