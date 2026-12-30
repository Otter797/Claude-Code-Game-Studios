using Gravelight.Combat;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Player
{
    /// <summary>Where a weapon is held before the eyes, and how it is turned: y runs up the blade, and x is the edge that cuts.</summary>
    public readonly struct HeldPose
    {
        public readonly Vector3 Fist;
        public readonly Quaternion Turn;

        public HeldPose(Vector3 fist, Quaternion turn)
        {
            Fist = fist;
            Turn = turn;
        }

        /// <summary>A pose from where the blade points and which way its edge faces.</summary>
        public static HeldPose Of(Vector3 fist, Vector3 blade, Vector3 edge)
        {
            blade.Normalize();
            Vector3 flat = Vector3.Cross(edge, blade);
            if (flat.sqrMagnitude < 1e-6f) flat = Vector3.Cross(Mathf.Abs(blade.y) < 0.9f ? Vector3.up : Vector3.forward, blade);
            return new HeldPose(fist, Quaternion.LookRotation(flat.normalized, blade));
        }

        /// <summary>Between this pose and another.</summary>
        public HeldPose To(HeldPose other, float share) => new HeldPose(Vector3.Lerp(Fist, other.Fist, share), Quaternion.Slerp(Turn, other.Turn, share));

        /// <summary>The same on the left as this is on the right.</summary>
        public HeldPose Mirrored => Of(Flip(Fist), Flip(Turn * Vector3.up), Flip(Turn * Vector3.right));

        private static Vector3 Flip(Vector3 v) => new Vector3(-v.x, v.y, v.z);
    }

    /// <summary>
    /// How a weapon moves through a blow, as seen by whoever strikes: it is drawn back, falls into its path, runs through it, runs on a
    /// little and comes home. While it can hurt, its tip is where the tip is that hits are traced with (<see cref="Traced"/>), for what
    /// is drawn is what hits; the hand goes a shorter way and stays in sight, and the wrist and a lean into the blow do the rest. All poses
    /// are in the eyes' frame. Main thread only.
    /// <example><code>
    /// HeldPose now = SwingMotion.Strike(SwingPath.Overhead, 0.5f, bladeLength);
    /// </code></example>
    /// </summary>
    public static class SwingMotion
    {
        /// <summary>The right shoulder, about which blows turn.</summary>
        public static readonly Vector3 Shoulder = new Vector3(0.18f, -0.25f, 0f);
        /// <summary>From the shoulder to the fist in a blow, metres.</summary>
        public const float ArmLength = 0.62f;
        /// <summary>So much further the fist goes at the sides, where one leans into the blow, metres.</summary>
        public const float Leans = 0.12f;
        /// <summary>At that share of its reach a blow's middle line meets the crosshair.</summary>
        public const float AimAt = 0.75f;

        // How far round the fist goes, for how far the tip does, on its own side and on the other; how much of its way down it goes; and
        // how high it stays, metres from the shoulder: lower than that it is out of sight.
        private const float OwnShare = 0.3f, OtherShare = 0.36f, FistSinks = 0.3f, FistRises = 0.4f, FistStays = 0.02f;
        // The most that a wrist gives: how far off the fist is from the line between shoulder and tip, for the length of the blade.
        private const float WristGives = 0.78f;
        // So much of its path a blade falls in from before it, and runs on after it.
        private const float FallsIn = 0.2f, RunsOn = 0.12f;
        // How long it takes to fall into its path at most, seconds and as a share of the time it is drawn back; how much of that
        // time it has been raised by; and when it turns for home, as a share of the time it takes to recover.
        private const float FallTime = 0.17f, FallShare = 0.45f, RaisedBy = 0.75f, TurnsHome = 0.1f;
        // How far it dips on its way home, metres.
        private const float Dip = 0.02f;

        /// <summary>The shoulder that a blow of this hand turns about.</summary>
        public static Vector3 ShoulderOf(bool left) => left ? new Vector3(-Shoulder.x, Shoulder.y, Shoulder.z) : Shoulder;

        // The whole blow is turned so that its middle line meets the crosshair.
        private static Quaternion Aimed(Vector3 shoulder, float blade) =>
            Quaternion.LookRotation(Vector3.forward * Mathf.Max(0.5f, (ArmLength + blade) * AimAt) - shoulder, Vector3.up);

        /// <summary>
        /// The straight line that hits are traced along: the arm held out from the shoulder, and the blade on from the fist. What is drawn
        /// (<see cref="Strike"/>) has its tip there too, but its hand is nearer the middle; a hit there would be one with the handle.
        /// </summary>
        /// <param name="blade">From the fist to the tip, metres.</param>
        /// <param name="left">The blow of a left hand, from the left shoulder.</param>
        public static HeldPose Traced(SwingPath path, float t, float blade, bool left = false)
        {
            if (path == SwingPath.Thrust) return Strike(path, t, blade, left);
            Vector3 shoulder = ShoulderOf(left);
            Quaternion aim = Aimed(shoulder, blade);
            Vector3 way = aim * Way(path, BladePath.Angle(path, t)), next = aim * Way(path, BladePath.Angle(path, t + 0.02f));
            return HeldPose.Of(shoulder + way * ArmLength, way, next - way);
        }

        /// <summary>
        /// The weapon in its path: 0 when it begins to be dangerous, 1 when that ends. Before and after, it goes on the same way.
        /// </summary>
        /// <param name="blade">From the fist to the tip, metres.</param>
        /// <param name="left">The blow of a left hand, from the left shoulder.</param>
        public static HeldPose Strike(SwingPath path, float t, float blade, bool left = false)
        {
            Vector3 shoulder = ShoulderOf(left);
            Quaternion aim = Aimed(shoulder, blade);
            if (path == SwingPath.Thrust)
            {
                Vector3 straight = aim * Way(path, 0f);
                return HeldPose.Of(shoulder + straight * Mathf.LerpUnclamped(0.2f, ArmLength + 0.1f, t), straight, new Vector3(left ? -0.5f : 0.5f, -0.86f, 0f));
            }
            Vector3 fist = Arm(path, t, blade, left, aim, out Vector3 points);
            Arm(path, t + 0.02f, blade, left, aim, out Vector3 next);
            return HeldPose.Of(shoulder + fist, points, next - points);
        }

        // Where the fist is from the shoulder, and which way the blade points from there for its tip to be on its path.
        private static Vector3 Arm(SwingPath path, float t, float blade, bool left, Quaternion aim, out Vector3 points)
        {
            float angle = BladePath.Angle(path, t);
            Vector3 tip = aim * Way(path, angle), middle = aim * Way(path, 0f), fist = aim * Way(path, angle * (angle > 0f != left ? OwnShare : OtherShare));
            bool over = path == SwingPath.Overhead;
            fist.y = Mathf.Lerp(middle.y, fist.y, fist.y < middle.y ? FistSinks : over ? 1f : FistRises);
            fist = fist.normalized * ArmLength;
            if (fist.y < FistStays) fist = (new Vector3(fist.x, 0f, fist.z).normalized * Mathf.Sqrt(ArmLength * ArmLength - FistStays * FistStays)) + Vector3.up * FistStays;

            // A short blade cannot be as far off its line as a long one: its hand goes further round.
            Vector3 aside = fist - tip * Vector3.Dot(fist, tip);
            float off = aside.magnitude, most = Mathf.Min(blade * WristGives, ArmLength * 0.98f), now = off / Mathf.Pow(1f + Mathf.Pow(off / most, 6f), 1f / 6f);
            if (off > 1e-5f) aside *= now / off;
            // The tip is as far away as an arm and a blade in one line would reach, or as near to that as leaning gets it.
            float on = Mathf.Sqrt(Mathf.Max(0f, blade * blade - now * now)), arm = ArmLength + Leans;
            fist = tip * Mathf.Min(ArmLength + blade - on, Mathf.Sqrt(arm * arm - now * now)) + aside;
            points = tip * on - aside;
            return fist;
        }

        /// <summary>Where an arm is drawn from: lower than a shoulder is, for the sleeve would hide what one strikes at.</summary>
        public static Vector3 ArmFrom(bool left) => left ? new Vector3(-0.15f, -0.46f, 0.06f) : new Vector3(0.24f, -0.36f, 0f);

        /// <summary>Where an elbow is at ease when its hand is at <paramref name="fist"/>.</summary>
        public static Vector3 Elbow(Vector3 fist, bool left) =>
            Vector3.Lerp(ArmFrom(left), fist, 0.4f) + (left ? new Vector3(-0.1f, -0.16f, -0.02f) : new Vector3(0.14f, -0.12f, -0.04f));

        /// <summary>The weapon drawn back for a blow.</summary>
        public static HeldPose Drawn(SwingPath path, bool left = false)
        {
            if (left) return Drawn(Other(path)).Mirrored;
            switch (path)
            {
                case SwingPath.SlashRightToLeft: return HeldPose.Of(new Vector3(0.3f, -0.15f, 0.42f), new Vector3(0.42f, 0.6f, -0.66f), new Vector3(-0.1f, -0.2f, 0.95f));
                case SwingPath.SlashLeftToRight: return HeldPose.Of(new Vector3(-0.15f, -0.19f, 0.44f), new Vector3(-0.45f, 0.58f, -0.66f), new Vector3(0.1f, -0.2f, 0.95f));
                case SwingPath.DiagonalRightToLeft: return HeldPose.Of(new Vector3(0.27f, -0.05f, 0.4f), new Vector3(0.4f, 0.62f, -0.68f), new Vector3(-0.1f, 0.2f, 0.95f));
                case SwingPath.DiagonalLeftToRight: return HeldPose.Of(new Vector3(-0.13f, -0.09f, 0.43f), new Vector3(-0.42f, 0.62f, -0.66f), new Vector3(0.1f, 0.2f, 0.95f));
                case SwingPath.Overhead: return HeldPose.Of(new Vector3(0.1f, 0.08f, 0.4f), new Vector3(0.05f, 0.62f, -0.78f), new Vector3(0f, 0.5f, 0.86f));
                case SwingPath.SweepLow: return HeldPose.Of(new Vector3(0.31f, -0.2f, 0.4f), new Vector3(0.75f, 0.1f, -0.65f), new Vector3(0f, -0.2f, 0.95f));
                default: return HeldPose.Of(new Vector3(0.25f, -0.2f, 0.27f), new Vector3(-0.12f, 0.1f, 0.98f), new Vector3(0.5f, -0.86f, 0f));
            }
        }

        /// <summary>The weapon <paramref name="seconds"/> after a blow was begun, on its way from where it was to the start of its path.</summary>
        /// <param name="windup">How long that takes, and how long the blow itself does, seconds.</param>
        public static HeldPose Raise(HeldPose from, SwingPath path, float seconds, float windup, float active, float blade, bool left = false)
        {
            if (windup <= 0f) return Strike(path, 0f, blade, left);
            float rest = Mathf.Max(0f, windup - seconds), fall = Mathf.Min(FallTime, windup * FallShare);
            HeldPose raised = from.To(Drawn(path, left), Smooth(seconds / (windup * RaisedBy)));
            if (rest >= fall) return raised;
            // It gathers speed until it is as fast as the blow is.
            float before = -FallsIn * (1f - Mathf.Exp(-rest / (Mathf.Max(0.01f, active) * FallsIn)));
            return raised.To(Strike(path, before, blade, left), Smooth(1f - rest / fall));
        }

        /// <summary>The weapon <paramref name="seconds"/> after a blow has ended at <paramref name="end"/> of its path, on its way to <paramref name="home"/>.</summary>
        /// <param name="bounced">Something hard stopped it: it springs back.</param>
        public static HeldPose Recover(SwingPath path, float end, HeldPose home, float seconds, float recovery, float active, float blade, bool left = false, bool bounced = false)
        {
            float on = bounced ? -0.6f * RunsOn : RunsOn;
            float slows = Mathf.Max(0.01f, active) * RunsOn * (bounced ? 0.5f : 1f);
            HeldPose now = Strike(path, end + on * (1f - Mathf.Exp(-seconds / slows)), blade, left);
            float turn = recovery * TurnsHome, share = recovery > turn ? Smooth((seconds - turn) / (recovery - turn)) : 1f;
            HeldPose back = now.To(home, share);
            return new HeldPose(back.Fist + Vector3.down * (Dip * Mathf.Sin(share * Mathf.PI)), back.Turn);
        }

        private static SwingPath Other(SwingPath path) => path switch
        {
            SwingPath.SlashRightToLeft => SwingPath.SlashLeftToRight,
            SwingPath.SlashLeftToRight => SwingPath.SlashRightToLeft,
            SwingPath.DiagonalRightToLeft => SwingPath.DiagonalLeftToRight,
            SwingPath.DiagonalLeftToRight => SwingPath.DiagonalRightToLeft,
            _ => path,
        };

        private static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private static Vector3 Way(SwingPath path, float degrees) => HitBody.ToVector(BladePath.Way(path, degrees));
    }
}
