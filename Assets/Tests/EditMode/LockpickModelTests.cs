using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    public class LockpickModelTests
    {
        private const float MaxAngle = 180f;
        private const float HalfWidth = 5f;
        private const float Falloff = 50f;
        private const float MaxPartial = 0.8f;
        private const float TurnSpeed = 1f;
        private const float ReturnSpeed = 2f;
        private const float Durability = 1f;
        private const float SweetSpot = 90f;
        private const float Step = 0.1f;
        private const float Tolerance = 0.0001f;

        private static LockpickSettings Settings() => new LockpickSettings
        {
            MaxAngle = MaxAngle,
            SweetSpotHalfWidth = HalfWidth,
            FalloffRange = Falloff,
            MaxPartialTurn = MaxPartial,
            TurnSpeed = TurnSpeed,
            ReturnSpeed = ReturnSpeed,
            PickDurability = Durability,
        };

        private static LockpickModel Lock() => new LockpickModel(Settings(), SweetSpot);

        private static LockpickEvent HoldTension(LockpickModel model, float seconds)
        {
            int steps = (int)System.Math.Round(seconds / Step);
            for (int i = 0; i < steps; i++)
            {
                LockpickEvent e = model.Tick(Step, true);
                if (e != LockpickEvent.None) return e;
            }
            return LockpickEvent.None;
        }

        [Test]
        public void AllowedTurn_InsideSweetSpot_IsFull()
        {
            var model = Lock();
            Assert.AreEqual(1f, model.AllowedTurn(SweetSpot));
            Assert.AreEqual(1f, model.AllowedTurn(SweetSpot + HalfWidth));
            Assert.AreEqual(1f, model.AllowedTurn(SweetSpot - HalfWidth));
        }

        [Test]
        public void AllowedTurn_FallsOffWithDistance_ToZero()
        {
            var model = Lock();
            Assert.AreEqual(MaxPartial * 0.75f, model.AllowedTurn(SweetSpot + HalfWidth + Falloff * 0.25f), Tolerance);
            Assert.AreEqual(MaxPartial * 0.25f, model.AllowedTurn(SweetSpot + HalfWidth + Falloff * 0.75f), Tolerance);
            Assert.AreEqual(0f, model.AllowedTurn(SweetSpot + HalfWidth + Falloff));
            Assert.AreEqual(0f, model.AllowedTurn(0f));
        }

        [Test]
        public void Tension_AtSweetSpot_OpensLock_WithoutWearingPick()
        {
            var model = Lock();
            model.SetPickAngle(SweetSpot);
            Assert.AreEqual(LockpickEvent.Opened, HoldTension(model, 2f));
            Assert.IsTrue(model.IsOpen);
            Assert.AreEqual(1f, model.PickHealth);
        }

        [Test]
        public void Tension_FarFromSweetSpot_BreaksPick()
        {
            var model = Lock();
            model.SetPickAngle(0f);
            Assert.AreEqual(LockpickEvent.PickBroke, HoldTension(model, Durability + 1f));
            Assert.IsTrue(model.IsPickBroken);
            Assert.IsFalse(model.IsOpen);
            Assert.AreEqual(0f, model.Turn);
        }

        [Test]
        public void Tension_NearSweetSpot_TurnsPartWayAndStrains()
        {
            var model = Lock();
            float angle = SweetSpot + HalfWidth + Falloff * 0.5f;
            model.SetPickAngle(angle);
            HoldTension(model, 0.5f);
            Assert.AreEqual(model.AllowedTurn(angle), model.Turn, Tolerance);
            Assert.IsTrue(model.IsStraining);
            Assert.Less(model.PickHealth, 1f);
        }

        [Test]
        public void ReleasingTension_SpringsBack_AndStopsWear()
        {
            var model = Lock();
            model.SetPickAngle(SweetSpot + HalfWidth + Falloff * 0.5f);
            HoldTension(model, 0.6f);
            float health = model.PickHealth;
            for (int i = 0; i < 10; i++) model.Tick(Step, false);
            Assert.AreEqual(0f, model.Turn);
            Assert.IsFalse(model.IsStraining);
            Assert.AreEqual(health, model.PickHealth);
        }

        [Test]
        public void PickCannotMove_WhileCylinderIsTurned()
        {
            var model = Lock();
            model.SetPickAngle(SweetSpot + HalfWidth + Falloff * 0.5f);
            float before = model.PickAngle;
            model.Tick(Step, true);
            Assert.IsFalse(model.SetPickAngle(SweetSpot));
            Assert.AreEqual(before, model.PickAngle);
        }

        [Test]
        public void SetPickAngle_ClampsToRange()
        {
            var model = Lock();
            model.SetPickAngle(MaxAngle + 40f);
            Assert.AreEqual(MaxAngle, model.PickAngle);
            model.SetPickAngle(-10f);
            Assert.AreEqual(0f, model.PickAngle);
        }

        [Test]
        public void BrokenPick_DoesNothing_UntilReplaced()
        {
            var model = Lock();
            model.SetPickAngle(0f);
            HoldTension(model, Durability + 1f);
            Assert.IsFalse(model.SetPickAngle(SweetSpot));
            Assert.AreEqual(LockpickEvent.None, model.Tick(Step, true));

            model.ReplacePick();
            Assert.AreEqual(1f, model.PickHealth);
            Assert.IsTrue(model.SetPickAngle(SweetSpot));
            Assert.AreEqual(LockpickEvent.Opened, HoldTension(model, 2f));
        }

        [Test]
        public void OpenLock_IgnoresFurtherInput()
        {
            var model = Lock();
            model.SetPickAngle(SweetSpot);
            HoldTension(model, 2f);
            Assert.AreEqual(LockpickEvent.None, model.Tick(Step, true));
            Assert.IsFalse(model.SetPickAngle(0f));
            Assert.IsTrue(model.IsOpen);
        }
    }
}
