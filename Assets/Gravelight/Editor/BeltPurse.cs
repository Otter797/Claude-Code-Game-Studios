using System.Collections.Generic;
using System.Linq;
using Gravelight.Loot;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The purse on a sleeper's belt, made here in code: a bag of tanned leather full of coins, drawn shut by a cord that is wound round its neck, and
    /// hung by that cord from a ring in a strap that goes over the belt. It is made in pieces, for a cutpurse leaves some of them behind. The place
    /// where the ring hangs in the strap is at 0, the bag hangs down -Y, and +Z is away from the body. See <see cref="PurseRig"/> for how it is used.
    /// </summary>
    public static class BeltPurse
    {
        /// <summary>Where it is saved.</summary>
        public const string PrefabPath = MadeModel.Folder + "/belt_purse.prefab";

        private const string Stamp = "belt-purse-v1", PictureStamp = "belt-purse-picture-v1";
        private const string LeatherPath = "Assets/Gravelight/Materials/Purse_Leather.mat", StrapPath = "Assets/Gravelight/Materials/Purse_Strap.mat", Pictures = MadeModel.Folder + "/belt_purse";
        // The frill round its mouth, from the bottom of that up over its rim and down to its neck: how far out it reaches, and how far that is below the neck, metres. From there on it is as the rig says.
        private static readonly Vector2[] Frill =
        {
            new Vector2(0f, 0.001f), new Vector2(0.0075f, -0.001f), new Vector2(0.0145f, -0.01f), new Vector2(0.0215f, -0.0185f), new Vector2(0.0232f, -0.0192f), new Vector2(0.0238f, -0.018f), new Vector2(0.0185f, -0.0105f), new Vector2(0.012f, -0.0035f),
        };
        private static readonly Vector2[] Line = Frill.Concat(PurseRig.Outline).ToArray();
        // It is drawn into so many folds at its neck; they are gone where it is full. How deep they are there and in the frill, as shares of how far out it is, and where they end below the neck, metres.
        private const int Folds = 13;
        private const float FoldsDeep = 0.34f, FrillDeep = 0.42f, FoldsEnd = 0.068f;
        // How much a coin in it shows through the leather, and how large one is, metres.
        private const float CoinShows = 0.0017f, CoinWide = 0.0118f;
        // How large its picture is, texels, and how much of the leather that shows, metres.
        private const int Pixels = 1024;
        private const float Round = 0.26f;
        // The tooled band round it: from where to where below the neck, how wide its lines are, metres, and how many lozenges are in it.
        private const float BandFrom = 0.047f, BandTo = 0.0685f, LineWide = 0.0011f;
        private const int Lozenges = 12;
        // The cord, and the ring: how thick each is and how wide the ring is, from its middle to that of the wire, metres.
        private const float CordThick = 0.00125f, WireThick = 0.0015f, RingWide = 0.0105f;
        // The strap: how wide and how thick it is, and how high it goes over the belt, metres.
        private const float StrapWide = 0.021f, StrapThick = 0.0032f;

        private static float[] _far;
        private static readonly List<Vector2> Coins = new List<Vector2>();

        /// <summary>The purse, made when missing or out of date.</summary>
        public static GameObject Build(bool force = false)
        {
            Material leather = MadeSurface.Build(LeatherPath, Pictures, PictureStamp, At, Pixels, Pixels, new Vector2(Round, Far(Line.Length - 1)), TextureWrapMode.Repeat, squeezed: true);
            if (leather == null) return null;
            // The strap is of the same leather, dyed dark: a plain strip of that picture.
            Material strap = ModelMaterials.Copy(leather, StrapPath);
            ManorArt.Tint(strap, new Color(0.3f, 0.26f, 0.22f));
            ManorArt.Tint(leather, new Color(0.62f, 0.75f, 0.58f));   // by candlelight it would be as pale as the hands
            strap.SetTextureScale("_BaseColorMap", new Vector2(2.3f, 2f));   // it lies between the two seams
            strap.SetTextureOffset("_BaseColorMap", new Vector2(0.04f, 0.43f));
            EditorUtility.SetDirty(strap);
            Material cord = Step1GreyboxMenu.MaterialAsset("Purse_Cord", new Color(0.115f, 0.068f, 0.04f), 0f, 0.36f);
            Material brass = Step1GreyboxMenu.MaterialAsset("Purse_Brass", new Color(0.74f, 0.54f, 0.27f), 0.7f, 0.56f);
            if (MadeModel.IsMade(PrefabPath, Stamp, out GameObject made) && !force) return made;

            MadeModel.Part Part(string name, Mesh mesh, Material of) =>
                new MadeModel.Part(name, MadeModel.Save(mesh, MadeModel.Folder + "/belt_purse_" + name.ToLowerInvariant() + ".asset"), new[] { of }, Vector3.zero, Quaternion.identity, Vector3.one);
            return MadeModel.SavePrefab(PrefabPath, Stamp,
                Part(PurseRig.Strap, Strap(), strap), Part(PurseRig.Rivets, Rivets(), brass), Part(PurseRig.Ring, Ring(), brass), Part(PurseRig.Stub, Strands("Stub", Hanging(0.0235f, PurseRig.CutAt), true), cord),
                Part(PurseRig.Cords, Strands("Cords", Hanging(PurseRig.CutAt, PurseRig.NeckAt), false), cord), Part(PurseRig.Ends, Strands("Ends", Fallen(), false), cord),
                Part(PurseRig.Bag, Bag(), leather), Part(PurseRig.Wound, Wound(), cord));
        }

        // ------------------------------------------------------------------ the bag

        // How far along its line a point of that is, metres.
        private static float Far(int point)
        {
            if (_far == null)
            {
                _far = new float[Line.Length];
                for (int i = 1; i < _far.Length; i++) _far[i] = _far[i - 1] + (Line[i] - Line[i - 1]).magnitude;
            }
            return _far[point];
        }

        // How far out it reaches at a share of the way along its line, and how far below its neck that is, metres; as if it had no folds.
        private static Vector2 Along(float share)
        {
            float far = Mathf.Clamp01(share) * Far(Line.Length - 1);
            int i = 0;
            while (i < Line.Length - 2 && Far(i + 1) < far) i++;
            Vector2 a = Line[Mathf.Max(i - 1, 0)], b = Line[i], c = Line[i + 1], d = Line[Mathf.Min(i + 2, Line.Length - 1)];
            float t = Mathf.InverseLerp(Far(i), Far(i + 1), far), t2 = t * t, t3 = t2 * t;
            Vector2 p = 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2 + (3f * b - a - 3f * c + d) * t3);
            return new Vector2(Mathf.Max(0f, p.x), p.y);
        }

        // How far out of the bottom of a fold a place is, 0..1, at a share of the way round.
        private static float Fold(float round)
        {
            float a = 2f * Mathf.PI * round;
            return Mathf.Abs(Mathf.Cos(0.5f * (Folds * a + 1.1f * Mathf.Sin(2f * a + 0.7f) + 0.6f * Mathf.Sin(5f * a))));
        }

        // How deep the folds are at so far below the neck, as a share of how far out it is.
        private static float Deep(float below) => below < 0f ? Mathf.Lerp(FoldsDeep, FrillDeep, below / -0.018f) : FoldsDeep * Mathf.Pow(1f - Mathf.Clamp01(below / FoldsEnd), 1.6f);

        private static Vector3 Skin(float round, float along)
        {
            Vector2 p = Along(along);
            float a = 2f * Mathf.PI * round, side = Mathf.Cos(a), front = Mathf.Sin(a);
            float far = p.x * (1f - Deep(p.y) * (1f - Fold(round)));
            // Where the cords go up past it, the frill is pressed in.
            float pressed = 0f;
            foreach (float at in new[] { 0f, 0.5f, 1f }) pressed = Mathf.Max(pressed, Mathf.Exp(-Mathf.Pow((round - at) / 0.05f, 2f)));
            if (p.y < 0f) far *= 1f - 0.66f * pressed * Mathf.Clamp01(p.y / -0.01f);
            float full = Mathf.Clamp01(p.y / 0.045f);
            far *= 1f + 0.05f * (RingNoise.Layered(round * 5f, along * 5f, 3.3f, 64, 64) - 0.5f) * full * Mathf.Clamp01(8f * Mathf.Min(round, 1f - round));
            far += Shows(round, p.y) * Mathf.Clamp01(p.x / 0.02f);
            return new Vector3(side * far, -PurseRig.NeckAt - p.y, front * far * PurseRig.Flat(p.y, front > 0f));
        }

        // How much further out the leather is over the coins, metres.
        private static float Shows(float round, float below)
        {
            if (Coins.Count == 0)
            {
                var dice = new System.Random(8);
                for (int i = 0; i < 26; i++) Coins.Add(new Vector2((float)dice.NextDouble(), Mathf.Lerp(0.074f, 0.119f, (float)dice.NextDouble())));
            }
            float most = 0f;
            for (int i = 0; i < Coins.Count; i++)
            {
                float across = Mathf.Abs(Mathf.Repeat(round - Coins[i].x + 0.5f, 1f) - 0.5f) * 2f * Mathf.PI * 0.042f, down = below - Coins[i].y;
                float lies = 0.62f + 0.38f * Mathf.Abs(Mathf.Sin(i * 2.4f));   // most of them are seen aslant
                float off = new Vector2(across, down / lies).magnitude;
                most = Mathf.Max(most, CoinShows * (0.6f + 0.4f * Mathf.Sin(i * 1.7f)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.15f, off / CoinWide))));
            }
            return most;
        }

        private static Mesh Bag()
        {
            var pen = new MeshPen();
            pen.Skin(Skin, 104, 64);
            return pen.ToMesh("belt_purse_bag");
        }

        // The picture of its leather: across is the way round it, up is along its line.
        private static (Color32 colour, Color32 mask, float height) At(float u, float v)
        {
            const int Grain = 150;
            Vector2 p = Along(v);
            float below = p.y, across = (Mathf.Repeat(u + 0.25f, 0.5f) - 0.25f) * Round;   // metres from the seam at that side
            float clouds = RingNoise.Layered(2.7f, u * 7f, v * 6f, 7, 6), fine = RingNoise.Layered(8.1f, u * 60f, v * 46f, 60, 46);
            float cell = RingNoise.Plates(u * Grain, v * Grain * 0.77f, Grain, 1f, 40, out float own), pore = 1f - Mathf.Clamp01(cell * 5f);
            float deep = Deep(below) / FoldsDeep, valley = Mathf.Clamp01((1f - Fold(u)) * 1.25f) * Mathf.Clamp01(deep);
            float coins = below > 0f ? Shows(u, below) / CoinShows : 0f;
            float inside = v < Far(4) / Far(Line.Length - 1) ? 1f : 0f;

            Vector3 colour = Vector3.Lerp(new Vector3(0.5f, 0.315f, 0.15f), new Vector3(0.74f, 0.52f, 0.285f), clouds * 0.75f + fine * 0.25f);
            colour = Vector3.Lerp(colour, new Vector3(0.83f, 0.63f, 0.38f), 0.45f * coins * (0.5f + 0.5f * fine));   // rubbed light over the coins
            colour *= 0.9f + 0.16f * own;
            colour *= 1f - 0.16f * pore;
            colour = Vector3.Lerp(colour, new Vector3(0.17f, 0.095f, 0.05f), 0.8f * valley);
            float grime = MadeSurface.Ramp(0.108f, 0.127f, below + 0.012f * (clouds - 0.5f));
            colour = Vector3.Lerp(colour, new Vector3(0.24f, 0.145f, 0.08f), 0.6f * grime);
            float height = 0.00009f * Mathf.Clamp01(cell * 3f) + 0.00012f * fine, smooth = Mathf.Lerp(0.3f, 0.47f, 0.5f * clouds + 0.5f * coins) - 0.16f * valley - 0.1f * pore;

            // Pressed into it with a hot iron: two lines round it, and a row of lozenges between them, a dot in each.
            float middle = 0.5f * (BandFrom + BandTo), half = 0.5f * (BandTo - BandFrom), along = (Mathf.Repeat(u * Lozenges, 1f) - 0.5f) * Round / Lozenges;
            float lines = Mathf.Min(Mathf.Abs(below - BandFrom), Mathf.Abs(below - BandTo));
            if (Mathf.Abs(below - middle) < half)
            {
                float lozenge = Mathf.Abs(along) / (0.5f * Round / Lozenges) + Mathf.Abs(below - middle) / half;
                lines = Mathf.Min(lines, Mathf.Abs(lozenge - 0.86f) * half * 0.7f, Mathf.Max(0f, new Vector2(along, below - middle).magnitude - 0.0013f));
            }
            float pressed = below > 0f ? 1f - MadeSurface.Ramp(LineWide * 0.35f, LineWide * 0.85f, lines) : 0f;
            colour = Vector3.Lerp(colour, new Vector3(0.2f, 0.105f, 0.05f), 0.78f * pressed);
            height -= 0.0004f * pressed;

            // The seams at its sides, sewn with waxed thread.
            if (below > 0.004f)
            {
                float seam = 1f - MadeSurface.Ramp(0.0004f, 0.0011f, Mathf.Abs(across));
                colour = Vector3.Lerp(colour, new Vector3(0.12f, 0.07f, 0.04f), 0.85f * seam);
                height -= 0.0006f * seam;
                float stitch = (1f - MadeSurface.Ramp(0.0004f, 0.0007f, Mathf.Abs(Mathf.Abs(across) - 0.0026f))) * (Mathf.Repeat(below / 0.0052f, 1f) < 0.62f ? 1f : 0f);
                colour = Vector3.Lerp(colour, new Vector3(0.68f, 0.58f, 0.42f), 0.9f * stitch);
                height += 0.0004f * stitch;
            }
            colour *= 1f - 0.72f * inside;
            return (MadeSurface.Stored(colour), new Color32(0, MadeSurface.Byte((1f - 0.6f * valley) * (1f - 0.7f * inside)), 0, MadeSurface.Byte(smooth * (1f - 0.5f * inside))), height);
        }

        // ------------------------------------------------------------------ what it hangs by

        // The two strands of its cord between these places under the ring: they go straight from its neck to the ring.
        private static Vector3[][] Hanging(float from, float to)
        {
            const float top = 0.0225f;
            var strands = new Vector3[2][];
            for (int k = 0; k < 2; k++)
            {
                float side = k == 0 ? -1f : 1f;
                Vector3 up = new Vector3(side * 0.0021f, -top, 0.0006f), down = new Vector3(side * 0.0108f, -PurseRig.NeckAt, 0.0008f);
                strands[k] = new[] { Vector3.Lerp(up, down, Mathf.InverseLerp(top, PurseRig.NeckAt, from)), Vector3.Lerp(up, down, Mathf.InverseLerp(top, PurseRig.NeckAt, 0.5f * (from + to))), Vector3.Lerp(up, down, Mathf.InverseLerp(top, PurseRig.NeckAt, to)) };
            }
            return strands;
        }

        // The same once they are cut: they lie over the bag as they fell.
        private static Vector3[][] Fallen()
        {
            float neck = -PurseRig.NeckAt;
            return new[]
            {
                new[] { new Vector3(-0.0108f, neck, 0.0008f), new Vector3(-0.016f, neck + 0.009f, 0.004f), new Vector3(-0.0245f, neck + 0.008f, 0.0085f), new Vector3(-0.031f, neck - 0.006f, 0.0135f), new Vector3(-0.033f, neck - 0.026f, 0.021f), new Vector3(-0.0295f, neck - 0.046f, 0.0305f), new Vector3(-0.0265f, neck - 0.062f, 0.0335f) },
                new[] { new Vector3(0.0108f, neck, 0.0008f), new Vector3(0.0155f, neck + 0.0075f, 0.007f), new Vector3(0.0205f, neck + 0.004f, 0.0155f), new Vector3(0.02f, neck - 0.014f, 0.0215f), new Vector3(0.0135f, neck - 0.034f, 0.0295f), new Vector3(0.0125f, neck - 0.053f, 0.036f), new Vector3(0.017f, neck - 0.069f, 0.0365f) },
            };
        }

        // Plaited: every few millimetres a little thicker. A knot holds the ring.
        private static Mesh Strands(string name, Vector3[][] strands, bool knot)
        {
            const float step = 0.0011f;
            var pen = new MeshPen();
            foreach (Vector3[] strand in strands)
            {
                var path = new List<Vector3>();
                var thick = new List<float>();
                float length = 0f;
                for (int i = 0; i + 1 < strand.Length; i++)
                {
                    Vector3 a = strand[Mathf.Max(i - 1, 0)], b = strand[i], c = strand[i + 1], d = strand[Mathf.Min(i + 2, strand.Length - 1)];
                    int steps = Mathf.Max(1, Mathf.CeilToInt((c - b).magnitude / step));
                    for (int s = i == 0 ? 0 : 1; s <= steps; s++)
                    {
                        float t = s / (float)steps, t2 = t * t, t3 = t2 * t;
                        Vector3 p = 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2 + (3f * b - a - 3f * c + d) * t3);
                        if (path.Count > 0) length += (p - path[path.Count - 1]).magnitude;
                        path.Add(p);
                        thick.Add(CordThick * (1f + 0.13f * Mathf.Sin(length / 0.0036f * 2f * Mathf.PI)));
                    }
                }
                pen.Tube(path, thick, 8);
                for (int end = 0; end < 2; end++)
                {
                    int at = end == 0 ? 0 : path.Count - 1, next = end == 0 ? 1 : path.Count - 2;
                    Vector3 out_ = (path[at] - path[next]).normalized;
                    pen.Rod(path[at] - out_ * 0.0004f, path[at] + out_ * 0.0003f, thick[at], 0.0001f, 8);
                }
            }
            if (knot)
            {
                // Round the ring's lowest place and back through itself.
                var path = new List<Vector3>();
                const int Steps = 72;
                for (int i = 0; i <= Steps; i++)
                {
                    float t = i / (float)Steps, a = 2f * Mathf.PI * (0.25f + 3f * t);
                    path.Add(new Vector3(Mathf.Lerp(-0.0042f, 0.0042f, t), -2f * RingWide - 0.0002f + 0.0029f * Mathf.Sin(a), 0.0029f * Mathf.Cos(a)));
                }
                pen.Tube(path, System.Array.ConvertAll(path.ToArray(), _ => CordThick * 1.05f), 8);
            }
            return pen.ToMesh("belt_purse_" + name.ToLowerInvariant());
        }

        // Three turns round its neck, and the knot that holds them.
        private static Mesh Wound()
        {
            var pen = new MeshPen();
            var path = new List<Vector3>();
            const int Steps = 120;
            for (int i = 0; i <= Steps; i++)
            {
                float t = i / (float)Steps, a = 2f * Mathf.PI * (0.02f + 3f * t);
                path.Add(new Vector3(Mathf.Cos(a) * 0.0112f, -PurseRig.NeckAt + Mathf.Lerp(0.0032f, -0.0032f, t), Mathf.Sin(a) * 0.0112f));
            }
            pen.Tube(path, System.Array.ConvertAll(path.ToArray(), _ => CordThick * 1.08f), 8);
            path.Clear();
            for (int i = 0; i <= 40; i++)
            {
                float t = i / 40f, a = 2f * Mathf.PI * 2f * t;
                path.Add(new Vector3(0.0028f * Mathf.Cos(a), -PurseRig.NeckAt + Mathf.Lerp(0.0042f, -0.0042f, t), 0.0132f + 0.0021f * Mathf.Sin(a)));
            }
            pen.Tube(path, System.Array.ConvertAll(path.ToArray(), _ => CordThick * 1.1f), 8);
            return pen.ToMesh("belt_purse_wound");
        }

        private static Mesh Ring()
        {
            var pen = new MeshPen();
            var path = new List<Vector3>();
            const int Steps = 48;
            for (int i = 0; i <= Steps; i++)
            {
                float a = 2f * Mathf.PI * i / Steps;
                path.Add(new Vector3(Mathf.Sin(a) * RingWide, -RingWide + Mathf.Cos(a) * RingWide, 0f));
            }
            pen.Tube(path, System.Array.ConvertAll(path.ToArray(), _ => WireThick), 12);
            return pen.ToMesh("belt_purse_ring");
        }

        // It comes over the top of the belt from behind it, down its outside, through the ring and up again on its inside.
        private static Mesh Strap()
        {
            var pen = new MeshPen();
            float r = WireThick + 0.5f * StrapThick;
            var path = new List<Vector3>();
            // From inside the ring's bend it goes round the wire to the front, and up.
            path.Add(new Vector3(0f, 0.02f, -r));
            path.Add(new Vector3(0f, 0.008f, -r));
            for (int i = 0; i <= 8; i++)
            {
                float a = Mathf.PI * i / 8f;
                path.Add(new Vector3(0f, -Mathf.Sin(a) * r, -Mathf.Cos(a) * r));
            }
            path.Add(new Vector3(0f, 0.012f, r));
            path.Add(new Vector3(0f, 0.024f, r * 0.75f));
            path.Add(new Vector3(0f, 0.07f, r * 0.6f));
            float top = PurseRig.StrapHigh;
            path.Add(new Vector3(0f, top - 0.012f, r * 0.55f));
            path.Add(new Vector3(0f, top - 0.004f, 0f));
            path.Add(new Vector3(0f, top, -0.007f));
            path.Add(new Vector3(0f, top - 0.001f, -0.018f));
            pen.Bar(path, Vector3.right, StrapThick, StrapWide, 0.0008f);
            return pen.ToMesh("belt_purse_strap");
        }

        private static Mesh Rivets()
        {
            var pen = new MeshPen();
            foreach (float side in new[] { -0.0055f, 0.0055f })
                pen.Turned(Vector3.zero, new[] { new Vector2(0.0031f, 0f), new Vector2(0.0029f, 0.0009f), new Vector2(0.0019f, 0.0017f), new Vector2(0f, 0.002f) }, 16);
            Mesh both = pen.ToMesh("belt_purse_rivets");
            // The pen turns upright things: these are laid down on the strap, one beside the other.
            Vector3[] points = both.vertices, facing = both.normals;
            Quaternion lies = Quaternion.Euler(90f, 0f, 0f);
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 to = new Vector3(i < points.Length / 2 ? -0.0055f : 0.0055f, 0.0165f, WireThick + StrapThick - 0.0012f);
                points[i] = lies * points[i] + to;
                facing[i] = lies * facing[i];
            }
            both.vertices = points;
            both.normals = facing;
            both.RecalculateBounds();
            both.RecalculateTangents();
            return both;
        }
    }
}
