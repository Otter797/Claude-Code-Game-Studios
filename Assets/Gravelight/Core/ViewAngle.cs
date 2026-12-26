using System;

namespace Gravelight.Core
{
    /// <summary>
    /// Turns the player's field-of-view setting (horizontal degrees on a 16:9 screen) into the
    /// camera's vertical angle for the real screen shape. Formula, with h = setting, a = aspect:
    /// <code>
    /// v       = 2 atan(tan(h/2) / (16/9))          (the same view a 16:9 screen gets)
    /// wide    = 2 atan(tan(v/2) * a)               (how wide that is on this screen)
    /// if wide &gt; h + MaxExtraWidth:  v = 2 atan(tan((h + MaxExtraWidth)/2) / a)
    /// </code>
    /// So a wider screen sees a little more at the sides, but an ultrawide never bends into a fisheye.
    /// </summary>
    public static class ViewAngle
    {
        /// <summary>The screen shape the setting is measured on.</summary>
        public const float ReferenceAspect = 16f / 9f;
        /// <summary>Most extra horizontal degrees a screen wider than 16:9 may add.</summary>
        public const float MaxExtraWidth = 15f;

        /// <summary>Vertical camera angle, degrees, for a horizontal setting on a screen of this aspect.</summary>
        public static float Vertical(float horizontalSetting, float aspect)
        {
            if (aspect <= 0f || float.IsNaN(aspect)) aspect = ReferenceAspect;
            double v = Vert(horizontalSetting, ReferenceAspect);
            double wide = Horiz(v, aspect);
            double cap = Math.Min(170.0, horizontalSetting + MaxExtraWidth);
            if (wide > cap) v = Vert(cap, aspect);
            return (float)v;
        }

        /// <summary>Horizontal angle, degrees, a vertical angle gives on a screen of this aspect.</summary>
        public static float Horizontal(float vertical, float aspect) => (float)Horiz(vertical, aspect);

        private static double Vert(double h, double aspect) => 2.0 * Deg(Math.Atan(Math.Tan(Rad(h) / 2.0) / aspect));
        private static double Horiz(double v, double aspect) => 2.0 * Deg(Math.Atan(Math.Tan(Rad(v) / 2.0) * aspect));
        private static double Rad(double d) => d * Math.PI / 180.0;
        private static double Deg(double r) => r * 180.0 / Math.PI;
    }
}
