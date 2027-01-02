using System;
using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    public class SkullRiddleModelTests
    {
        private static readonly string[] Names = { "Monk", "Knight", "Maiden", "King" };

        [Test]
        public void Claims_AreTrueOrFalseForATarget()
        {
            Assert.IsTrue(new SkullClaim(SkullClaimKind.IsMe, 1, 0).IsTrueFor(1));
            Assert.IsTrue(new SkullClaim(SkullClaimKind.NotMe, 1, 0).IsTrueFor(2));
            Assert.IsTrue(new SkullClaim(SkullClaimKind.Is, 0, 3).IsTrueFor(3));
            Assert.IsFalse(new SkullClaim(SkullClaimKind.IsNot, 0, 3).IsTrueFor(3));
            Assert.IsTrue(new SkullClaim(SkullClaimKind.LeftOfMe, 2, 0).IsTrueFor(0));
            Assert.IsFalse(new SkullClaim(SkullClaimKind.LeftOfMe, 2, 0).IsTrueFor(3));
            Assert.IsTrue(new SkullClaim(SkullClaimKind.RightOfMe, 0, 0).IsTrueFor(3));
        }

        [Test]
        public void HandMadeRiddle_HasTheExpectedAnswer()
        {
            // Only one speaks true. Monk: "not in me". Knight: "in the King". Maiden: "in me". King: "to my left".
            var claims = new[]
            {
                new SkullClaim(SkullClaimKind.NotMe, 0, 0),
                new SkullClaim(SkullClaimKind.Is, 1, 3),
                new SkullClaim(SkullClaimKind.IsMe, 2, 0),
                new SkullClaim(SkullClaimKind.LeftOfMe, 3, 0),
            };
            // Flame in the Monk: Monk false, Knight false, Maiden false, King true -> exactly one true.
            var riddle = new SkullRiddleModel(4, 1, claims);
            Assert.AreEqual(0, riddle.Target);
        }

        [Test]
        public void AmbiguousClaims_AreRejected()
        {
            var claims = new[]
            {
                new SkullClaim(SkullClaimKind.NotMe, 0, 0), new SkullClaim(SkullClaimKind.NotMe, 1, 0),
                new SkullClaim(SkullClaimKind.NotMe, 2, 0), new SkullClaim(SkullClaimKind.NotMe, 3, 0),
            };
            Assert.Throws<ArgumentException>(() => new SkullRiddleModel(4, 3, claims), "every position makes three true");
        }

        [Test]
        public void Generate_AlwaysHasExactlyOneAnswer([Values(1, 3)] int truthful)
        {
            for (int seed = 0; seed < 200; seed++)
            {
                SkullRiddleModel r = SkullRiddleModel.Generate(new Random(seed), 4, truthful);
                Assert.AreEqual(1, SkullRiddleModel.CountAnswers(r.Claims, 4, truthful, out int answer), $"seed {seed}");
                Assert.AreEqual(r.Target, answer);
                foreach (SkullClaim c in r.Claims) Assert.IsNotEmpty(c.Describe(Names));
            }
        }

        [Test]
        public void Choose_RightSkullSolves_WrongSkullFailsAndCounts()
        {
            SkullRiddleModel r = SkullRiddleModel.Generate(new Random(5), 4, 1);
            int wrong = (r.Target + 1) % 4;
            Assert.AreEqual(PuzzleState.Failed, r.Choose(wrong));
            Assert.AreEqual(1, r.Mistakes);
            Assert.AreEqual(PuzzleState.Solved, r.Choose(r.Target));
            Assert.AreEqual(PuzzleState.Solved, r.Choose(wrong), "stays solved");
        }

        [Test]
        public void Describe_NamesTheSubject()
        {
            Assert.AreEqual("\u201CThe flame sleeps in the King.\u201D", new SkullClaim(SkullClaimKind.Is, 0, 3).Describe(Names));
        }
    }
}
