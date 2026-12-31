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
    /// <summary>The puzzle box, played on its lid: a fingertip that pushes three rings of signs round until their suns are at the mark.</summary>
    public class PuzzleWorkTests : LootWorkFixture
    {
        protected override LootKind Kind => LootKind.PuzzleBox;
        protected override PlayerClass Usually => PlayerClass.Fighter;

        private PuzzleRig Box => Thing.GetComponentInChildren<PuzzleRig>();
        private PuzzleBoxGame Game => (PuzzleBoxGame)Raid.LootHost.Game;

        // The ring that goes along with each of them.
        private static int DraggedBy(int ring) => (ring + 1) % PuzzleRig.Rings;

        // Where the tip of the first finger is, in the frame of the box.
        private Vector3 Fingertip()
        {
            ArmRig arm = Eye.GetComponentsInChildren<ArmRig>().Single(a => !a.Left);
            Transform last = arm.Joints[1 * ArmRig.FingerJoints + 2];
            return Box.Frame.InverseTransformPoint(last.position + last.forward * (arm.Tips[1] - arm.Thick[1]));
        }

        private static float Out(Vector3 at) => new Vector2(at.x, at.z).magnitude;

        // Moves the mouse until the finger is over the middle of that ring.
        private IEnumerator PointAt(int ring)
        {
            float middle = Out(PuzzleRig.On(ring, 0f));
            for (int i = 0; i < 90; i++)
            {
                Vector3 tip = Fingertip();
                float off = middle - Out(tip);
                if (Mathf.Abs(off) < 0.002f && i > 8) yield break;
                Mini.Pointer = new Vector2(tip.x, tip.z).normalized * Mathf.Clamp(off / 0.0009f, -25f, 25f);
                yield return null;
            }
            Assert.Fail($"the finger does not come to ring {ring + 1}: it is {Out(Fingertip())} from the middle, that is {middle}");
        }

        private void AssertShows(int[] values, string when)
        {
            CollectionAssert.AreEqual(values, Game.Model.Values(), when);
            for (int i = 0; i < PuzzleRig.Rings; i++)
            {
                Transform ring = Box.GetComponentsInChildren<Transform>().Single(t => t.name == PuzzleRig.RingName + (i + 1));
                Assert.Less(Quaternion.Angle(ring.localRotation, Quaternion.AngleAxis(values[i] * PuzzleRig.Step, Vector3.up)), 0.5f, $"{when}: ring {i + 1} of the lid shows it");
            }
        }

        [UnityTest]
        public IEnumerator AFingertip_PushesTheRingItIsOn_AndTheOneThatHangsOnItGoesAlong()
        {
            yield return Begin();
            Assert.IsNotNull(Box, "its rings are on it");
            int[] shows = { 1, 3, 4 };
            Box.Show(shows);
            yield return Open();
            AssertShows(shows, "at first");
            for (int ring = PuzzleRig.Rings - 1; ring >= 0; ring--)
            {
                yield return PointAt(ring);
                Mini.PressPrimary();
                float from = Box.Turned(ring), farthest = 0f, gone = 0f;
                yield return null;
                while (!Game.Ready)
                {
                    if (gone > 1f && gone < PuzzleRig.Step - 1f)
                    {
                        // It goes with the ring, on its face. The hand is moved after the ring: here it is where that was a picture ago.
                        Vector3 tip = Fingertip(), on = PuzzleRig.On(ring, 90f + gone);
                        farthest = Mathf.Max(farthest, (tip - on).magnitude);
                    }
                    gone = Box.Turned(ring) - from;
                    yield return null;
                }
                Assert.That(farthest, Is.InRange(0.002f, 0.013f), $"how far the middle of the fingertip is from the stud that it pushes, on ring {ring + 1}, metres");
                shows[ring]++;
                shows[DraggedBy(ring)]++;
                AssertShows(shows.Select(v => v % PuzzleRig.Signs).ToArray(), $"after ring {ring + 1}");
                shows = Game.Model.Values();
            }
            Assert.AreEqual(3, Heard.Count(s => s == MinigameSound.BoxTurns), "each time it is heard");
        }

        [UnityTest]
        public IEnumerator SpaceOrShift_TurnsItBack_AndANumberIsARing()
        {
            yield return Begin();
            Box.Show(new[] { 3, 3, 3 });
            yield return Open();
            yield return PointAt(1);
            Mini.PressAlternate();
            yield return null;
            yield return Until(() => Game.Ready, 1f, "it is turned");
            AssertShows(new[] { 3, 2, 2 }, "with space");
            Mini.Shift = true;
            Mini.PressPrimary();
            yield return null;
            yield return Until(() => Game.Ready, 1f, "it is turned");
            AssertShows(new[] { 3, 1, 1 }, "with shift");
            Mini.PressNumber(3);
            yield return null;
            yield return Until(() => Game.Ready, 1f, "it is turned");
            AssertShows(new[] { 2, 1, 0 }, "with shift and a number");
            Assert.AreEqual(1, Heard.Count(s => s == MinigameSound.BoxSun), "a sun at the mark is heard");
            Mini.Shift = false;
            Mini.PressNumber(1);
            yield return null;
            yield return Until(() => Game.Ready, 1f, "it is turned");
            AssertShows(new[] { 3, 2, 0 }, "with a number");
        }

        [UnityTest]
        public IEnumerator WhatIsAskedForWhileItTurns_ComesAfterIt()
        {
            yield return Begin();
            Box.Show(new[] { 1, 1, 2 });
            yield return Open();
            foreach (int number in new[] { 1, 3, 1, 2 })
            {
                Mini.PressNumber(number);
                yield return null;
            }
            yield return Until(() => Game.Ready, 1.4f, "all four are done, and faster than one by one");
            Assert.AreEqual(4, Game.Model.Turns);
            AssertShows(new[] { 4, 4, 4 }, "after four turns");
        }

        [UnityTest]
        public IEnumerator WhenAllSunsAreAtTheMark_TheLidSpringsOpen_AndTheGoldIsTheirs()
        {
            yield return Begin();
            Vector3 stood = Candle.position;
            Box.Show(new[] { 0, 5, 5 });
            yield return Open();
            Renderer gold = Box.GetComponentsInChildren<Renderer>().Single(r => r.name == "Coins");
            Transform ring = Box.GetComponentsInChildren<Transform>().Single(t => t.name == PuzzleRig.RingName + 1);
            float shut = ring.position.y;
            Mini.PressNumber(2);
            yield return Until(() => Game.State == PuzzleState.Solved, 1f, "that was the last turn");
            Assert.AreEqual(0f, Box.Opened, "first one sees the suns");
            yield return Until(() => Box.Opened > 0.95f, 1.5f, "the lid springs open");
            Assert.IsFalse(IsOver);
            Assert.IsTrue(Heard.Contains(MinigameSound.BoxOpens));
            Assert.Greater(ring.position.y, shut + 0.05f, "its rings go up with it");
            yield return Wait(0.8f);
            Assert.IsTrue(gold.enabled && gold.gameObject.activeInHierarchy, "there is gold in it");
            AssertInPicture(gold.bounds.center, "the gold");
            yield return Until(() => IsOver, 2f, "it is over");
            Assert.IsTrue(Thing.Done);
            yield return Wait(1f);
            AssertAllIsBack(stood);
            Assert.AreEqual(1f, Box.Opened, "it stays open");
            Assert.IsFalse(gold.gameObject.activeInHierarchy, "and what was in it is gone");
        }

        [UnityTest]
        public IEnumerator WhoLeaves_FindsTheRingsAsTheyWereLeft()
        {
            yield return Begin();
            Vector3 stood = Candle.position;
            Box.Show(new[] { 2, 3, 1 });
            yield return Open();
            Mini.PressNumber(1);
            yield return Until(() => Game.Model.Turns == 1, 1f, "it begins to turn");
            yield return Wait(0.1f);
            Mini.PressCancel();   // while it turns
            yield return null;
            yield return Until(() => IsOver, 0.5f, "they leave");
            yield return Wait(1f);
            AssertAllIsBack(stood);
            Assert.IsFalse(Thing.Done);
            Assert.AreEqual(0f, Box.Opened, "it is shut");
            CollectionAssert.AreEqual(new[] { 3, 4, 1 }, Box.Values);
            yield return Open();
            AssertShows(new[] { 3, 4, 1 }, "when they come back");
        }

        [UnityTest]
        public IEnumerator TheRingsAreInThePicture_AndNoSleeveEndsThere()
        {
            yield return Begin();
            Box.Show(new[] { 0, 5, 5 });
            yield return Open();
            void Look(string when)
            {
                Assert.AreEqual(2, AssertSleeves(when), "both arms are there");
                foreach (float angle in new[] { 0f, 90f, 180f, 270f }) AssertInPicture(Box.Frame.TransformPoint(PuzzleRig.On(0, angle) * 1.2f), $"the lid at {angle} degrees, {when},");
                Vector3 mark = Eye.WorldToScreenPoint(Box.Frame.TransformPoint(new Vector3(0f, 0.01f, 0.09f)));
                Assert.Greater(On(Named("Note")).yMin, mark.y, "what is written is over it");
            }
            for (int ring = 0; ring < PuzzleRig.Rings; ring++)
            {
                yield return PointAt(ring);
                Look("at ring " + (ring + 1));
            }
            Mini.PressNumber(2);
            yield return Until(() => Game.State == PuzzleState.Solved, 1f, "that was the last turn");
            while (!IsOver && Eye.transform.Find("CloseUp") != null)
            {
                AssertSleeves("when it opens");
                yield return null;
            }
        }
    }
}
