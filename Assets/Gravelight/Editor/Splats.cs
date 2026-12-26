using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// What blood and bone dust leave on the floor, painted here in code on one sheet: a row of wet splashes, each a puddle with
    /// spray thrown on from it, over a row of dry crumbs. (Flat round discs stood in for them.) The cover of a point grows with
    /// how far it is from the nearest edge, so that one shown with a higher and higher cut dries up from its edges.
    /// </summary>
    public static class Splats
    {
        /// <summary>How many splats there are of each sort.</summary>
        public const int Columns = 4;

        private const string Pictures = "Assets/Gravelight/Textures/Vfx/splats", Path = "Assets/Gravelight/Resources/Fx/Fx_Splats.mat";
        private const string Stamp = "splats-v2";
        private const int Cell = 256;
        // How much of a splat's picture is still covered just outside its edge fades this fast, for a cell one wide.
        private const float Outside = 14f;

        // A drop, a streak from one point to another that thins out, or a crumb's flat sides.
        private struct Blot
        {
            public Vector2 From, To;
            public float Thick, Thin;
        }

        /// <summary>The sheet as a material, or null outside HDRP.</summary>
        public static Material Build()
        {
            var wet = new List<Blot>[Columns];
            var dry = new List<Vector3[]>[Columns];   // a crumb is its sides: which way each faces, and how far out it is
            for (int i = 0; i < Columns; i++)
            {
                wet[i] = Splash(i);
                dry[i] = Crumbs(i);
            }
            (Color32, Color32, float) At(float u, float v)
            {
                int column = Mathf.Min((int)(u * Columns), Columns - 1);
                var p = new Vector2(u * Columns - column, Mathf.Repeat(v * 2f, 1f));
                return v >= 0.5f ? Wet(wet[column], p, column) : Dry(dry[column], p, column);
            }
            Material splats = MadeSurface.Build(Path, Pictures, Stamp, At, Cell * Columns, Cell * 2, new Vector2(0.12f * Columns, 0.24f), TextureWrapMode.Clamp, cover: true, maps: MadeSurface.Maps.Bumps);
            if (splats == null) return null;
            // How it shines is set where it is used: wet or dry.
            splats.SetFloat("_AlphaCutoffEnable", 1f);
            splats.SetFloat("_AlphaCutoff", 0.5f);
            HDMaterial.ValidateMaterial(splats);
            EditorUtility.SetDirty(splats);
            return splats;
        }

        // A puddle, streaks that shoot out of it, mostly on the way it came, a drop at the end of each, and scattered drops.
        private static List<Blot> Splash(int kind)
        {
            var chance = new System.Random(911 + kind * 31);
            float Some(float from, float to) => Mathf.Lerp(from, to, (float)chance.NextDouble());
            var blots = new List<Blot>();
            void Drop(Vector2 at, float r) => blots.Add(new Blot { From = at, To = at, Thick = r, Thin = r });
            var middle = new Vector2(0.5f, 0.36f);
            float size = Some(0.095f, 0.14f);
            Drop(middle, size * 0.8f);
            for (int i = 0; i < 9; i++) Drop(middle + Turned(Some(0f, 360f)) * size * Some(0.45f, 0.95f), size * Some(0.2f, 0.55f));
            for (int i = 0; i < 26; i++)
            {
                // Most are short, a few go far; those thrown on the way it came go furthest.
                bool on = i < 15;
                float turn = on ? Some(-60f, 60f) * Some(0.3f, 1f) : Some(60f, 300f), far = (on ? 0.42f : 0.1f) * Mathf.Pow(Some(0.12f, 1f), 2.2f) + 0.012f;
                Vector2 way = Turned(turn), side = Turned(turn + 90f) * Some(-0.02f, 0.02f), to = middle + way * (size + far) + side;
                float thick = Some(0.006f, 0.017f);
                blots.Add(new Blot { From = middle + way * size * 0.75f, To = to, Thick = thick, Thin = thick * Some(0.05f, 0.3f) });
                if (chance.NextDouble() < 0.6) blots.Add(new Blot { From = to, To = to + way * thick * Some(0f, 1.6f), Thick = thick * Some(0.4f, 0.8f), Thin = thick * Some(0.3f, 0.6f) });
            }
            for (int i = 0; i < 46; i++)
            {
                bool on = i < 34;
                float turn = on ? Some(-75f, 75f) * Some(0.3f, 1f) : Some(0f, 360f), r = Mathf.Lerp(0.0028f, 0.012f, Mathf.Pow(Some(0f, 1f), 3f));
                Vector2 way = Turned(turn), at = middle + way * (size + Some(0.02f, on ? 0.48f : 0.18f));
                if (at.x < 0.03f || at.x > 0.97f || at.y < 0.03f || at.y > 0.97f) continue;
                blots.Add(new Blot { From = at, To = at + way * r * Some(0f, 3.5f), Thick = r, Thin = r * 0.5f });
            }
            return blots;
        }

        private static List<Vector3[]> Crumbs(int kind)
        {
            var chance = new System.Random(377 + kind * 53);
            float Some(float from, float to) => Mathf.Lerp(from, to, (float)chance.NextDouble());
            var crumbs = new List<Vector3[]>();
            for (int i = 0; i < 46; i++)
            {
                Vector2 at = new Vector2(0.5f, 0.44f) + Turned(Some(0f, 360f)) * (0.42f * Mathf.Pow(Some(0f, 1f), 0.8f));
                float r = i < 9 ? Some(0.024f, 0.05f) : Some(0.004f, 0.018f), turn = Some(0f, 360f);
                var sides = new Vector3[4 + chance.Next(3)];
                for (int s = 0; s < sides.Length; s++)
                {
                    Vector2 faces = Turned(turn + (s + Some(-0.25f, 0.25f)) * 360f / sides.Length);
                    sides[s] = new Vector3(faces.x, faces.y, Vector2.Dot(faces, at) + r * Some(0.55f, 1f));
                }
                crumbs.Add(sides);
            }
            return crumbs;
        }

        private static (Color32, Color32, float) Wet(List<Blot> blots, Vector2 p, int kind)
        {
            // Its edge is not quite round anywhere.
            p += new Vector2(RingNoise.At(kind * 7f + 0.3f, p.x * 16f, p.y * 16f, 997, 997) - 0.5f, RingNoise.At(kind * 7f + 3.3f, p.x * 16f, p.y * 16f, 997, 997) - 0.5f) * 0.02f;
            float inside = -1f;
            foreach (Blot b in blots)
            {
                Vector2 way = b.To - b.From;
                float share = way.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(p - b.From, way) / way.sqrMagnitude) : 0f;
                inside = Joined(inside, Mathf.Lerp(b.Thick, b.Thin, share) - (p - b.From - way * share).magnitude);
            }
            // Thick blood is darker, and stands up a little with a round edge.
            float shade = 1f - 0.3f * MadeSurface.Ramp(0f, 0.07f, inside);
            return (Covered(new Vector3(shade, shade, shade), inside, 0.15f), new Color32(0, 255, 0, 220), 0.0011f * (1f - Mathf.Exp(-Mathf.Max(0f, inside) / 0.014f)));
        }

        private static (Color32, Color32, float) Dry(List<Vector3[]> crumbs, Vector2 p, int kind)
        {
            float inside = -1f, shade = 1f;
            for (int i = 0; i < crumbs.Count; i++)
            {
                float within = float.MaxValue;
                foreach (Vector3 side in crumbs[i]) within = Mathf.Min(within, side.z - side.x * p.x - side.y * p.y);
                if (within <= inside) continue;
                inside = within;
                shade = 0.74f + 0.26f * (i * 0.618f % 1f);
            }
            shade *= 0.9f + 0.2f * RingNoise.Layered(kind * 5f + 0.7f, p.x * 70f, p.y * 70f, 997, 997);
            return (Covered(new Vector3(shade, shade, shade), inside, 0.035f), new Color32(0, 255, 0, 30), Mathf.Min(Mathf.Max(0f, inside) * 0.12f, 0.0016f));
        }

        // Half covered at the edge, all of it as deep in as "deepest", and nothing a little way outside.
        private static Color32 Covered(Vector3 colour, float inside, float deepest)
        {
            Color32 stored = MadeSurface.Stored(colour);
            stored.a = MadeSurface.Byte(inside >= 0f ? 0.505f + 0.495f * inside / deepest : 0.5f + inside * Outside);
            return stored;
        }

        // Two blots that all but touch run together.
        private static float Joined(float a, float b)
        {
            const float reach = 0.014f;
            float share = Mathf.Max(0f, reach - Mathf.Abs(a - b)) / reach;
            return Mathf.Max(a, b) + share * share * reach * 0.25f;
        }

        // Which way is so many degrees to the right of up.
        private static Vector2 Turned(float degrees) => new Vector2(Mathf.Sin(degrees * Mathf.Deg2Rad), Mathf.Cos(degrees * Mathf.Deg2Rad));
    }
}
