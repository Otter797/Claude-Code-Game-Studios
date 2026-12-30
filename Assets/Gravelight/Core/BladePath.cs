using System;

namespace Gravelight.Core
{
    /// <summary>The path a weapon's blade takes through an attack.</summary>
    public enum SwingPath
    {
        /// <summary>A flat arc at chest height, from the right side to the left.</summary>
        SlashRightToLeft,
        /// <summary>A flat arc at chest height, from the left side to the right.</summary>
        SlashLeftToRight,
        /// <summary>An arc tilted 40°, high right to low left.</summary>
        DiagonalRightToLeft,
        /// <summary>An arc tilted 40°, high left to low right.</summary>
        DiagonalLeftToRight,
        /// <summary>From above and behind, straight down the centre line.</summary>
        Overhead,
        /// <summary>A straight jab forward.</summary>
        Thrust,
        /// <summary>A flat arc at knee height, right to left.</summary>
        SweepLow,
    }

    /// <summary>
    /// Where the blade is at each moment of an attack, in the attacker's swing frame: origin at the
    /// shoulder the swing turns about, z where the attacker aims, y up, x to the right. The blade runs
    /// from the hand (<c>grip</c> metres out) to the tip (<c>reach</c> metres out).
    /// </summary>
    public static class BladePath
    {
        private const float Deg = (float)(Math.PI / 180.0);
        /// <summary>Most degrees (or for a thrust, tenths of a metre) between two checked blade positions.</summary>
        public const float StepDegrees = 4f;

        private readonly struct Arc
        {
            public readonly float Roll, Pitch, From, To;
            public Arc(float roll, float pitch, float from, float to) { Roll = roll; Pitch = pitch; From = from; To = to; }
        }

        private static Arc ArcOf(SwingPath path) => path switch
        {
            SwingPath.SlashRightToLeft => new Arc(0f, -8f, 80f, -80f),
            SwingPath.SlashLeftToRight => new Arc(0f, -8f, -80f, 80f),
            SwingPath.DiagonalRightToLeft => new Arc(40f, -6f, 85f, -70f),
            SwingPath.DiagonalLeftToRight => new Arc(-40f, -6f, -85f, 70f),
            SwingPath.Overhead => new Arc(90f, 0f, 100f, -55f),
            SwingPath.SweepLow => new Arc(0f, -34f, 75f, -75f),
            _ => new Arc(0f, -5f, 0f, 0f),
        };

        /// <summary>Degrees the blade turns over the whole attack (0 for a thrust).</summary>
        public static float SweepDegrees(SwingPath path)
        {
            if (path == SwingPath.Thrust) return 0f;
            Arc a = ArcOf(path);
            return Math.Abs(a.To - a.From);
        }

        /// <summary>
        /// The blade at <paramref name="t"/> (0 start of the active window, 1 its end).
        /// A thrust starts with the tip at 55% of its reach and drives it out to full reach.
        /// </summary>
        public static void At(SwingPath path, float t, float reach, float grip, out Vec3 hand, out Vec3 tip)
        {
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            grip = Math.Min(grip, reach * 0.9f);
            Arc a = ArcOf(path);
            if (path == SwingPath.Thrust)
            {
                Vec3 forward = Direction(0f, a.Pitch, 0f);
                float out_ = reach * (0.55f + 0.45f * t);
                float blade = reach - grip;
                hand = forward * (out_ - blade);
                tip = forward * out_;
                return;
            }
            Vec3 dir = Direction(a.Roll, a.Pitch, a.From + (a.To - a.From) * t);
            hand = dir * grip;
            tip = dir * reach;
        }

        /// <summary>How many positions to check between <paramref name="t0"/> and <paramref name="t1"/> so no step is coarser than <see cref="StepDegrees"/>.</summary>
        public static int Steps(SwingPath path, float t0, float t1, float reach)
        {
            float span = Math.Abs(t1 - t0);
            float amount = path == SwingPath.Thrust ? reach * 0.45f * span * 10f : SweepDegrees(path) * span;
            return Math.Max(1, (int)Math.Ceiling(amount / StepDegrees));
        }

        /// <summary>
        /// How far round the blade is at <paramref name="t"/>, degrees: 0 straight ahead. Before 0 and after 1 it goes on the same way,
        /// for a blade that is drawn back and one that runs on. Always 0 for a thrust.
        /// </summary>
        public static float Angle(SwingPath path, float t)
        {
            Arc a = ArcOf(path);
            return a.From + (a.To - a.From) * t;
        }

        /// <summary>Which way something points that is so many degrees round a path (see <see cref="Angle"/>).</summary>
        public static Vec3 Way(SwingPath path, float degrees)
        {
            Arc a = ArcOf(path);
            return Direction(a.Roll, a.Pitch, degrees);
        }

        // A unit direction at angle `theta` round the swing's plane. The plane starts flat (theta 0
        // forward, +90 to the right), tips down by `pitch`, then rolls about the forward axis.
        private static Vec3 Direction(float roll, float pitch, float theta)
        {
            float st = (float)Math.Sin(theta * Deg), ct = (float)Math.Cos(theta * Deg);
            // In the flat plane.
            float x = st, y = 0f, z = ct;
            // Pitch about x (negative tips the forward part down).
            float sp = (float)Math.Sin(pitch * Deg), cp = (float)Math.Cos(pitch * Deg);
            float y1 = y * cp + z * sp, z1 = -y * sp + z * cp;
            // Roll about z (positive lifts the right side).
            float sr = (float)Math.Sin(roll * Deg), cr = (float)Math.Cos(roll * Deg);
            float x2 = x * cr - y1 * sr, y2 = x * sr + y1 * cr;
            return new Vec3(x2, y2, z1);
        }
    }
}
