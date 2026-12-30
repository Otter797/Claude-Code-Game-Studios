using System.Linq;
using UnityEngine;
using static Gravelight.EditorTools.MadeSurface;

namespace Gravelight.EditorTools
{
    /// <summary>What the makers of iron and brass things share: the heads of nails, the filed edges of plates, and how old brass looks.</summary>
    internal static class Smithy
    {
        /// <summary>A number for something of a piece's part, 0..1: the same each time it is asked for.</summary>
        internal static float Chance(int part, int what) => RingNoise.At(part, what * 7, 4, 997, 997);

        /// <summary>Lets what is drawn next show its own stretch of the wood or the iron.</summary>
        internal static void From(MeshPen pen, int part) => pen.PictureFrom = new Vector2(3f * Chance(part, 1), 3f * Chance(part, 2));

        /// <summary>The head of a nail, hammered to a low point: none is quite square, and none sits as the next does.</summary>
        internal static void Nail(MeshPen pen, Vector3 at, Vector3 outward, float wide, int which)
        {
            Vector3 up = Mathf.Abs(outward.y) > 0.5f ? Vector3.forward : Vector3.up, across = Vector3.Cross(up, outward).normalized;
            float turn = 45f + 26f * (Chance(which, 5) - 0.5f);
            var foot = new Vector3[4];
            for (int k = 0; k < 4; k++)
            {
                float a = (turn + 90f * k) * Mathf.Deg2Rad, far = wide * (0.62f + 0.13f * Chance(which * 5 + k, 6));
                foot[k] = at - outward * 0.0004f + (across * Mathf.Cos(a) + up * Mathf.Sin(a)) * far;
            }
            Vector3 tip = at + outward * (wide * 0.34f) + (across * (Chance(which, 7) - 0.5f) + up * (Chance(which, 8) - 0.5f)) * (wide * 0.22f);
            for (int k = 0; k < 4; k++)
            {
                Vector3 next = foot[(k + 1) % 4];
                pen.Face(outward * wide + (foot[k] + next) * 0.5f - at, foot[k], next, tip);
            }
        }

        /// <summary>The corners of an outline that goes round against the clock, each moved in as far as brings its two edges in by this much.</summary>
        internal static Vector2[] Inset(Vector2[] outline, float by)
        {
            int n = outline.Length;
            Vector2 Out(int i)
            {
                Vector2 along = outline[(i + 1) % n] - outline[i];
                return new Vector2(along.y, -along.x).normalized;
            }
            return outline.Select((p, i) =>
            {
                Vector2 before = Out((i + n - 1) % n), after = Out(i);
                return p - (before + after) * (by / (1f + Vector2.Dot(before, after)));
            }).ToArray();
        }

        /// <summary>
        /// Old brass at a point, turned on a lathe: tarnished brown in clouds and in the corners of what is cut into it, and bright
        /// where it is rubbed. What is cut into it is filled with black wax.
        /// </summary>
        /// <param name="u">Where on the brass, across; a fifth of a metre is 1. <paramref name="v"/> the same, up.</param>
        /// <param name="reach">How far from the middle that it was turned about, metres.</param>
        /// <param name="cut">Whether something is cut into it there, 0..1.</param>
        /// <param name="beside">The same half a millimetre away on two sides, added up.</param>
        /// <param name="rubbed">How much it is rubbed there, 0..1.</param>
        internal static (Color32 colour, Color32 mask, float height) Brass(float u, float v, float reach, float cut, float beside, float rubbed)
        {
            float clouds = RingNoise.Layered(3.3f, u * 6f, v * 6f, 997, 997), blots = RingNoise.Layered(8.1f, u * 23f, v * 23f, 997, 997), grain = RingNoise.At(5.7f, u * 260f, v * 260f, 997, 997);
            float turned = RingNoise.At(12.4f, reach * 2600f, 0.5f, 99991, 997), scratch = Mathf.Max(0f, RingNoise.At(6.2f, (u + v * 0.35f) * 190f, (v - u * 0.35f) * 7f, 997, 997) - 0.78f) * 4f;
            float tarnish = Ramp(0.3f, 0.72f, 0.62f * clouds + 0.3f * blots + 0.08f * grain + 0.2f * Mathf.Min(1f, beside) - rubbed);
            Vector3 brass = Vector3.Lerp(new Vector3(0.77f, 0.64f, 0.4f), new Vector3(0.5f, 0.39f, 0.24f), tarnish) * (0.9f + 0.1f * turned + 0.08f * grain) * (1f + 0.1f * scratch);
            Vector3 colour = Vector3.Lerp(brass, new Vector3(0.062f, 0.05f, 0.04f), cut);
            float smooth = Mathf.Lerp(Mathf.Lerp(0.48f, 0.28f, tarnish) + 0.06f * (turned - 0.5f), 0.22f, cut);
            float height = -0.00035f * cut + 0.000012f * turned - 0.00002f * scratch - 0.00006f * Ramp(0.6f, 0.8f, blots);
            return (Stored(colour), new Color32(Byte(1f - cut), Byte(1f - 0.45f * cut), 0, Byte(smooth)), height);
        }
    }
}
