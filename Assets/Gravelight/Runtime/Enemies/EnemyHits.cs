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
        public static bool FirstAlong(Vector3 from, Vector3 to, float radius, out BanditAI first, out float along) =>
            FirstAlong(from, to, radius, out first, out along, out _);

        /// <summary>
        /// As above, and which body zone (head, torso, arm, leg) it strikes first. Enemies without
        /// zones count as all torso.
        /// </summary>
        public static bool FirstAlong(Vector3 from, Vector3 to, float radius, out BanditAI first, out float along, out HitZone zone)
        {
            first = null;
            along = float.MaxValue;
            zone = HitZone.Torso;
            var living = BanditAI.Living;
            for (int i = 0; i < living.Count; i++)
            {
                BanditAI b = living[i];
                if (b == null || b.IsDead) continue;
                Vector3 p = b.transform.position;
                if (!SegmentMath.SweepHitsUprightCapsule(from.x, from.y, from.z, to.x, to.y, to.z, radius,
                        p.x, p.y, p.z, b.HitHeight, b.HitRadius, out float s))
                    continue;
                HitZone z = HitZone.Torso;
                if (b.TryGetComponent(out Combat.HitBody body))
                {
                    // Inside the rough capsule: now the exact zones (a shot past the arm misses).
                    if (!ZoneHits.Touch(Combat.HitBody.ToVec(from), Combat.HitBody.ToVec(to), radius, body.Zones(), out z, out s)) continue;
                }
                if (s >= along) continue;
                along = s;
                first = b;
                zone = z;
            }
            return first != null;
        }
    }
}
