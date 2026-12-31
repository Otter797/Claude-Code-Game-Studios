using System.Collections.Generic;
using Gravelight.Loot;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// What stands on the alchemist's table, made here in code: five apothecary's jars, narrow in the middle so that a hand goes round them, glazed
    /// dark and painted in gold with the sign of what is in each, as the potters of Faenza did it; that itself, in the jar and as the little heap
    /// that is poured from it; and the iron dish in which it is mixed. See <see cref="SealRig"/> for how they are used.
    /// </summary>
    public static class AlchemyTable
    {
        /// <summary>Where the dish is saved.</summary>
        public const string DishPath = MadeModel.Folder + "/alchemy_dish.prefab";
        /// <summary>What the files of the jars are called, in the order of the reagents.</summary>
        public static readonly string[] Stuffs = { "salt", "ember", "mercury", "bone_ash", "wormwood" };
        /// <summary>Where a jar is saved.</summary>
        public static string JarPath(int stuff) => MadeModel.Folder + "/alchemy_" + Stuffs[stuff] + ".prefab";

        private const string Stamp = "alchemy-jars-v1", PictureStamp = "alchemy-jars-picture-v2", DishStamp = "alchemy-dish-v1";
        private const string GlazePath = "Assets/Gravelight/Materials/Alchemy_Jars.mat", Pictures = MadeModel.Folder + "/alchemy_jars", Signs = Pictures + "_signs.png";
        // All jars are in one picture, each with its outside unrolled in a field of its own.
        private const int PixelsWide = 2048, PixelsHigh = 1024, Columns = 2, Rows = 3, Around = 56;
        // Where on that the front of a jar is, as a share of the way round it: -Z, which is turned to who stands before it.
        private const float Front = 0.75f;
        // The jar from its foot over its lip down to what is in it: how far out, and how high, metres.
        private static readonly Vector2[] Line =
        {
            new Vector2(0f, 0.0018f), new Vector2(0.029f, 0.0018f), new Vector2(0.03f, 0f), new Vector2(0.034f, 0f), new Vector2(0.0352f, 0.0014f), new Vector2(0.0355f, 0.006f), new Vector2(0.0345f, 0.0105f),
            new Vector2(0.0315f, 0.016f), new Vector2(0.0292f, 0.026f), new Vector2(0.028f, 0.04f), new Vector2(0.0276f, 0.054f), new Vector2(0.0282f, 0.069f), new Vector2(0.03f, 0.082f), new Vector2(0.033f, 0.09f),
            new Vector2(0.0352f, 0.095f), new Vector2(0.0355f, 0.1f), new Vector2(0.034f, 0.1045f), new Vector2(0.0306f, 0.1085f), new Vector2(0.0302f, 0.113f), new Vector2(0.0325f, 0.1175f), new Vector2(0.034f, 0.12f),
            new Vector2(0.0338f, 0.1218f), new Vector2(0.0318f, SealRig.JarHigh), new Vector2(0.0296f, 0.1218f), new Vector2(0.028f, 0.118f), new Vector2(0.0272f, 0.112f), new Vector2(0.0285f, 0.104f), new Vector2(0.031f, 0.099f),
        };
        private const int Lip = 22;   // the highest of those
        // What is in the jar: how high it stands there, how wide it is and how much higher in its middle; and the same of a heap in the dish, metres.
        private const float Filled = 0.1035f, FilledWide = 0.0288f, FilledHigh = 0.0042f, HeapWide = 0.023f, HeapHigh = 0.0105f;
        // The painted field: its middle and how far it reaches, and how large the sign in it is, metres.
        private const float FieldHigh = 0.055f, FieldWide = 0.0205f, SignWide = 0.0142f;
        // How much of a metal the gold on them is: it is lustre, and thin; all of a metal, it would be black wherever nothing shines in it.
        private const float GiltMetal = 0.6f;
        // The colours of the glazes: stronger than they look by day, for a candle takes most of the blue out of them.
        private static readonly Vector3[] Grounds =
        {
            new Vector3(0.11f, 0.27f, 0.78f), new Vector3(0.5f, 0.09f, 0.05f), new Vector3(0.3f, 0.15f, 0.56f), new Vector3(0.56f, 0.37f, 0.15f), new Vector3(0.09f, 0.46f, 0.2f),
        };

        /// <summary>The jars, made when missing or out of date. Each stands on its foot: "Jar", "Stuff" with what is in it, and "Heap", a little of that as it lies in the dish.</summary>
        public static GameObject[] BuildJars(bool force = false)
        {
            Material glaze = Glaze();
            var jars = new GameObject[Stuffs.Length];
            for (int i = 0; i < jars.Length; i++)
            {
                Material stuff = Stuff(i);
                if (MadeModel.IsMade(JarPath(i), Stamp, out jars[i]) && !force) continue;
                MadeModel.Part Part(string name, Mesh mesh, Material of, bool casts) =>
                    new MadeModel.Part(name, MadeModel.Save(mesh, MadeModel.Folder + "/alchemy_" + Stuffs[i] + "_" + name.ToLowerInvariant() + ".asset"), new[] { of }, Vector3.zero, Quaternion.identity, Vector3.one, casts);
                jars[i] = MadeModel.SavePrefab(JarPath(i), Stamp, Part("Jar", Jar(i), glaze, true), Part("Stuff", Heap(i, Vector3.up * Filled, FilledWide, FilledHigh, 11 + i), stuff, false),
                    Part("Heap", Heap(i, Vector3.zero, HeapWide, HeapHigh, 31 + i), stuff, true));
            }
            return jars;
        }

        /// <summary>The dish, made when missing or out of date: it stands on its foot, and its floor is <see cref="SealRig.DishFloor"/> over that.</summary>
        public static GameObject BuildDish(bool force = false)
        {
            Material iron = OakFurniture.LitAt(Strongbox.IronPath);
            if (MadeModel.IsMade(DishPath, DishStamp, out GameObject made) && !force) return made;
            var pen = new MeshPen();
            pen.Turned(Vector3.zero, new[]
            {
                new Vector2(0.03f, 0f), new Vector2(0.034f, 0f), new Vector2(0.0345f, 0.0035f), new Vector2(0.0322f, 0.006f), new Vector2(0.05f, 0.0122f), new Vector2(0.0635f, 0.0215f), new Vector2(0.07f, 0.0272f),
                new Vector2(0.0707f, 0.0292f), new Vector2(0.0697f, 0.0309f), new Vector2(0.0675f, 0.0306f), new Vector2(0.06f, 0.0242f), new Vector2(0.047f, 0.0154f), new Vector2(0.03f, 0.0108f), new Vector2(0f, SealRig.DishFloor),
            }, 72);
            return MadeModel.SavePrefab(DishPath, DishStamp,
                new MadeModel.Part("Dish", MadeModel.Save(pen.ToMesh("alchemy_dish"), MadeModel.Folder + "/alchemy_dish.asset"), new[] { iron }, Vector3.zero, Quaternion.identity, Vector3.one));
        }

        // ------------------------------------------------------------------ the jar

        private static float Length(int points)
        {
            float length = 0f;
            for (int i = 1; i < points; i++) length += (Line[i] - Line[i - 1]).magnitude;
            return length;
        }

        private static Mesh Jar(int stuff)
        {
            var pen = new MeshPen();
            pen.Turned(Vector3.zero, Line, Around);
            Mesh mesh = pen.ToMesh("alchemy_" + Stuffs[stuff] + "_jar");
            // Its field of the picture. The pen draws face by face, four corners each: so the last one round it does not run back over the whole picture.
            Vector3[] points = mesh.vertices;
            Vector2[] picture = mesh.uv;
            float all = Length(Line.Length);
            int column = stuff % Columns, row = stuff / Columns;
            for (int face = 0; face < points.Length; face += 4)
            {
                float highest = 0f, lowest = 1f;
                var round = new float[4];
                for (int k = 0; k < 4; k++)
                {
                    round[k] = Mathf.Repeat(Mathf.Atan2(points[face + k].z, points[face + k].x) / (2f * Mathf.PI), 1f);
                    (lowest, highest) = (Mathf.Min(lowest, round[k]), Mathf.Max(highest, round[k]));
                }
                for (int k = 0; k < 4; k++)
                {
                    float turn = highest - lowest > 0.5f && round[k] < 0.5f ? round[k] + 1f : round[k];
                    picture[face + k] = new Vector2((column + Mathf.Clamp(turn, 0.0005f, 0.9995f)) / Columns, (row + Mathf.Lerp(0.004f, 0.996f, picture[face + k].y / all)) / Rows);
                }
            }
            mesh.uv = picture;
            mesh.RecalculateTangents();
            return mesh;
        }

        private static Material Glaze()
        {
            Material glaze = MadeSurface.Build(GlazePath, Pictures, PictureStamp, At, PixelsWide, PixelsHigh, new Vector2(2f * Mathf.PI * 0.03f * Columns, Length(Line.Length) * Rows), TextureWrapMode.Clamp);
            if (glaze == null) return null;
            if (!ModelMaterials.IsMade(Signs, PictureStamp))
            {
                var signs = new Color32[PixelsWide * PixelsHigh];
                for (int i = 0; i < signs.Length; i++)
                {
                    (int jar, float x, float high, _, bool inside) = Unrolled((i % PixelsWide + 0.5f) / PixelsWide, (i / PixelsWide + 0.5f) / PixelsHigh);
                    byte light = MadeSurface.Byte(jar < Stuffs.Length && !inside ? Covered(Mathf.Min(Sign(jar, x, high), Rim(x, high))) : 0f);
                    signs[i] = new Color32(light, light, light, 255);
                }
                MadeSurface.SavePlain(Signs, PictureStamp, signs, PixelsWide, PixelsHigh, TextureWrapMode.Clamp, _ => { });
            }
            ManorArt.Tint(glaze, new Color(0.86f, 0.83f, 0.8f));
            glaze.SetTexture("_EmissiveColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Signs));
            glaze.SetColor("_EmissiveColor", Color.black);   // how brightly a jar's sign gleams is said in the game, see SealRig
            HDMaterial.ValidateMaterial(glaze);
            EditorUtility.SetDirty(glaze);
            return glaze;
        }

        // Which jar a point of the picture is on, and where: to the right of the middle of its front, how high, how far out, and whether that is over its lip.
        private static (int jar, float x, float high, float turn, bool inside) Unrolled(float u, float v)
        {
            int column = Mathf.Min((int)(u * Columns), Columns - 1), row = Mathf.Min((int)(v * Rows), Rows - 1);
            float turn = u * Columns - column, along = Mathf.Clamp01(Mathf.InverseLerp(0.004f, 0.996f, v * Rows - row)) * Length(Line.Length);
            int i = 1;
            for (float length; i < Line.Length - 1 && along > (length = (Line[i] - Line[i - 1]).magnitude); i++) along -= length;
            Vector2 at = Vector2.Lerp(Line[i - 1], Line[i], along / (Line[i] - Line[i - 1]).magnitude);
            return (row * Columns + column, (Mathf.Repeat(turn - Front + 0.5f, 1f) - 0.5f) * 2f * Mathf.PI * at.x, at.y, turn, i > Lip);
        }

        private static float Covered(float away) => Mathf.Clamp01(0.5f - away / 0.0004f);

        private static float Sign(int jar, float x, float high) => AlchemySigns.Away(jar, new Vector2(x, high - FieldHigh) / SignWide) * SignWide;

        // The two rings round the sign.
        private static float Rim(float x, float high)
        {
            float far = new Vector2(x, high - FieldHigh).magnitude;
            return Mathf.Min(Mathf.Abs(far - FieldWide) - 0.0008f, Mathf.Abs(far - FieldWide + 0.0024f) - 0.00028f);
        }

        /// <summary>The jars at a point of their picture: glaze, and what is painted on it in gold.</summary>
        private static (Color32 colour, Color32 mask, float height) At(float u, float v)
        {
            (int jar, float x, float high, float turn, bool inside) = Unrolled(u, v);
            if (jar >= Stuffs.Length) return (new Color32(60, 50, 40, 255), new Color32(0, 255, 0, 200), 0f);
            float clouds = RingNoise.Layered(3.7f + jar * 1.9f, turn * 24f, high * 210f, 24, 997), fine = RingNoise.At(8.3f + jar, turn * 190f, high * 1100f, 190, 997);
            float gold = 0f;
            if (!inside)
            {
                float far = new Vector2(x, high - FieldHigh).magnitude, drawn = Mathf.Min(Sign(jar, x, high), Rim(x, high));
                foreach ((float at, float half) in new[] { (0.0125f, 0.0008f), (0.0215f, 0.0007f), (0.0243f, 0.0003f), (0.0856f, 0.0003f), (0.0882f, 0.0007f), (0.0975f, 0.0013f), (0.1135f, 0.0005f) }) drawn = Mathf.Min(drawn, Mathf.Abs(high - at) - half);
                if (high > 0.1188f) drawn = -1f;   // the lip
                if (far > FieldWide + 0.0022f && high > 0.0262f && high < 0.0838f) drawn = Mathf.Min(drawn, Flowers(turn, high));
                gold = Covered(drawn + 0.00012f * (fine - 0.5f)) * (1f - 0.45f * MadeSurface.Ramp(0.62f, 0.8f, fine) * MadeSurface.Ramp(0.4f, 0.7f, clouds));   // some of it is worn off
            }
            // Where it was knocked, the clay shows.
            float edge = inside ? 1f : Mathf.Min(Mathf.Abs(high - 0.001f), Mathf.Abs(high - SealRig.JarHigh));
            float chip = MadeSurface.Ramp(0.66f, 0.74f, RingNoise.Layered(21.4f + jar, turn * 30f, high * 260f, 30, 997)) * (1f - MadeSurface.Ramp(0.0012f, 0.0035f, edge));
            Vector3 ground = (inside ? new Vector3(0.36f, 0.31f, 0.23f) : Grounds[jar]) * (0.7f + 0.45f * clouds + 0.08f * fine), gilt = new Vector3(0.78f, 0.59f, 0.28f) * (0.82f + 0.3f * fine);
            Vector3 colour = Vector3.Lerp(Vector3.Lerp(ground, gilt, gold), new Vector3(0.44f, 0.27f, 0.17f) * (0.8f + 0.4f * fine), chip);
            gold *= 1f - chip;
            return (MadeSurface.Stored(colour), new Color32(MadeSurface.Byte(GiltMetal * gold), MadeSurface.Byte(inside ? 0.75f : 1f), 0, MadeSurface.Byte(Mathf.Lerp(Mathf.Lerp(0.84f - 0.12f * clouds, 0.6f, gold), 0.18f, chip))),
                0.00009f * gold - 0.0003f * chip + 0.00003f * clouds);
        }

        // Small flowers of four petals all over it, and a dot between them.
        private static float Flowers(float turn, float high)
        {
            const int around = 26;
            const float tall = 0.0072f;
            float a = turn * around, b = (high - 0.0262f) / tall;
            int i = Mathf.FloorToInt(a), k = Mathf.FloorToInt(b);
            var p = new Vector2((a - i - 0.5f) * 2f * Mathf.PI * 0.0285f / around, (b - k - 0.5f) * tall);
            if (((i + k) & 1) != 0) return p.magnitude - 0.0005f;
            return Mathf.Min(new Vector2(Mathf.Abs(p.x) - 0.0014f, p.y).magnitude, new Vector2(p.x, Mathf.Abs(p.y) - 0.0014f).magnitude) - 0.0009f;
        }

        // ------------------------------------------------------------------ what is in them

        private static Material Stuff(int stuff)
        {
            switch (stuff)
            {
                case 0: return Step1GreyboxMenu.MaterialAsset("Alchemy_Salt", new Color(0.5f, 0.49f, 0.47f), 0f, 0.62f);
                case 1: return Coals();
                case 2: return Step1GreyboxMenu.MaterialAsset("Alchemy_Mercury", new Color(0.8f, 0.81f, 0.84f), 1f, 0.68f);
                case 3: return Step1GreyboxMenu.MaterialAsset("Alchemy_BoneAsh", new Color(0.36f, 0.335f, 0.3f), 0f, 0.12f);
                default: return Step1GreyboxMenu.MaterialAsset("Alchemy_Wormwood", new Color(0.11f, 0.15f, 0.06f), 0f, 0.22f);
            }
        }

        // The hearths' coals, but with hardly any ash on them: a candle is held over these, and would turn that pale.
        private static Material Coals()
        {
            const string path = "Assets/Gravelight/Materials/Alchemy_Ember.mat";
            var hearth = AssetDatabase.LoadAssetAtPath<Material>("Assets/Gravelight/Materials/Decor/Hearth_Embers.mat");
            if (hearth == null) return Step1GreyboxMenu.MaterialAsset("Alchemy_Ember", new Color(0.3f, 0.05f, 0.01f), 0f, 0.2f);
            Material coals = ModelMaterials.Aglow(hearth, path, 1.6f);
            ManorArt.Tint(coals, new Color(0.22f, 0.2f, 0.19f));
            return coals;
        }

        // A little of one of the stuffs, heaped up on `foot`.
        private static Mesh Heap(int stuff, Vector3 foot, float wide, float high, int seed)
        {
            var rng = new System.Random(seed);
            float Any(float from, float to) => Mathf.Lerp(from, to, (float)rng.NextDouble());
            Vector3 Round() => Quaternion.Euler(Any(0f, 360f), Any(0f, 360f), 0f) * Vector3.forward;
            // Somewhere on the heap, up to so far out as a share of its width.
            Vector3 On(float most)
            {
                float way = Any(0f, 6.283f), far = Mathf.Sqrt(Any(0f, 1f)) * most;
                return foot + new Vector3(Mathf.Cos(way) * far * wide, Over(far) * high, Mathf.Sin(way) * far * wide);
            }
            var pen = new MeshPen();
            Domed(pen, foot, wide, high, 32);
            switch (stuff)
            {
                case 0:   // crystals
                    for (int i = 0; i < 150; i++)
                    {
                        float large = Any(0.0007f, 0.0019f);
                        Vector3 at = On(0.95f), along = Round() * large * Any(0.7f, 1.2f);
                        pen.Rod(at - along, at + along, large * 1.25f, large * 0.12f, 4);
                    }
                    break;
                case 1:   // small coals
                    for (int i = 0; i < 44; i++)
                    {
                        float large = Any(0.0022f, 0.0046f);
                        Vector3 at = On(0.86f), along = Round() * large * Any(0.7f, 1.3f);
                        pen.Rod(at - along, at + along, large, large * 0.35f, 5 + i % 3);
                    }
                    break;
                case 2:   // beads that have not run together yet
                    for (int i = 0; i < 7; i++)
                    {
                        float large = Any(0.0016f, 0.0042f), way = Any(0f, 6.283f), far = Any(0.55f, 0.93f) * (wide - large);
                        Bead(pen, foot + new Vector3(Mathf.Cos(way) * far, Over(far / wide) * high + large * 0.35f, Mathf.Sin(way) * far), large);
                    }
                    break;
                case 3:   // fine, with bits of bone in it
                    for (int i = 0; i < 46; i++) Domed(pen, On(0.88f) + Vector3.down * 0.0004f, Any(0.0016f, 0.0046f), Any(0.0006f, 0.0017f), 10);
                    for (int i = 0; i < 16; i++)
                    {
                        Vector3 at = On(0.8f), along = Vector3.ProjectOnPlane(Round(), Vector3.up).normalized * Any(0.0012f, 0.0034f) + Vector3.up * Any(-0.0006f, 0.0008f);
                        pen.Rod(at - along, at + along, Any(0.0005f, 0.001f), 0.0002f, 5);
                    }
                    break;
                default:   // dried leaves
                    for (int i = 0; i < 120; i++)
                    {
                        Vector3 up = Round();
                        up = (Vector3.ProjectOnPlane(up, Vector3.up) + Vector3.up * Any(-0.15f, 0.45f)).normalized;
                        float large = Any(0.0035f, 0.0085f);
                        Vector3 across = Quaternion.AngleAxis(Any(-50f, 50f), up) * Vector3.Cross(up, Vector3.up).normalized;
                        pen.Board(On(0.9f) + Vector3.up * 0.0006f - up * (large * 0.5f), across, up, 0.00035f, 0.0001f,
                            (0f, -0.0002f, 0.0002f), (large * 0.4f, -large * 0.17f, large * 0.17f), (large * 0.75f, -large * 0.12f, large * 0.12f), (large, -0.0001f, 0.0001f));
                    }
                    break;
            }
            Mesh mesh = pen.ToMesh("alchemy_" + Stuffs[stuff]);
            if (stuff != 1) return mesh;
            // The picture of the hearth's coals, from above, much smaller than it is there.
            Vector3[] points = mesh.vertices;
            var picture = new Vector2[points.Length];
            for (int i = 0; i < points.Length; i++) picture[i] = new Vector2(0.5f + (points[i].x + points[i].y * 0.4f) * 5.2f, 0.5f + (points[i].z - points[i].y * 0.3f) * 6.4f);
            mesh.uv = picture;
            mesh.RecalculateTangents();
            return mesh;
        }

        // How high a heap is, as a share of its highest place, so far out as a share of its width.
        private static float Over(float far) => Mathf.Cos(Mathf.Clamp01(far) * Mathf.PI * 0.5f);

        private static void Domed(MeshPen pen, Vector3 foot, float wide, float high, int around)
        {
            const int steps = 7;
            var line = new Vector2[steps + 1];
            for (int i = 0; i <= steps; i++) line[i] = new Vector2(wide * (1f - i / (float)steps), high * Over(1f - i / (float)steps));
            pen.Turned(foot, line, around);
        }

        private static void Bead(MeshPen pen, Vector3 middle, float radius)
        {
            const int steps = 8;
            var line = new Vector2[steps + 1];
            for (int i = 0; i <= steps; i++) line[i] = new Vector2(i == 0 || i == steps ? 0f : radius * Mathf.Sin(Mathf.PI * i / steps), -radius * Mathf.Cos(Mathf.PI * i / steps));
            pen.Turned(middle, line, 14);
        }
    }
}
