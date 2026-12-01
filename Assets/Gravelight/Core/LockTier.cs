using System;

namespace Gravelight.Core
{
    /// <summary>How hard a lock is, Skyrim-style.</summary>
    public enum LockTier { Novice, Apprentice, Adept, Expert, Master }

    /// <summary>One tier's tuning.</summary>
    [Serializable]
    public struct LockTierTuning
    {
        /// <summary>Degrees either side of the sweet spot that open the lock.</summary>
        public float SweetSpotHalfWidth;
        /// <summary>Seconds a pick survives straining against this lock.</summary>
        public float PickDurability;
        /// <summary>Multiplies the chest's gold.</summary>
        public float GoldMultiplier;
        /// <summary>Relative chance of a chest getting this tier.</summary>
        public float Weight;
    }

    /// <summary>
    /// Lock tiers (lockpicking, build step 7 polish): applying a tier to the base settings, and
    /// rolling a tier by weight. Pure C#.
    /// <example><code>
    /// LockTier tier = LockTiers.Roll(tunings, rng.NextDouble());
    /// LockpickSettings s = LockTiers.Apply(baseSettings, tunings[(int)tier]);
    /// </code></example>
    /// </summary>
    public static class LockTiers
    {
        /// <summary>Display name ("Adept").</summary>
        public static string Name(LockTier tier) => tier.ToString();

        /// <summary>The base settings with the tier's sweet spot and pick durability.</summary>
        public static LockpickSettings Apply(LockpickSettings baseSettings, LockTierTuning tier)
        {
            LockpickSettings s = baseSettings;
            if (tier.SweetSpotHalfWidth > 0f) s.SweetSpotHalfWidth = tier.SweetSpotHalfWidth;
            if (tier.PickDurability > 0f) s.PickDurability = tier.PickDurability;
            return s;
        }

        /// <summary>Picks a tier by weight; <paramref name="roll"/> is uniform in [0, 1).</summary>
        public static LockTier Roll(LockTierTuning[] tiers, double roll)
        {
            if (tiers == null || tiers.Length == 0) return LockTier.Novice;
            double total = 0;
            foreach (LockTierTuning t in tiers) total += Math.Max(0f, t.Weight);
            if (total <= 0) return LockTier.Novice;
            double at = Math.Max(0, Math.Min(roll, 0.999999)) * total;
            int count = Math.Min(tiers.Length, Enum.GetValues(typeof(LockTier)).Length);
            for (int i = 0; i < count; i++)
            {
                at -= Math.Max(0f, tiers[i].Weight);
                if (at < 0) return (LockTier)i;
            }
            return (LockTier)(count - 1);
        }
    }
}
