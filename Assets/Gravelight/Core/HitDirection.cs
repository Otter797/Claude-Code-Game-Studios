using System;

namespace Gravelight.Core
{
    /// <summary>
    /// Where a hit came from, relative to where the player is facing: the angle the HUD's damage
    /// indicator points at. Pure C#.
    /// <example><code>
    /// float degrees = HitDirection.RelativeAngle(playerYaw, source.x - player.x, source.z - player.z);
    /// // 0 = straight ahead, 90 = from the right, -90 = from the left, 180 = behind.
    /// </code></example>
    /// </summary>
    public static class HitDirection
    {
        /// <summary>
        /// Degrees clockwise from the player's facing (yaw, 0 = +z, 90 = +x) to the source offset
        /// (<paramref name="dx"/>, <paramref name="dz"/>), in (-180, 180]. A source on top of the
        /// player counts as straight ahead.
        /// </summary>
        public static float RelativeAngle(float yawDegrees, float dx, float dz)
        {
            if (Math.Abs(dx) < 1e-5f && Math.Abs(dz) < 1e-5f) return 0f;
            double toSource = Math.Atan2(dx, dz) * 180.0 / Math.PI;
            double rel = (toSource - yawDegrees) % 360.0;
            if (rel > 180.0) rel -= 360.0;
            if (rel <= -180.0) rel += 360.0;
            return (float)rel;
        }
    }
}
