using System.Collections;
using System.Linq;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Loot;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>The ritual skulls, played on their table: they whisper, and the wizard sets a lit candle on one of them.</summary>
    public class SkullsWorkTests : LootWorkFixture
    {
        protected override LootKind Kind => LootKind.RitualSkulls;
        protected override PlayerClass Usually => PlayerClass.Wizard;

        private SkullRiddleGame Game => (SkullRiddleGame)Raid.LootHost.Game;
        private int Candles => Has(Loot.CandlesId);
        private SkullsRig Rig => Thing.GetComponentInChildren<SkullsRig>();
        private int Wrong => (Game.Riddle.Target + 1) % SkullsRig.Skulls;

        // The wax of the candle in the hand, or null.
        private Renderer Held => Wax(Eye.transform.Find("CloseUp")).SingleOrDefault();

        private static Renderer[] Wax(Transform under) => under.GetComponentsInChildren<Renderer>().Where(r => r.name == "Wax").ToArray();

        private IEnumerator Whispered()
        {
            yield return Until(() => !Game.Whispering, 6f, "they have whispered");
        }

        private IEnumerator Offer(int skull)
        {
            int stood = Rig.Candles;
            Mini.Pointer = Game.WayTo(skull);
            yield return null;
            Assert.AreEqual(skull, Game.Chosen, "the mouse chooses it");
            Mini.PressPrimary();
            yield return Until(() => Rig.Candles == stood + 1, 1.5f, "the candle is set on it");
        }

        [UnityTest]
        public IEnumerator TheyWhisperOneAfterAnother_AndTheCandleHoversOverTheOneThatIsMeant()
        {
            yield return Begin();
            Assert.IsNotNull(Rig, "a raid lays them out");
            Assert.That(Rig.Level(0), Is.InRange(0.02f, 0.4f), "their sockets glimmer when nobody is at it");
            yield return Open();
            Assert.IsTrue(Game.Whispering);
            int said = 0;
            yield return Until(() =>
            {
                int now = Heard.Count(s => s >= MinigameSound.Skull1 && s <= MinigameSound.Skull4);
                if (now > said)
                {
                    Assert.AreEqual(said + 1, now, "one after another");
                    Assert.AreEqual(MinigameSound.Skull1 + said, Heard.Last(), "from the left");
                    said = now;
                    Assert.AreEqual(said - 1, Enumerable.Range(0, SkullsRig.Skulls).OrderByDescending(Rig.Level).First(), "the one that speaks glows brightest");
                }
                return !Game.Whispering;
            }, 6f, "they have whispered");
            Assert.AreEqual(SkullsRig.Skulls, said);
            foreach (AudioClip voice in Configs.Audio.SkullWhispers) CollectionAssert.Contains(Played, voice, "each has a voice of its own");
            Assert.AreEqual(SkullsRig.Skulls, Configs.Audio.SkullWhispers.Distinct().Count());

            for (int skull = 0; skull < SkullsRig.Skulls; skull++)
            {
                if (skull > 0) Assert.Greater(Eye.WorldToViewportPoint(Rig.CrownOf(skull)).x, Eye.WorldToViewportPoint(Rig.CrownOf(skull - 1)).x + 0.1f, "the first is on the left");
                Mini.Pointer = Game.WayTo(skull);
                yield return Wait(1f);
                Assert.AreEqual(skull, Game.Chosen);
                Assert.AreEqual(1, AssertSleeves($"over skull {skull}"), "one hand is there");
                Bounds candle = Held.bounds;
                Vector3 crown = Rig.CrownOf(skull);
                Assert.That(candle.min.y - crown.y, Is.InRange(0.015f, 0.08f), "its foot is a little over the crown, metres");
                Assert.Less(new Vector2(candle.center.x - crown.x, candle.center.z - crown.z).magnitude, 0.02f, "right over it, metres");
                AssertInPicture(crown, $"skull {skull}");
                AssertInPicture(candle.max + Vector3.up * 0.04f, "the flame");
                Assert.AreEqual(skull, Enumerable.Range(0, SkullsRig.Skulls).OrderByDescending(Rig.Level).First(), "it glows more than the others");
            }
            Mini.PressNumber(2);
            yield return null;
            Assert.AreEqual(1, Game.Chosen, "a number chooses too");
            Assert.AreEqual(3, Candles, "and nothing more");
        }

        [UnityTest]
        public IEnumerator TheyStandOnTheirTable_InARow_AndNoneTouchesAnother()
        {
            yield return Begin();
            Renderer[] skulls = Rig.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.StartsWith("Skull")).OrderBy(r => -Rig.transform.InverseTransformPoint(r.bounds.center).x).ToArray();
            Assert.AreEqual(SkullsRig.Skulls, skulls.Length);
            for (int i = 0; i < skulls.Length; i++)
            {
                Vector3[] points = skulls[i].GetComponent<MeshFilter>().sharedMesh.vertices.Select(p => Rig.transform.InverseTransformPoint(skulls[i].transform.TransformPoint(p))).ToArray();
                Assert.AreEqual(Rig.Top, points.Min(p => p.y), 0.003f, $"skull {i} stands on the table, metres");
                Assert.AreEqual(points.Max(p => p.y), Rig.transform.InverseTransformPoint(Rig.CrownOf(i)).y, 0.002f, "a candle goes on its highest place");
                if (i > 0) Assert.Greater(skulls[i - 1].bounds.SqrDistance(skulls[i].bounds.ClosestPoint(skulls[i - 1].bounds.center)), 0.05f * 0.05f, "there is room between them");
            }
        }

        [UnityTest]
        public IEnumerator WhatTheySay_CanBeRead_UnderEachOfThem_AsLongAsItIs()
        {
            yield return Begin();
            yield return Open();
            yield return Whispered();
            yield return Wait(0.5f);
            for (int meant = 0; meant < SkullsRig.Skulls; meant++)
            {
                Mini.Pointer = Game.WayTo(meant);
                yield return Wait(1f);
                Rect[] all = Texts.Select(On).ToArray();
                Text[] texts = Texts;
                for (int skull = 0; skull < SkullsRig.Skulls; skull++)
                {
                    Text name = Named("Name" + skull), words = Named("Whisper" + skull);
                    Assert.AreEqual(Game.Riddle.Claims[skull].Describe(new[] { "Monk", "Knight", "Maiden", "King" }), words.text);
                    words.text = "\u201CThe flame sleeps in the Maiden.\u201D";   // no line is longer
                    Rect at = On(words);
                    Assert.IsTrue(at.xMin > 0f && at.xMax < Eye.pixelWidth && at.yMin > 0f, $"all of what skull {skull} says is on the screen while {meant} is meant: {at}");
                    Assert.Less(Mathf.Abs(On(name).center.x - Eye.WorldToScreenPoint(Rig.UnderOf(skull)).x), 3f, "it is written under it");
                }
                for (int i = 0; i < texts.Length; i++)
                    for (int j = i + 1; j < texts.Length; j++) Assert.IsFalse(On(texts[i]).Overlaps(On(texts[j])), $"'{texts[i].text}' {On(texts[i])} lies on '{texts[j].text}' {On(texts[j])} while {meant} is meant");
            }
        }

        [UnityTest]
        public IEnumerator TheTrueFlame_LeapsUp_AndBurnsOn()
        {
            yield return Begin();
            Vector3 stood = Candle.position;
            yield return Open();
            yield return Whispered();
            int right = Game.Riddle.Target;
            yield return Offer(right);
            Assert.AreEqual(2, Candles, "it takes one");
            Assert.AreEqual(PuzzleState.Solved, Game.State);
            Assert.AreEqual(-1, Rig.Burning, "a moment passes before it shows");
            Transform wax = Wax(Rig.transform).Single().transform;
            Assert.AreEqual(Rig.CrownOf(right).y, wax.GetComponent<Renderer>().bounds.min.y, 0.006f, "it stands on its crown, metres");
            Assert.Less(Vector3.Angle(wax.up, Vector3.up), 0.5f, "upright");
            yield return Until(() => Rig.Burning == right, 1f, "the flame leaps up in it");
            yield return Wait(0.4f);
            CollectionAssert.IsSubsetOf(new[] { MinigameSound.CandleSet, MinigameSound.FlameLeaps }, Heard);
            Assert.IsFalse(IsOver, "one sees it burn");
            Assert.AreEqual(0, Raid.Carry.LootGold);
            for (float t = 0f; t < 1f; t += Time.deltaTime)
            {
                AssertSleeves("while the hand goes back");
                yield return null;
            }
            yield return Until(() => IsOver, 2.5f, "it ends by itself");
            Assert.IsTrue(Thing.Done);
            Assert.GreaterOrEqual(Raid.Carry.LootGold, Loot.SkullsGold.x);
            yield return Wait(1.5f);
            AssertAllIsBack(stood);
            Assert.Greater(Rig.Level(right), 0.8f, "it burns on");
            for (int i = 0; i < SkullsRig.Skulls; i++) if (i != right) Assert.Less(Rig.Level(i), 0.05f, "the others are dark");
            Assert.Greater(wax.parent.GetComponentsInChildren<Light>().Where(l => l.name == "Light").Sum(l => l.intensity), 0.5f, "and gives light");
        }

        [UnityTest]
        public IEnumerator AFalseOne_EatsUpTheCandle_AndBites_AndTheyWhisperAnew()
        {
            yield return Begin();
            Vector3 stood = Candle.position;
            yield return Open();
            yield return Whispered();
            SkullRiddleModel first = Game.Riddle;
            float health = Player.Health.Current;
            int wrong = Wrong;
            yield return Offer(wrong);
            Assert.AreEqual(health, Player.Health.Current, "a moment passes before it bites");
            yield return Until(() => Player.Health.Current < health, 1f, "it bites");
            Assert.AreEqual(health - Loot.SkullsFailDamage, Player.Health.Current, 0.01f);
            Assert.AreNotSame(first, Game.Riddle, "they have thought of something new");
            CollectionAssert.Contains(Heard, MinigameSound.FlameDies);
            yield return Wait(1f);
            Renderer wax = Wax(Rig.transform).Single();
            Bounds stump = wax.bounds;
            Assert.Less(stump.size.y, 0.035f, "only a stump is left, metres");
            Assert.AreEqual(Rig.CrownOf(wrong).y, stump.min.y, 0.006f, "still on its crown");
            Assert.IsEmpty(wax.transform.parent.GetComponentsInChildren<Light>().Where(l => l.enabled && l.intensity > 1e-3f), "and it is out");
            yield return Until(() => Game.Whispering, 1f, "they whisper anew");
            yield return Whispered();
            Assert.AreEqual(8, Heard.Count(s => s >= MinigameSound.Skull1 && s <= MinigameSound.Skull4));
            yield return Wait(0.4f);
            Assert.IsNotNull(Held, "there is a new candle in the hand");
            Assert.AreEqual(2, Candles);

            // The next one may go on the same skull.
            yield return Offer(wrong);
            Assert.AreEqual(1, Candles);
            Assert.AreEqual(stump.max.y, Wax(Rig.transform).Single(w => w != wax).bounds.min.y, 0.012f, "it stands on the stump, not in it, metres");
            yield return Until(() => Game.State == PuzzleState.Solved || Player.Health.Current < health - Loot.SkullsFailDamage, 1.5f, "it counts as the first did");
            Mini.PressCancel();
            yield return null;
            yield return Wait(1.5f);
            AssertAllIsBack(stood);
        }

        [UnityTest]
        public IEnumerator WhoHasNoCandleLeft_StepsBack_AndNothingIsDone()
        {
            yield return Begin();
            Assert.IsTrue(Raid.Carry.Gear.TryRemove(Loot.CandlesId, 2));
            Assert.AreEqual(1, Candles);
            Vector3 stood = Candle.position;
            yield return Open();
            yield return Whispered();
            yield return Offer(Wrong);
            Assert.AreEqual(0, Candles);
            yield return Until(() => Named("Message") is Text said && said != null && said.text.StartsWith("You have no ritual candles left"), 3f, "they are told");
            Assert.IsFalse(IsOver, "and have the time to read it");
            yield return Until(() => IsOver, 3f, "it ends");
            Assert.IsFalse(Thing.Done);
            yield return Wait(1.5f);
            AssertAllIsBack(stood);
            Assert.IsFalse(Raid.TryStartLoot(Thing), "without a candle it cannot be begun");
        }

        [UnityTest]
        public IEnumerator WhoLeavesBeforeItShows_IsBittenAllTheSame([Values(false, true)] bool right)
        {
            yield return Begin();
            yield return Open();
            Mini.PressPrimary();   // whoever clicks need not wait for the whispers
            yield return Until(() => !Game.Whispering, 0.3f, "they have said it all at once");
            float health = Player.Health.Current;
            int skull = right ? Game.Riddle.Target : Wrong;
            yield return Offer(skull);
            Mini.PressCancel();
            yield return null;
            yield return Until(() => IsOver, 0.2f, "they turn away");
            Assert.AreEqual(right ? health : health - Loot.SkullsFailDamage, Player.Health.Current, 0.01f);
            Assert.AreEqual(right, Thing.Done);
            yield return Wait(1f);
            Assert.AreEqual(right ? skull : -1, Rig.Burning);
            Assert.AreEqual(2, Candles);
        }
    }
}
