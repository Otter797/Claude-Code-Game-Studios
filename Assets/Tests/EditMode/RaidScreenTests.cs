using System.Linq;
using Gravelight.Raid;
using Gravelight.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Tests.EditMode
{
    /// <summary>What the raid's display writes, and when it is bright, dim or gone.</summary>
    public sealed class RaidScreenTests
    {
        private GameObject _root;
        private RaidScreen _screen;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("RaidScreenTest");
            _screen = new RaidScreen(_root.transform, new Vector2(44f, 38f)) { Visible = true };
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        private static RaidView View(int gold = 0, int treasures = 0, string ammo = null, int left = 0, int most = 0, int bells = -1, bool rung = false) =>
            new RaidView { Gold = gold, Treasures = treasures, AmmoName = ammo, AmmoLeft = left, AmmoMost = most, UntilBells = bells, BellsRung = rung };

        private string Shown(RaidView view)
        {
            _screen.Show(view);
            return _screen.Words();
        }

        private Text The(string name) => _root.GetComponentsInChildren<Text>(true).Single(t => t.name == name);

        // ---------- what is carried ----------

        [Test]
        public void Carried_GoldIsAlwaysTold_TreasuresOnlyWhenThereAreAny()
        {
            StringAssert.Contains("0\ngold", Shown(View()));
            StringAssert.DoesNotContain("treasure", _screen.Words());
            StringAssert.Contains("1,250\ngold", Shown(View(gold: 1250, treasures: 1)));
            StringAssert.Contains("1\ntreasure\n", _screen.Words());
            StringAssert.Contains("2\ntreasures\n", Shown(View(treasures: 2)));
        }

        [Test]
        public void Carried_ArrowsAreCounted_AndWarnWhenThereIsNoneLeft()
        {
            StringAssert.DoesNotContain("arrows", Shown(View()), "whoever shoots nothing has nothing to count");
            StringAssert.Contains("12\narrows", Shown(View(ammo: "arrows", left: 12)));
            Assert.AreEqual(MenuKit.Bright, The("Ammo").color);
            StringAssert.Contains("0\narrows", Shown(View(ammo: "arrows")));
            Assert.AreEqual(MenuKit.Warning, The("Ammo").color);
            StringAssert.Contains("4/6\nknives", Shown(View(ammo: "knives", left: 4, most: 6)));
        }

        [Test]
        public void Carried_NothingLiesOnAnother([Values(0, 2)] int treasures)
        {
            _screen.Show(View(gold: 125, treasures: treasures, ammo: "arrows", left: 7));
            float[] heights = new[] { "Gold", "Treasures", "Ammo" }.Select(The).Where(t => t.enabled).Select(t => t.rectTransform.anchoredPosition.y).OrderBy(y => y).ToArray();
            for (int i = 1; i < heights.Length; i++) Assert.Greater(heights[i] - heights[i - 1], 26f, "room for a line between two of them");
        }

        // They are in two fonts and of two sizes; set by their middles, the words stood up to seven pixels too high (2026-12-31).
        [Test]
        public void Numbers_StandOnOneLineWithTheirWords()
        {
            _screen.Show(View(gold: 125, treasures: 3, ammo: "arrows", left: 7, bells: 885));
            foreach ((string number, string words) in new[] { ("Clock", "ClockWords"), ("Gold", "GoldUnit"), ("Treasures", "TreasuresUnit"), ("Ammo", "AmmoUnit") })
                Assert.AreEqual(LineOf(The(number)), LineOf(The(words)), 1f, number);
        }

        // How high the line is that a text really stands on, by where its first letter is set.
        internal static float LineOf(Text text)
        {
            TextGenerationSettings set = text.GetGenerationSettings(text.rectTransform.rect.size);
            set.scaleFactor = 1f;
            var letters = new TextGenerator();
            Assert.IsTrue(letters.Populate(text.text, set));
            text.font.RequestCharactersInTexture(text.text, text.fontSize);
            Assert.IsTrue(text.font.GetCharacterInfo(text.text[0], out CharacterInfo first, text.fontSize));
            return text.rectTransform.anchoredPosition.y + letters.verts[2].position.y - first.minY;
        }

        // ---------- the time and the ways out ----------

        [Test]
        public void Clock_TellsTheTimeUntilTheBells_AndWarnsInTheLastMinute()
        {
            StringAssert.Contains("14:45\nuntil the bells", Shown(View(bells: 885)));
            Assert.AreEqual(MenuKit.Bright, The("Clock").color);
            StringAssert.Contains("0:59\n", Shown(View(bells: 59)));
            Assert.AreEqual(MenuKit.Warning, The("Clock").color);
        }

        [Test]
        public void Clock_OnceTheBellsHaveRung_OnlySaysSo()
        {
            _screen.Show(View(bells: 1));
            string words = Shown(View(bells: 0, rung: true));
            StringAssert.Contains("The bells have rung", words);
            StringAssert.DoesNotContain("until", words);
            StringAssert.DoesNotContain("0:0", words);
        }

        [Test]
        public void Clock_IsNotThere_WhereNoBellsWillRing()
        {
            string words = Shown(View());
            StringAssert.DoesNotContain("bells", words);
            StringAssert.DoesNotContain(":", words);
        }

        [Test]
        public void WaysOut_AreBrightAtFirst_ThenDim_AndBrightAgainOnceTheBellsRing()
        {
            _screen.SetWaysOut(new[] { "Chapel Door", "Crypt Tunnel" });
            _screen.Show(View(bells: 900));
            StringAssert.Contains("Chapel Door\nCrypt Tunnel", _screen.Words());
            var ways = _root.GetComponentInChildren<CanvasGroup>();
            Run(10f);
            Assert.AreEqual(1f, ways.alpha, "still to be read");
            Run(20f);
            Assert.Less(ways.alpha, 0.6f, "later out of the way");
            Assert.Greater(ways.alpha, 0.3f, "but there for whoever looks");
            _screen.Show(View(rung: true));
            Run(3f);
            Assert.AreEqual(1f, ways.alpha, "high time to leave");
            Run(60f);
            Assert.AreEqual(1f, ways.alpha);
        }

        [Test]
        public void WaysOut_OfARaidBefore_AreGone()
        {
            _screen.SetWaysOut(new[] { "Chapel Door", "Crypt Tunnel" });
            _screen.SetWaysOut(new[] { "Gallery Window" });
            StringAssert.Contains("Gallery Window", _screen.Words());
            StringAssert.DoesNotContain("Crypt Tunnel", _screen.Words());
            StringAssert.Contains("only way out", _screen.Words());
            _screen.SetWaysOut(new string[0]);
            StringAssert.DoesNotContain("way", _screen.Words());
        }

        private void Run(float seconds)
        {
            const float step = 0.1f;
            for (float t = 0f; t < seconds; t += step) _screen.Tick(step, step);
        }

        // ---------- the middle ----------

        [Test]
        public void Prompt_NamesAKey_OnlyWhenItCanBeDone()
        {
            _screen.Prompt(new PromptView { Key = "F", Text = "Pick the lock", Note = "Novice lock" });
            StringAssert.Contains("F\nPick the lock\nNovice lock", _screen.Words());
            Assert.AreEqual(MenuKit.Bright, The("Text").color);
            _screen.Prompt(new PromptView { Text = "Novice lock", Note = "no lockpicks left" });
            StringAssert.Contains("Novice lock\nno lockpicks left", _screen.Words());
            StringAssert.DoesNotContain("F\n", _screen.Words());
            Assert.AreEqual(MenuKit.WarningOnPicture, The("Note").color);
            _screen.Prompt(null);
            StringAssert.DoesNotContain("lock", _screen.Words());
            _screen.Prompt(new PromptView { Text = "Novice lock", Note = "no lockpicks left" });
            StringAssert.Contains("Novice lock", _screen.Words(), "the same again after a while");
        }

        [Test]
        public void Message_ShowsItsSumInGold_AndGoes()
        {
            string gold = MenuKit.Tag(MenuKit.Gold);
            _screen.Say("+35 gold, silver goblet", 2f);
            StringAssert.Contains($"<color={gold}>+35 gold</color>, silver goblet", _screen.Words());
            _screen.Say("You find 12 gold in the barrel.", 2f);
            StringAssert.Contains($"You find <color={gold}>12 gold</color> in the barrel.", _screen.Words());
            _screen.Say("Nothing but stale water, no gold.", 2f);
            StringAssert.Contains("Nothing but stale water, no gold.", _screen.Words());
            Run(2.2f);
            StringAssert.DoesNotContain("stale", _screen.Words());
        }

        [Test]
        public void RoomName_GoesByItself()
        {
            _screen.Enter("Great Hall");
            Run(1f);
            StringAssert.Contains("Great Hall", _screen.Words());
            Run(2f);
            StringAssert.DoesNotContain("Great Hall", _screen.Words());
        }

        // In the middle of the screen the blade of a raised sword stood behind its last letters (2026-12-31).
        [Test]
        public void RoomName_IsInTheUpperLeftCorner_LevelWithTheTime()
        {
            _screen.Enter("Great Hall");
            _screen.Show(View(bells: 885));
            Text room = The("RoomName");
            var corner = new Vector2(0f, 1f);
            var block = (RectTransform)room.transform.parent;
            Assert.AreEqual((corner, corner), (block.anchorMin, block.anchorMax));
            Assert.AreEqual(new Vector2(44f, -38f), block.anchoredPosition, "as far from the edges as all the rest");
            Assert.AreEqual(TextAnchor.MiddleLeft, room.alignment);
            Assert.AreEqual(LineOf(The("Clock")), LineOf(room), 1f, "on one line");
        }

        // While the world stands still, in the pause menu, the name waits.
        [Test]
        public void RoomName_WaitsWhileTheWorldStandsStill()
        {
            _screen.Enter("Great Hall");
            for (int i = 0; i < 100; i++) _screen.Tick(0f, 0.1f);
            StringAssert.Contains("Great Hall", _screen.Words());
        }
    }
}
