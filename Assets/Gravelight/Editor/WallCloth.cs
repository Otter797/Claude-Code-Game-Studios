using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using static Gravelight.EditorTools.MadeSurface;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Long cloths that hang on the walls, made entirely here: heavy wool on an iron rod, falling in folds, with the arms of the
    /// house (see <see cref="HouseArms"/>) laid on in gold thread. The hall's end in a point with a fringe to it; the chapel's
    /// is blue, hangs straight and bears its light. Their backs are at z = 0 and their fronts look along +Z.
    /// </summary>
    public static class WallCloth
    {
        /// <summary>The cloths' ids in the decor catalogue.</summary>
        public const string Red = "cloth_red", Green = "cloth_green", Chapel = "cloth_chapel";
        /// <summary>All of them.</summary>
        public static readonly string[] Ids = { Red, Green, Chapel };

        /// <summary>How wide a cloth is laid flat, and how far down its longest thread reaches, metres.</summary>
        public const float Wide = 1.24f, Long = 2.5f;

        // Raised whenever a picture's recipe, or the shape, below changes, so that they are made again.
        private const string PictureStamp = "wall-cloth-v3", ShapeStamp = "wall-cloth-shape-v2";
        private const string Materials = "Assets/Gravelight/Materials/Decor/";
        private const int Across = 1024, Up = 2048;
        // How much higher the two sides of the hall's cloths end than their middle, the hem of thread below it all, and the sleeve the rod runs in.
        private const float Point = 0.3f, Fringe = 0.045f, Sleeve = 0.055f;
        // The rod: how far it stands off the wall, and how thick it is, and it with the cloth round it.
        private const float RodOff = 0.036f, RodThick = 0.0115f, Round = 0.0165f, RodPast = 0.075f;
        private const int Columns = 40, Rows = 22;

        private readonly struct Dye
        {
            internal readonly Vector3 Field, Border, Gold;
            internal Dye(Vector3 field, Vector3 border, Vector3 gold) => (Field, Border, Gold) = (field, border, gold);
        }

        private static readonly Vector3 Gold = new Vector3(0.79f, 0.6f, 0.29f);
        private static Dye DyeOf(string id) =>
            id == Red ? new Dye(new Vector3(0.45f, 0.1f, 0.085f), new Vector3(0.17f, 0.21f, 0.14f), Gold)
            : id == Green ? new Dye(new Vector3(0.17f, 0.27f, 0.17f), new Vector3(0.37f, 0.09f, 0.075f), Gold)
            : new Dye(new Vector3(0.14f, 0.17f, 0.31f), new Vector3(0.47f, 0.41f, 0.31f), new Vector3(0.82f, 0.66f, 0.36f));

        /// <summary>Where a cloth is saved.</summary>
        public static string PathOf(string id) => $"{MadeModel.Folder}/{id}.prefab";

        /// <summary>The cloth called <paramref name="id"/>, made when missing or out of date. Null outside HDRP.</summary>
        public static GameObject Build(string id, bool force = false)
        {
            Material wool = Wool(id), iron = JawTrap.Iron();
            if (wool == null || iron == null) return null;
            if (!force && MadeModel.IsMade(PathOf(id), ShapeStamp, out GameObject made)) return made;
            // Both of the hall's hang alike.
            string shape = id == Chapel ? "wall_cloth_straight" : "wall_cloth_pointed";
            return MadeModel.SavePrefab(PathOf(id), ShapeStamp,
                new MadeModel.Part("Cloth", MadeModel.Save(ClothShape(id), $"{MadeModel.Folder}/{shape}.asset"), new[] { wool }, Vector3.zero, Quaternion.identity, Vector3.one),
                new MadeModel.Part("Rod", MadeModel.Save(RodShape(), $"{MadeModel.Folder}/wall_cloth_rod.asset"), new[] { iron }, Vector3.zero, Quaternion.identity, Vector3.one));
        }

        // How high above its lowest point a cloth ends, this far from its left side.
        private static float Hem(string id, float x) => id == Chapel ? 0f : Point * Mathf.Abs(x / Wide * 2f - 1f);

        // ---- The shape ----

        /// <summary>
        /// The cloth's mesh: a sleeve over the rod, then straight down in folds that open as they fall. What a fold takes from its
        /// width it loses, as cloth does: its picture is not stretched. Its lowest point is at y = 0.
        /// </summary>
        public static Mesh ClothShape(string id)
        {
            const int behind = 3, over = 4;   // rows of the sleeve, behind the rod's top and before it
            float quarter = Round * Mathf.PI * 0.5f, rod = Long - quarter;   // the rod's middle: from its top the cloth goes a quarter round, then down
            int rows = behind + over + Rows;
            var points = new Vector3[(Columns + 1) * (rows + 1)];
            var picture = new Vector2[points.Length];
            for (int j = 0; j <= rows; j++)
            {
                float x = 0f;
                for (int i = 0; i <= Columns; i++)
                {
                    float flat = Wide * i / Columns, down = 0f;
                    Vector3 p;
                    if (j < behind + over)
                    {
                        float turn = (j - behind) * 90f / over;   // from the rod's top: behind it when less than none
                        p = new Vector3(0f, rod + Round * Mathf.Cos(turn * Mathf.Deg2Rad), RodOff + Round * Mathf.Sin(turn * Mathf.Deg2Rad));
                        down = Mathf.Abs(turn) / 90f * quarter;
                    }
                    else
                    {
                        float share = (float)(j - behind - over) / Rows;
                        down = Mathf.Lerp(quarter, Long - Hem(id, flat), share);
                        p = new Vector3(0f, Long - down, RodOff + Round + Fold(flat, down));
                    }
                    int at = j * (Columns + 1) + i;
                    if (i > 0)
                    {
                        float step = Wide / Columns, off = p.z - points[at - 1].z;
                        x += Mathf.Sqrt(Mathf.Max(step * step - off * off, 1e-8f));
                    }
                    p.x = x;
                    points[at] = p;
                    picture[at] = new Vector2(1f - flat / Wide, 1f - down / Long);   // it is seen from the front, where +x lies to the left
                }
                for (int i = 0; i <= Columns; i++) points[j * (Columns + 1) + i].x -= x * 0.5f;
            }
            var corners = new List<int>();
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < Columns; i++)
                {
                    int a = j * (Columns + 1) + i, b = a + 1, c = a + Columns + 1, d = c + 1;
                    corners.AddRange(new[] { a, c, b, b, c, d });
                }
            var mesh = new Mesh { name = id };
            mesh.SetVertices(points);
            mesh.SetUVs(0, picture);
            mesh.SetTriangles(corners, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        // How far a fold stands out, this far from the left side and this far below the rod's top. They begin at the rod and open downwards.
        private static float Fold(float x, float down)
        {
            float u = x / Wide, open = 0.03f * Ramp(0.03f, 1.3f, down);
            return open * (0.55f * Mathf.Sin(2f * Mathf.PI * (2.6f * u + 0.13f + 0.09f * down)) + 0.3f * Mathf.Sin(2f * Mathf.PI * (5.3f * u + 0.4f - 0.06f * down))
                           + 0.3f * (RingNoise.At(3.3f, u * 6f, down * 1.3f, 997, 997) - 0.5f));
        }

        private static Mesh RodShape()
        {
            var pen = new MeshPen();
            float high = Long - Round * Mathf.PI * 0.5f, half = Wide * 0.5f + RodPast;
            Vector3 At(float x) => new Vector3(x, high, RodOff);
            pen.Rod(At(-half), At(half), RodThick, 0.002f, 12);
            foreach (float side in new[] { -1f, 1f })
            {
                // A ball at either end.
                var ball = new List<Vector3>();
                var thick = new List<float>();
                for (int k = 0; k <= 8; k++)
                {
                    float a = Mathf.Lerp(-0.85f, 1f, k / 8f) * Mathf.PI * 0.5f;
                    ball.Add(At(side * (half + 0.014f + 0.022f * Mathf.Sin(a))));
                    thick.Add(Mathf.Max(0.022f * Mathf.Cos(a), 0.0012f));
                }
                pen.Tube(ball, thick, 12);
                // It lies in a hook that is nailed to the wall.
                float x = side * (Wide * 0.5f + RodPast * 0.55f), under = high - RodThick - 0.0045f;
                pen.Bar(new[] { new Vector3(x, under - 0.05f, 0.0025f), new Vector3(x, under + 0.045f, 0.0025f) }, Vector3.forward, 0.026f, 0.005f, 0.001f);
                pen.Tube(new[] { new Vector3(x, under, 0.002f), new Vector3(x, under - 0.002f, RodOff * 0.6f), new Vector3(x, under, RodOff), new Vector3(x, under + 0.006f, RodOff + 0.013f), new Vector3(x, under + 0.018f, RodOff + 0.018f) },
                    new[] { 0.0055f, 0.005f, 0.005f, 0.0045f, 0.003f }, 8);
            }
            return pen.ToMesh("wall_cloth_rod");
        }

        // ---- The pictures ----

        private static Material Wool(string id)
        {
            string of = MadeModel.Folder + "/" + id;
            StrokeSheet gold = null, rim = null;
            (Color32, Color32, float) Paint(float u, float v)
            {
                if (gold == null)
                {
                    List<HouseArms.Stroke> arms = Arms(id);
                    (gold, rim) = (HouseArms.Ink(arms, Up, Long), HouseArms.Ink(arms, Up, Long, 0.0045f));
                }
                float x = u * Wide, y = v * Long;
                return At(id, x, y, gold.At(x / Long, y / Long), rim.At(x / Long, y / Long));
            }
            return MadeSurface.Build($"{Materials}{id}.mat", of, PictureStamp, Paint, Across, Up, new Vector2(Wide, Long), TextureWrapMode.Clamp, twoSided: true, squeezed: true);
        }

        /// <summary>How near to its edge the arms on a cloth come, metres. (The border is 0.08 m wide.)</summary>
        public static float RoomRoundTheArms(string id)
        {
            float least = float.MaxValue;
            foreach (HouseArms.Stroke s in Arms(id)) least = Mathf.Min(least, Mathf.Min(Inside(id, s.From.x, s.From.y, out float _) - s.Half.x, Inside(id, s.To.x, s.To.y, out float _) - s.Half.y));
            return least;
        }

        // The strokes of a cloth's arms, laid down on it in metres from its lower left corner.
        private static List<HouseArms.Stroke> Arms(string id) =>
            id == Chapel ? HouseArms.Light(new Vector2(Wide * 0.5f, 1.42f), 0.52f) : HouseArms.Tree(new Vector2(Wide * 0.5f, 1.43f), 0.66f);

        // How far inside its edge a point of a cloth is, metres, and how far along that edge.
        private static float Inside(string id, float x, float y, out float along)
        {
            float slope = id == Chapel ? 1f : 1f / Mathf.Sqrt(1f + Mathf.Pow(Point / (Wide * 0.5f), 2f));
            float side = Mathf.Min(x, Wide - x), top = Long - Sleeve - y, hem = (y - Hem(id, x)) * slope - Fringe;
            along = side <= top && side <= hem ? top : top <= hem ? side : side / slope;
            return Mathf.Min(side, Mathf.Min(top, hem));
        }

        /// <summary>The cloth at a point, metres from its lower left corner: its colour, its mask and how high it stands (see <see cref="MadeSurface.Painter"/>).</summary>
        private static (Color32 colour, Color32 mask, float height) At(string id, float x, float y, float gold, float rim)
        {
            Dye dye = DyeOf(id);
            float weft = RingNoise.At(5.5f, x * 26f, y * 330f, 99991, 99991), warp = RingNoise.At(9.1f, x * 330f, y * 26f, 99991, 99991), thread = 0.55f * weft + 0.45f * warp;
            float age = RingNoise.Layered(25.8f, x * 5f, y * 5f, 997, 997), streaks = RingNoise.Layered(41.2f, x * 14f, y * 1.6f, 997, 997), damp = RingNoise.Layered(17.2f, x * 2.2f, y * 2.2f, 997, 997);
            float inside = Inside(id, x, y, out float along);

            // The border: a band of the other colour between two gold lines, with a row of lozenges in it.
            const float outer = 0.012f, inner = 0.08f, pitch = 0.105f;
            float middle = (outer + inner) * 0.5f, band = Ramp(outer - 0.0008f, outer + 0.0008f, inside) * (1f - Ramp(inner - 0.0008f, inner + 0.0008f, inside));
            float lozenge = Mathf.Abs(Mathf.Repeat(along - middle + pitch * 0.5f, pitch) - pitch * 0.5f) / 0.026f + Mathf.Abs(inside - middle) / 0.0165f;
            gold = Mathf.Max(gold, Mathf.Max(Line(inside, outer, 0.0036f), Line(inside, inner, 0.0052f)));
            gold = Mathf.Max(gold, 1f - Ramp(0.93f, 1.03f, lozenge));
            rim = Mathf.Max(rim, Mathf.Max(Line(inside, outer, 0.0066f), Line(inside, inner, 0.0086f)));
            rim = Mathf.Max(rim, 1f - Ramp(1.16f, 1.26f, lozenge));

            float below = id == Chapel ? y : (y - Hem(id, x)) / Mathf.Sqrt(1f + Mathf.Pow(Point / (Wide * 0.5f), 2f));   // from the lower edge, square to it
            bool sleeve = y > Long - Sleeve, fringe = below < Fringe;
            float seam = Line(y, Long - Sleeve, 0.0016f) * (0.5f + 0.5f * Ramp(0.35f, 0.5f, Mathf.Abs(Mathf.Repeat(x, 0.011f) / 0.011f - 0.5f)));

            Vector3 wool = Vector3.Lerp(dye.Field, dye.Border, sleeve || fringe ? 0f : band);
            // Years of light have bleached it, the more where it stands out; the damp has left marks and the hem is dark with hands.
            wool = Vector3.Lerp(wool, new Vector3(0.44f, 0.38f, 0.31f), 0.05f + 0.16f * Ramp(0.42f, 0.75f, age) + 0.1f * Ramp(0.45f, 0.75f, streaks));
            wool *= 0.78f + 0.44f * thread;
            wool *= 1f - 0.26f * Ramp(0.52f, 0.66f, damp) + 0.1f * Ramp(0.66f, 0.8f, damp);
            float frayed = Ramp(0.6f, 0.78f, 0.7f * RingNoise.Layered(63.4f, x * 26f, y * 26f, 997, 997) + 0.3f * age);   // where the gold has worn through

            // Gold thread, laid side by side and slanting.
            float stitch = 0.5f + 0.5f * Mathf.Sin((x * 0.7f + y) * 2f * Mathf.PI / 0.0052f + 3f * weft);
            Vector3 thrown = dye.Gold * (0.68f + 0.3f * stitch + 0.16f * (warp - 0.5f));
            float cover = gold * (1f - 0.65f * frayed);
            if (fringe)
            {
                // Threads that hang from a cord.
                float strand = Mathf.Repeat(x + 0.0016f * (weft - 0.5f), 0.0062f) / 0.0062f, lit = Mathf.Sin(strand * Mathf.PI), cord = Line(below, Fringe - 0.004f, 0.0042f);
                float shade = Mathf.Lerp(0.2f + 0.7f * lit * (0.75f + 0.5f * RingNoise.At(71.1f, Mathf.Floor((x + 0.0008f) / 0.0062f) * 3.7f + 0.5f, 0.5f, 99991, 3)), 0.55f + 0.4f * stitch, cord);
                thrown = dye.Gold * shade;
                (cover, rim) = (1f, 0f);
            }
            Vector3 colour = Vector3.Lerp(wool, wool * 0.3f, rim * (1f - gold) * 0.85f);
            colour = Vector3.Lerp(colour, thrown, cover) * (1f - 0.55f * seam);
            colour *= Mathf.Lerp(0.72f, 1f, Ramp(0f, 0.3f, below + 0.12f * (age - 0.5f)));

            float height = 0.0005f * (thread - 0.5f) + cover * (0.0011f + 0.0003f * stitch) - 0.0005f * rim * (1f - gold) - 0.0008f * seam;
            float shine = cover * (1f - 0.5f * age);
            return (Stored(colour), new Color32(Byte(0.5f * shine), Byte(0.82f + 0.18f * thread - 0.25f * rim * (1f - gold)), 0, Byte(0.1f + 0.34f * shine)), height);
        }

        // 1 on a line this far in, of this half width, and 0 off it.
        private static float Line(float at, float line, float half) => 1f - Ramp(half - 0.0009f, half + 0.0009f, Mathf.Abs(at - line));
    }
}
