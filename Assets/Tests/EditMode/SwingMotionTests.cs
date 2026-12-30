using System;
using System.Collections.Generic;
using Gravelight.Core;
using Gravelight.Player;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// How a weapon moves through a blow (the weapons made again, 2026-12-29): while it can hurt, its tip is where the rules say, and where
    /// hits are traced, for what is drawn is what hits; the hand, which used to go round with the tip and out of sight, stays before the
    /// eyes; and from the first moment to the last nothing jumps.
    /// </summary>
    public sealed class SwingMotionTests
    {
        // From the fist to the tip, metres: a knife, a dagger, a mace, a longsword, a greatsword.
        private static readonly float[] Blades = { 0.17f, 0.3f, 0.55f, 0.95f, 1.2f };
        private static readonly SwingPath[] Paths = (SwingPath[])Enum.GetValues(typeof(SwingPath));
        private const float Windup = 0.3f, Active = 0.15f, Recovery = 0.4f;
        // Hundredths of a blow in which the hand is at least in the picture (16 to 9, 90 degrees wide), and more than it was when it went round with the tip.
        private const int LeastSeen = 50, MoreSeen = 12;
        // Degrees to each side of where a blow is aimed: most of the picture, and where one strikes at somebody.
        private const float InFront = 25f;
        private static readonly HeldPose Home = HeldPose.Of(new Vector3(0.2f, -0.17f, 0.45f), new Vector3(-0.15f, 0.86f, 0.48f), new Vector3(-0.2f, -0.45f, 0.85f));

        [Test]
        public void TheTip_GoesRoundTheShoulder_AsTheRulesSay([ValueSource(nameof(Paths))] SwingPath path, [ValueSource(nameof(Blades))] float blade)
        {
            // The whole blow is turned to where one aims: so against three of its own moments.
            foreach (float against in new[] { 0f, 0.5f, 1f })
                for (int i = 0; i <= 20; i++)
                {
                    float t = i / 20f;
                    Assert.AreEqual(Vector3.Angle(Rule(path, t), Rule(path, against)), Vector3.Angle(FromShoulder(path, t, blade), FromShoulder(path, against, blade)), 0.2f,
                        $"degrees between its tip at {t:0.00} and at {against:0.0} of its way");
                }
        }

        [Test]
        public void HitsAreTraced_OnAStraightLineFromTheShoulder([ValueSource(nameof(Paths))] SwingPath path, [ValueSource(nameof(Blades))] float blade)
        {
            if (path == SwingPath.Thrust) return;   // it goes straight in, as it is drawn
            for (int i = 0; i <= 20; i++)
            {
                HeldPose p = SwingMotion.Traced(path, i / 20f, blade);
                Vector3 fist = p.Fist - SwingMotion.Shoulder, tip = Tip(p, blade) - SwingMotion.Shoulder;
                Assert.AreEqual(SwingMotion.ArmLength, fist.magnitude, 0.001f, "metres from the shoulder to the fist");
                Assert.AreEqual(SwingMotion.ArmLength + blade, tip.magnitude, 0.001f, "metres from the shoulder to the tip");
                Assert.Less(Vector3.Angle(tip, FromShoulder(path, i / 20f, blade)), 0.2f, $"degrees between the tip that hits and the one that is drawn, at {i} twentieths");
            }
        }

        [Test]
        public void WhereOneLooks_TheTipThatIsDrawnIsTheOneThatHits([ValueSource(nameof(Paths))] SwingPath path, [ValueSource(nameof(Blades))] float blade)
        {
            // In a low sweep the hand stays in sight, higher than its line, and a knife is too short to make up for all of that.
            float near = path == SwingPath.SweepLow ? 0.08f : 0.01f;
            int looked = 0;
            for (int i = 0; i <= 100; i++)
            {
                float t = i / 100f;
                if (Mathf.Abs(BladePath.Angle(path, t)) > InFront) continue;
                looked++;
                Assert.Less(Vector3.Distance(Tip(SwingMotion.Strike(path, t, blade), blade), Tip(SwingMotion.Traced(path, t, blade), blade)), near, $"metres, {BladePath.Angle(path, t):0} degrees round");
            }
            Assert.Greater(looked, 10, "moments looked at");
        }

        [Test]
        public void StraightAhead_ItReachesAsFarAsArmAndWeaponDo([ValueSource(nameof(Paths))] SwingPath path, [ValueSource(nameof(Blades))] float blade)
        {
            float full = SwingMotion.ArmLength + blade, most = 0f;
            for (int i = 0; i <= 100; i++) most = Mathf.Max(most, FromShoulder(path, i / 100f, blade).magnitude);

            // The hand stays in sight in a low sweep, higher than its line: that costs a little.
            Assert.Greater(most, full * (path == SwingPath.SweepLow ? 0.9f : 0.99f), "metres from the shoulder to the tip at the most");
        }

        [Test]
        public void TheHand_IsInSight_ForMostOfTheBlow([ValueSource(nameof(Paths))] SwingPath path, [ValueSource(nameof(Blades))] float blade)
        {
            const int moments = 100;
            int seen = 0, seenRound = 0;
            for (int i = 0; i <= moments; i++)
            {
                float t = i / (float)moments;
                Vector3 fist = SwingMotion.Strike(path, t, blade).Fist;
                if (InSight(fist)) seen++;
                if (InSight(SwingMotion.Shoulder + FromShoulder(path, t, blade).normalized * SwingMotion.ArmLength)) seenRound++;
                Assert.Less((fist - SwingMotion.Shoulder).magnitude, SwingMotion.ArmLength + SwingMotion.Leans + 0.001f, "metres from the shoulder: no further than an arm goes when one leans into it");
            }
            Assert.Greater(seen, LeastSeen, "hundredths of the blow");
            if (path != SwingPath.Thrust) Assert.GreaterOrEqual(seen, seenRound + MoreSeen, $"hundredths of the blow, for {seenRound} if it went round with the tip");
        }

        [Test]
        public void FromBeginningToEnd_NothingJumps([ValueSource(nameof(Paths))] SwingPath path, [ValueSource(nameof(Blades))] float blade, [Values(false, true)] bool left)
        {
            const float step = 0.002f;
            HeldPose home = left ? Home.Mirrored : Home;
            var tips = new List<Vector3>();
            for (float s = 0f; s < Windup; s += step) tips.Add(Tip(SwingMotion.Raise(home, path, s, Windup, Active, blade, left), blade));
            for (float s = 0f; s < Active; s += step) tips.Add(Tip(SwingMotion.Strike(path, s / Active, blade, left), blade));
            for (float s = 0f; s <= Recovery; s += step) tips.Add(Tip(SwingMotion.Recover(path, 1f, home, s, Recovery, Active, blade, left), blade));

            Assert.Less(Vector3.Distance(tips[0], Tip(home, blade)), 0.001f, "it begins where the weapon was");
            Assert.Less(Vector3.Distance(tips[tips.Count - 1], Tip(home, blade)), 0.01f, "and ends where it rests");
            for (int i = 2; i + 1 < tips.Count; i++)
            {
                float before = Vector3.Distance(tips[i - 1], tips[i - 2]), now = Vector3.Distance(tips[i], tips[i - 1]), after = Vector3.Distance(tips[i + 1], tips[i]);
                Assert.Less(now, Mathf.Max(before, after) * 1.5f + 0.004f, $"metres that its tip goes in the {i}th five-hundredth of a second, next to {before:0.000} and {after:0.000}");
            }
        }

        [Test]
        public void TheLeftHandsBlow_IsTheMirrorImageOfTheRights([ValueSource(nameof(Blades))] float blade)
        {
            for (int i = 0; i <= 10; i++)
            {
                Vector3 right = Tip(SwingMotion.Strike(SwingPath.SlashRightToLeft, i / 10f, blade), blade), left = Tip(SwingMotion.Strike(SwingPath.SlashLeftToRight, i / 10f, blade, true), blade);
                Assert.Less(Vector3.Distance(new Vector3(-right.x, right.y, right.z), left), 0.002f, $"metres, at {i} tenths of the blow");
            }
        }

        private static bool InSight(Vector3 at) => at.z > 0.05f && Mathf.Abs(at.x) < at.z && Mathf.Abs(at.y) < at.z * 9f / 16f;

        private static Vector3 Tip(HeldPose p, float blade) => p.Fist + p.Turn * Vector3.up * blade;

        private static Vector3 FromShoulder(SwingPath path, float t, float blade) => Tip(SwingMotion.Strike(path, t, blade), blade) - SwingMotion.Shoulder;

        private static Vector3 Rule(SwingPath path, float t)
        {
            BladePath.At(path, t, 1.5f, 0.6f, out _, out Vec3 tip);
            return new Vector3(tip.X, tip.Y, tip.Z);
        }
    }
}
