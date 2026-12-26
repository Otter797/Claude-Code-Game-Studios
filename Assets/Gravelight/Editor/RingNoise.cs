using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Smooth noise for pictures made in code: always the same numbers, with no pattern to see, and repeating along two of
    /// its axes, so that a flame can rise in a ring and a picture of stone can be laid edge to edge.
    /// </summary>
    internal static class RingNoise
    {
        /// <summary>The noise at a point, 0..1. It repeats every <paramref name="ringY"/> along y and every <paramref name="ringZ"/> along z.</summary>
        internal static float At(float x, float y, float z, int ringY, int ringZ)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y), iz = Mathf.FloorToInt(z);
            float fx = Mathf.SmoothStep(0f, 1f, x - ix), fy = Mathf.SmoothStep(0f, 1f, y - iy), fz = Mathf.SmoothStep(0f, 1f, z - iz);
            float sum = 0f;
            for (int dz = 0; dz < 2; dz++)
                for (int dy = 0; dy < 2; dy++)
                {
                    int b = Wrap(iy + dy, ringY), c = Wrap(iz + dz, ringZ);
                    sum += (dz == 1 ? fz : 1f - fz) * (dy == 1 ? fy : 1f - fy) * Mathf.Lerp(Spot(ix, b, c), Spot(ix + 1, b, c), fx);
                }
            return sum;
        }

        /// <summary>Three layers of it, each twice as fine and half as strong as the last; 0..1.</summary>
        internal static float Layered(float x, float y, float z, int ringY, int ringZ) =>
            (At(x, y, z, ringY, ringZ) + 0.5f * At(x * 2f + 31f, y * 2f, z * 2f, ringY * 2, ringZ * 2)
             + 0.25f * At(x * 4f + 77f, y * 4f, z * 4f, ringY * 4, ringZ * 4)) / 1.75f;

        /// <summary>
        /// Round pocks of all sizes, scattered: how deep a point lies in one, 0..1. The picture (0..1 across and up) repeats.
        /// </summary>
        /// <param name="across">How many places for a pock there are along each side of the picture.</param>
        /// <param name="share">How many of those places have one, 0..1.</param>
        internal static float Pocks(float u, float v, int across, float share, int kind)
        {
            float x = u * across, y = v * across, deepest = 0f;
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int cx = Wrap(ix + dx, across), cy = Wrap(iy + dy, across);
                    if (Spot(cx, cy, kind) > share) continue;
                    float size = Spot(cx, cy, kind + 1), length = 0.6f + 0.8f * Spot(cx, cy, kind + 2), turn = Spot(cx, cy, kind + 3) * Mathf.PI;
                    size = 0.1f + 0.34f * size * size * size;   // most are small
                    float px = x - (ix + dx + 0.25f + 0.5f * Spot(cx, cy, kind + 4)), py = y - (iy + dy + 0.25f + 0.5f * Spot(cx, cy, kind + 5));
                    float a = (px * Mathf.Cos(turn) + py * Mathf.Sin(turn)) / (size * length), b = (py * Mathf.Cos(turn) - px * Mathf.Sin(turn)) / size;
                    deepest = Mathf.Max(deepest, 1f - (a * a + b * b));
                }
            return Mathf.Clamp01(deepest * 1.6f);
        }

        /// <summary>
        /// A sheet that broke into plates, one for each square of a grid, like bark or dried mud: how far a point lies from the
        /// nearest break, 0 on it and up to about half a plate's width in the middle of one. It repeats every
        /// <paramref name="ringX"/> along x.
        /// </summary>
        /// <param name="upright">How many times longer than wide a square of the grid is in the picture: every break is then as narrow, whichever way it runs.</param>
        /// <param name="own">The plate's own number, 0..1.</param>
        internal static float Plates(float x, float y, int ringX, float upright, int kind, out float own)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y), cx = ix, cy = iy;
            var at = new Vector2(x, y);
            Vector2 mine = Vector2.positiveInfinity;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    Vector2 to = Middle(ix + dx, iy + dy, ringX, kind) - at;
                    if (to.sqrMagnitude >= mine.sqrMagnitude) continue;
                    (mine, cx, cy) = (to, ix + dx, iy + dy);
                }
            own = Spot(Wrap(cx, ringX), cy, kind + 2);
            float nearest = float.MaxValue;
            for (int dy = -2; dy <= 2; dy++)
                for (int dx = -2; dx <= 2; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    // The break runs half way between the middles of the two plates, square to the line that joins them.
                    Vector2 to = Middle(cx + dx, cy + dy, ringX, kind) - at, across = to - mine;
                    nearest = Mathf.Min(nearest, Vector2.Dot((to + mine) * 0.5f, across) / new Vector2(across.x, across.y / upright).magnitude);
                }
            return Mathf.Max(0f, nearest);
        }

        // Where in its square the middle of a plate is.
        private static Vector2 Middle(int x, int y, int ringX, int kind) =>
            new Vector2(x + 0.1f + 0.8f * Spot(Wrap(x, ringX), y, kind), y + 0.1f + 0.8f * Spot(Wrap(x, ringX), y, kind + 1));

        private static int Wrap(int i, int ring) => (i % ring + ring) % ring;

        // A fixed number for each point of a grid, 0..1.
        private static float Spot(int x, int y, int z)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)y * 668265263u + (uint)z * 1274126177u;
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777216f;
            }
        }
    }
}
