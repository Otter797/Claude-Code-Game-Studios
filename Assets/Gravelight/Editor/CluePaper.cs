using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The clue note that lies on the floor near a seal or the ritual skulls, made here in code: a sheet of old parchment with torn
    /// edges and curling ends, written over by hand. (A flat beige block stood in for it.) What it says there is a letter of no use to
    /// a raider: the order itself changes every raid, and is told when the note is read. It lies on y = 0, its top toward +Z.
    /// </summary>
    public static class CluePaper
    {
        /// <summary>Where the made sheet is saved.</summary>
        public const string PrefabPath = MadeModel.Folder + "/clue_paper.prefab";
        /// <summary>The sheet as it was cut: how wide it is and how long along its curls, metres.</summary>
        public const float Wide = 0.21f, Long = 0.38f;

        private const string PicturePath = MadeModel.Folder + "/clue_paper.png", MaterialPath = "Assets/Gravelight/Materials/Decor/Clue_Paper.mat";
        private const string ShapeStamp = "clue-paper-v1", PictureStamp = "clue-paper-v1";
        // From the sheet's middle: where its top and its foot begin to curl, and how tightly, metres.
        private const float TopFlat = 0.145f, TopRound = 0.012f, FootFlat = 0.155f, FootRound = 0.022f;
        private const int Across = 8, Up = 56;
        // The picture's size, texels, and the writing's measures, metres.
        private const int PictureWide = 512, PictureTall = 1024;
        private const float SideMargin = 0.022f, FirstLine = 0.128f, LineApart = 0.0158f, Letter = 0.0042f, Between = 0.0007f, Space = 0.0034f;

        private const string Letterwork =
            "hat which is shut by craft is not opened by the hand alone. three signs are set upon it and each of them has its hour. " +
            "he that would pass must wake them in their order and wake none of them twice. let him bring what is owed and burn it there " +
            "and speak no word until the last is lit. if he should err let him step back and wait for the smoke to clear and then begin " +
            "again. i have written it down for my own sake for i grow old and my memory is not what it was. show this to none but the " +
            "one who comes after me and burn it when you have learned it";

        // Each letter: how far the pen moves on, then the strokes it is made of, each through these points. One is the height of an
        // "o"; 0 is the line it stands on.
        private static readonly Dictionary<char, string> Alphabet = new Dictionary<char, string>
        {
            ['a'] = "0.95|.72,.8 .4,1 .08,.5 .32,0 .7,.4;.74,1 .72,.2 .95,.08", ['b'] = "0.9|.12,2 .12,.1;.12,.6 .5,1 .8,.5 .45,0 .12,.15",
            ['c'] = "0.75|.7,.85 .4,1 .08,.5 .38,0 .75,.18", ['d'] = "0.95|.72,.8 .4,1 .08,.5 .32,0 .7,.4;.3,2 .62,1.5 .76,.8 .72,.2 .95,.08",
            ['e'] = "0.75|.1,.5 .62,.7 .4,1 .08,.5 .36,0 .75,.2", ['f'] = "0.6|.6,1.85 .3,1.9 .2,1.2 .18,-.4;0,1 .5,1",
            ['g'] = "0.9|.72,.8 .4,1 .08,.5 .32,0 .7,.4;.74,1 .74,-.5 .42,-.95 .1,-.7", ['h'] = "0.95|.12,2 .12,0;.12,.6 .5,1 .72,.7 .7,.15 .95,.08",
            ['i'] = "0.45|.02,.8 .18,1 .18,.15 .42,.08", ['k'] = "0.85|.12,2 .12,0;.12,.45 .6,1;.3,.6 .62,.1 .85,.08",
            ['l'] = "0.45|.12,2 .12,.2 .4,.06", ['m'] = "1.35|.02,.85 .15,1 .15,0;.15,.65 .45,1 .6,.7 .6,0;.6,.65 .92,1 1.08,.7 1.08,.15 1.32,.08",
            ['n'] = "0.95|.02,.85 .15,1 .15,0;.15,.65 .5,1 .68,.7 .68,.15 .92,.08", ['o'] = "0.85|.4,1 .08,.5 .4,0 .74,.5 .4,1",
            ['p'] = "0.9|.15,1 .15,-.95;.15,.65 .5,1 .8,.5 .45,0 .15,.2", ['r'] = "0.65|.02,.85 .15,1 .15,0;.15,.65 .4,1 .62,.88",
            ['s'] = "0.65|.6,.85 .35,1 .15,.75 .5,.35 .3,0 .05,.12", ['t'] = "0.6|.2,1.35 .18,.2 .5,.04;0,1 .5,1",
            ['u'] = "0.95|.12,1 .12,.25 .38,0 .7,.4;.72,1 .72,.15 .95,.08", ['v'] = "0.8|.05,1 .2,.5 .38,0 .7,.6 .7,1.05",
            ['w'] = "1.2|.05,1 .18,0 .5,.6;.5,.9 .6,0 1,.6 1,1.05", ['y'] = "0.9|.12,1 .15,.3 .4,.05 .72,.45;.76,1 .7,-.5 .3,-.95", ['.'] = "0.4|.12,.1 .2,.02",
        };

        /// <summary>The sheet, made when missing or out of date.</summary>
        public static GameObject Build(bool force = false)
        {
            Material parchment = Parchment();
            if (parchment == null) return null;
            if (MadeModel.IsMade(PrefabPath, ShapeStamp, out GameObject made) && !force) return made;
            return MadeModel.SavePrefab(PrefabPath, "Sheet", MadeModel.Save(Shape(), MadeModel.Folder + "/clue_paper_mesh.asset"), new[] { parchment }, Quaternion.identity, Vector3.one, ShapeStamp);
        }

        /// <summary>The sheet's mesh: flat in the middle, but not quite, its top rolled over and its foot standing up.</summary>
        public static Mesh Shape()
        {
            var points = new List<Vector3>();
            var uv = new List<Vector2>();
            var corners = new List<int>();
            for (int j = 0; j <= Up; j++)
            {
                float along = ((float)j / Up - 0.5f) * Long;
                Vector2 at = along >= 0f ? Curl(along, TopFlat, TopRound) : Vector2.Scale(Curl(-along, FootFlat, FootRound), new Vector2(-1f, 1f));
                for (int i = 0; i <= Across; i++)
                {
                    float x = ((float)i / Across - 0.5f) * Wide;
                    float wave = 0.0011f * (1f + Mathf.Sin(along * 38f + x * 17f)) + 0.05f * x * x;   // never under the floor
                    points.Add(new Vector3(x, at.y + wave, at.x));
                    uv.Add(new Vector2((float)i / Across, (float)j / Up));
                }
            }
            for (int j = 0; j < Up; j++)
                for (int i = 0; i < Across; i++)
                {
                    int a = j * (Across + 1) + i, b = a + 1, c = a + Across + 1;
                    corners.AddRange(new[] { a, c, b, b, c, c + 1 });
                }
            var mesh = new Mesh { name = "CluePaper" };
            mesh.SetVertices(points);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(corners, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        // How far out and how high the sheet is after "along" metres of it: flat to begin with, then round a roll.
        private static Vector2 Curl(float along, float flat, float round)
        {
            if (along <= flat) return new Vector2(along, 0f);
            float turn = (along - flat) / round;
            return new Vector2(flat + Mathf.Sin(turn) * round, (1f - Mathf.Cos(turn)) * round);
        }

        private static Material Parchment()
        {
            if (!ModelMaterials.IsMade(PicturePath, PictureStamp))
                ModelMaterials.SavePicture(PicturePath, Paint(), PictureWide, PictureTall, true, true, TextureWrapMode.Clamp, PictureStamp);
            var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(PicturePath);
            Shader lit = Shader.Find("HDRP/Lit");
            if (picture == null || lit == null) return null;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat == null)
            {
                mat = new Material(lit);
                ModelMaterials.Folder("Assets/Gravelight/Materials/Decor");
                AssetDatabase.CreateAsset(mat, MaterialPath);
            }
            mat.shader = lit;
            mat.SetTexture("_BaseColorMap", picture);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.22f);
            mat.SetFloat("_DoubleSidedEnable", 1f);
            mat.SetFloat("_AlphaCutoffEnable", 1f);
            mat.SetFloat("_AlphaCutoff", 0.5f);
            HDMaterial.ValidateMaterial(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---- The picture ----

        /// <summary>The sheet's picture, from the bottom left: parchment, ink, and in alpha where the sheet is and is not.</summary>
        public static Color32[] Paint()
        {
            float[] ink = new float[PictureWide * PictureTall], red = new float[PictureWide * PictureTall];
            Write(ink);
            Initial(red);
            var texels = new Color32[PictureWide * PictureTall];
            for (int i = 0; i < texels.Length; i++)
            {
                float u = (i % PictureWide + 0.5f) / PictureWide, v = (i / PictureWide + 0.5f) / PictureTall;
                float x = (u - 0.5f) * Wide, y = (v - 0.5f) * Long;   // metres from the sheet's middle
                float torn = Mathf.Min(Mathf.Min(u, 1f - u) * Wide - Tear(y, u < 0.5f ? 3f : 41f), Mathf.Min(v, 1f - v) * Long - Tear(x, v < 0.5f ? 17f : 63f));
                float mottled = RingNoise.Layered(u * 7f, v * 13f, 2.5f, 13, 8), grain = RingNoise.At(u * 90f, v * 170f, 1f, 170, 8);
                float age = 0.62f * Mathf.Exp(-Mathf.Max(torn, 0f) / 0.009f) + 0.5f * Mathf.Max(0f, mottled - 0.45f);
                foreach (float fold in new[] { -0.058f, 0.06f }) age += 0.16f * Mathf.Exp(-Mathf.Abs(y - fold) / 0.0012f);
                float ring = (new Vector2(x - 0.045f, y + 0.07f).magnitude - 0.038f) / 0.0022f;   // a cup stood on it
                age += 0.22f * Mathf.Exp(-ring * ring) * (0.5f + mottled);
                Color c = Color.Lerp(new Color(0.8f, 0.7f, 0.5f), new Color(0.42f, 0.29f, 0.16f), Mathf.Clamp01(age)) * (0.94f + 0.12f * grain);
                float faded = 0.72f + 0.5f * (RingNoise.At(u * 11f, v * 23f, 5f, 23, 8) - 0.5f);   // the pen ran dry and was dipped again
                c = Color.Lerp(c, new Color(0.13f, 0.08f, 0.05f), Mathf.Clamp01(ink[i] * faded));
                c = Color.Lerp(c, new Color(0.42f, 0.07f, 0.045f), red[i] * 0.92f);
                c.a = torn > 0f ? 1f : 0f;
                texels[i] = c;
            }
            return texels;
        }

        // How much of the edge is gone at a place along it, metres.
        private static float Tear(float along, float kind) => 0.0009f + 0.0042f * Mathf.Pow(RingNoise.Layered(along * 60f + 40f, kind, 3f, 90, 8), 2.2f);

        private static void Write(float[] ink)
        {
            float right = Wide * 0.5f - SideMargin, y = FirstLine;
            const float initial = 0.032f;
            int line = 0;
            float Left() => -Wide * 0.5f + SideMargin + (line < 2 ? initial : 0f);
            float x = Left();
            foreach (string word in Letterwork.Split(' '))
            {
                float wide = 0f;
                foreach (char c in word) wide += Advance(c);
                if (x + wide > right)
                {
                    line++;
                    x = Left();
                    y -= LineApart;
                }
                foreach (char c in word)
                {
                    // No two of a hand's letters are the same height or stand quite on the line.
                    float shake = RingNoise.At(x * 220f, y * 90f, 7f, 64, 8) - 0.5f, size = Letter * (1f + 0.16f * shake), foot = y + 0.0011f * shake;
                    foreach (List<Vector2> stroke in Strokes(c)) Pen(ink, stroke.ConvertAll(p => new Vector2(x + (p.x + 0.1f * p.y) * size, foot + p.y * size)), 0.00016f, 0.00048f);
                    x += Advance(c);
                }
                x += Space;
            }
            // A flourish under the last line, in place of a name.
            float end = y - LineApart * 1.2f;
            Pen(ink, new List<Vector2> { new Vector2(0.01f, end), new Vector2(0.035f, end + 0.006f), new Vector2(0.05f, end - 0.005f), new Vector2(0.03f, end - 0.006f),
                new Vector2(0.045f, end + 0.004f), new Vector2(0.078f, end - 0.002f) }, 0.0002f, 0.0006f);
        }

        // The first letter, a T two lines high, drawn with a broad pen in red.
        private static void Initial(float[] red)
        {
            float left = -Wide * 0.5f + SideMargin, foot = FirstLine - LineApart, top = FirstLine + Letter * 2f;
            Pen(red, new List<Vector2> { new Vector2(left + 0.0005f, top - 0.004f), new Vector2(left + 0.006f, top), new Vector2(left + 0.017f, top - 0.0015f), new Vector2(left + 0.026f, top + 0.0012f) }, 0.0011f, 0.0017f);
            Pen(red, new List<Vector2> { new Vector2(left + 0.0145f, top), new Vector2(left + 0.0115f, top - 0.009f), new Vector2(left + 0.0125f, foot + 0.003f), new Vector2(left + 0.02f, foot), new Vector2(left + 0.0255f, foot + 0.004f) }, 0.0009f, 0.0021f);
            Pen(red, new List<Vector2> { new Vector2(left + 0.004f, top - 0.004f), new Vector2(left + 0.0035f, foot + 0.008f), new Vector2(left + 0.0065f, foot + 0.003f) }, 0.0003f, 0.0005f);
        }

        private static float Advance(char c) => float.Parse(Alphabet[c].Substring(0, Alphabet[c].IndexOf('|')), CultureInfo.InvariantCulture) * Letter + Between;

        private static IEnumerable<List<Vector2>> Strokes(char c)
        {
            foreach (string stroke in Alphabet[c].Substring(Alphabet[c].IndexOf('|') + 1).Split(';'))
            {
                var points = new List<Vector2>();
                foreach (string point in stroke.Split(' '))
                {
                    int cut = point.IndexOf(',');
                    points.Add(new Vector2(float.Parse(point.Substring(0, cut), CultureInfo.InvariantCulture), float.Parse(point.Substring(cut + 1), CultureInfo.InvariantCulture)));
                }
                yield return points;
            }
        }

        // Draws a smooth stroke through these points (metres from the sheet's middle) with a pen cut broad and held aslant: half its
        // width runs from "thin", drawn along the cut, to "broad", drawn across it.
        private static void Pen(float[] onto, List<Vector2> through, float thin, float broad)
        {
            const int Bits = 7;
            Vector2 Point(int i) => through[Mathf.Clamp(i, 0, through.Count - 1)];
            Vector2 last = through[0];
            for (int i = 0; i + 1 < through.Count; i++)
                for (int k = 1; k <= Bits; k++)
                {
                    float t = k / (float)Bits;
                    Vector2 a = Point(i - 1), b = Point(i), c = Point(i + 1), d = Point(i + 2);
                    Vector2 next = 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
                    Vector2 way = (next - last).normalized;
                    Line(onto, last, next, Mathf.Lerp(thin, broad, Mathf.Abs(way.x * 0.64f + way.y * -0.77f)));
                    last = next;
                }
        }

        private static void Line(float[] onto, Vector2 a, Vector2 b, float half)
        {
            Vector2 texel = new Vector2(Wide / PictureWide, Long / PictureTall), middle = new Vector2(Wide, Long) * 0.5f, ab = b - a;
            float soft = texel.x, reach = half + soft;
            int x0 = Mathf.Max(0, (int)((Mathf.Min(a.x, b.x) - reach + middle.x) / texel.x)), x1 = Mathf.Min(PictureWide - 1, (int)((Mathf.Max(a.x, b.x) + reach + middle.x) / texel.x));
            int y0 = Mathf.Max(0, (int)((Mathf.Min(a.y, b.y) - reach + middle.y) / texel.y)), y1 = Mathf.Min(PictureTall - 1, (int)((Mathf.Max(a.y, b.y) + reach + middle.y) / texel.y));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) * texel.x, (y + 0.5f) * texel.y) - middle;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-12f)), off = (p - a - ab * t).magnitude;
                    int i = y * PictureWide + x;
                    onto[i] = Mathf.Max(onto[i], Mathf.Clamp01((half - off) / soft + 0.5f));
                }
        }
    }
}
