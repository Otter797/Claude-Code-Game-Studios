using System.Linq;
using Gravelight.Raid;
using Gravelight.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Tests.EditMode
{
    /// <summary>The page at the end of a raid: what it writes, what it dims, and when it can be left.</summary>
    public sealed class EndScreenTests
    {
        private GameObject _root;
        private EndScreen _end;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("EndScreenTest");
            _end = new EndScreen(_root.transform, null);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        private static EndView View(bool out_, params PackSlot[] found) => new EndView
        {
            Title = out_ ? "You got out" : "You died", GotOut = out_, Found = found, Note = "The stash is safe.",
            Weapon = new PackSlot { Name = "Longsword", Count = 1, Width = 4, Height = 1, Enabled = true },
            Bag = new[] { new PackSlot { Name = "Lockpick", Count = 3, Enabled = true } },
            Account = new[] { new EndLine("Place", "Ashford Manor"), new EndLine("Gold", "125", MenuKit.Gold, apart: true) },
        };

        private static PackSlot Goblet => new PackSlot { Name = "Silver goblet", Count = 1, Enabled = true };

        private string Words() => string.Join("\n", _root.GetComponentsInChildren<Text>().Where(t => t.enabled && t.text.Length > 0).Select(t => t.text));

        [Test]
        public void GotOut_AllIsBright_AndNothingIsCalledLost()
        {
            Assert.IsFalse(_end.IsShown, "not before a raid is over");
            _end.Show(View(true, Goblet));
            string words = Words();
            foreach (string said in new[] { "You got out", "Place\nAshford Manor", "Gold\n125", "What you found", "What you brought", "Longsword", "The stash is safe." }) StringAssert.Contains(said, words);
            StringAssert.DoesNotContain("lost", words);
            foreach (Button block in _root.GetComponentsInChildren<Button>().Where(b => b.name != "GoOn")) Assert.IsTrue(block.interactable, block.name);
        }

        [Test]
        public void Died_AllIsDim_AndCalledLost()
        {
            _end.Show(View(false, Goblet));
            string words = Words();
            foreach (string said in new[] { "You died", "What you had found", "What you had brought" }) StringAssert.Contains(said, words);
            Assert.AreEqual(2, words.Split('\n').Count(w => w == "lost"));
            Button[] blocks = _root.GetComponentsInChildren<Button>().Where(b => b.name != "GoOn").ToArray();
            Assert.AreEqual(3, blocks.Length, "the goblet, the sword and the lockpicks");
            foreach (Button block in blocks) Assert.IsFalse(block.interactable, block.name);
        }

        [Test]
        public void NothingFound_IsSaid_AndNotCalledLost()
        {
            _end.Show(View(false));
            StringAssert.Contains("Nothing.", Words());
            Assert.AreEqual(1, Words().Split('\n').Count(w => w == "lost"), "only what had been brought");
        }

        [Test]
        public void ALineApart_StandsFurtherDown_AndTheNoteUnderTheLast()
        {
            _end.Show(View(true));
            float place = Y("Ashford Manor"), gold = Y("125"), note = Y("The stash is safe.");
            Assert.Greater(place - gold, 60f, "a gap before a new part");
            Assert.Greater(gold - note, 40f);
        }

        [Test]
        public void AValue_StandsOnOneLineWithWhatItIs()
        {
            _end.Show(View(true));
            foreach (string value in new[] { "Ashford Manor", "125" })
            {
                Text of = _root.GetComponentsInChildren<Text>().Single(t => t.text == value), what = of.transform.parent.Find("What").GetComponent<Text>();
                Assert.AreEqual(RaidScreenTests.LineOf(what), RaidScreenTests.LineOf(of), 1f, value);
            }
        }

        private float Y(string words) => _root.GetComponentsInChildren<Text>().Single(t => t.text == words).transform.position.y / _root.GetComponentInChildren<Canvas>().transform.localScale.y;

        [Test]
        public void ItComesSlowly_AndCanBeLeftOnlyThen()
        {
            _end.Show(View(true));
            var seen = _root.GetComponentInChildren<CanvasGroup>();
            Assert.AreEqual(0f, seen.alpha);
            Assert.IsFalse(_end.CanLeave, "a key that is still down from the fight does nothing");
            _end.Tick(0.2f);
            Assert.That(seen.alpha, Is.InRange(0.05f, 0.95f));
            Assert.IsFalse(_end.CanLeave);
            _end.Tick(0.4f);
            Assert.AreEqual(1f, seen.alpha);
            Assert.IsTrue(_end.CanLeave);
            _end.Hide();
            Assert.IsFalse(_end.CanLeave);
        }

        [Test]
        public void ItsButton_GoesOn()
        {
            int gone = 0;
            _end.WentOn += () => gone++;
            _end.Show(View(true));
            _root.GetComponentsInChildren<Button>().Single(b => b.name == "GoOn").onClick.Invoke();
            Assert.AreEqual(1, gone);
        }
    }
}
