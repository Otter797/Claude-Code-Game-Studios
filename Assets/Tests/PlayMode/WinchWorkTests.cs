using System.Collections;
using System.Linq;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Loot;
using Gravelight.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>The winch, played on the winch itself: a hand on a spoke at each end of its wheel, and the gate that it raises.</summary>
    public class WinchWorkTests : LootWorkFixture
    {
        protected override LootKind Kind => LootKind.Winch;
        protected override PlayerClass Usually => PlayerClass.Fighter;

        private WinchRig Winch => Thing.GetComponentInChildren<WinchRig>();
        private WinchGame Game => (WinchGame)Raid.LootHost.Game;
        private TimingBarModel Bar => Game.Model.Bar;
        private Portcullis Gate => Thing.Portcullis;
        private Transform Wheel => Thing.GetComponentsInChildren<Transform>().First(t => t.name.StartsWith("Wheel"));
        private Renderer Nose => Thing.GetComponentsInChildren<Renderer>().Single(r => r.name == "CatchNose");

        // How near to the middle of the catch a spoke is, as a share of how far it may be.
        private float Off => Mathf.Abs(Bar.Marker - Bar.WindowCentre) / (Bar.WindowWidth * 0.5f);

        private IEnumerator Haul(bool well)
        {
            yield return Until(() => Game.Ready && (well ? Off < 0.55f : Off > 1.6f), 3f, well ? "a spoke lifts the catch" : "no spoke is near the catch");
            Mini.PressPrimary();
            yield return null;
        }

        // The hands: each has its fingers round a spoke of its side.
        private void AssertHandsOnTheSpokes(string when)
        {
            ArmRig[] arms = Eye.GetComponentsInChildren<ArmRig>();
            Assert.AreEqual(2, arms.Length, when + ": both hands are there");
            foreach (ArmRig arm in arms)
            {
                float nearest = float.PositiveInfinity;
                Vector3 palm = arm.Hand.position + arm.Hand.forward * 0.07f;
                for (float high = -30f; high <= 90f; high += 1f) nearest = Mathf.Min(nearest, (Winch.OnSpoke(arm.Left, high, 0.212f) - palm).magnitude);
                Assert.Less(nearest, 0.06f, $"{when}: the {(arm.Left ? "left" : "right")} hand is on the wheel");
            }
        }

        [UnityTest]
        public IEnumerator EachHaulAtTheCatch_TurnsTheWheelByASpoke_AndRaisesTheGate_ForAllToHear()
        {
            yield return Begin();
            Vector3 stood = Candle.position;
            Assert.IsNotNull(Winch, "its catch is on it");
            yield return Open();
            AssertHandsOnTheSpokes("before");
            Collider shut = Gate.GetComponentInChildren<Collider>();
            for (int haul = 1; haul <= Loot.WinchCranks; haul++)
            {
                yield return Haul(true);
                Assert.AreEqual(haul / (float)Loot.WinchCranks, Game.Model.Progress, 1e-3f, "it has held");
                if (haul == Loot.WinchCranks) break;
                yield return Until(() => Game.Ready, 2f, "the hands have hold of the next spokes");
                Assert.AreEqual(haul * WinchRig.Step, Winch.Turned, Loot.WinchRocks + 0.1f, "the wheel has gone on by a spoke");
                Assert.AreEqual(Game.Model.Progress * 3.2f, Gate.Raised, 0.12f, "and the gate is up as far as it was raised");
                Assert.IsFalse(Gate.IsOpen, "nobody can pass yet");
                Assert.IsTrue(shut.enabled);
                AssertHandsOnTheSpokes("after haul " + haul);
            }
            Assert.IsFalse(IsOver, "one sees it go up");
            yield return Until(() => IsOver, 3f, "it is over");
            Assert.IsTrue(Thing.Done);
            Assert.IsTrue(Gate.IsOpen, "the gate is open");
            Assert.AreEqual(3.2f, Gate.Raised, 0.05f);
            Assert.AreEqual(Loot.WinchCranks, Heard.Count(s => s == MinigameSound.WinchHauls), "each haul was heard");
            Assert.AreEqual(1, Heard.Count(s => s == MinigameSound.GateUp));
            yield return Wait(1f);
            Assert.AreEqual(Loot.WinchCranks * WinchRig.Step, Winch.Turned, 0.01f, "the catch holds the wheel where it is");
            AssertAllIsBack(stood);
        }

        [UnityTest]
        public IEnumerator AHaulWithNothingUnderTheCatch_TearsTheSpokesAway_AndTheGateDrops()
        {
            yield return Begin();
            yield return Open();
            yield return Haul(true);
            yield return Until(() => Game.Ready, 2f, "the hands have hold of the next spokes");
            float raised = Gate.Raised, turned = Winch.Turned;
            yield return Haul(false);
            Assert.AreEqual(1f / Loot.WinchCranks - Loot.WinchSlip, Game.Model.Progress, 1e-3f, "it has lost what a slip costs");
            yield return Until(() => Heard.Contains(MinigameSound.WinchSlips), 1f, "it is heard");
            yield return Until(() => Game.Ready, 2f, "the hands have hold of it again");
            Assert.Less(Gate.Raised, raised - 0.3f, "the gate has dropped");
            Assert.AreEqual(0f, Winch.Turned, Loot.WinchRocks + 0.1f, "the wheel is back by a spoke");
            Assert.IsFalse(IsOver, "one may go on");
            AssertHandsOnTheSpokes("after it");
        }

        [UnityTest]
        public IEnumerator TheCatchIsLifted_AndShines_JustWhenAHaulWouldHold()
        {
            yield return Begin();
            yield return Open();
            yield return Until(() => Game.Ready, 2f, "it can be hauled");
            var shows = new MaterialPropertyBlock();
            int times = 0;
            bool under = true;
            Quaternion level = Wheel.localRotation * Quaternion.AngleAxis(Winch.Turned, Vector3.right);
            float low = 0f, high = 0f;
            Heard.Clear();
            for (float t = 0f; t < 3.2f; t += Time.deltaTime)
            {
                yield return null;
                Nose.GetPropertyBlock(shows);
                float shines = shows.GetColor("_EmissiveColor").maxColorComponent;
                if (Off < 0.75f) Assert.IsTrue(Winch.Lifted > 0.99f && shines > 1f, $"a spoke is under it: {Winch.Lifted}, it shines {shines}");
                if (Off > 1.3f) Assert.IsTrue(Winch.Lifted < 0.01f && shines < 0.05f, $"none is under it: {Winch.Lifted}, it shines {shines}");
                if (Bar.InWindow && !under) times++;
                under = Bar.InWindow;
                (low, high) = (Mathf.Min(low, Winch.Turned), Mathf.Max(high, Winch.Turned));
                Assert.Less(Quaternion.Angle(level * Quaternion.AngleAxis(-Winch.Turned, Vector3.right), Wheel.localRotation), 0.1f, "the wheel itself has turned so far");
            }
            Assert.Greater(times, 2);
            Assert.AreEqual(times, Heard.Count(s => s == MinigameSound.WinchTicks), 1, "each time it is heard");
            Assert.Greater(high - low, Loot.WinchRocks * 0.8f, "it rocks to and fro");
            Assert.LessOrEqual(high - low, Loot.WinchRocks);
        }

        [UnityTest]
        public IEnumerator WhoLetsGo_LetsTheGateFallShut()
        {
            yield return Begin();
            Vector3 stood = Candle.position;
            yield return Open();
            yield return Haul(true);
            yield return Until(() => Game.Ready, 2f, "the hands have hold of the next spokes");
            yield return Haul(true);
            yield return Until(() => Game.Ready, 2f, "the hands have hold of the next spokes");
            Assert.Greater(Gate.Raised, 0.9f);
            Mini.PressCancel();
            yield return Until(() => IsOver, 1f, "they have let go");
            yield return Wait(1f);
            Assert.AreEqual(0f, Gate.Raised, 1e-3f, "the gate is down again");
            Assert.IsFalse(Gate.IsOpen);
            Assert.IsFalse(Thing.Done, "it can be tried again");
            Assert.AreEqual(0f, Winch.Turned, 1e-3f, "its wheel has run back");
            AssertAllIsBack(stood);
            yield return Open();
            Assert.AreEqual(0f, Game.Model.Progress, "from the beginning");
            yield return Haul(true);
            Assert.Greater(Game.Model.Progress, 0f);
        }

        [UnityTest]
        public IEnumerator ClicksWhileTheHandsAreOffIt_DoNothing()
        {
            yield return Begin();
            yield return Open();
            yield return Haul(true);
            float progress = Game.Model.Progress;
            float seconds = 0f;
            while (Game.Model.Progress == progress)
            {
                Assert.Less(seconds, 1.2f, "soon a click hauls again");
                Mini.PressPrimary();
                yield return null;
                seconds += Time.deltaTime;
            }
            Assert.Greater(seconds, 0.85f, "until the hands have hold of the next spokes, nothing is hauled");
        }

        [UnityTest]
        public IEnumerator TheSleevesAreNeverSeen_AndTheHandsAndTheCatchAreInThePicture()
        {
            yield return Begin();
            yield return Open();
            for (int i = 0; i < 2; i++)
            {
                yield return Until(() => Game.Ready, 2f, "it can be hauled");
                yield return Until(() => Bar.Marker > 0.95f, 2f, "it is at one end");
                AssertSleeves("at one end");
                AssertInPicture(Winch.OnSpoke(true, 45f, 0.3f), "the spoke at the catch");
                AssertInPicture(Winch.OnSpoke(false, 45f, 0.3f), "the other hand's spoke");
                AssertInPicture(Nose.bounds.center, "the catch");
                yield return Until(() => Bar.Marker < 0.05f, 2f, "it is at the other end");
                AssertSleeves("at the other end");
                yield return Haul(i == 0);
                for (float t = 0f; t < 0.85f; t += Time.deltaTime)
                {
                    AssertSleeves("while it is " + (i == 0 ? "hauled" : "torn away"));
                    yield return null;
                }
            }
        }
    }
}
