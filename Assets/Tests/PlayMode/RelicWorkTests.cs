using System.Collections;
using System.Linq;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Game;
using Gravelight.Loot;
using Gravelight.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>The cursed relic, played on the thing itself: a skull that twists in both hands, bites whoever holds it, and rises when it is held upright.</summary>
    public class RelicWorkTests : LootWorkFixture
    {
        // What the skin of a hand may be in the metal, how far a fingertip may be off it, and the hollow of the palm, metres.
        private const float Sinks = 0.008f, TipOff = 0.009f, PalmOff = 0.03f;
        // How deep the seen part of a sleeve may be in the altar, metres: it is soft, and as thick as a fist.
        private const float Pressed = 0.02f;

        protected override LootKind Kind => LootKind.CursedRelic;
        protected override PlayerClass Usually => PlayerClass.Rogue;

        private RelicRig Relic => Thing.GetComponentInChildren<RelicRig>();
        private RelicGame Game => (RelicGame)Raid.LootHost.Game;
        // The skull itself, and which way is up for it when it stands on its altar.
        private Transform Skull => Relic.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Relic");

        // A raid with so many flasks of holy water in the pack.
        private IEnumerator Begin(int holyWater, PlayerClass? as_ = null)
        {
            yield return Begin(as_);
            int had = Has(Loot.HolyWaterId);
            if (had > 0) Assert.IsTrue(Raid.Carry.Gear.TryRemove(Loot.HolyWaterId, had));
            if (holyWater > 0) Raid.Carry.Gear.Add(Loot.HolyWaterId, holyWater);
        }

        private IEnumerator Take()
        {
            yield return Open();
            yield return Until(() => Game.Ready, 2.5f, "the hands take it");
        }

        // The mouse that brings the mark there.
        private void Steer(float to) => Mini.Pointer = new Vector2((to - Game.Model.Mark) / Loot.RelicPerPixel * 0.3f, 0f);

        private IEnumerator Hold(float seconds, float at = 0f)
        {
            for (float t = 0f; t < seconds && !IsOver && Game.State == PuzzleState.Working; t += Time.deltaTime)
            {
                Steer(at);
                yield return null;
            }
        }

        // How far it leans, degrees, more than 0 to the right of who stands before it.
        private float Leans
        {
            get
            {
                Vector3 up = Relic.Frame.InverseTransformDirection(Relic.Held.up);
                return Mathf.Atan2(up.x, up.y) * Mathf.Rad2Deg;
            }
        }

        // How far a place is from the metal, less than 0 in it: seen from the middle of the skull, which has nothing hidden behind something else there.
        private float Off(ModelSurface metal, Vector3 place)
        {
            Vector3 middle = Relic.Held.TransformPoint(RelicRig.Middle), way = (place - middle).normalized;
            Assert.IsTrue(metal.Meets(middle + way * 0.4f, -way, 0.4f, out RaycastHit hit), "there is metal that way");
            return hit.distance - (0.4f - (place - middle).magnitude);
        }

        // Both hands have it: fingertips and thumbs on the metal, none of them in it. The hands are a picture behind the skull: "was" is where it was then.
        private void AssertHeld(Matrix4x4 was, string when)
        {
            using var metal = new ModelSurface(Skull.gameObject);
            Matrix4x4 since = Relic.Held.localToWorldMatrix * was.inverse;
            ArmRig[] arms = Eye.transform.Find("CloseUp").GetComponentsInChildren<ArmRig>();
            Assert.AreEqual(2, arms.Length, "both hands are there");
            foreach (ArmRig arm in arms)
            {
                string hand = arm.Left ? "left" : "right";
                float palm = Off(metal, since.MultiplyPoint(arm.Hand.TransformPoint(arm.PalmAt)));
                Assert.That(palm, Is.InRange(0f, PalmOff), $"the {hand} palm lies round it {when}, metres");
                int touch = 0;
                for (int f = 0; f < ArmRig.Fingers; f++)
                {
                    Transform last = arm.Joints[f * ArmRig.FingerJoints + 2];
                    float tip = Off(metal, since.MultiplyPoint(last.position + last.forward * (arm.Tips[f] - arm.Thick[f]))) - arm.Thick[f];
                    Assert.Greater(tip, -Sinks, $"finger {f} of the {hand} hand is in the metal {when}, metres");
                    if (tip < TipOff) touch++;
                }
                Assert.GreaterOrEqual(touch, 4, $"fingertips of the {hand} hand that touch it {when}");
            }
        }

        [UnityTest]
        public IEnumerator ItLeansAsTheCurseHasIt_AndBothHandsStayOnIt()
        {
            yield return Begin(0);
            Assert.IsNotNull(Relic, "there is a relic on the altar");
            yield return Take();
            foreach (float side in new[] { 1f, -1f, 0f })
            {
                yield return Hold(1.1f, side);
                Matrix4x4 was = Relic.Held.localToWorldMatrix;
                Steer(side);
                yield return null;
                Assert.AreEqual(side, Game.Model.Mark, 0.12f, "it is where the mouse has it");
                Assert.AreEqual(side * Loot.RelicLeans, Leans, side == 0f ? 5f : 7f, "and one sees how far it leans, degrees");
                AssertHeld(was, $"when the mark is at {side}");
                Assert.AreEqual(Game.Model.Inside, side == 0f);
            }
            // Left alone it goes its own way, and that is seen too.
            float least = 0f, most = 0f;
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                yield return null;
                (least, most) = (Mathf.Min(least, Leans), Mathf.Max(most, Leans));
            }
            Assert.Greater(most - least, 15f, "the curse twists it, degrees");
        }

        [UnityTest]
        public IEnumerator HeldUpright_ItRises_TheCurseLetsGo_AndItIsTaken()
        {
            yield return Begin(0);
            Vector3 stood = Candle.position;
            float health = Player.Health.Current;
            yield return Open();
            Assert.Greater(Relic.Level, 0.2f, "its sockets glow");
            yield return Until(() => Game.Ready, 2.5f, "the hands take it");
            Assert.AreEqual(health, Player.Health.Current, "it bites nobody before that");
            StringAssert.Contains("Holy water would make it safer", Named("Note").text);
            CollectionAssert.DoesNotContain(Heard, MinigameSound.RelicHisses);
            Assert.AreEqual(1, Heard.Count(s => s == MinigameSound.RelicWakes));

            float began = Time.time, low = Relic.Held.position.y;
            yield return Hold(Loot.RelicSeconds * 0.5f);
            Assert.AreEqual(Loot.RelicDrainPerSecond * (Time.time - began), health - Player.Health.Current, Loot.RelicDrainPerSecond * 0.1f, "it bites all the while");
            float half = Relic.Held.position.y;
            Assert.Greater(half, low + RelicRig.Rises * 0.25f, "it has risen off its altar");
            Assert.Greater(Heard.Count(s => s == MinigameSound.RelicBeats), 1, "its heart is heard");
            yield return Until(() => Game.State != PuzzleState.Working || Tick(), Loot.RelicSeconds, "the curse lets go");
            Assert.AreEqual(PuzzleState.Solved, Game.State);
            float left = Player.Health.Current;
            Assert.Greater(Relic.Held.position.y, half, "and still it rose");
            Assert.IsFalse(Thing.Done, "it is still in their hands");
            Assert.AreEqual(1, Heard.Count(s => s == MinigameSound.RelicYields));
            yield return Wait(0.6f);
            Assert.Less(Relic.Level, 0.05f, "its sockets are dark");
            Assert.Less(Mathf.Abs(Leans), 2f, "and it is quiet");
            Vector3 before = Relic.Held.position;
            yield return Until(() => IsOver, 2f, "it is taken");
            Assert.IsTrue(Thing.Done);
            Assert.AreEqual(1, Raid.Carry.LootItems.Count("cursed_relic"), "it is in their pack");
            Assert.IsFalse(Skull.gameObject.activeInHierarchy && Skull.GetComponentsInChildren<Renderer>().Any(r => r.enabled), "it is gone from the altar");
            Assert.Less(Vector3.Distance(Eye.transform.position, Relic.Held.position), Vector3.Distance(Eye.transform.position, before), "it was taken towards them");
            yield return Wait(1f);
            Assert.AreEqual(left, Player.Health.Current, "it bites no more");
            CollectionAssert.DoesNotContain(Heard, MinigameSound.RelicFalls);
            AssertAllIsBack(stood);
        }

        private bool Tick()
        {
            Steer(0f);
            return false;
        }

        [UnityTest]
        public IEnumerator HolyWaterIsPouredOverIt_AndTheCurseBitesLess()
        {
            yield return Begin(2);
            float health = Player.Health.Current;
            yield return Open();
            Assert.AreEqual(1, Has(Loot.HolyWaterId), "one flask is used up");
            StringAssert.Contains("the curse bites less", Named("Note").text);
            Transform flask = Eye.GetComponentsInChildren<Transform>().First(t => t.name.StartsWith(Loot.HolyWaterModel.name));
            Vector3 crown = Relic.Frame.TransformPoint(RelicRig.Crown);
            int ran = 0;
            Vector3 lip = Vector3.zero, up = Vector3.up;
            while (!Game.Ready)
            {
                yield return null;
                // The hand and what is in it are a picture behind.
                if (Game.Falling > 0 && flask != null && flask.gameObject.activeInHierarchy && Heard.Contains(MinigameSound.RelicHisses))
                {
                    if (ran++ is > 1 and < 14)
                    {
                        (lip, up) = (flask.TransformPoint(Vector3.up * RelicRig.FlaskLong), flask.up);
                        Assert.Greater(Vector3.Angle(up, Vector3.up), 90f, "it runs out of a flask that is tipped over");
                        Vector3 off = lip - crown;
                        Assert.Less(new Vector2(off.x, off.z).magnitude, 0.06f, "over the crown of the skull");
                        Assert.That(off.y, Is.InRange(0.02f, 0.12f), "a little over it");
                    }
                }
                Assert.AreEqual(health, Player.Health.Current, "nobody touches it yet");
            }
            Assert.Greater(ran, 10, "one sees it run");
            Assert.AreEqual(1, Heard.Count(s => s == MinigameSound.RelicHisses), "it hisses once");
            Assert.IsTrue(flask == null || !flask.gameObject.activeInHierarchy, "the flask is put away: both hands have the relic");
            float began = Time.time;
            yield return Hold(1.5f);
            Assert.AreEqual(Loot.RelicDrainPerSecond * Loot.HolyWaterDrain * (Time.time - began), health - Player.Health.Current, 0.3f, "it bites less");
            Assert.AreEqual(1, Has(Loot.HolyWaterId), "one flask was enough");
        }

        [UnityTest]
        public IEnumerator LetGo_ItFallsBackToWhereItStood_AndBitesNoMore([Values(1f, -1f, 0f)] float leaning)
        {
            yield return Begin(1);
            Vector3 stood = Candle.position;
            var home = new Pose(Skull.position, Skull.rotation);
            yield return Take();
            yield return Hold(2f);
            yield return Hold(0.9f, leaning);
            Assert.Greater(Vector3.Distance(home.position, Skull.position), 0.01f, "it is in their hands");
            Mini.PressCancel();
            yield return null;
            Assert.IsTrue(IsOver, "they let go");
            Assert.IsFalse(Thing.Done);
            float health = Player.Health.Current, highest = Skull.position.y;
            Assert.AreEqual(1, Heard.Count(s => s == MinigameSound.RelicFalls));
            for (float t = 0f; t < 1.3f; t += Time.deltaTime)
            {
                yield return null;
                Assert.Less(Skull.position.y, highest + 0.02f, "it falls, and does not fly");
                if (Eye.transform.Find("CloseUp") != null) AssertSleeves("when the eyes lean back");
            }
            Assert.Less(Vector3.Distance(home.position, Skull.position), 1e-4f, "it stands where it stood");
            Assert.Less(Quaternion.Angle(home.rotation, Skull.rotation), 0.05f, "and as it stood");
            Assert.AreEqual(health, Player.Health.Current, "it bites no more");
            Assert.Greater(Relic.Level, 0.1f, "its sockets go on glowing");
            AssertAllIsBack(stood);

            // The water is gone, the curse is not, and what was won before is lost.
            Assert.AreEqual(0, Has(Loot.HolyWaterId));
            yield return Take();
            Assert.Less(Game.Model.Progress, 0.02f);
            StringAssert.Contains("Holy water would make it safer", Named("Note").text);
        }

        [UnityTest]
        public IEnumerator WhoLeavesBeforeTheyTouchIt_LeavesItAsItStood([Values(0.1f, 0.9f, 1.9f)] float after)
        {
            yield return Begin(1);
            Vector3 stood = Candle.position;
            var home = new Pose(Skull.position, Skull.rotation);
            float health = Player.Health.Current;
            Assert.IsTrue(Raid.TryStartLoot(Thing), "it can be tried");
            yield return Wait(after);
            Assert.IsFalse(Game.Ready, "the hands are not on it yet");
            Mini.PressCancel();
            yield return null;
            Assert.IsTrue(IsOver, "they leave");
            Assert.Less(Vector3.Distance(home.position, Skull.position), 1e-4f, "it has not moved");
            CollectionAssert.DoesNotContain(Heard, MinigameSound.RelicFalls);
            yield return Wait(1f);
            Assert.AreEqual(health, Player.Health.Current);
            Assert.IsFalse(Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Any(b => b.GetType().Name == "GrainPour"), "nothing falls any more");
            AssertAllIsBack(stood);
        }

        // The skull and the note are in the picture, no sleeve ends in it, and no arm is in the marble. On this screen too, which is narrower than most.
        [UnityTest]
        public IEnumerator NothingIsCutOff_ForAnyoneWhoTakesIt([Values] PlayerClass who)
        {
            yield return Begin(1, who);
            float altar = 0f;
            string where = "nowhere";
            yield return Open();
            int seen = 0;
            void Look(string when)
            {
                AssertSleeves(when);
                if (++seen % 4 != 0) return;
                foreach (ArmRig arm in Eye.transform.Find("CloseUp").GetComponentsInChildren<ArmRig>())
                {
                    var skin = arm.GetComponentInChildren<SkinnedMeshRenderer>();
                    var shape = new Mesh();
                    skin.BakeMesh(shape, true);
                    foreach (Vector3 p in shape.vertices)
                    {
                        Vector3 at = skin.transform.TransformPoint(p), here = Relic.Frame.InverseTransformPoint(at), on = Eye.WorldToViewportPoint(at);
                        if (here.z < -0.45f || Mathf.Abs(here.x) > 0.75f || on.z < 0f || on.x < 0f || on.x > 1f || on.y < 0f || on.y > 1f || -here.y <= altar) continue;
                        (altar, where) = (-here.y, $"the {(arm.Left ? "left" : "right")} arm {when}");
                    }
                    Object.Destroy(shape);
                }
            }
            while (!Game.Ready)
            {
                Look("before they touch it");
                yield return null;
            }
            Rect note = On(Named("Note"));
            Assert.IsTrue(note.xMin > 0f && note.xMax < Screen.width && note.yMax < Screen.height, $"the whole note: {note}");
            foreach (float side in new[] { 1f, -1f, 0f })
                for (float t = 0f; t < 0.9f; t += Time.deltaTime)
                {
                    Steer(side);
                    Look("when it leans to " + side);
                    if (t > 0.6f) AssertInPicture(Relic.Held.TransformPoint(RelicRig.Crown), "its crown");
                    if (t > 0.6f) AssertInPicture(Relic.Held.position, "its chin");
                    yield return null;
                }
            Assert.Greater(note.yMin, Eye.WorldToScreenPoint(Relic.Held.TransformPoint(RelicRig.Crown)).y, "the note does not lie on the skull");
            while (!IsOver)
            {
                if (Game.State == PuzzleState.Working) Steer(0f);
                Look("until it is taken");
                yield return null;
            }
            while (Eye.transform.Find("CloseUp") != null)
            {
                AssertSleeves("when the eyes lean back");
                yield return null;
            }
            Assert.Less(altar, Pressed, "how deep a sleeve is in the altar, metres: " + where);
        }
    }
}
