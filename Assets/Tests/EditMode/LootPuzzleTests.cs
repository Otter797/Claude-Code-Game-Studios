using System.Collections.Generic;
using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    public class LootPuzzleTests
    {
        private const float Tolerance = 0.0001f;

        // ---------- locks ----------

        [Test]
        public void Lock_WrongClass_ThenMissingItem_ThenOk()
        {
            bool none(string _) => false;
            bool has(string _) => true;
            Assert.AreEqual(LockCheck.WrongClass, LootLocks.Check(PlayerClass.Fighter, PlayerClass.Rogue, null, has));
            Assert.AreEqual(LockCheck.MissingItem, LootLocks.Check(PlayerClass.Ranger, PlayerClass.Ranger, "disarm_kit", none));
            Assert.AreEqual(LockCheck.Ok, LootLocks.Check(PlayerClass.Ranger, PlayerClass.Ranger, "disarm_kit", has));
            Assert.AreEqual(LockCheck.Ok, LootLocks.Check(PlayerClass.Wizard, null, null, none), "open to anyone, nothing needed");
        }

        // ---------- safe ----------

        [Test]
        public void Safe_ClicksOnTheNumber_ThreeConfirmsOpen()
        {
            var safe = new SafeDialModel(new[] { 5, 30, 12 });
            Assert.IsTrue(safe.Turn(5f), "click on 5");
            Assert.IsTrue(safe.Confirm());
            safe.Turn(25f);
            Assert.IsTrue(safe.Confirm());
            safe.Turn(-18f);
            Assert.AreEqual(12, safe.Current);
            Assert.IsTrue(safe.Confirm());
            Assert.AreEqual(PuzzleState.Solved, safe.State);
        }

        [Test]
        public void Safe_WrongConfirm_ResetsTheSequence()
        {
            var safe = new SafeDialModel(new[] { 5, 30, 12 });
            safe.Turn(5f);
            safe.Confirm();
            safe.Turn(1f);
            Assert.IsFalse(safe.Confirm());
            Assert.AreEqual(0, safe.Step);
        }

        [Test]
        public void Safe_DialWrapsAround()
        {
            var safe = new SafeDialModel(new[] { 38 }, 40);
            safe.Turn(-2f);
            Assert.AreEqual(38, safe.Current);
            Assert.IsTrue(safe.OnTarget);
        }

        // ---------- timing bar ----------

        [Test]
        public void TimingBar_BouncesBetweenEnds_WindowDetected()
        {
            var bar = new TimingBarModel(0.5f, 0.2f, 1f);
            bar.Tick(0.5f);
            Assert.IsTrue(bar.InWindow);
            bar.Tick(0.7f);
            Assert.AreEqual(0.8f, bar.Marker, Tolerance, "bounced off 1 and came back");
            Assert.IsFalse(bar.InWindow);
        }

        // ---------- wire trap ----------

        [Test]
        public void WireTrap_ProbeTakesTime_SlackCutDisarms()
        {
            var trap = new WireTrapModel(4, 2, 10f, 1f);
            trap.Probe(2);
            trap.Tick(0.5f);
            Assert.IsFalse(trap.IsProbed(2));
            trap.Tick(0.6f);
            Assert.IsTrue(trap.IsSlack(2));
            Assert.AreEqual(PuzzleState.Solved, trap.Cut(2));
        }

        [Test]
        public void WireTrap_TautCutOrFuseOut_Fires()
        {
            Assert.AreEqual(PuzzleState.Failed, new WireTrapModel(4, 2, 10f, 1f).Cut(0));
            var slow = new WireTrapModel(4, 2, 2f, 1f);
            slow.Tick(2.1f);
            Assert.AreEqual(PuzzleState.Failed, slow.State);
        }

        // ---------- latch search ----------

        [Test]
        public void Latch_TheNearerItIsPressed_TheMoreItGives_AndOnItItOpens()
        {
            var latch = new LatchSearchModel(0.3f, 1.4f, 0.05f, 0.85f, 1f);
            Assert.AreEqual(0f, latch.WarmthAt(0.3f, 2.4f), Tolerance, "too far off");
            Assert.AreEqual(0.5f, latch.WarmthAt(-0.15f, 1.4f), Tolerance, "half-way");
            Assert.AreEqual(1f, latch.WarmthAt(0.33f, 1.43f), Tolerance, "within reach of it");
            Assert.Less(latch.WarmthAt(0.36f, 1.4f), 1f, "just beside it");

            Assert.IsTrue(latch.Press(-0.15f, 1.4f));
            latch.Tick(0.99f);
            Assert.IsFalse(latch.Press(0.3f, 1.4f), "the hand is still at the other place");
            latch.Tick(0.02f);
            Assert.AreEqual(PuzzleState.Working, latch.State);
            Assert.AreEqual(0.5f, latch.Warmth, Tolerance);
            Assert.IsTrue(latch.Press(0.3f, 1.44f));
            latch.Tick(LatchSearchModel.Known - 0.01f);
            Assert.AreEqual(PuzzleState.Working, latch.State, "it has to go in first");
            latch.Tick(0.02f);
            Assert.AreEqual(PuzzleState.Solved, latch.State);
            Assert.AreEqual(2, latch.Presses);
            Assert.IsFalse(latch.Press(0f, 0f), "once is enough");
        }

        // ---------- sequence (seal, skulls) ----------

        [Test]
        public void Sequence_RightOrderSolves_WrongOrderFailsAndResets()
        {
            var seal = new SequencePuzzleModel(5, new[] { 3, 0, 4 });
            seal.Choose(0);
            seal.Choose(3);
            Assert.AreEqual(PuzzleState.Failed, seal.Choose(4));
            Assert.AreEqual(1, seal.Mistakes);
            Assert.AreEqual(0, seal.Entered.Count);
            seal.Choose(3);
            seal.Choose(0);
            Assert.AreEqual(PuzzleState.Solved, seal.Choose(4));
        }

        // ---------- puzzle box ----------

        // The box is five turns from open when a raid begins: it must not be open already.
        [Test]
        public void NoFiveTurns_LeadBackToTheThreeSuns()
        {
            int[][] links = { new[] { 1 }, new[] { 2 }, new[] { 0 } };
            for (int way = 0; way < 7776; way++)
            {
                var moves = new List<(int, int)>();
                for (int i = 0, left = way; i < 5; i++, left /= 6) moves.Add((left % 3, left % 6 < 3 ? 1 : -1));
                CollectionAssert.AreNotEqual(new int[3], RingPuzzleModel.Scramble(3, 6, links, moves));
            }
        }

        [Test]
        public void Rings_LinkedRingsTurnTogether_AndScrambleIsSolvable()
        {
            int[][] links = { new[] { 1 }, new[] { 2 }, new int[0] };
            var moves = new List<(int, int)> { (0, 1), (2, 1), (1, -1), (0, 1) };
            int[] start = RingPuzzleModel.Scramble(3, 6, links, moves);
            var box = new RingPuzzleModel(6, start, links);
            Assert.AreEqual(PuzzleState.Working, box.State);
            for (int i = moves.Count - 1; i >= 0; i--) box.Turn(moves[i].Item1, moves[i].Item2);
            Assert.AreEqual(PuzzleState.Solved, box.State);
        }

        [Test]
        public void Rings_TurnMovesLinkedRing()
        {
            var box = new RingPuzzleModel(6, new[] { 1, 1, 1 }, new[] { new[] { 1 }, new int[0], new int[0] });
            box.Turn(0, -1);
            Assert.AreEqual(0, box.RingAt(0));
            Assert.AreEqual(0, box.RingAt(1));
            Assert.AreEqual(1, box.RingAt(2));
        }

        // ---------- winch ----------

        [Test]
        public void Winch_GoodCranksRaise_MissesSlipBack()
        {
            var bar = new TimingBarModel(0.5f, 0.3f, 1f, 0.5f);
            var winch = new WinchModel(2, 0.25f, bar, 1);
            Assert.IsTrue(winch.Crank());
            Assert.AreEqual(0.5f, winch.Progress, Tolerance);
            bar.MoveWindow(0f);
            Assert.IsFalse(winch.Crank());
            Assert.AreEqual(0.25f, winch.Progress, Tolerance);
        }

        // ---------- rune vault ----------

        [Test]
        public void Runes_ShownThenRepeated_AllRoundsOpen()
        {
            var vault = new RuneMemoryModel(6, new[] { 2, 3 }, 0.5f, 7);
            Assert.IsTrue(vault.Showing);
            Assert.AreEqual(PuzzleState.Working, vault.Press(vault.Sequence[0]), "input ignored while showing");
            while (vault.Showing) vault.Tick(0.1f);
            foreach (int r in new List<int>(vault.Sequence)) vault.Press(r);
            Assert.AreEqual(1, vault.Round);
            while (vault.Showing) vault.Tick(0.1f);
            foreach (int r in new List<int>(vault.Sequence)) vault.Press(r);
            Assert.AreEqual(PuzzleState.Solved, vault.State);
        }

        [Test]
        public void Runes_WrongRuneFails()
        {
            var vault = new RuneMemoryModel(6, new[] { 3 }, 0.1f, 3);
            while (vault.Showing) vault.Tick(0.05f);
            Assert.AreEqual(PuzzleState.Failed, vault.Press((vault.Sequence[0] + 1) % 6));
        }

        // ---------- cursed relic ----------

        [Test]
        public void Relic_HeldInside_FillsAndDrains_HolyWaterHalves()
        {
            var relic = new CursedRelicModel(2f, 0.3f, 0f, 10f, 1f, 1);
            float drained = 0f;
            for (int i = 0; i < 25; i++) drained += relic.Tick(0.1f, 0f);
            Assert.AreEqual(PuzzleState.Solved, relic.State);
            Assert.AreEqual(20f, drained, 0.01f);
            Assert.AreEqual(5f, new CursedRelicModel(2f, 0.3f, 0f, 10f, 0.5f, 1).DrainPerSecond, Tolerance);
        }

        [Test]
        public void Relic_MarkOutside_NoProgress()
        {
            var relic = new CursedRelicModel(2f, 0.1f, 0f, 10f, 1f, 1);
            relic.Tick(0.1f, 0.5f);
            Assert.IsFalse(relic.Inside);
            Assert.AreEqual(0f, relic.Progress, Tolerance);
        }
    }
}
