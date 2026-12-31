using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The signs of the five stuffs on the alchemist's table, in the order of <see cref="Gravelight.Loot.LootInteractable"/>'s reagents: salt (a circle
    /// cut through), ember (fire), mercury, bone ash (crossed bones) and wormwood (a sprig). Drawn once, for the jars and for the seal.
    /// </summary>
    internal static class AlchemySigns
    {
        // Half the width of a stroke, where the sign itself reaches about 1 from its middle.
        private const float Stroke = 0.078f;

        /// <summary>How far a point is outside of a sign; less than 0 on it. The sign reaches about 1 from its middle, up is +y.</summary>
        internal static float Away(int sign, Vector2 p)
        {
            float Line(float x0, float y0, float x1, float y1, float half = Stroke)
            {
                Vector2 a = new Vector2(x0, y0), way = new Vector2(x1, y1) - a;
                return (p - a - way * Mathf.Clamp01(Vector2.Dot(p - a, way) / way.sqrMagnitude)).magnitude - half;
            }
            float Disc(float x, float y, float r) => (p - new Vector2(x, y)).magnitude - r;
            float Ring(float x, float y, float r) => Mathf.Abs(Disc(x, y, r)) - Stroke;
            float Any(params float[] of) => Mathf.Min(of);
            switch (sign)
            {
                case 0: return Any(Ring(0f, 0f, 0.72f), Line(-0.72f, 0f, 0.72f, 0f));
                case 1: return Any(Line(0f, 0.86f, -0.82f, -0.56f), Line(-0.82f, -0.56f, 0.82f, -0.56f), Line(0.82f, -0.56f, 0f, 0.86f), Disc(0f, -0.12f, 0.15f));
                case 2: return Any(Ring(0f, 0.12f, 0.35f), Line(0f, -0.24f, 0f, -0.95f), Line(-0.32f, -0.6f, 0.32f, -0.6f), Mathf.Max(Ring(0f, 0.82f, 0.35f), p.y - 0.84f));
                case 3:
                {
                    float bones = Any(Line(-0.55f, -0.55f, 0.55f, 0.55f, Stroke * 1.25f), Line(-0.55f, 0.55f, 0.55f, -0.55f, Stroke * 1.25f));
                    foreach (float x in new[] { -1f, 1f })
                        foreach (float y in new[] { -1f, 1f })
                            bones = Any(bones, Disc(x * 0.71f, y * 0.52f, 0.155f), Disc(x * 0.52f, y * 0.71f, 0.155f));
                    return bones;
                }
                default:
                {
                    float sprig = Any(Line(0f, -0.95f, 0f, 0.5f, 0.05f), Leaf(p, new Vector2(0f, 0.4f), new Vector2(0f, 0.98f), 0.13f));
                    for (int i = 0; i < 3; i++)
                        foreach (float side in new[] { -1f, 1f })
                        {
                            float foot = -0.62f + 0.36f * i, far = 0.66f - 0.12f * i;
                            sprig = Any(sprig, Leaf(p, new Vector2(0f, foot), new Vector2(side * far, foot + 0.44f), 0.12f));
                        }
                    return sprig;
                }
            }
        }

        // Pointed at both its ends, and so wide to each side in its middle.
        private static float Leaf(Vector2 p, Vector2 from, Vector2 to, float half)
        {
            float length = (to - from).magnitude * 0.5f, bow = (length * length + half * half) / (2f * half);
            Vector2 middle = (from + to) * 0.5f, across = new Vector2(from.y - to.y, to.x - from.x).normalized * (bow - half);
            return Mathf.Max((p - middle - across).magnitude, (p - middle + across).magnitude) - bow;
        }
    }
}
