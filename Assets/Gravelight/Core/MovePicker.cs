using System;

namespace Gravelight.Core
{
    /// <summary>What decides whether an enemy may use one of its attacks.</summary>
    public readonly struct MoveOption
    {
        public readonly float MinRange, MaxRange, Weight, BelowHealth;
        public readonly bool NeedsBlocking;

        public MoveOption(float minRange, float maxRange, float weight, float belowHealth, bool needsBlocking)
        {
            MinRange = minRange;
            MaxRange = maxRange;
            Weight = weight;
            BelowHealth = belowHealth;
            NeedsBlocking = needsBlocking;
        }
    }

    /// <summary>Picks an enemy's next attack from its moveset. Pure, so tests can drive the roll.</summary>
    public static class MovePicker
    {
        /// <summary>
        /// The index of the attack to use: a weighted pick among those whose range covers
        /// <paramref name="distance"/>, whose health condition holds and (for a shield bash) when
        /// the player is blocking. When none fits the distance, the one whose range is nearest it
        /// (the enemy closes in for it). -1 when there are none at all.
        /// </summary>
        /// <param name="roll">A random 0-1.</param>
        public static int Pick(MoveOption[] moves, float distance, float healthFraction, bool playerBlocking, float roll)
        {
            if (moves == null || moves.Length == 0) return -1;
            float total = 0f;
            for (int i = 0; i < moves.Length; i++)
                if (Fits(moves[i], distance, healthFraction, playerBlocking)) total += Math.Max(0f, moves[i].Weight);
            if (total > 0f)
            {
                float pick = Math.Max(0f, Math.Min(0.9999f, roll)) * total;
                for (int i = 0; i < moves.Length; i++)
                {
                    if (!Fits(moves[i], distance, healthFraction, playerBlocking)) continue;
                    pick -= Math.Max(0f, moves[i].Weight);
                    if (pick < 0f) return i;
                }
            }
            // Nothing in range: the usable attack that needs the least moving to reach.
            int best = -1;
            float bestGap = float.MaxValue;
            for (int i = 0; i < moves.Length; i++)
            {
                MoveOption m = moves[i];
                if (m.Weight <= 0f || !Allowed(m, healthFraction, playerBlocking)) continue;
                float gap = distance > m.MaxRange ? distance - m.MaxRange : distance < m.MinRange ? m.MinRange - distance : 0f;
                if (gap < bestGap)
                {
                    bestGap = gap;
                    best = i;
                }
            }
            return best;
        }

        private static bool Fits(MoveOption m, float distance, float health, bool blocking) =>
            m.Weight > 0f && distance >= m.MinRange && distance <= m.MaxRange && Allowed(m, health, blocking);

        private static bool Allowed(MoveOption m, float health, bool blocking) =>
            (m.BelowHealth >= 1f || m.BelowHealth <= 0f || health < m.BelowHealth) && (!m.NeedsBlocking || blocking);
    }
}
