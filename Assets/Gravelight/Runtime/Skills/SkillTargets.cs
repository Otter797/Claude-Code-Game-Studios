using System.Collections.Generic;
using Gravelight.Combat;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Player;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>Finds damageable targets around a point for area skills (main thread only, no per-call allocation).</summary>
    public static class SkillTargets
    {
        private static readonly Collider[] Overlap = new Collider[32];

        /// <summary>
        /// Fills <paramref name="results"/> with living damageable things within <paramref name="radius"/>
        /// of <paramref name="centre"/>, other than <paramref name="self"/>, each once.
        /// </summary>
        public static void Gather(Vector3 centre, float radius, FighterController self, List<IDamageable> results)
        {
            results.Clear();
            int n = Physics.OverlapSphereNonAlloc(centre, radius, Overlap, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                IDamageable d = Overlap[i].GetComponentInParent<IDamageable>();
                if (d == null || d.IsDead || ReferenceEquals(d, self) || results.Contains(d)) continue;
                results.Add(d);
            }

            // Bandits by exact distance to their bodies too, so an area never misses one whose
            // physics collider has not caught up with it.
            var living = BanditAI.Living;
            for (int i = 0; i < living.Count; i++)
            {
                BanditAI b = living[i];
                if (b == null || b.IsDead || results.Contains(b)) continue;
                Vector3 p = b.transform.position;
                float d2 = SegmentMath.SegmentSegmentDistanceSq(centre.x, centre.y, centre.z, centre.x, centre.y, centre.z,
                    p.x, p.y + EnemyHits.BodyRadius, p.z, p.x, p.y + EnemyHits.BodyHeight - EnemyHits.BodyRadius, p.z, out _);
                float reach = radius + EnemyHits.BodyRadius;
                if (d2 <= reach * reach) results.Add(b);
            }
        }

        /// <summary>The bandit behind <paramref name="target"/>, or null.</summary>
        public static BanditAI AsBandit(IDamageable target) => target as BanditAI;

        /// <summary>Planar angle between <paramref name="forward"/> and the direction from <paramref name="from"/> to <paramref name="to"/>.</summary>
        public static float PlanarAngle(Vector3 forward, Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            d.y = 0f;
            forward.y = 0f;
            return d.sqrMagnitude < 0.0001f ? 0f : Vector3.Angle(forward, d);
        }
    }
}
