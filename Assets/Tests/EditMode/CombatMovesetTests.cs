using Gravelight.Core;
using Gravelight.UI;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    /// <summary>Hit zones, blade paths, move picking and armour share (design/combat-movesets.md).</summary>
    public class CombatMovesetTests
    {
        private const float Tolerance = 0.0001f;
        private const float Height = 1.8f;

        // ---------- sweet spot ----------

        [Test]
        public void SweetSpot_FullFromItsStartToTheTip_LessTowardTheHilt()
        {
            // A spear: full damage only on the last 15%; the shaft at the hilt does 40%.
            Assert.AreEqual(1f, SweetSpot.Multiplier(1f, 0.85f, 0.4f), Tolerance, "the tip");
            Assert.AreEqual(1f, SweetSpot.Multiplier(0.85f, 0.85f, 0.4f), Tolerance, "where the sweet spot starts");
            Assert.AreEqual(0.4f, SweetSpot.Multiplier(0f, 0.85f, 0.4f), Tolerance, "the hilt");
            Assert.AreEqual(0.7f, SweetSpot.Multiplier(0.425f, 0.85f, 0.4f), Tolerance, "halfway up to the sweet spot");
        }

        [Test]
        public void SweetSpot_StartingAtTheHilt_IsFullDamageEverywhere()
        {
            // A dagger.
            Assert.AreEqual(1f, SweetSpot.Multiplier(0f, 0f, 0.3f), Tolerance);
            Assert.AreEqual(1f, SweetSpot.Multiplier(0.5f, 0f, 0.3f), Tolerance);
        }

        // ---------- zones ----------

        [Test]
        public void ZoneMultipliers_HeadOneAndAHalf_LimbsLess()
        {
            ZoneMultipliers m = ZoneMultipliers.Default;
            Assert.AreEqual(1.5f, m.Of(HitZone.Head), Tolerance);
            Assert.AreEqual(1f, m.Of(HitZone.Torso), Tolerance);
            Assert.AreEqual(0.6f, m.Of(HitZone.Arm), Tolerance);
            Assert.AreEqual(0.6f, m.Of(HitZone.Leg), Tolerance);
        }

        [Test]
        public void Humanoid_ABladeAtHeadHeightHitsTheHead()
        {
            ZoneCapsule[] body = BodyLayout.Humanoid(Height);
            float y = Height * 0.925f;
            Assert.IsTrue(ZoneHits.Touch(new Vec3(-1f, y, 0f), new Vec3(1f, y, 0f), 0.03f, body, out HitZone zone, out _));
            Assert.AreEqual(HitZone.Head, zone);
        }

        [Test]
        public void Humanoid_ABladeAtShinHeightHitsALeg_AndAboveTheHeadMisses()
        {
            ZoneCapsule[] body = BodyLayout.Humanoid(Height);
            Assert.IsTrue(ZoneHits.Touch(new Vec3(-1f, 0.3f, 0f), new Vec3(1f, 0.3f, 0f), 0.03f, body, out HitZone zone, out _));
            Assert.AreEqual(HitZone.Leg, zone);
            Assert.IsFalse(ZoneHits.Touch(new Vec3(-1f, Height + 0.2f, 0f), new Vec3(1f, Height + 0.2f, 0f), 0.03f, body, out _, out _));
        }

        [Test]
        public void Humanoid_CrouchingLowersTheHeadBelowAStandingHeadSlash()
        {
            float y = Height * 0.925f;
            ZoneCapsule[] crouched = BodyLayout.Humanoid(Height * 0.6f);
            bool hit = ZoneHits.Touch(new Vec3(-1f, y, 0f), new Vec3(1f, y, 0f), 0.05f, crouched, out _, out _);
            Assert.IsFalse(hit, "a slash at standing head height passes over a crouched body");
        }

        [Test]
        public void Humanoid_AThrustThroughTheChestHitsTheTorso()
        {
            ZoneCapsule[] body = BodyLayout.Humanoid(Height);
            float y = Height * 0.65f;
            Assert.IsTrue(ZoneHits.Touch(new Vec3(0f, y, -1.5f), new Vec3(0f, y, 0.2f), 0.03f, body, out HitZone zone, out float along));
            Assert.AreEqual(HitZone.Torso, zone);
            Assert.That(along, Is.InRange(0f, 1f));
        }

        // ---------- blade paths ----------

        [Test]
        public void Slash_RightToLeft_StartsRightAndEndsLeft()
        {
            BladePath.At(SwingPath.SlashRightToLeft, 0f, 2f, 0.5f, out _, out Vec3 start);
            BladePath.At(SwingPath.SlashRightToLeft, 1f, 2f, 0.5f, out _, out Vec3 end);
            Assert.Greater(start.X, 1f);
            Assert.Less(end.X, -1f);
            Assert.AreEqual(2f, start.Length, 0.001f, "the tip stays at full reach round the arc");
        }

        [Test]
        public void Overhead_ComesDownTheCentreLine()
        {
            BladePath.At(SwingPath.Overhead, 0f, 2f, 0.5f, out _, out Vec3 start);
            BladePath.At(SwingPath.Overhead, 0.5f, 2f, 0.5f, out _, out Vec3 mid);
            BladePath.At(SwingPath.Overhead, 1f, 2f, 0.5f, out _, out Vec3 end);
            Assert.Greater(start.Y, 1.5f, "starts above");
            Assert.Less(end.Y, -1f, "ends below");
            Assert.AreEqual(0f, mid.X, 0.01f, "never leaves the centre line");
        }

        [Test]
        public void SweepLow_StaysBelowTheShoulder_AndPassesInFrontAtKneeHeight()
        {
            for (float t = 0f; t <= 1f; t += 0.1f)
            {
                BladePath.At(SwingPath.SweepLow, t, 2.5f, 0.5f, out _, out Vec3 tip);
                Assert.Less(tip.Y, -0.25f);
            }
            BladePath.At(SwingPath.SweepLow, 0.5f, 2.5f, 0.5f, out _, out Vec3 front);
            Assert.Less(front.Y, -1.0f, "a shoulder at 1.4 m puts the tip at the shins in front");
            Assert.Greater(front.Y, -1.5f, "but not into the floor");
        }

        [Test]
        public void Thrust_DrivesStraightOutToFullReach()
        {
            BladePath.At(SwingPath.Thrust, 0f, 3f, 0.6f, out _, out Vec3 start);
            BladePath.At(SwingPath.Thrust, 1f, 3f, 0.6f, out Vec3 hand, out Vec3 end);
            Assert.AreEqual(3f * 0.55f, start.Length, 0.001f);
            Assert.AreEqual(3f, end.Length, 0.001f);
            Assert.AreEqual(0f, end.X, Tolerance, "straight ahead");
            Assert.AreEqual(2.4f, (end - hand).Length, 0.001f, "the blade is reach minus grip");
        }

        [Test]
        public void Steps_AreFineEnoughNotToSkipABody()
        {
            // A 160 degree slash in one frame: no gap wider than 4 degrees.
            Assert.GreaterOrEqual(BladePath.Steps(SwingPath.SlashRightToLeft, 0f, 1f, 2f), 40);
            Assert.AreEqual(1, BladePath.Steps(SwingPath.SlashRightToLeft, 0.5f, 0.5f, 2f));
        }

        // ---------- move picking ----------

        private static readonly MoveOption[] Bandit =
        {
            new MoveOption(0f, 2f, 3f, 1f, false),     // diagonal
            new MoveOption(1.8f, 3.2f, 2f, 1f, false), // lunge
            new MoveOption(0f, 1.6f, 4f, 1f, true),    // shield bash: only on a block
            new MoveOption(0f, 2.4f, 3f, 0.5f, false), // combo: below half health
        };

        [Test]
        public void Pick_OnlyAttacksInRange()
        {
            Assert.AreEqual(1, MovePicker.Pick(Bandit, 3f, 1f, false, 0f), "only the lunge reaches 3 m");
            Assert.AreEqual(0, MovePicker.Pick(Bandit, 1f, 1f, false, 0f));
        }

        [Test]
        public void Pick_ShieldBashOnlyWhenThePlayerBlocks()
        {
            for (float roll = 0f; roll < 1f; roll += 0.05f)
                Assert.AreNotEqual(2, MovePicker.Pick(Bandit, 1f, 1f, false, roll));
            bool seen = false;
            for (float roll = 0f; roll < 1f; roll += 0.05f) seen |= MovePicker.Pick(Bandit, 1f, 1f, true, roll) == 2;
            Assert.IsTrue(seen);
        }

        [Test]
        public void Pick_TheComboOnlyBelowHalfHealth()
        {
            for (float roll = 0f; roll < 1f; roll += 0.05f)
                Assert.AreNotEqual(3, MovePicker.Pick(Bandit, 1f, 0.8f, false, roll));
            bool seen = false;
            for (float roll = 0f; roll < 1f; roll += 0.05f) seen |= MovePicker.Pick(Bandit, 1f, 0.4f, false, roll) == 3;
            Assert.IsTrue(seen);
        }

        [Test]
        public void Pick_OutOfRange_ThePositionNeedingTheLeastMoving()
        {
            Assert.AreEqual(1, MovePicker.Pick(Bandit, 6f, 1f, false, 0.5f), "the lunge has the longest range");
            Assert.AreEqual(-1, MovePicker.Pick(new MoveOption[0], 1f, 1f, false, 0f));
        }

        // ---------- zones and armour on enemies ----------

        private static EnemyDefense Knight() => new EnemyDefense { ArmorDamageTaken = 0.5f, FireDamageTaken = 1f, MinDamageToStagger = 18f };

        [Test]
        public void Resolve_AHeadHitDoesOneAndAHalf()
        {
            EnemyHitResult head = EnemyDamage.Resolve(20f, DamageKind.Physical, 0f, 1f, new EnemyDefense { ArmorDamageTaken = 1f, FireDamageTaken = 1f }, 1f, false, 1.5f, 1f);
            Assert.AreEqual(30f, head.Damage, Tolerance);
        }

        [Test]
        public void Resolve_AMaceIgnoresHalfOfArmour()
        {
            float sword = EnemyDamage.Resolve(40f, DamageKind.Physical, 0f, 1f, Knight(), 1f, false, 1f, 1f).Damage;
            float mace = EnemyDamage.Resolve(40f, DamageKind.Physical, 0f, 1f, Knight(), 1f, false, 1f, 0.5f).Damage;
            Assert.AreEqual(20f, sword, Tolerance, "armour halves a sword");
            Assert.AreEqual(30f, mace, Tolerance, "half the armour counts: 1 - 0.5 x 0.5 = 0.75");
        }
    
        // ---------- damage numbers ----------

        [Test]
        public void DamageNumber_NamesTheHeadAndLimbs_NotTheBody()
        {
            Assert.AreEqual("HEAD 33", DamageNumbers.Label(HitZone.Head, 33f));
            Assert.AreEqual("22", DamageNumbers.Label(HitZone.Torso, 22.2f));
            Assert.AreEqual("LEG 13", DamageNumbers.Label(HitZone.Leg, 13.2f));
            Assert.AreEqual("ARM 1", DamageNumbers.Label(HitZone.Arm, 0.3f), "never shows 0 for a hit that landed");
        }
    }
}
