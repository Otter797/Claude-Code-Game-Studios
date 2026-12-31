using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Loot;
using Gravelight.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>Pickpocketing, played on the sleeper themself: a purse that swings on their belt, a hand that waits under its path, and a dagger for its cord.</summary>
    public class PurseWorkTests : LootWorkFixture
    {
        // What the skin of a hand may be in the leather, how far a fingertip may be off it, and the hollow of the palm, metres.
        private const float Sinks = 0.008f, TipOff = 0.009f, PalmOff = 0.03f;
        // The two ends of where the window can be on the bar.
        private const float FarLeft = 0.255f, FarRight = 0.745f;

        protected override LootKind Kind => LootKind.Pickpocket;
        protected override PlayerClass Usually => PlayerClass.Rogue;

        private BodySkin _skin;
        private Transform[] _bones;
        private int[] _near;

        private BanditAI Sleeper => Thing.Victim;
        private PurseRig Purse => Sleeper.GetComponent<PurseRig>();
        private PickpocketGame Game => (PickpocketGame)Raid.LootHost.Game;
        private Transform CloseUpKit => Eye.transform.Find("CloseUp");
        private ArmRig Arm(bool left) => CloseUpKit.GetComponentsInChildren<ArmRig>().Single(a => a.Left == left);

        // Behind the sleeper, and nobody else is about.
        protected override void StandBefore()
        {
            foreach (BanditAI other in new List<BanditAI>(BanditAI.Living)) if (other != Sleeper) other.gameObject.SetActive(false);
            Transform own = Sleeper.transform;
            Stand(own.position - own.forward * 1.3f, own.eulerAngles.y);
        }

        // A raid with the sleeper as the game has them. Their model may not be shared, so a copy of the project can be without it.
        private IEnumerator BeginOnTheBody(float? nod = null)
        {
            var own = UnityEditor.AssetDatabase.LoadAssetAtPath<BanditConfig>("Assets/Gravelight/Config/BanditConfig.asset");
            Assume.That(own.Model, Is.Not.Null, "its model may not be shared");
            Assume.That(EnemyModel.MissingMesh(own.Model), Is.False);
            Vector2 cooldown = Configs.Bandit.AttackCooldown;
            float notices = Configs.Bandit.DetectionRadius;
            UnityEditor.EditorUtility.CopySerialized(own, Configs.Bandit);
            (Configs.Bandit.AttackCooldown, Configs.Bandit.DetectionRadius) = (cooldown, notices);
            // They nod by the clock: so far through a nod, as a share of it, they are when the raid begins.
            while (nod is float share && Mathf.Repeat(Time.time / own.SleepNod - share, 1f) > 1.01f * Frame / own.SleepNod) yield return null;
            yield return Begin();
            Assert.IsTrue(Sleeper.GetComponent<EnemyModel>().TrySkin(out _skin, out _bones));
            Matrix4x4[] now = System.Array.ConvertAll(_bones, b => b.localToWorldMatrix);
            _near = Enumerable.Range(0, _skin.Places.Length).Where(i => (_skin.Where(i, now) - Purse.Frame.TransformPoint(PurseRig.Middle)).magnitude < 0.34f).ToArray();
            Assert.Greater(_near.Length, 300, "it hangs on them");
        }

        // The places of the skin near the purse, as the body stands now.
        private Vector3[] Skin()
        {
            Matrix4x4[] now = System.Array.ConvertAll(_bones, b => b.localToWorldMatrix);
            return System.Array.ConvertAll(_near, i => _skin.Where(i, now));
        }

        // How far the bag is off the body, metres; less than 0 = in it.
        private float OffTheBody()
        {
            Vector3 middle = Purse.Hangs.TransformPoint(PurseRig.Middle);
            float off = 1f;
            foreach (Vector3 place in Skin())
                if ((place - middle).sqrMagnitude < 0.13f * 0.13f) off = Mathf.Min(off, PurseRig.Off(Purse.Hangs.InverseTransformPoint(place)));
            return off;
        }

        // Begins it, with the window at that place of the bar if one is wanted, and waits for the hand to be ready.
        private IEnumerator Take(float? window = null)
        {
            for (int seed = 0; window != null; seed++)
            {
                Random.InitState(seed);
                if (Mathf.Abs(((PickpocketGame)Thing.CreateGame(Raid.LootContext())).Bar.WindowCentre - window.Value) > 0.005f) continue;
                Random.InitState(seed);
                break;
            }
            Assert.IsTrue(Raid.TryStartLoot(Thing), "it can be tried");
            if (window != null) Assert.AreEqual(window.Value, Game.Bar.WindowCentre, 0.01f, "the dice have the window there");
            yield return Until(() => Game.Ready, 2.5f, "the hand waits under it");
        }

        private float FromTheWindow => Mathf.Abs(Game.Bar.Marker - Game.Bar.WindowCentre);

        private IEnumerator CloseTheHand(bool onIt)
        {
            yield return Until(() => onIt ? FromTheWindow < 0.02f : FromTheWindow > 0.25f, 3f, "it swings there");
            Mini.PressPrimary();
            yield return null;
            Assert.AreEqual(onIt ? PuzzleState.Solved : PuzzleState.Failed, Game.State);
        }

        // Every place of what one sees of an arm, in the world.
        private static Vector3[] Seen(ArmRig arm)
        {
            var skin = arm.GetComponentInChildren<SkinnedMeshRenderer>();
            var shape = new Mesh();
            skin.BakeMesh(shape, true);
            Vector3[] places = System.Array.ConvertAll(shape.vertices, p => skin.transform.TransformPoint(p));
            Object.Destroy(shape);
            return places;
        }

        private float OffTheBag(IEnumerable<Vector3> places) => places.Min(p => PurseRig.Off(Purse.Hangs.InverseTransformPoint(p)));

        private Vector3[] Blade()
        {
            MeshFilter blade = CloseUpKit.GetComponentsInChildren<MeshFilter>().Single(f => f.name == "dagger");
            return System.Array.ConvertAll(blade.sharedMesh.vertices, blade.transform.TransformPoint);
        }

        // The right hand has it: its palm under it, fingertips and thumb on the leather and none of them in it.
        private void AssertHeld(string when)
        {
            ArmRig arm = Arm(left: false);
            Assert.That(OffTheBag(new[] { arm.Hand.TransformPoint(arm.PalmAt) }), Is.InRange(0f, PalmOff), $"the palm is under it {when}, metres");
            int touch = 0;
            for (int f = 0; f < ArmRig.Fingers; f++)
            {
                Transform last = arm.Joints[f * ArmRig.FingerJoints + 2];
                float tip = OffTheBag(new[] { last.position + last.forward * (arm.Tips[f] - arm.Thick[f]) }) - arm.Thick[f];
                Assert.Greater(tip, -Sinks, $"finger {f} is in the leather {when}, metres");
                if (tip < TipOff) touch++;
            }
            Assert.GreaterOrEqual(touch, 4, $"fingertips that touch it {when}");
        }

        private Renderer Part(string name) => Purse.Frame.GetComponentsInChildren<Renderer>(true).Single(r => r.name == name);
        private bool IsSeen(string part) => Part(part).enabled && Part(part).gameObject.activeInHierarchy;

        // ------------------------------------------------------------------ the sleeper and what hangs on them

        [UnityTest]
        public IEnumerator ThePurse_HangsOnTheirBelt_AndIsNeverInTheBody()
        {
            yield return BeginOnTheBody();
            Assert.IsTrue(Purse.Placed);
            yield return Wait(Configs.Bandit.SleepNod);
            Transform belt = Purse.Frame.Find("Belt");
            float least = 1f, most = -1f;
            void Look(string when)
            {
                Assert.Greater(OffTheBody(), -0.001f, $"the bag is in the body {when}, metres");
                float strap = 1f;
                foreach (Vector3 place in Skin())
                {
                    Vector3 on = belt.InverseTransformPoint(place);
                    if (Mathf.Abs(on.x) < 0.012f && on.y > 0f && on.y < PurseRig.StrapHigh - 0.02f) strap = Mathf.Min(strap, on.z);
                }
                Assert.That(strap, Is.InRange(0f, 0.012f), $"the strap lies on the belt {when}, metres");
            }
            // Through a whole nod of theirs, by itself; and through its whole swing when someone is at it.
            for (float t = 0f; t < Configs.Bandit.SleepNod; t += Time.deltaTime)
            {
                Look("by itself");
                yield return null;
            }
            yield return Take();
            for (float t = 0f; t < 2.2f; t += Time.deltaTime)
            {
                Look("as it swings");
                (least, most) = (Mathf.Min(least, Purse.Swing), Mathf.Max(most, Purse.Swing));
                yield return null;
            }
            Assert.AreEqual(-Loot.PurseSwings, least, 1.5f);
            Assert.AreEqual(Loot.PurseSwings, most, 1.5f);
        }

        [UnityTest]
        public IEnumerator ThePurse_IsNeverInTheBody_WheneverItWasHungOn([Values(0f, 0.2f, 0.4f, 0.6f, 0.8f)] float nod)
        {
            yield return BeginOnTheBody(nod);
            yield return Wait(Configs.Bandit.SleepNod);   // in their first nod it learns how near the body comes
            // However far they have nodded, and wherever in its swing it is then.
            float least = 1f;
            string where = "";
            for (float t = 0f; t < Configs.Bandit.SleepNod; t += Time.deltaTime)
            {
                Vector3[] skin = System.Array.ConvertAll(Skin(), Purse.Frame.InverseTransformPoint);
                for (float swing = -Loot.PurseSwings; swing <= Loot.PurseSwings; swing += 5f)
                {
                    Quaternion back = Quaternion.Inverse(Purse.Hanging(swing));
                    foreach (Vector3 place in skin)
                    {
                        Vector3 at = back * place;
                        if ((at - PurseRig.Middle).sqrMagnitude > 0.07f * 0.07f) continue;
                        float off = PurseRig.Off(at);
                        if (off < least) (least, where) = (off, $"{t:F2} s later, swung {swing:F0} degrees");
                    }
                }
                yield return null;
            }
            Assert.Greater(least, 0f, $"the bag is in the body {where}, metres");
        }

        [UnityTest]
        public IEnumerator TheSleeper_StandsWithTheSwordOnTheFloor_AndTheHeadBowed_UntilTheyWake()
        {
            yield return BeginOnTheBody();
            Transform[] all = Sleeper.GetComponentsInChildren<Transform>();
            Transform sword = all.Single(t => t.name == "Sword" && t.parent.name.Contains("RightHand")), head = all.Single(t => t.name.Contains(":Head_"));
            float floor = Sleeper.transform.position.y, far = sword.GetComponentsInChildren<MeshFilter>().Max(f => f.sharedMesh.vertices.Max(p => sword.InverseTransformPoint(f.transform.TransformPoint(p)).z));
            Vector3 Point() => sword.TransformPoint(Vector3.forward * far);
            Vector3 stood = Point();
            for (float t = 0f; t < Configs.Bandit.SleepNod; t += Time.deltaTime)
            {
                Assert.AreEqual(floor, Point().y, 0.012f, "the sword's point is on the floor, metres");
                Assert.Less(Vector3.Distance(stood, Point()), 0.08f, "and stays there, metres");
                Assert.Less(head.up.y, 0.85f, "the head is bowed");
                yield return null;
            }
            Sleeper.Wake();
            yield return Wait(0.8f);
            Assert.Greater(Point().y, floor + 0.3f, "woken, they take it up, metres");
        }

        [UnityTest]
        public IEnumerator ASleeperWhoIsKilled_KeepsThePurseOnThem()
        {
            yield return BeginOnTheBody();
            float Off() => Skin().Min(p => Vector3.Distance(p, Purse.Frame.position));
            float hung = Off();
            Sleeper.Wound(10000f, Player.transform.position);
            Assert.IsTrue(Sleeper.IsDead);
            for (float t = 0f; t < 2.5f; t += Time.deltaTime)
            {
                yield return null;
                Assert.Less(Off(), hung + 0.03f, "it falls with them, metres");
            }
            Assert.Less(Purse.Frame.position.y, Sleeper.transform.position.y + 0.6f, "they lie on the floor");
        }

        // ------------------------------------------------------------------ the one try

        [UnityTest]
        public IEnumerator ThePurse_SwingsAsTheMarkerGoes_AndTheHandWaitsWhereTheWindowIs([Values(FarLeft, FarRight)] float window)
        {
            yield return Begin();
            yield return Take(window);
            float over = 1f, away = 0f, touches = 1f, blade = 1f, marker = Game.Bar.Marker;
            for (float t = 0f; t < 2.2f; t += Time.deltaTime)
            {
                yield return null;
                Assert.AreEqual(Loot.PurseSwings * Mathf.Sin((marker - 0.5f) * Mathf.PI), Purse.Swing, 0.1f, "it swings as the marker goes, degrees");
                // Seen from the purse as it hangs then: the cord points at the hand that it swings over.
                Vector3 palm = Purse.Hangs.InverseTransformPoint(Arm(left: false).Hand.TransformPoint(Arm(left: false).PalmAt));
                float aside = Mathf.Abs(palm.x);
                if (Mathf.Abs(marker - window) < 0.02f)
                {
                    over = Mathf.Min(over, aside);
                    Assert.Less(palm.y, -PurseRig.Long, "the hand is under it, metres");
                }
                if (Mathf.Abs(marker - window) > 0.5f) away = Mathf.Max(away, aside);
                touches = Mathf.Min(touches, OffTheBag(Seen(Arm(left: false))));
                blade = Mathf.Min(blade, OffTheBag(Blade()));
                marker = Game.Bar.Marker;
            }
            Assert.Less(over, 0.025f, "where the window is, it is over the hand, metres");
            Assert.Greater(away, 0.1f, "at the other end it is not, metres");
            Assert.Greater(touches, 0.004f, "and it does not brush the hand that waits, metres");
            Assert.Greater(blade, 0.03f, "nor the blade, metres");
            CollectionAssert.Contains(Heard, MinigameSound.PurseSwings);
            CollectionAssert.Contains(Played, Configs.Audio.PurseSwings);
            Assert.AreEqual(PuzzleState.Working, Game.State);
        }

        [UnityTest]
        public IEnumerator AHandClosedInTime_HasThePurse_CutsItLoose_AndTheySleepOn([Values(0.5f, FarLeft, FarRight)] float window)
        {
            bool ownBody = window != 0.5f;   // a copy of the project without their model has plain shapes for them
            yield return ownBody ? BeginOnTheBody() : Begin();
            Vector3 stood = Candle.position;
            int gold = Raid.Carry.LootGold;
            yield return Take(window);
            yield return CloseTheHand(onIt: true);
            Assert.IsTrue(Game.Lingers, "one sees what comes of it");
            Assert.AreEqual(1, Heard.Count(s => s == MinigameSound.PurseCaught));
            yield return Wait(0.24f);
            Assert.IsFalse(Purse.IsCut);
            AssertHeld("when it is caught");
            // The blade goes to the cord and through it, and not into who wears it.
            Vector3 cord = Vector3.zero;
            float near = 1f;
            for (float t = 0f; !Purse.IsCut; t += Time.deltaTime)
            {
                Assert.Less(t, 1f, "it is cut");
                cord = Purse.Hangs.TransformPoint(Vector3.down * PurseRig.CutAt);
                near = Blade().Min(p => Vector3.Distance(p, cord));
                yield return null;
            }
            Assert.Less(near, 0.02f, "the blade is at the cord when that is cut, metres");
            CollectionAssert.Contains(Heard, MinigameSound.PurseCut);
            if (ownBody)
            {
                Vector3[] body = System.Array.ConvertAll(Skin(), Purse.Frame.InverseTransformPoint);
                foreach (Vector3 at in Blade().Where((_, i) => i % 5 == 0).Select(Purse.Frame.InverseTransformPoint))
                    foreach (Vector3 p in body)
                        if (Mathf.Abs(p.x - at.x) < 0.01f && Mathf.Abs(p.y - at.y) < 0.01f) Assert.Less(at.z, p.z + 0.001f, "the blade is in the body, metres");
            }
            yield return Wait(0.36f);
            AssertHeld("when it is taken away");
            Assert.Greater(Vector3.Distance(Purse.Hangs.position, Purse.Frame.position), 0.03f, "it goes with the hand, metres");
            yield return Until(() => IsOver, 2f, "it is over");
            Assert.IsTrue(Thing.Done);
            Assert.IsFalse(Purse.HasBag);
            Assert.IsFalse(IsSeen(PurseRig.Bag));
            foreach (string left in new[] { PurseRig.Strap, PurseRig.Rivets, PurseRig.Ring, PurseRig.Stub }) Assert.IsTrue(IsSeen(left), $"the {left} stays on the belt");
            Assert.IsFalse(IsSeen(PurseRig.Cords));
            Assert.IsTrue(Sleeper.IsAsleep, "they sleep on");
            Assert.Greater(Raid.Carry.LootGold, gold);
            CollectionAssert.DoesNotContain(Heard, MinigameSound.PurseMissed);
            yield return Wait(0.8f);
            AssertAllIsBack(stood);
        }

        [UnityTest]
        public IEnumerator AHandClosedOnNothing_WakesThem_AndThePurseStaysWhereItIs()
        {
            yield return BeginOnTheBody();
            Vector3 stood = Candle.position;
            yield return Take();
            yield return CloseTheHand(onIt: false);
            Assert.IsTrue(Game.Lingers, "one sees the hand miss it");
            Assert.AreEqual(1, Heard.Count(s => s == MinigameSound.PurseMissed));
            Assert.IsTrue(Sleeper.IsAsleep, "not before that");
            yield return Wait(0.25f);
            Assert.Greater(OffTheBag(Seen(Arm(left: false))), 0f, "the hand has not got it, metres");
            yield return Until(() => IsOver, 2f, "it is over");
            Assert.IsFalse(Sleeper.IsAsleep);
            Assert.IsTrue(Sleeper.IsAware);
            Assert.IsTrue(Thing.Done, "there is no second try");
            Assert.IsFalse(Purse.IsCut);
            foreach (string part in new[] { PurseRig.Strap, PurseRig.Ring, PurseRig.Bag, PurseRig.Cords }) Assert.IsTrue(IsSeen(part), $"the {part} is still there");
            Assert.AreEqual(0, Raid.Carry.LootGold);
            CollectionAssert.DoesNotContain(Heard, MinigameSound.PurseCut);
            yield return Wait(0.8f);
            AssertAllIsBack(stood);
        }

        [UnityTest]
        public IEnumerator WhoBacksOff_WakesNobody_AndThePurseSwingsOut()
        {
            yield return Begin();
            Vector3 stood = Candle.position;
            yield return Take();
            yield return Until(() => Game.Bar.Marker > 0.9f, 3f, "it is far out");
            Mini.PressCancel();
            yield return null;
            yield return null;
            Assert.IsTrue(IsOver);
            Assert.IsFalse(Thing.Done);
            Assert.IsTrue(Sleeper.IsAsleep);
            float least = 0f;
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                yield return null;
                least = Mathf.Min(least, Purse.Swing);
            }
            Assert.Less(least, -5f, "it swings back by itself, degrees");
            AssertAllIsBack(stood);
            yield return Wait(4f);
            Assert.Less(Mathf.Abs(Purse.Swing), 3f, "and hangs still in the end, degrees");
            yield return Take();
            Assert.IsTrue(Game.Ready, "it can be tried again");
        }

        [UnityTest]
        public IEnumerator WhenSomethingElseWakesThem_TheHandsAreTakenBack()
        {
            yield return Begin();
            Vector3 stood = Candle.position;
            yield return Take();
            Sleeper.HearNoise(Sleeper.transform.position + Vector3.right, 5f);
            Assert.IsFalse(Sleeper.IsAsleep);
            yield return null;
            yield return null;
            Assert.IsTrue(IsOver, "nobody picks the pocket of someone who looks round");
            Assert.IsFalse(Thing.Done);
            Assert.IsFalse(Thing.IsOffered(Player, Loot));
            yield return Wait(0.8f);
            AssertAllIsBack(stood);
        }

        [UnityTest]
        public IEnumerator ThePurse_TheHands_AndTheNote_AreInThePicture([Values(FarLeft, FarRight)] float window)
        {
            yield return Begin();
            yield return Take(window);
            for (float t = 0f; t < 1.1f; t += Time.deltaTime)
            {
                AssertInPicture(Purse.Hangs.TransformPoint(PurseRig.Middle), "the purse");
                if ((int)(t / Frame) % 6 == 0) Assert.AreEqual(2, AssertSleeves("while it swings"));
                yield return null;
            }
            foreach (bool left in new[] { false, true }) AssertInPicture(Arm(left).Hand.TransformPoint(Arm(left).PalmAt), left ? "the left hand" : "the right hand");
            Text note = Named("Note"), help = Texts.Single(t => t.text.Contains("RMB"));
            StringAssert.Contains("One try", note.text);
            StringAssert.Contains("close your hand", help.text);
            Rect words = On(note), below = On(help);
            Assert.IsTrue(words.xMin > 0f && words.xMax < Screen.width && words.yMin > 0f, $"the note is on the screen: {words}");
            Assert.IsFalse(words.Overlaps(below), $"the note {words} is not on the help {below}");
            yield return CloseTheHand(onIt: true);
            Assert.IsNull(Named("Note"), "it is decided");
            for (float t = 0f; !IsOver; t += Time.deltaTime)
            {
                Assert.Less(t, 3f, "it is over");
                if ((int)(t / Frame) % 4 == 0) AssertSleeves($"{t:F2} s after the hand has closed");
                yield return null;
            }
        }
    }
}
