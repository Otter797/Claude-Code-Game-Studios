using System.Collections.Generic;
using UnityEngine;
using static Gravelight.EditorTools.MadeSurface;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The yard's chopping block, made entirely here: a length of oak with its bark on, worn bare in places, whose top shows
    /// its rings, the cracks it dried in and the cuts of the axe. (A scanned stump stood in for it, which had brought a square
    /// of forest floor along to lie on the cobbles.) It stands on y = 0.
    /// </summary>
    public static class ChoppingBlock
    {
        /// <summary>The block's id in the decor catalogue.</summary>
        public const string Id = "chopping_block";
        /// <summary>How high it is and how far it reaches from its middle, metres.</summary>
        public const float Height = 0.46f, Radius = 0.235f;

        /// <summary>Where the made block is saved.</summary>
        public const string PrefabPath = MadeModel.Folder + "/chopping_block.prefab";

        private const string Pictures = MadeModel.Folder + "/chopping_block_", Materials = "Assets/Gravelight/Materials/Decor/";
        // Raised whenever the shape, or a picture's recipe, below changes, so that it is made again.
        private const string ShapeStamp = "chopping-block-v2", BarkStamp = "chopping-bark-v3", GrainStamp = "chopping-grain-v3";
        private const int Around = 64;

        // From the foot up the bark, and from the rim to the middle of the top: how far out, for the radius, and how high, metres.
        private static readonly Vector2[] Side =
        {
            new Vector2(1.1f, 0f), new Vector2(1.06f, 0.03f), new Vector2(1.025f, 0.085f), new Vector2(1.005f, 0.15f), new Vector2(0.995f, 0.22f),
            new Vector2(0.99f, 0.28f), new Vector2(0.99f, 0.32f), new Vector2(0.995f, 0.355f), new Vector2(0.995f, 0.385f), new Vector2(0.995f, 0.41f),
            new Vector2(0.99f, 0.43f), new Vector2(0.975f, 0.445f), new Vector2(0.95f, 0.453f),
        };
        private static readonly Vector2[] Top =
        {
            new Vector2(0.95f, 0.453f), new Vector2(0.9f, 0.46f), new Vector2(0.7f, 0.459f), new Vector2(0.45f, 0.456f), new Vector2(0.2f, 0.453f), new Vector2(0f, 0.452f),
        };

        /// <summary>The block, made when missing or out of date. Null outside HDRP.</summary>
        public static GameObject Build()
        {
            Material bark = MadeSurface.Build(Materials + "Block_Bark.mat", Pictures + "bark", BarkStamp, BarkAt, 2048, 512, new Vector2(2f * Mathf.PI * Radius, Height), TextureWrapMode.Repeat);
            StrokeSheet cracks = null, cuts = null;
            (Color32, Color32, float) Grain(float u, float v)
            {
                if (cracks == null) (cracks, cuts) = (Cracks(), Cuts());
                return GrainAt(u, v, cracks.At(u, v), cuts.At(u, v));
            }
            Material grain = MadeSurface.Build(Materials + "Block_Grain.mat", Pictures + "grain", GrainStamp, Grain, 1024, 1024, Vector2.one * 2f * Radius, TextureWrapMode.Clamp);
            if (bark == null || grain == null) return null;
            if (MadeModel.IsMade(PrefabPath, ShapeStamp, out GameObject made)) return made;
            return MadeModel.SavePrefab(PrefabPath, "Block", MadeModel.Save(Shape(), MadeModel.Folder + "/chopping_block_mesh.asset"), new[] { bark, grain }, Quaternion.identity, Vector3.one, ShapeStamp);
        }

        /// <summary>The block's mesh: its bark, then its top.</summary>
        public static Mesh Shape()
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var picture = new List<Vector2>();
            var corners = new[] { new List<int>(), new List<int>() };
            for (int part = 0; part < 2; part++)
            {
                Vector2[] line = part == 0 ? Side : Top;
                int first = points.Count;
                for (int i = 0; i < line.Length; i++)
                    for (int k = 0; k <= Around; k++)
                    {
                        float turn = (float)k / Around;
                        points.Add(At(turn, line[i]));
                        // Which way it faces: across the lines that run along it and round it. The middle of the top has none round it.
                        Vector3 along = At(turn, line[Mathf.Min(i + 1, line.Length - 1)]) - At(turn, line[Mathf.Max(i - 1, 0)]), round = At(turn + 0.004f, line[i]) - At(turn - 0.004f, line[i]);
                        Vector3 normal = line[i].x > 0f ? Vector3.Cross(along, round).normalized : Vector3.up;
                        normals.Add(part == 1 && normal.y < 0f || part == 0 && Vector3.Dot(normal, new Vector3(points[points.Count - 1].x, 0f, points[points.Count - 1].z)) < 0f ? -normal : normal);
                        picture.Add(part == 0 ? new Vector2(turn, line[i].y / Height) : Vector2.one * 0.5f + Way(turn * 360f) * (0.5f * line[i].x));
                    }
                for (int i = 0; i + 1 < line.Length; i++)
                    for (int k = 0; k < Around; k++)
                    {
                        int a = first + i * (Around + 1) + k, b = a + 1, c = a + Around + 1, d = c + 1;
                        Add(corners[part], points, normals, a, c, b);
                        Add(corners[part], points, normals, b, c, d);
                    }
            }
            var mesh = new Mesh { name = "ChoppingBlock", subMeshCount = 2 };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, picture);
            mesh.SetTriangles(corners[0], 0);
            mesh.SetTriangles(corners[1], 1);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        // A triangle, turned to face the way its points do.
        private static void Add(List<int> corners, List<Vector3> points, List<Vector3> normals, int a, int b, int c)
        {
            Vector3 n = Vector3.Cross(points[b] - points[a], points[c] - points[a]);
            if (n.sqrMagnitude < 1e-14f) return;
            bool turned = Vector3.Dot(n, normals[a] + normals[b] + normals[c]) < 0f;
            corners.Add(a);
            corners.Add(turned ? c : b);
            corners.Add(turned ? b : c);
        }

        // A tree is not a pillar: it swells and draws in on its way round, and its bark stands out in ridges.
        private static Vector3 At(float turn, Vector2 line)
        {
            turn = Mathf.Repeat(turn, 1f);
            float round = 1f + 0.16f * (RingNoise.Layered(5.3f, turn * 5f, line.y * 2.5f, 5, 997) - 0.5f) + 0.05f * (RingNoise.At(9.1f, turn * 26f, line.y * 7f, 26, 997) - 0.5f);
            float worn = line.x < 0.9f ? 0.005f * (RingNoise.Layered(3.7f, turn * 6f, line.x * 5f, 6, 997) - 0.5f) : 0f;
            // Where the bark is gone, so is its thickness.
            float thin = Bark * Ramp(-0.02f, 0.02f, Chipped(turn) - (Height - line.y)) * Ramp(0.6f, 0.95f, line.x);
            float a = turn * 2f * Mathf.PI, off = Radius * line.x * round - thin;
            return new Vector3(Mathf.Cos(a) * off, line.y + (line.x > 0f ? worn : 0f), Mathf.Sin(a) * off);
        }

        // How thick the bark is, metres.
        private const float Bark = 0.011f;

        // How far down from the rim the bark has gone, metres, at a turn round the block (0..1): the axe slips off there.
        private static float Chipped(float turn) =>
            0.12f * Ramp(0.44f, 0.78f, RingNoise.Layered(44.7f, turn * 7f, 0.5f, 7, 997)) + 0.016f * RingNoise.Layered(51.2f, turn * 80f, 0.5f, 80, 997) - 0.006f;

        // ---- The pictures ----

        /// <summary>The bark at a point of its picture (once round, and from the foot up): long plates with deep furrows between them, moss at the foot, and grey wood where it has come away.</summary>
        private static (Color32 colour, Color32 mask, float height) BarkAt(float u, float v)
        {
            const int plates = 50, flakes = 74;
            const float tall = 0.115f, flake = 0.036f, around = 2f * Mathf.PI * Radius;
            float up = v * Height, sway = RingNoise.Layered(2.2f, u * 40f, up * 26f, 40, 997) - 0.5f, lean = RingNoise.At(7.7f, u * 9f, up * 8f, 9, 997) - 0.5f;
            float edge = RingNoise.Plates(u * plates + 0.8f * sway + 0.9f * lean, up / tall + 0.3f * sway, plates, tall * plates / around, 11, out float own);
            float split = RingNoise.Plates(u * flakes + 1.5f * sway, up / flake + 0.9f * sway, flakes, flake * flakes / around, 23, out float chip);
            float fine = RingNoise.Layered(14.1f, u * 330f, up * 210f, 330, 997), hairs = RingNoise.Layered(31.3f, u * 420f + 4f * sway, up * 16f, 420, 997), patch = RingNoise.Layered(20.5f, u * 6f, up * 6f, 6, 997);
            float plate = Ramp(0.02f, 0.24f, edge + 0.07f * (fine - 0.5f)), crack = (1f - Ramp(0f, 0.07f, split)) * plate;
            // It has come away in a patch or two, and round the rim, where the axe slips off.
            float ragged = 0.01f * (fine - 0.5f) + 0.012f * (1f - plate);
            float bare = Mathf.Max(Ramp(0.655f, 0.675f, patch + 1.2f * ragged), Ramp(-0.002f, 0.002f, Chipped(u) + ragged - (Height - up)));

            Vector3 colour = Vector3.Lerp(new Vector3(0.25f, 0.212f, 0.175f), new Vector3(0.4f, 0.36f, 0.31f), 0.45f * own + 0.2f * chip + 0.45f * hairs);
            colour = Vector3.Lerp(colour, new Vector3(0.47f, 0.46f, 0.4f), 0.45f * Ramp(0.5f, 0.72f, RingNoise.Layered(61.9f, u * 34f, up * 23f, 34, 997)) * plate);   // lichen
            colour = Vector3.Lerp(new Vector3(0.1f, 0.075f, 0.058f), colour, plate) * (0.82f + 0.36f * fine);
            colour = Vector3.Lerp(colour, new Vector3(0.13f, 0.1f, 0.08f), 0.4f * crack);
            float moss = Ramp(0.42f, 0.7f, RingNoise.Layered(26.7f, u * 13f, up * 10f, 13, 997)) * (1f - Ramp(0.03f, 0.24f, up)) * (0.45f + 0.55f * fine);
            colour = Vector3.Lerp(colour, new Vector3(0.23f, 0.25f, 0.125f), 0.8f * moss);

            Vector3 wood = Vector3.Lerp(new Vector3(0.27f, 0.225f, 0.18f), new Vector3(0.5f, 0.44f, 0.365f), hairs);
            wood = Vector3.Lerp(wood, new Vector3(0.4f, 0.385f, 0.35f), 0.5f * RingNoise.Layered(70.3f, u * 24f, up * 12f, 24, 997));
            float check = 1f - Ramp(0f, 0.05f, RingNoise.Plates(u * 46f + 0.4f * sway, up / 0.3f, 46, 0.3f * 46f / around, 37, out _));   // the cracks it dried in
            wood = Vector3.Lerp(wood, new Vector3(0.12f, 0.09f, 0.07f), 0.85f * check);
            // The broken edge of the bark throws a line of shadow on the wood beside it.
            colour = Vector3.Lerp(colour, wood, bare) * (1f - 0.55f * (1f - Mathf.Abs(2f * bare - 1f)));

            float high = Mathf.Lerp(0.0075f * plate * (0.8f + 0.2f * own) + 0.0016f * (fine - 0.5f) + 0.0012f * plate * (hairs - 0.5f) - 0.0009f * crack, 0.0014f * (hairs - 0.5f) - 0.003f * check, bare);
            float light = (1f - Mathf.Lerp(0.72f * (1f - plate) + 0.15f * crack, 0.5f * check, bare)) * (1f - 0.6f * (1f - Mathf.Abs(2f * bare - 1f)));
            return (Stored(colour), new Color32(0, Byte(light), 0, Byte(Mathf.Lerp(0.12f + 0.08f * fine, 0.22f, bare))), high);
        }

        // The cracks of a log that dried: from its heart to its rim, wider as they go.
        private static StrokeSheet Cracks()
        {
            var chance = new System.Random(1187);
            float Some(float from, float to) => Mathf.Lerp(from, to, (float)chance.NextDouble());
            var sheet = new StrokeSheet(1024, false);
            const int count = 7;
            for (int i = 0; i < count; i++)
            {
                float heading = (i + Some(-0.32f, 0.32f)) * 360f / count, wide = i % 3 == 0 ? 3.4f : Some(0.8f, 1.8f), from = Some(0f, 0.12f), to = i % 3 == 0 ? 0.5f : Some(0.2f, 0.47f);
                Vector2 at = Heart + Way(heading) * from;
                for (float gone = from; gone < to;)
                {
                    float step = Some(0.01f, 0.03f), share = gone / 0.5f;
                    heading += Some(-1.6f, 1.6f);
                    Vector2 next = Heart + Way(heading) * (gone + step);
                    sheet.Line(at, next, new Vector2(0.4f + wide * share, 0.4f + wide * (share + step * 2f)), new Vector2(0.75f + 0.25f * share, 1f));
                    at = next;
                    gone += step;
                }
            }
            return sheet;
        }

        // Where the axe came down: short straight cuts, most of them one way and near the middle, wide at the top and narrow below.
        private static StrokeSheet Cuts()
        {
            var chance = new System.Random(3301);
            float Some(float from, float to) => Mathf.Lerp(from, to, (float)chance.NextDouble());
            var sheet = new StrokeSheet(1024, false);
            for (int i = 0; i < 110; i++)
            {
                Vector2 middle = Vector2.one * 0.5f + Way(Some(0f, 360f)) * (0.38f * Mathf.Pow(Some(0f, 1f), 0.8f)), half = Way(Some(-34f, 34f) + (chance.NextDouble() < 0.22 ? 90f : 0f)) * Some(0.04f, 0.115f);
                float deep = Some(0.3f, 1f);
                for (int layer = 0; layer < 3; layer++)
                {
                    float wide = (1.2f + 3.6f * deep) * (1f - 0.34f * layer), dark = deep * (0.34f + 0.33f * layer);
                    sheet.Line(middle - half, middle, new Vector2(0.3f, wide), new Vector2(0.4f, 1f) * dark);
                    sheet.Line(middle, middle + half, new Vector2(wide, 0.3f), new Vector2(1f, 0.4f) * dark);
                }
            }
            return sheet;
        }

        // The heart of the tree in the picture of the top. It is seldom in the middle.
        private static readonly Vector2 Heart = new Vector2(0.545f, 0.475f);

        private static Vector2 Way(float degrees) => new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));

        /// <summary>The top at a point of its picture, whose edges the rim touches: rings, darker at the heart, weathered, with bark round the rim.</summary>
        private static (Color32 colour, Color32 mask, float height) GrainAt(float u, float v, float crack, float cut)
        {
            var p = new Vector2(u, v);
            float rim = (p - Vector2.one * 0.5f).magnitude * 2f;
            Vector2 off = p - Heart;
            float turn = Mathf.Repeat(Mathf.Atan2(off.y, off.x) / (2f * Mathf.PI), 1f);
            // Towards the rim the rings take the shape of the rim.
            float grown = Mathf.Lerp(off.magnitude * 2f, rim, Ramp(0.2f, 0.9f, rim));
            grown += 0.05f * (RingNoise.Layered(3.3f, turn * 5f, grown * 2f, 5, 997) - 0.5f);
            float years = grown * 46f + 3f * RingNoise.At(1.5f, 0f, grown * 13f, 997, 997), ring = years - Mathf.Floor(years);
            float late = Ramp(0.35f, 0.92f, ring) * (1f - Ramp(0.93f, 1f, ring)), rays = RingNoise.Layered(6.6f, turn * 240f, grown * 9f, 240, 997);
            float fine = RingNoise.Layered(12.8f, u * 260f, v * 260f, 997, 997), weather = RingNoise.Layered(17.4f, u * 7f, v * 7f, 997, 997);

            Vector3 colour = Vector3.Lerp(new Vector3(0.39f, 0.29f, 0.205f), new Vector3(0.53f, 0.44f, 0.325f), Ramp(0.5f, 0.74f, grown));
            // It stood in the rain: greyed, and dark in the middle, where the work is done.
            colour = Vector3.Lerp(colour, new Vector3(0.42f, 0.395f, 0.35f), 0.3f + 0.45f * Ramp(0.35f, 0.7f, weather));
            colour *= (1f - 0.34f * late) * (0.84f + 0.32f * rays) * (0.9f + 0.2f * fine) * (0.74f + 0.26f * Ramp(0.1f, 0.75f, rim + 0.5f * (weather - 0.5f)));
            // A cut is paler at its lips and dark in its depth.
            colour = Vector3.Lerp(colour, new Vector3(0.52f, 0.44f, 0.335f), 0.4f * Ramp(0.05f, 0.25f, cut));
            colour = Vector3.Lerp(colour, new Vector3(0.11f, 0.08f, 0.06f), Mathf.Clamp01(Ramp(0.16f, 0.6f, cut) + crack));
            // Where the axe has not knocked the bark off, its edge shows.
            float around = Mathf.Repeat(Mathf.Atan2(v - 0.5f, u - 0.5f) / (2f * Mathf.PI), 1f);
            float bark = Ramp(0.9f, 0.915f, rim + 0.05f * (fine - 0.5f)) * (1f - Ramp(0.012f, 0.02f, Chipped(around)));
            colour = Vector3.Lerp(colour, new Vector3(0.2f, 0.155f, 0.12f) * (0.6f + 0.8f * fine), bark);

            float high = -0.0007f * late + 0.0006f * (fine - 0.5f) - 0.006f * crack - 0.0045f * cut - 0.002f * bark;
            return (Stored(colour), new Color32(0, Byte(1f - 0.75f * crack - 0.45f * cut), 0, Byte(0.3f - 0.12f * weather - 0.1f * bark)), high);
        }
    }
}
