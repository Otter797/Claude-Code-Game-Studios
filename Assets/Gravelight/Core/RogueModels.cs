using System;

namespace Gravelight.Core
{
    /// <summary>
    /// Poison on an enemy (rogue's Poisoned Blades): damage per second for a duration.
    /// A new dose refreshes the duration and keeps the stronger damage; doses do not stack.
    /// </summary>
    public sealed class PoisonModel
    {
        /// <summary>Damage per second while poisoned.</summary>
        public float DamagePerSecond { get; private set; }
        /// <summary>Seconds of poison left.</summary>
        public float Remaining { get; private set; }
        /// <summary>True while poisoned.</summary>
        public bool IsActive => Remaining > 0f;

        /// <summary>Applies a dose.</summary>
        public void Apply(float damagePerSecond, float duration)
        {
            if (damagePerSecond <= 0f || duration <= 0f) return;
            DamagePerSecond = IsActive ? Math.Max(DamagePerSecond, damagePerSecond) : damagePerSecond;
            Remaining = Math.Max(Remaining, duration);
        }

        /// <summary>Advances time; returns the damage dealt this tick.</summary>
        public float Tick(float deltaTime)
        {
            if (!IsActive || deltaTime <= 0f) return 0f;
            float t = Math.Min(deltaTime, Remaining);
            Remaining -= t;
            if (Remaining <= 0f)
            {
                Remaining = 0f;
                float dps = DamagePerSecond;
                DamagePerSecond = 0f;
                return dps * t;
            }
            return DamagePerSecond * t;
        }

        /// <summary>Ends the poison.</summary>
        public void Clear()
        {
            Remaining = 0f;
            DamagePerSecond = 0f;
        }
    }

    /// <summary>Geometry for ground effects (smoke, caltrops) and Shadowstep, on plain floats.</summary>
    public static class ZoneMath
    {
        /// <summary>True when the segment a→b passes within <paramref name="radius"/> of the centre c.</summary>
        public static bool SegmentHitsSphere(float ax, float ay, float az, float bx, float by, float bz,
            float cx, float cy, float cz, float radius)
        {
            float dx = bx - ax, dy = by - ay, dz = bz - az;
            float lenSq = dx * dx + dy * dy + dz * dz;
            float t = 0f;
            if (lenSq > 1e-8f) t = ((cx - ax) * dx + (cy - ay) * dy + (cz - az) * dz) / lenSq;
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            float px = ax + dx * t - cx, py = ay + dy * t - cy, pz = az + dz * t - cz;
            return px * px + py * py + pz * pz <= radius * radius;
        }

        /// <summary>True when (x, z) is within <paramref name="radius"/> of (cx, cz) on the ground plane.</summary>
        public static bool InCircle(float x, float z, float cx, float cz, float radius)
        {
            float dx = x - cx, dz = z - cz;
            return dx * dx + dz * dz <= radius * radius;
        }

        /// <summary>
        /// The point <paramref name="distance"/> behind a target at (tx, tz) facing (fx, fz)
        /// (the facing need not be normalised).
        /// </summary>
        public static (float x, float z) BehindPoint(float tx, float tz, float fx, float fz, float distance)
        {
            float len = (float)Math.Sqrt(fx * fx + fz * fz);
            if (len < 1e-6f) return (tx, tz - distance);
            return (tx - fx / len * distance, tz - fz / len * distance);
        }
    }
}
