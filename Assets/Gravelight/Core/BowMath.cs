using System;

namespace Gravelight.Core
{
    /// <summary>Plain tuning values of a bow (copied from the BowConfig asset).</summary>
    public struct BowSettings
    {
        /// <summary>Seconds to a full draw.</summary>
        public float DrawTime;
        /// <summary>Draw fraction below which releasing does not shoot.</summary>
        public float MinDraw;
        public float MinSpeed;
        public float MaxSpeed;
        public float MinDamage;
        public float MaxDamage;
    }

    /// <summary>
    /// The longbow's draw: holding the attack button draws the bow; the arrow's speed and damage
    /// grow with the draw. Pure C# so EditMode tests check the curve.
    /// <example><code>
    /// float draw = BowMath.Draw(heldSeconds, settings.DrawTime * mods.DrawTime);
    /// float damage = BowMath.Damage(settings, draw);
    /// </code></example>
    /// </summary>
    public static class BowMath
    {
        /// <summary>Draw fraction (0-1) after holding for <paramref name="held"/> seconds.</summary>
        public static float Draw(float held, float drawTime) =>
            drawTime <= 0f ? 1f : Math.Max(0f, Math.Min(1f, held / drawTime));

        /// <summary>True when releasing at <paramref name="draw"/> looses an arrow.</summary>
        public static bool CanLoose(BowSettings s, float draw) => draw >= s.MinDraw;

        /// <summary>Arrow speed at <paramref name="draw"/>, metres per second.</summary>
        public static float Speed(BowSettings s, float draw) => Lerp(s.MinSpeed, s.MaxSpeed, Shape(s, draw));

        /// <summary>Arrow damage at <paramref name="draw"/>.</summary>
        public static float Damage(BowSettings s, float draw) => Lerp(s.MinDamage, s.MaxDamage, Shape(s, draw));

        // 0 at the minimum draw, 1 at full draw.
        private static float Shape(BowSettings s, float draw)
        {
            float span = 1f - s.MinDraw;
            if (span <= 0f) return 1f;
            return Math.Max(0f, Math.Min(1f, (draw - s.MinDraw) / span));
        }

        private static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }
}
