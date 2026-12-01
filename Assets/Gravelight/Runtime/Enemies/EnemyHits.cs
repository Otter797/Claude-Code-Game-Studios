using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Enemies
{
    /// <summary>
    /// Deterministic projectile hits against enemies: tests a moving sphere against each living
    /// bandit's body (an upright capsule at its real position), independent of when physics last
    /// updated its collider. Main thread only.
    /// <example><code>
    /// if (EnemyHits.FirstAlong(from, to, 0.05f, out BanditAI hit, out float along)) { ... }
    /// </code></example>
    /// </summary>
    public static class EnemyHits
    {
        /// <summary>Body height used for hits, metres.</summary>
        public const float BodyHeight = 1.8f;
        /// <summary>Body radius used for hits, metres.</summary>
        public const float BodyRadius = 0.35f;

        /// <summary>
        /// The first living bandit a sphere of <paramref name="radius"/> touches moving from
        /// <paramref name="from"/> to <paramref name="to"/>, and how far along (0-1) it is.
        /// </summary>
        public static bool FirstAlong(Vector3 from, Vector3 to, float radius, out BanditAI first, out float along)
        {
            first = null;
            along = float.MaxValue;
            var living = BanditAI.Living;
            for (int i = 0; i < living.Count; i++)
            {
                BanditAI b = living[i];
                if (b == null || b.IsDead) continue;
                Vector3 p = b.transform.position;
                if (!SegmentMath.SweepHitsUprightCapsule(from.x, from.y, from.z, to.x, to.y, to.z, radius,
                        p.x, p.y, p.z, b.HitHeight, b.HitRadius, out float s))
                    continue;
                if (s >= along) continue;
                along = s;
                first = b;
            }
            return first != null;
        }
    }
}
