using System;

namespace Gravelight.Core
{
    /// <summary>
    /// Closest-approach geometry on plain floats, for projectile hits against character capsules
    /// (a capsule is a segment with a radius).
    /// </summary>
    public static class SegmentMath
    {
        /// <summary>
        /// Squared distance between segments p1→q1 and p2→q2, and the parameter (0-1) along the
        /// first segment of the closest point.
        /// </summary>
        public static float SegmentSegmentDistanceSq(
            float p1x, float p1y, float p1z, float q1x, float q1y, float q1z,
            float p2x, float p2y, float p2z, float q2x, float q2y, float q2z,
            out float s)
        {
            float d1x = q1x - p1x, d1y = q1y - p1y, d1z = q1z - p1z;
            float d2x = q2x - p2x, d2y = q2y - p2y, d2z = q2z - p2z;
            float rx = p1x - p2x, ry = p1y - p2y, rz = p1z - p2z;
            float a = d1x * d1x + d1y * d1y + d1z * d1z;
            float e = d2x * d2x + d2y * d2y + d2z * d2z;
            float f = d2x * rx + d2y * ry + d2z * rz;
            float t;
            const float eps = 1e-8f;

            if (a <= eps && e <= eps)
            {
                s = 0f;
                return rx * rx + ry * ry + rz * rz;
            }
            if (a <= eps)
            {
                s = 0f;
                t = Clamp01(f / e);
            }
            else
            {
                float c = d1x * rx + d1y * ry + d1z * rz;
                if (e <= eps)
                {
                    t = 0f;
                    s = Clamp01(-c / a);
                }
                else
                {
                    float b = d1x * d2x + d1y * d2y + d1z * d2z;
                    float denom = a * e - b * b;
                    s = denom > eps ? Clamp01((b * f - c * e) / denom) : 0f;
                    t = (b * s + f) / e;
                    if (t < 0f)
                    {
                        t = 0f;
                        s = Clamp01(-c / a);
                    }
                    else if (t > 1f)
                    {
                        t = 1f;
                        s = Clamp01((b - c) / a);
                    }
                }
            }

            float cx = p1x + d1x * s - (p2x + d2x * t);
            float cy = p1y + d1y * s - (p2y + d2y * t);
            float cz = p1z + d1z * s - (p2z + d2z * t);
            return cx * cx + cy * cy + cz * cz;
        }

        /// <summary>
        /// True when a sphere of <paramref name="projectileRadius"/> moving from p to q touches an
        /// upright capsule standing at (cx, cy, cz) with <paramref name="height"/> and <paramref name="radius"/>.
        /// <paramref name="along"/> is how far along p→q (0-1) the closest approach is.
        /// </summary>
        public static bool SweepHitsUprightCapsule(float px, float py, float pz, float qx, float qy, float qz,
            float projectileRadius, float cx, float cy, float cz, float height, float radius, out float along)
        {
            float bottom = cy + Math.Min(radius, height * 0.5f);
            float top = cy + Math.Max(height - radius, height * 0.5f);
            float reach = radius + projectileRadius;
            float d2 = SegmentSegmentDistanceSq(px, py, pz, qx, qy, qz, cx, bottom, cz, cx, top, cz, out along);
            return d2 <= reach * reach;
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
