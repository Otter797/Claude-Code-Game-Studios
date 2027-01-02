using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Loot;
using Gravelight.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>The alchemist's seal, played on the table: a hand that takes painted jars, pours out of them into the dish, and puts them back.</summary>
    public class SealWorkTests : LootWorkFixture
    {
        // How deep the glove or the sleeve may be in a jar that stands on the table, metres.
        private const float Grazes = 0.01f;

        protected override LootKind Kind => LootKind.AlchemistSeal;
        protected override PlayerClass Usually => PlayerClass.Wizard;

        private SealRig Seal => Thing.GetComponentInChildren<SealRig>();
        private SequenceGame Game => (SequenceGame)Raid.LootHost.Game;
        private int Reagents => Has(Loot.ReagentsId);
        private ArmRig Hand => Eye.GetComponentsInChildren<ArmRig>().Single(a => !a.Left);

        // Where the middle of a finger's tip is.
        private Vector3 Tip(int finger)
        {
            Transform last = Hand.Joints[finger * ArmRig.FingerJoints + 2];
            return last.position + last.forward * (Hand.Tips[finger] - Hand.Thick[finger]);
        }

        // A mixture that is not the one of the note, of three stuffs.
        private int[] Wrong => new[] { Game.Model.Answer[2], Game.Model.Answer[1], Game.Model.Answer[0] };

        // Chooses a jar with the mouse and clicks.
        private IEnumerator Ask(int jar)
        {
            Mini.Pointer = Game.WayTo(jar);
            yield return null;
            Assert.AreEqual(jar, Game.Chosen, "the mouse goes along the row");
            Mini.PressPrimary();
            yield return null;
        }

        private IEnumerator Mix(IEnumerable<int> jars)
        {
            int place = 0;
            foreach (int jar in jars)
            {
                yield return Until(() => Game.Ready, 2.5f, "the hand is free");
                yield return Ask(jar);
                yield return Until(() => Seal.SignIn(place) == jar, 2f, "it is poured and its sign is lit");
                place++;
            }
        }

        private void AssertJarsStand(string when)
        {
            for (int i = 0; i < SealRig.Jars; i++)
            {
                Assert.Less((Seal.JarOf(i).localPosition - Seal.HomeOf(i)).magnitude, 1e-4f, $"jar {i + 1} stands where it belongs {when}");
                Assert.Less(Vector3.Angle(Seal.JarOf(i).up, Vector3.up), 0.01f, $"jar {i + 1} is upright {when}");
            }
        }

        private void AssertDishIsEmpty(string when)
        {
            for (int k = 0; k < SealRig.Places; k++)
            {
                Assert.AreEqual(-1, Seal.SignIn(k), "no sign is lit " + when);
                Assert.IsTrue(Seal.HeapOf(k) == null, "nothing lies in the dish " + when);
            }
        }

        [UnityTest]
        public IEnumerator AJarIsTaken_ItRunsIntoTheDish_AndItIsPutBack()
        {
            yield return Begin();
            Assert.IsNotNull(Seal, "there is a seal on the table");
            AssertJarsStand("at first");
            int had = Reagents;
            yield return Open();
            int[] jars = Wrong;
            for (int place = 0; place < jars.Length; place++)
            {
                int jar = jars[place];
                yield return Until(() => Game.Ready, 2.5f, "the hand is free");
                Heard.Clear();
                yield return Ask(jar);
                yield return Until(() => Game.Held == jar, 1.5f, "it is in the hand");
                Transform stands = Seal.JarOf(jar);
                float near = float.MaxValue, far = 0f;
                int ran = 0;
                Vector3 belly = stands.TransformPoint(Vector3.up * SealRig.Waist), axis = stands.up;
                while (Seal.SignIn(place) < 0)
                {
                    yield return null;
                    // The hand is moved after the jar: here it is where that was a picture ago.
                    if (Game.Held == jar)
                    {
                        float off = Vector3.Cross(Tip(2) - belly, axis).magnitude;
                        (near, far) = (Mathf.Min(near, off), Mathf.Max(far, off));
                    }
                    (belly, axis) = (stands.TransformPoint(Vector3.up * SealRig.Waist), stands.up);
                    if (Seal.Falling == 0) continue;
                    ran++;
                    if (ran > 1 && ran < 8) Assert.Greater(Vector3.Angle(stands.up, Vector3.up), 95f, "it runs out of a jar that is tipped over");
                    Vector3 lip = stands.TransformPoint(Vector3.up * SealRig.JarHigh) - Seal.Dish.position;
                    if (ran < 8) Assert.Less(new Vector2(lip.x, lip.z).magnitude, SealRig.DishWide, "over the dish");
                    if (ran < 8) Assert.That(lip.y, Is.InRange(0.03f, 0.12f), "a little over it");
                }
                Assert.IsTrue(near > 0.034f && far < 0.044f, $"the middle of a fingertip is {near:F4} to {far:F4} from the middle of the jar: it lies on it, and stays there");
                Assert.Greater(ran, 6, "one sees it run");
                Assert.AreEqual(had - 1, Reagents, "a mixture takes one of their reagents, with the first jar");
                Bounds heap = Seal.HeapOf(place).GetComponentInChildren<Renderer>().bounds;
                Vector3 lies = heap.center - Seal.Dish.position;
                Assert.Less(new Vector2(lies.x, lies.z).magnitude, 0.03f, "it lies in the dish");
                Assert.That(heap.min.y - Seal.Dish.position.y, Is.InRange(SealRig.DishFloor - 0.004f, SealRig.DishFloor + 0.004f), "on its floor");
                yield return Until(() => Heard.Count(s => s == MinigameSound.JarTaken) == 2, 1f, "it is put down again");
                AssertJarsStand("after jar " + (jar + 1));
                Assert.AreEqual(1, Heard.Count(s => s == MinigameSound.JarPours), "it is heard once");
                Assert.AreEqual(1, Heard.Count(s => s == MinigameSound.SealDrinks), "and the seal once");
            }
        }

        [UnityTest]
        public IEnumerator TheRightMixture_BurnsTheSealOut_AndLeavesGoldInTheDish()
        {
            yield return Begin();
            Vector3 stood = Candle.position;
            float health = Player.Health.Current;
            yield return Open();
            SequenceGame game = Game;
            yield return Mix(game.Model.Answer);
            Assert.AreEqual(PuzzleState.Solved, game.State, "that is it");
            Assert.IsFalse(Seal.Broken, "but first it stands for a moment");
            Assert.Less(Seal.Lit, 2.5f);
            yield return Until(() => Seal.Broken, 1.5f, "then it breaks");
            Assert.IsTrue(Heard.Contains(MinigameSound.SealBreaks));
            yield return Wait(0.1f);
            Assert.Greater(Seal.Lit, 3f, "it flares up");
            yield return Until(() => Seal.HasGold, 0.5f, "under the flame it turns to gold");
            for (int k = 0; k < SealRig.Places; k++) Assert.IsTrue(Seal.HeapOf(k) == null, "nothing is left of what was poured");
            yield return Wait(1.2f);
            Assert.IsFalse(IsOver, "one sees it for a while");
            AssertInPicture(Seal.Dish.position + Vector3.up * 0.02f, "the gold");
            yield return Until(() => IsOver, 1.5f, "it is over");
            Assert.IsTrue(Thing.Done);
            Assert.AreEqual(health, Player.Health.Current);
            yield return Wait(1f);
            AssertAllIsBack(stood);
            AssertJarsStand("at the end");
            Assert.IsFalse(Seal.HasGold, "it is in their pack");
            Assert.AreEqual(0f, Seal.Lit, "the lines have burnt out");
        }

        [UnityTest]
        public IEnumerator AWrongMixture_Stings_AndTheyCanMixAnew()
        {
            yield return Begin();
            Raid.Carry.Gear.Add(Loot.ReagentsId, 3);
            int had = Reagents;
            float health = Player.Health.Current;
            yield return Open();
            SequenceGame game = Game;
            yield return Mix(Wrong);
            Assert.AreEqual(PuzzleState.Working, game.State);
            Assert.AreEqual(health, Player.Health.Current, "first it stands for a moment");
            yield return Until(() => Player.Health.Current < health, 1.5f, "then it stings");
            Assert.AreEqual(Loot.SealFailDamage, health - Player.Health.Current, 0.01f);
            Assert.IsTrue(Heard.Contains(MinigameSound.SealFumes));
            AssertDishIsEmpty("after that");
            yield return Until(() => Texts.Any(t => t.text.Contains("wrong", System.StringComparison.OrdinalIgnoreCase)), 0.2f, "it is said");
            yield return Until(() => game.Ready, 2.5f, "and they can try again");
            Assert.AreEqual(had - 1, Reagents);
            yield return Mix(game.Model.Answer);
            Assert.AreEqual(had - 2, Reagents);
            Assert.AreEqual(Loot.SealFailDamage, health - Player.Health.Current, 0.01f, "it stings once");
            yield return Until(() => IsOver, 4f, "it is over");
            Assert.IsTrue(Thing.Done);
        }

        [UnityTest]
        public IEnumerator WhoHasNothingLeftToMix_StepsBack()
        {
            yield return Begin();
            Vector3 stood = Candle.position;
            Assert.IsTrue(Raid.Carry.Gear.TryRemove(Loot.ReagentsId, Reagents - 1), "only one is left");
            float health = Player.Health.Current;
            yield return Open();
            yield return Mix(Wrong);
            yield return Until(() => Texts.Any(t => t.text.Contains("no reagents left")), 3.5f, "it is said");
            Assert.AreEqual(0, Reagents);
            Assert.IsFalse(IsOver, "one can read it");
            yield return Until(() => IsOver, 2.5f, "it is over");
            Assert.IsFalse(Thing.Done);
            Assert.AreEqual(Loot.SealFailDamage, health - Player.Health.Current, 0.01f, "only the fumes hurt");
            yield return Wait(1f);
            AssertAllIsBack(stood);
            AssertJarsStand("at the end");
        }

        [UnityTest]
        public IEnumerator WhoLeavesWhileItRuns_LosesTheMixture_AndNothingHangsInTheAir()
        {
            yield return Begin();
            Vector3 stood = Candle.position;
            int had = Reagents;
            float health = Player.Health.Current;
            yield return Open();
            yield return Mix(Wrong.Take(1));
            yield return Until(() => Game.Ready, 2.5f, "the hand is free");
            yield return Ask(Wrong[1]);
            yield return Until(() => Seal.Falling > 0, 2f, "the second one runs");
            Mini.PressCancel();
            yield return null;
            yield return Until(() => IsOver, 0.5f, "they leave");
            AssertJarsStand("when they left");
            AssertDishIsEmpty("when they left");
            yield return Wait(1f);
            AssertAllIsBack(stood);
            Assert.AreEqual(0, Seal.Falling, "nothing falls any more");
            Assert.IsFalse(Thing.Done || Seal.Broken);
            Assert.AreEqual(health, Player.Health.Current);
            Assert.AreEqual(had - 1, Reagents, "what was mixed is lost");
            yield return Open();
            AssertDishIsEmpty("when they come back");
            Assert.AreEqual(had - 1, Reagents);
        }

        [UnityTest]
        public IEnumerator WhatIsDecided_IsSo_WhenTheyLeaveBeforeItShows([Values(true, false)] bool right)
        {
            yield return Begin();
            Vector3 stood = Candle.position;
            float health = Player.Health.Current;
            yield return Open();
            yield return Mix(right ? Game.Model.Answer.ToArray() : Wrong);
            Mini.PressCancel();
            yield return null;
            yield return Until(() => IsOver, 0.5f, "they leave");
            Assert.AreEqual(right, Thing.Done);
            Assert.AreEqual(right, Seal.Broken);
            Assert.AreEqual(right ? 0f : Loot.SealFailDamage, health - Player.Health.Current, 0.01f);
            yield return Wait(1f);
            AssertAllIsBack(stood);
            AssertJarsStand("at the end");
        }

        [UnityTest]
        public IEnumerator WhatIsAskedForWhileTheHandIsBusy_ComesAfterIt_ButAJarInTheHandIsNotAskedForTwice()
        {
            yield return Begin();
            yield return Open();
            int[] jars = Wrong;
            // One after the other, a picture apart, and one more than goes into a mixture.
            float began = Time.time;
            foreach (int jar in jars.Append(Enumerable.Range(0, SealRig.Jars).First(j => !jars.Contains(j))))
            {
                Mini.PressNumber(jar + 1);
                yield return null;
            }
            yield return Until(() => Seal.SignIn(2) >= 0, 4.5f, "all three are poured");
            CollectionAssert.AreEqual(jars, Enumerable.Range(0, SealRig.Places).Select(Seal.SignIn), "in that order");
            float took = Time.time - began;
            yield return Until(() => Heard.Contains(MinigameSound.SealFumes), 2f, "that was wrong");
            yield return Until(() => Game.Ready, 2.5f, "and they can try again");
            yield return Wait(1.2f);
            AssertDishIsEmpty("the one too many is not poured");

            began = Time.time;
            yield return Mix(jars);
            Assert.Less(took, (Time.time - began) * 0.85f, "it goes faster than one by one");
            yield return Until(() => Heard.Count(s => s == MinigameSound.SealFumes) == 2, 2f, "that was wrong again");
            yield return Until(() => Game.Ready, 2.5f, "and they can try again");

            Mini.PressNumber(2);
            yield return null;
            yield return Until(() => Game.Held == 1, 1.5f, "it is in the hand");
            Mini.PressNumber(2);
            yield return null;
            yield return Until(() => Seal.SignIn(0) == 1, 2f, "it is poured");
            yield return Until(() => Game.Ready, 2f, "it is put back");
            yield return Wait(1.2f);
            Assert.AreEqual(-1, Seal.SignIn(1), "a click too many");
        }

        [UnityTest]
        public IEnumerator TheJarsTheirNamesAndTheSealAreInThePicture_AndNoSleeveEndsThere()
        {
            yield return Begin();
            yield return Open();
            void Look(string when)
            {
                Assert.AreEqual(2, AssertSleeves(when), "both arms are there");
                var names = new List<Rect>();
                for (int i = 0; i < SealRig.Jars; i++)
                {
                    AssertInPicture(Seal.Frame.TransformPoint(Seal.HomeOf(i) + Vector3.up * SealRig.JarHigh), $"jar {i + 1} {when}");
                    Text name = Named("Jar" + (i + 1));
                    Assert.IsNotNull(name, $"the name of jar {i + 1} {when}");
                    Rect on = On(name);
                    Assert.IsTrue(on.xMin > 0f && on.yMin > 0f && on.xMax < Screen.width, $"the whole of '{name.text}' {when}: {on}");
                    foreach (Rect other in names) Assert.IsFalse(other.Overlaps(on), $"'{name.text}' lies on another name {when}");
                    names.Add(on);
                }
                Rect note = On(Named("Note"));
                Assert.IsTrue(note.yMax < Screen.height && note.xMin > 0f && note.xMax < Screen.width, $"the whole note {when}: {note}");
                Assert.Greater(note.yMin, Eye.WorldToScreenPoint(Seal.Frame.TransformPoint(SealRig.PlaceOf(1))).y, "it does not lie on the circles for the signs");
            }
            for (int jar = 0; jar < SealRig.Jars; jar++)
            {
                Mini.Pointer = Game.WayTo(jar);
                yield return Wait(0.6f);
                Look("at jar " + (jar + 1));
            }
            foreach (int jar in Wrong)
            {
                yield return Until(() => Game.Ready, 2.5f, "the hand is free");
                yield return Ask(jar);
                yield return Until(() => Seal.Falling > 0, 2f, "it runs");
                yield return Wait(0.1f);
                Look("while jar " + (jar + 1) + " is poured");
                yield return Until(() => Seal.Falling == 0, 2f, "it has run");
            }
            yield return Until(() => Heard.Contains(MinigameSound.SealFumes), 3f, "that was wrong");
            yield return Until(() => Game.Ready, 2.5f, "and they can try again");
            yield return Mix(Game.Model.Answer);
            while (!IsOver && Eye.transform.Find("CloseUp") != null)
            {
                AssertSleeves("when it breaks");
                yield return null;
            }
        }

        // The sleeve is as thick as a jar, and they stand in a bow before it.
        [UnityTest]
        public IEnumerator TheArmGoesOverTheJars_NotThroughThem([Values("", "leather_gloves")] string wearing)
        {
            yield return Begin();
            Wear(wearing);
            Raid.Carry.Gear.Add(Loot.ReagentsId, 8);
            yield return Open();
            float deepest = 0f;
            string where = "nowhere";
            var skin = Hand.GetComponentInChildren<SkinnedMeshRenderer>();
            var shape = new Mesh();
            IEnumerator Watch(System.Func<bool> until, int but, string what)
            {
                for (float t = 0f; !until(); t += Time.deltaTime)
                {
                    Assert.Less(t, 4f, what);
                    yield return null;
                    if (skin == null) yield break;
                    skin.BakeMesh(shape, true);
                    Vector3[] points = System.Array.ConvertAll(shape.vertices, p => skin.transform.TransformPoint(p));
                    for (int j = 0; j < SealRig.Jars; j++)
                    {
                        if (j == Game.Held || j == but) continue;
                        Transform jar = Seal.JarOf(j);
                        foreach (Vector3 p in points)
                        {
                            Vector3 at = jar.InverseTransformPoint(p);
                            // The shortest way out of it, to its side or over its top: a finger that brushes over the lid is not deep in it.
                            float deep = at.y > 0.002f ? Mathf.Min(0.0325f - new Vector2(at.x, at.z).magnitude, SealRig.JarHigh - at.y) : 0f;
                            if (deep > deepest) (deepest, where) = (deep, $"in jar {j + 1} when it {what}, {t:F2} s after that began; there is {Part(p)}");
                        }
                    }
                }
            }
            string Part(Vector3 p) => new[] { Hand.Upper, Hand.Fore, Hand.Hand }.Concat(Hand.Joints).OrderBy(j => (j.position - p).magnitude).Select(j => $"{j.name}, and the point lies {j.InverseTransformPoint(p):F3} from it").First();
            // Each jar comes first, second and third.
            for (int shift = 0; shift < SealRig.Jars; shift++)
            {
                yield return Until(() => Game.Ready, 4f, "the hand is free");
                for (int place = 0; place < SealRig.Places; place++)
                {
                    int jar = (shift + 2 * place) % SealRig.Jars;
                    yield return Watch(() => Game.Ready, -1, "waits");
                    Mini.Pointer = Game.WayTo(jar);
                    float from = Time.time;
                    yield return Watch(() => Time.time - from > 0.4f, -1, "goes to jar " + (jar + 1));
                    Mini.PressPrimary();
                    yield return Watch(() => Seal.SignIn(place) == jar, jar, "pours from jar " + (jar + 1));
                    if (Game.State == PuzzleState.Solved) yield break;
                    yield return Watch(() => place == 2 ? Heard.Last() == MinigameSound.JarTaken : Game.Ready, jar, "puts back jar " + (jar + 1));
                }
            }
            Object.Destroy(shape);
            Assert.Less(deepest, Grazes, "how deep it is in one, metres: " + where);
        }
    }
}
