using System;

namespace Gravelight.Core
{
    /// <summary>
    /// Where on the blade a hit lands decides how hard it lands: full damage from
    /// <c>start</c> (a share of the blade, measured from the hilt) out to the tip, and less nearer
    /// the hilt, down to <c>hiltDamage</c> at the hilt itself. A spear's shaft barely hurts; a
    /// dagger is full damage along its length (start 0).
    /// </summary>
    public static class SweetSpot
    {
        /// <summary>
        /// The damage multiplier for a hit <paramref name="along"/> the blade (0 at the hilt, 1 at the tip):
        /// <c>hiltDamage + (1 - hiltDamage) * min(1, along / start)</c>.
        /// </summary>
        public static float Multiplier(float along, float start, float hiltDamage)
        {
            along = Math.Clamp(along, 0f, 1f);
            hiltDamage = Math.Clamp(hiltDamage, 0f, 1f);
            if (start <= 0f || along >= start) return 1f;
            return hiltDamage + (1f - hiltDamage) * (along / start);
        }
    }
}
