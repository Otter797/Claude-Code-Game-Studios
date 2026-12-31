using System.Collections.Generic;
using Gravelight.Loot;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The lid of the puzzle box, made here in code: three gilt rings about a garnet, one higher than the other, each with six signs in enamel
    /// as the goldsmiths of Limoges made them. The ground under each sun is red, that under the others is not. It is drawn in the frame of who
    /// stands before it (see <see cref="PuzzleRig"/>), which also says how large the rings are. And the gold that is in the box.
    /// </summary>
    public static class PuzzleLid
    {
        /// <summary>Where they are saved.</summary>
        public const string RingsPath = MadeModel.Folder + "/puzzle_rings.prefab", GoldPath = MadeModel.Folder + "/puzzle_gold.prefab";

        private const string Stamp = "puzzle-rings-v5", PictureStamp = "puzzle-rings-picture-v1", GoldStamp = "puzzle-gold-v6";
        private const string FacePath = "Assets/Gravelight/Materials/Puzzle_Rings.mat", Pictures = MadeModel.Folder + "/puzzle_rings", Suns = Pictures + "_suns.png";
        private const int Pixels = 1024, Around = 120;
        // The picture shows the lid from above, so much of it to each side of its middle, metres.
        private const float Half = 0.08f;
        // How far down the rings go, and how much their edges are taken off.
        private const float Foot = 0.003f, Cut = 0.0005f;
        // The rim that they lie in: how far out it goes and where it ends; how far it goes over the edge of the box, and how wide that is; and its top.
        private const float RimOut = 0.0775f, RimIn = 0.0712f, Skirt = -0.0045f, Over = 0.0746f, RimTop = 0.0078f;
        // The stone in the middle: how far its collar goes out, and how high it is; and the same of the stone.
        private const float Collar = 0.0168f, CollarTop = 0.0232f, Stone = 0.0136f, StoneTop = 0.0302f;
        // Between two signs there is a stud, so large; it and a bar beside it are gilt, and so are the edges of the rings: how wide those are.
        private const float Stud = 0.0021f, StudHigh = 0.0017f, StudGround = 0.0034f, Bar = 0.0008f, Edge = 0.0012f;
        // The gold: how many coins, and how deep under the edge of the box its floor is.
        private const int Coins = 58, Jewels = 6;
        private const float Floor = -0.0605f;
        private static readonly Vector3[] Grounds = { new Vector3(0.075f, 0.13f, 0.3f), new Vector3(0.05f, 0.21f, 0.17f), new Vector3(0.075f, 0.13f, 0.3f) };
        private static readonly Vector3 SunGround = new Vector3(0.47f, 0.055f, 0.035f);

        /// <summary>The lid, made when missing or out of date: "Rim" with what does not turn, "Stones", "Inside", "Ring1" to "Ring3" from the outer one in, each with its sun at the mark, and "Leaf", the half of the hinge that is on the box.</summary>
        public static GameObject Build(bool force = false)
        {
            Material face = Face(), gilt = Gilt(), garnet = Garnet();
            if (MadeModel.IsMade(RingsPath, Stamp, out GameObject made) && !force) return made;
            var parts = new List<MadeModel.Part> { Part("Rim", Seen(Rim()), face), Part("Stones", Stones(), garnet), Part("Inside", Inside(), gilt), Part(PuzzleRig.LeafName, Leaf(), gilt) };
            for (int i = 0; i < PuzzleRig.Rings; i++) parts.Add(Part(PuzzleRig.RingName + (i + 1), Seen(Ring(i)), face));
            return MadeModel.SavePrefab(RingsPath, Stamp, parts.ToArray());
        }

        private static MadeModel.Part Part(string name, Mesh mesh, Material material) =>
            new MadeModel.Part(name, MadeModel.Save(mesh, MadeModel.Folder + "/puzzle_" + name.ToLowerInvariant() + ".asset"), new[] { material }, Vector3.zero, Quaternion.identity, Vector3.one);

        private static Material Garnet() => Step1GreyboxMenu.MaterialAsset("Puzzle_Garnet", new Color(0.13f, 0.006f, 0.01f), 0f, 0.93f);

        private static Material Gilt() => Step1GreyboxMenu.MaterialAsset("Puzzle_Gilt", new Color(0.43f, 0.31f, 0.15f), 1f, 0.56f);

        // ------------------------------------------------------------------ its shape

        private static Mesh Ring(int ring)
        {
            (float outer, float inner, float low, float high) = PuzzleRig.Faces[ring];
            var pen = new MeshPen();
            pen.Turned(Vector3.zero, new[]
            {
                new Vector2(outer, Foot), new Vector2(outer, low - Cut), new Vector2(outer - Cut, low), new Vector2(inner + Cut, high), new Vector2(inner, high - Cut), new Vector2(inner, Foot),
            }, Around);
            for (int k = 0; k < PuzzleRig.Signs; k++) Dome(pen, PuzzleRig.On(ring, (k + 0.5f) * PuzzleRig.Step) + Vector3.down * 0.0002f, Stud, StudHigh, 14);
            return pen.ToMesh("puzzle_" + PuzzleRig.RingName.ToLowerInvariant() + (ring + 1));
        }

        private static void Dome(MeshPen pen, Vector3 foot, float wide, float high, int around)
        {
            const int steps = 5;
            var line = new Vector2[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.PI * 0.5f * i / steps;
                line[i] = new Vector2(i == steps ? 0f : wide * Mathf.Cos(a), high * Mathf.Sin(a));
            }
            pen.Turned(foot, line, around);
        }

        // The rim, the floor under the rings, the collar of the stone, the mark on the far side and what the lid turns about when it opens.
        private static Mesh Rim()
        {
            var pen = new MeshPen();
            pen.Turned(Vector3.zero, new[]
            {
                new Vector2(Over, 0f), new Vector2(Over, Skirt), new Vector2(RimOut - 0.0008f, Skirt), new Vector2(RimOut, Skirt + 0.0008f), new Vector2(RimOut, 0.0008f), new Vector2(RimOut - 0.0009f, 0.0016f),
                new Vector2(RimOut - 0.0009f, 0.003f), new Vector2(RimOut, 0.0038f), new Vector2(RimOut, RimTop - 0.0011f), new Vector2(RimOut - 0.0011f, RimTop), new Vector2(RimIn + 0.0008f, RimTop),
                new Vector2(RimIn, RimTop - 0.0008f), new Vector2(RimIn, Foot), new Vector2(Collar, Foot), new Vector2(Collar, CollarTop - 0.0008f), new Vector2(Collar - 0.0008f, CollarTop),
                new Vector2(Stone + 0.0002f, CollarTop), new Vector2(Stone - 0.0004f, CollarTop - 0.001f),
            }, Around);
            pen.Board(new Vector3(0f, RimTop + 0.0011f, 0.0835f), Vector3.right, Vector3.back, 0.0024f, 0.0005f,
                (0f, -0.0042f, 0.0042f), (0.0022f, -0.0062f, 0.0062f), (0.0058f, -0.0052f, 0.0052f), (0.0105f, -0.0022f, 0.0022f), (0.0137f, -0.0006f, 0.0006f));
            pen.Rod(PuzzleRig.Hinge + Vector3.left * 0.013f, PuzzleRig.Hinge + Vector3.right * 0.013f, 0.003f, 0.0006f, 14);
            return pen.ToMesh("puzzle_rim");
        }

        // Nailed on the back of the box: it goes from what the lid turns about down to where the box is widest.
        private static Mesh Leaf()
        {
            var pen = new MeshPen();
            pen.Board(new Vector3(0f, PuzzleRig.Hinge.y + 0.001f, 0.0789f), Vector3.right, Vector3.down, 0.0018f, 0.0004f, (0f, -0.0085f, 0.0085f), (0.011f, -0.0078f, 0.0078f), (0.018f, -0.0052f, 0.0052f), (0.0225f, -0.0012f, 0.0012f));
            pen.Board(new Vector3(0f, PuzzleRig.Hinge.y - 0.0004f, 0.0745f), Vector3.right, Vector3.forward, 0.0016f, 0.0004f, (-0.002f, -0.0082f, 0.0082f), (0.005f, -0.0082f, 0.0082f));
            return pen.ToMesh("puzzle_leaf");
        }

        private static Mesh Stones()
        {
            var pen = new MeshPen();
            Dome(pen, new Vector3(0f, CollarTop - 0.0012f, 0f), Stone, StoneTop - CollarTop, 40);
            Dome(pen, new Vector3(0f, RimTop + 0.0021f, 0.0783f), 0.0026f, 0.0019f, 16);
            return pen.ToMesh("puzzle_stones");
        }

        // What one sees of the lid when it is open: its plate, the end of the pin that the rings turn about, and the nails that hold it.
        private static Mesh Inside()
        {
            var pen = new MeshPen();
            pen.Turned(Vector3.zero, new[] { new Vector2(0f, -0.0012f), new Vector2(0.058f, -0.0012f), new Vector2(0.0592f, 0f), new Vector2(0.0715f, 0f), new Vector2(Over, 0f) }, Around);
            pen.Rod(new Vector3(0f, -0.0008f, 0f), new Vector3(0f, -0.0042f, 0f), 0.0085f, 0.0012f, 24);
            pen.Turned(Vector3.down * 0.0019f, new[] { new Vector2(0.0225f, 0.0009f), new Vector2(0.0232f, 0f), new Vector2(0.0252f, 0f), new Vector2(0.0259f, 0.00091f) }, 72);
            for (int k = 0; k < 10; k++)
            {
                Vector3 at = Quaternion.AngleAxis(36f * k + 18f, Vector3.up) * Vector3.forward * 0.0525f;
                pen.Rod(at + Vector3.down * 0.0008f, at + Vector3.down * 0.0024f, 0.0021f, 0.0008f, 12);
            }
            return pen.ToMesh("puzzle_inside");
        }

        // Lays the picture on from above. Down a wall it would be drawn out to stripes: there it shows a little of the gilt edge beside that.
        private static Mesh Seen(Mesh mesh)
        {
            Vector3[] points = mesh.vertices, facing = mesh.normals;
            var picture = new Vector2[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                var flat = new Vector2(points[i].x, points[i].z);
                float far = flat.magnitude, out_ = far > 1e-5f ? Vector2.Dot(new Vector2(facing[i].x, facing[i].z), flat / far) : 0f;
                if (Mathf.Abs(facing[i].y) < 0.6f && far > 1e-5f) flat *= (far - Mathf.Sign(out_) * Mathf.Repeat(0.0003f - points[i].y * 0.09f, 0.001f)) / far;
                picture[i] = flat / (2f * Half) + Vector2.one * 0.5f;
            }
            mesh.uv = picture;
            mesh.RecalculateTangents();
            return mesh;
        }

        // ------------------------------------------------------------------ its picture

        private static Material Face()
        {
            Material face = MadeSurface.Build(FacePath, Pictures, PictureStamp, At, Pixels, Pixels, Vector2.one * (2f * Half), TextureWrapMode.Clamp);
            if (face == null) return null;
            if (!ModelMaterials.IsMade(Suns, PictureStamp))
            {
                var suns = new Color32[Pixels * Pixels];
                for (int i = 0; i < suns.Length; i++)
                {
                    Enamelled((i % Pixels + 0.5f) / Pixels, (i / Pixels + 0.5f) / Pixels, out int sign, out _, out float drawn);
                    byte light = MadeSurface.Byte(sign == 0 ? drawn : 0f);
                    suns[i] = new Color32(light, light, light, 255);
                }
                MadeSurface.SavePlain(Suns, PictureStamp, suns, Pixels, Pixels, TextureWrapMode.Clamp, _ => { });
            }
            ManorArt.Tint(face, new Color(0.8f, 0.77f, 0.73f));   // a candle burns right before it
            face.SetTexture("_EmissiveColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Suns));
            face.SetColor("_EmissiveColor", Color.black);   // how brightly the sun of each ring gleams is said in the game, see PuzzleRig
            HDMaterial.ValidateMaterial(face);
            EditorUtility.SetDirty(face);
            return face;
        }

        /// <summary>The lid at a point of its picture, seen from above with the mark at the top: gilt brass, and enamel round the signs.</summary>
        public static (Color32 colour, Color32 mask, float height) At(float u, float v)
        {
            float enamel = Enamelled(u, v, out int sign, out int ring, out _);
            float x = (u - 0.5f) * 2f * Half, y = (v - 0.5f) * 2f * Half, reach = Mathf.Sqrt(x * x + y * y);
            // The rim is punched with a row of dots.
            float dot = Mathf.Repeat(Mathf.Atan2(x, y) * Mathf.Rad2Deg / 6f, 1f) - 0.5f, dots = ring >= 0 || reach < 0.03f ? 0f
                : Covered(new Vector2(dot * 6f * Mathf.Deg2Rad * reach, reach - 0.0742f).magnitude - 0.0007f);
            (Color32 brass, Color32 mask, float height) = Smithy.Brass(u, v, reach, dots, sign == 0 ? 0f : 0.35f, sign == 0 ? 0.35f : 0.08f);
            if (enamel <= 0f) return (brass, mask, height + 0.00012f);
            float clouds = RingNoise.Layered(4.1f, u * 30f, v * 30f, 997, 997), grain = RingNoise.At(9.3f, u * 210f, v * 210f, 997, 997), pit = Mathf.Max(0f, RingNoise.At(2.6f, u * 140f, v * 140f, 997, 997) - 0.9f) * 8f;
            Vector3 ground = (sign == 0 ? SunGround : Grounds[ring]) * (0.72f + 0.42f * clouds + 0.08f * grain) * (1f - 0.5f * pit);
            var gilt = new Vector3(brass.r, brass.g, brass.b) / 255f;
            Color32 colour = MadeSurface.Stored(Vector3.Lerp(gilt, ground, enamel));
            byte Between(byte of, float glass) => MadeSurface.Byte(Mathf.Lerp(of / 255f, glass, enamel));
            return (colour, new Color32(Between(mask.r, 0f), Between(mask.g, 0.92f), 0, Between(mask.a, 0.8f - 0.35f * pit)), Mathf.Lerp(height + 0.00012f, -0.00003f * pit + 0.00001f * clouds, enamel));
        }

        // How much of a point of the picture is enamel, 0 to 1; which sign is there (or -1) and on which ring (or -1), and how much of that is the sign itself.
        private static float Enamelled(float u, float v, out int sign, out int ring, out float drawn)
        {
            float x = (u - 0.5f) * 2f * Half, y = (v - 0.5f) * 2f * Half, reach = Mathf.Sqrt(x * x + y * y);
            (sign, ring, drawn) = (-1, -1, 0f);
            for (int i = 0; i < PuzzleRig.Rings; i++)
                if (reach <= PuzzleRig.Faces[i].outer && reach >= PuzzleRig.Faces[i].inner) ring = i;
            if (ring < 0) return 0f;
            // The signs follow each other against the clock, so that a ring that is turned with it brings the next one to the mark.
            float angle = Mathf.Atan2(x, y) * Mathf.Rad2Deg;
            int turn = Mathf.RoundToInt(-angle / PuzzleRig.Step);
            float off = (angle + turn * PuzzleRig.Step) * Mathf.Deg2Rad, half = PuzzleRig.Step * 0.5f * Mathf.Deg2Rad;
            sign = (turn % PuzzleRig.Signs + PuzzleRig.Signs) % PuzzleRig.Signs;
            (float outer, float inner, _, _) = PuzzleRig.Faces[ring];
            float middle = (outer + inner) * 0.5f;
            var own = new Vector2(reach * Mathf.Sin(off), reach * Mathf.Cos(off));
            var stud = new Vector2(Mathf.Sign(off) * middle * Mathf.Sin(half), middle * Mathf.Cos(half));
            float within = Mathf.Min(Mathf.Min(reach - inner, outer - reach) - Edge, Mathf.Min(reach * Mathf.Sin(half - Mathf.Abs(off)) - Bar, (own - stud).magnitude - StudGround));
            drawn = Covered(Sign(sign, (own - Vector2.up * middle) * 1000f) * 0.001f);
            return Covered(-within) * (1f - drawn);
        }

        // How much of a point is inside what begins so far from it, metres (inside: less than 0).
        private static float Covered(float away) => Mathf.Clamp01(0.5f - away * Pixels / (2f * Half));

        // ------------------------------------------------------------------ the signs, in millimetres about their middle: how far a point is outside them

        private static readonly Vector2[] SunRays = Star(12, 6.2f, 4.1f), Mullet = Star(5, 6.4f, 2.7f),
            CrownCut = { new Vector2(-4.7f, -4.2f), new Vector2(4.7f, -4.2f), new Vector2(5.9f, 2.8f), new Vector2(2.6f, -0.7f), new Vector2(0f, 4.4f), new Vector2(-2.6f, -0.7f), new Vector2(-5.9f, 2.8f) };

        // In their order: the sun, the moon, a star, an eye, a key and a crown.
        private static float Sign(int sign, Vector2 p)
        {
            float Disc(float x, float y, float r) => (p - new Vector2(x, y)).magnitude - r;
            float Line(float x0, float y0, float x1, float y1, float r)
            {
                Vector2 a = new Vector2(x0, y0), way = new Vector2(x1, y1) - a;
                return (p - a - way * Mathf.Clamp01(Vector2.Dot(p - a, way) / way.sqrMagnitude)).magnitude - r;
            }
            float Block(float x, float y, float wide, float high) => Mathf.Max(Mathf.Abs(p.x - x) - wide, Mathf.Abs(p.y - y) - high);
            float Any(params float[] of) => Mathf.Min(of);
            switch (sign)
            {
                case 0: return Mathf.Max(Outside(p, SunRays), 0.32f - Mathf.Abs(p.magnitude - 3.3f));
                case 1: return Mathf.Max(Disc(-0.7f, 0f, 5.7f), -Disc(2f, 0.7f, 4.7f));
                case 2: return Outside(p + Vector2.up * 0.4f, Mullet);
                case 3: return Any(Mathf.Abs(Mathf.Max(Disc(0f, -4.5f, 7.6f), Disc(0f, 3.1f, 7.6f))) - 0.55f, Disc(0f, -0.7f, 1.75f), Line(0f, 4.6f, 0f, 5.7f, 0.5f), Line(-2.9f, 4f, -3.6f, 5f, 0.5f), Line(2.9f, 4f, 3.6f, 5f, 0.5f));
                case 4: return Any(Mathf.Abs(Disc(0f, 3.5f, 2.1f)) - 0.75f, Line(0f, 1.4f, 0f, -5.7f, 0.8f), Block(1.7f, -5.1f, 1.7f, 0.75f), Block(1.4f, -2.8f, 1.4f, 0.65f));
                default: return Any(Mathf.Max(Outside(p, CrownCut), 0.3f - Mathf.Abs(p.y + 2.5f)), Disc(-5.9f, 3.2f, 0.95f), Disc(0f, 4.9f, 1.05f), Disc(5.9f, 3.2f, 0.95f));
            }
        }

        private static Vector2[] Star(int points, float outer, float inner)
        {
            var star = new Vector2[points * 2];
            for (int i = 0; i < star.Length; i++)
            {
                float a = Mathf.PI * i / points, far = i % 2 == 0 ? outer : inner;
                star[i] = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * far;
            }
            return star;
        }

        // How far a point is outside a shape with straight sides; less than 0 inside it.
        private static float Outside(Vector2 p, Vector2[] corners)
        {
            float nearest = float.PositiveInfinity;
            bool inside = false;
            for (int i = 0, j = corners.Length - 1; i < corners.Length; j = i++)
            {
                Vector2 a = corners[j], b = corners[i], way = b - a;
                nearest = Mathf.Min(nearest, (p - a - way * Mathf.Clamp01(Vector2.Dot(p - a, way) / way.sqrMagnitude)).magnitude);
                if (a.y > p.y != b.y > p.y && p.x < a.x + (p.y - a.y) / (b.y - a.y) * way.x) inside = !inside;
            }
            return inside ? -nearest : nearest;
        }

        // ------------------------------------------------------------------ what is in it

        /// <summary>A heap of gold coins that lies in the box, made when missing or out of date. Its 0 is that of the lid.</summary>
        public static GameObject BuildGold(bool force = false)
        {
            Material gold = Step1GreyboxMenu.MaterialAsset("Puzzle_Gold", new Color(0.4f, 0.27f, 0.1f), 1f, 0.42f), garnet = Garnet();
            if (MadeModel.IsMade(GoldPath, GoldStamp, out GameObject made) && !force) return made;
            var rng = new System.Random(23);
            float Any(float from, float to) => Mathf.Lerp(from, to, (float)rng.NextDouble());
            // How high the heap is, millimetre by millimetre: each coin lies on those that were there before it.
            const int side = 104;
            var high = new float[side, side];
            int Cell(float metres) => Mathf.Clamp(Mathf.RoundToInt(metres * 1000f) + side / 2, 0, side - 1);
            void Under(float x, float z, float wide, System.Action<int, int, float, float> each)
            {
                int far = Mathf.CeilToInt(wide * 1000f);
                for (int i = -far; i <= far; i++)
                    for (int k = -far; k <= far; k++)
                        if (i * i + k * k <= wide * wide * 1e6f) each(Cell(x + i * 0.001f), Cell(z + k * 0.001f), i * 0.001f, k * 0.001f);
            }
            (float x, float z) Somewhere(float spread, float farthest)
            {
                Vector2 at;
                do at = new Vector2(0.007f, 0.005f) + new Vector2(Mathf.Cos(Any(0f, 6.283f)), Mathf.Sin(Any(0f, 6.283f))) * (spread * Mathf.Sqrt(-2f * Mathf.Log(Any(0.001f, 1f))));
                while (at.magnitude > farthest);
                return (at.x, at.y);
            }
            MeshPen coins = new MeshPen(), jewels = new MeshPen();
            for (int n = 0; n < Coins; n++)
            {
                float wide = Any(0.0078f, 0.0104f), thick = Any(0.0011f, 0.0015f), lowest = float.PositiveInfinity;
                (float x, float z) = Somewhere(0.032f, 0.041f);
                // It tips over until it lies as low as it can.
                Vector2 leans = Vector2.zero;
                for (int tried = 0; tried < 160; tried++)
                {
                    float way = Any(0f, 6.283f), steep = tried == 0 ? 0f : Any(0f, 0.6f);
                    var lean = new Vector2(Mathf.Cos(way), Mathf.Sin(way)) * steep;
                    float rests = 0f;
                    Under(x, z, wide, (i, k, dx, dz) => rests = Mathf.Max(rests, high[i, k] - lean.x * dx - lean.y * dz));
                    if (rests < lowest) (lowest, leans) = (rests, lean);
                }
                Vector3 faces = new Vector3(-leans.x, 1f, -leans.y).normalized, at = new Vector3(x, Floor + lowest, z);
                coins.Rod(at, at + faces * thick, wide, 0.0003f, 18);
                float over = lowest + thick / faces.y;
                Under(x, z, wide, (i, k, dx, dz) => high[i, k] = Mathf.Max(high[i, k], over + leans.x * dx + leans.y * dz));
            }
            for (int n = 0; n < Jewels; n++)
            {
                float wide = Any(0.0032f, 0.0048f), rests = float.PositiveInfinity;
                (float x, float z) = Somewhere(0.024f, 0.034f);
                Under(x, z, wide, (i, k, dx, dz) => rests = Mathf.Min(rests, high[i, k]));   // sunk in between them
                Dome(jewels, new Vector3(x, Floor + rests, z), wide, Any(0.0034f, 0.0046f), 14);
            }
            return MadeModel.SavePrefab(GoldPath, GoldStamp,
                new MadeModel.Part("Coins", MadeModel.Save(coins.ToMesh("puzzle_gold"), MadeModel.Folder + "/puzzle_gold.asset"), new[] { gold }, Vector3.zero, Quaternion.identity, Vector3.one),
                new MadeModel.Part("Jewels", MadeModel.Save(jewels.ToMesh("puzzle_jewels"), MadeModel.Folder + "/puzzle_jewels.asset"), new[] { garnet }, Vector3.zero, Quaternion.identity, Vector3.one));
        }
    }
}
