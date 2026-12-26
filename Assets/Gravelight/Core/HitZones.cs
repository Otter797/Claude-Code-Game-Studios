using System;
using System.Collections.Generic;

namespace Gravelight.Core
{
    /// <summary>A small vector for the engine-free combat maths (x right, y up, z forward).</summary>
    public readonly struct Vec3
    {
        public readonly float X, Y, Z;

        public Vec3(float x, float y, float z) { X = x; Y = y; Z = z; }

        public static readonly Vec3 Zero = new Vec3(0f, 0f, 0f);

        public static Vec3 operator +(Vec3 a, Vec3 b) => new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vec3 operator *(Vec3 a, float k) => new Vec3(a.X * k, a.Y * k, a.Z * k);
        public static Vec3 operator *(float k, Vec3 a) => a * k;

        /// <summary>Length of the vector.</summary>
        public float Length => (float)Math.Sqrt(X * X + Y * Y + Z * Z);

        /// <summary>Linear blend from <paramref name="a"/> to <paramref name="b"/>.</summary>
        public static Vec3 Lerp(Vec3 a, Vec3 b, float t) => a + (b - a) * t;

        public override string ToString() => $"({X:F2}, {Y:F2}, {Z:F2})";
    }

    /// <summary>Where on a body a hit lands.</summary>
    public enum HitZone
    {
        /// <summary>Hips to shoulders (and anything not zoned: spells, bursts).</summary>
        Torso,
        Head,
        Arm,
        Leg,
    }

    /// <summary>How much each zone multiplies a hit's damage.</summary>
    [Serializable]
    public struct ZoneMultipliers
    {
        public float Head;
        public float Torso;
        public float Arm;
        public float Leg;

        /// <summary>Head 1.5x, torso 1x, arms and legs 0.6x (design/combat-movesets.md).</summary>
        public static ZoneMultipliers Default => new ZoneMultipliers { Head = 1.5f, Torso = 1f, Arm = 0.6f, Leg = 0.6f };

        /// <summary>The multiplier for <paramref name="zone"/>.</summary>
        public float Of(HitZone zone) => zone switch
        {
            HitZone.Head => Head,
            HitZone.Arm => Arm,
            HitZone.Leg => Leg,
            _ => Torso,
        };
    }

    /// <summary>One zone of a body: a capsule from A to B (a sphere when A = B).</summary>
    public readonly struct ZoneCapsule
    {
        public readonly Vec3 A, B;
        public readonly float Radius;
        public readonly HitZone Zone;

        public ZoneCapsule(Vec3 a, Vec3 b, float radius, HitZone zone)
        {
            A = a;
            B = b;
            Radius = radius;
            Zone = zone;
        }
    }

    /// <summary>
    /// Zone shapes for bodies without bones to follow, in the body's own frame: origin at the feet,
    /// y up, z the way it faces, x to its right.
    /// </summary>
    public static class BodyLayout
    {
        /// <summary>Head, torso, two arms and two legs for a person <paramref name="height"/> tall (crouching = shorter).</summary>
        public static ZoneCapsule[] Humanoid(float height)
        {
            float h = Math.Max(0.4f, height);
            float legX = 0.065f * h, legR = 0.065f * h, hip = 0.47f * h;
            float shoulder = 0.78f * h, armX = 0.135f * h;
            return new[]
            {
                new ZoneCapsule(new Vec3(0f, 0.925f * h, 0f), new Vec3(0f, 0.925f * h, 0f), 0.068f * h, HitZone.Head),
                new ZoneCapsule(new Vec3(0f, 0.53f * h, 0f), new Vec3(0f, 0.75f * h, 0f), 0.1f * h, HitZone.Torso),
                new ZoneCapsule(new Vec3(armX, shoulder, 0f), new Vec3(armX + 0.02f * h, 0.45f * h, 0.03f * h), 0.04f * h, HitZone.Arm),
                new ZoneCapsule(new Vec3(-armX, shoulder, 0f), new Vec3(-armX - 0.02f * h, 0.45f * h, 0.03f * h), 0.04f * h, HitZone.Arm),
                new ZoneCapsule(new Vec3(legX, legR, 0f), new Vec3(legX, hip, 0f), legR, HitZone.Leg),
                new ZoneCapsule(new Vec3(-legX, legR, 0f), new Vec3(-legX, hip, 0f), legR, HitZone.Leg),
            };
        }

        /// <summary>Head, body and four legs for a four-legged beast <paramref name="length"/> long and <paramref name="height"/> tall at the shoulder.</summary>
        public static ZoneCapsule[] Quadruped(float length, float height)
        {
            float l = Math.Max(0.3f, length), h = Math.Max(0.2f, height);
            float bodyY = 0.68f * h, legR = 0.07f * h, legX = 0.12f * h;
            var zones = new List<ZoneCapsule>
            {
                new ZoneCapsule(new Vec3(0f, 0.85f * h, 0.47f * l), new Vec3(0f, 0.8f * h, 0.6f * l), 0.14f * h, HitZone.Head),
                new ZoneCapsule(new Vec3(0f, bodyY, -0.35f * l), new Vec3(0f, bodyY, 0.3f * l), 0.24f * h, HitZone.Torso),
            };
            foreach (float z in new[] { -0.32f * l, 0.28f * l })
            foreach (float x in new[] { -legX, legX })
                zones.Add(new ZoneCapsule(new Vec3(x, legR, z), new Vec3(x, bodyY - 0.15f * h, z), legR, HitZone.Leg));
            return zones.ToArray();
        }
    }

    /// <summary>Which zone a blade or projectile touches.</summary>
    public static class ZoneHits
    {
        /// <summary>
        /// True when a blade from <paramref name="hand"/> to <paramref name="tip"/> (thickness
        /// <paramref name="bladeRadius"/>) touches any of <paramref name="zones"/>. When several are
        /// touched, the one it cuts deepest into wins. <paramref name="along"/> is where on the blade
        /// (0 hand, 1 tip) the contact is.
        /// </summary>
        public static bool Touch(Vec3 hand, Vec3 tip, float bladeRadius, IReadOnlyList<ZoneCapsule> zones, out HitZone zone, out float along)
        {
            zone = HitZone.Torso;
            along = 0f;
            if (zones == null) return false;
            float best = 0f;
            bool any = false;
            for (int i = 0; i < zones.Count; i++)
            {
                ZoneCapsule c = zones[i];
                float d2 = SegmentMath.SegmentSegmentDistanceSq(hand.X, hand.Y, hand.Z, tip.X, tip.Y, tip.Z,
                    c.A.X, c.A.Y, c.A.Z, c.B.X, c.B.Y, c.B.Z, out float s);
                float reach = c.Radius + bladeRadius;
                if (d2 > reach * reach) continue;
                float depth = reach - (float)Math.Sqrt(d2);
                if (any && depth <= best) continue;
                any = true;
                best = depth;
                zone = c.Zone;
                along = s;
            }
            return any;
        }
    }
}
