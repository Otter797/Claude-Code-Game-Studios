using System;
using System.Collections.Generic;

namespace Gravelight.Core
{
    /// <summary>
    /// Arcane Ward: a pool of absorption that runs out by damage or by time.
    /// <example><code>
    /// var ward = new WardModel(); ward.Raise(50f, 10f);
    /// float through = ward.Absorb(30f);   // 0, ward left 20
    /// </code></example>
    /// </summary>
    public sealed class WardModel
    {
        /// <summary>Damage the ward can still absorb.</summary>
        public float Amount { get; private set; }
        /// <summary>Seconds until the ward fades.</summary>
        public float Remaining { get; private set; }
        /// <summary>True while the ward holds.</summary>
        public bool IsActive => Amount > 0f && Remaining > 0f;

        /// <summary>Raises (or replaces) the ward.</summary>
        public void Raise(float amount, float seconds)
        {
            Amount = Math.Max(0f, amount);
            Remaining = Math.Max(0f, seconds);
        }

        /// <summary>Soaks up <paramref name="damage"/>; returns what gets through.</summary>
        public float Absorb(float damage)
        {
            if (damage <= 0f) return 0f;
            if (!IsActive) return damage;
            float soaked = Math.Min(Amount, damage);
            Amount -= soaked;
            if (Amount <= 0f) Clear();
            return damage - soaked;
        }

        /// <summary>Advances time.</summary>
        public void Tick(float deltaTime)
        {
            if (!IsActive || deltaTime <= 0f) return;
            Remaining -= deltaTime;
            if (Remaining <= 0f) Clear();
        }

        /// <summary>Drops the ward.</summary>
        public void Clear()
        {
            Amount = 0f;
            Remaining = 0f;
        }
    }

    /// <summary>Chain Lightning's path: from the first target, each jump goes to the nearest unhit target in reach.</summary>
    public static class ChainMath
    {
        /// <summary>
        /// Indices of the targets hit, in order: <paramref name="first"/>, then up to
        /// <paramref name="maxTargets"/> - 1 jumps, each to the nearest target not yet hit within
        /// <paramref name="jumpRadius"/> of the last one (ground-plane distance).
        /// </summary>
        public static List<int> Chain(IReadOnlyList<(float x, float z)> points, int first, int maxTargets, float jumpRadius)
        {
            var hit = new List<int>();
            if (points == null || first < 0 || first >= points.Count || maxTargets <= 0) return hit;
            hit.Add(first);
            float reachSq = jumpRadius * jumpRadius;
            while (hit.Count < maxTargets)
            {
                (float lx, float lz) = points[hit[hit.Count - 1]];
                int best = -1;
                float bestSq = float.MaxValue;
                for (int i = 0; i < points.Count; i++)
                {
                    if (hit.Contains(i)) continue;
                    float dx = points[i].x - lx, dz = points[i].z - lz;
                    float sq = dx * dx + dz * dz;
                    if (sq <= reachSq && sq < bestSq)
                    {
                        bestSq = sq;
                        best = i;
                    }
                }
                if (best < 0) break;
                hit.Add(best);
            }
            return hit;
        }

        /// <summary>Damage of jump <paramref name="index"/> (0 = first target), falling off by <paramref name="falloff"/> per jump.</summary>
        public static float DamageAt(float baseDamage, int index, float falloff) =>
            baseDamage * (float)Math.Pow(Math.Max(0f, falloff), Math.Max(0, index));
    }
}
