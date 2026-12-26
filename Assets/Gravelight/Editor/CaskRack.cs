using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The smugglers' store of wine, made entirely here: great casks that lie on two beams with their heads to the front, three
    /// below and two in the hollows over them, those below with a tap. Each is built as a cooper does it: bent staves, iron hoops
    /// that hold them, and a head of boards let in at either end. The stack's back is at z = 0, and it stands on y = 0.
    /// </summary>
    public static class CaskRack
    {
        /// <summary>The stack's id in the decor catalogue.</summary>
        public const string Id = Gravelight.Game.UndercityDecor.Pieces.Casks;
        /// <summary>A cask: how long it is, how thick at its belly and at its ends (from its middle), metres.</summary>
        public const float Length = 1.04f, Belly = 0.4f, End = 0.325f;
        /// <summary>How many staves it has.</summary>
        public const int Staves = 22;

        /// <summary>Where it is saved.</summary>
        public const string PrefabPath = MadeModel.Folder + "/cask_rack.prefab";
        // Raised whenever the shape below changes, so that it is made again.
        private const string Stamp = "cask-rack-v1";
        // The beams they lie on, the air between two casks, and how far their heads are let in.
        private const float Beam = 0.13f, Apart = 0.012f, Let = 0.034f, StaveThick = 0.024f;
        private const float BeamsApart = 0.56f;
        private const int Rows = 8;

        /// <summary>The stack, made when missing or out of date. Null outside HDRP.</summary>
        public static GameObject Build(bool force = false)
        {
            Material iron = JawTrap.Iron(), oak = OakFurniture.LitAt("Assets/Gravelight/Materials/Decor/Cask_Oak.mat");
            if (iron == null || oak == null) return null;
            ManorArt.Oak(oak, new Color(0.86f, 0.7f, 0.55f));   // dark with cellar damp and spilt wine
            if (!force && MadeModel.IsMade(PrefabPath, Stamp, out GameObject made)) return made;
            MeshPen wood = new MeshPen(), hoops = new MeshPen();
            int cask = 0;
            foreach (Vector2 at in Places()) Cask(wood, hoops, new Vector3(at.x, at.y, Length * 0.5f + 0.02f * RingNoise.At(cask * 5f, 3.5f, 54.5f, 997, 997)), cask++, at.y < 1f);
            Cradle(wood);
            MadeModel.Part Of(string name, MeshPen pen, Material material) =>
                new MadeModel.Part(name, MadeModel.Save(pen.ToMesh(Id + "_" + name), $"{MadeModel.Folder}/cask_rack_{name.ToLowerInvariant()}.asset"), new[] { material }, Vector3.zero, Quaternion.identity, Vector3.one);
            return MadeModel.SavePrefab(PrefabPath, Stamp, Of("Wood", wood, oak), Of("Hoops", hoops, iron));
        }

        /// <summary>Where the middles of the casks are, across and up: three on the beams, and two that lie on those.</summary>
        public static Vector2[] Places()
        {
            const float between = Belly * 2f + Apart;
            // The lower ones lie on the beams with what is thinner than their bellies, which hang between; those over them belly on belly.
            const float touch = Belly * 2f + 0.003f;
            float low = Beam + Thick(BeamsApart * 0.5f), high = low + Mathf.Sqrt(touch * touch - between * between * 0.25f);
            return new[] { new Vector2(-between, low), new Vector2(0f, low), new Vector2(between, low), new Vector2(-between * 0.5f, high), new Vector2(between * 0.5f, high) };
        }

        private static float Chance(int cask, int part, int what) => RingNoise.At(cask * 5f + 0.5f, part * 3f + 0.5f, 60.5f + what * 7f, 997, 997);

        // How thick a cask is, this far from its middle: its staves are bent.
        private static float Thick(float along) => Mathf.Lerp(Belly, End, Mathf.Pow(Mathf.Abs(along) * 2f / Length, 2f));

        private static void Cask(MeshPen wood, MeshPen hoops, Vector3 at, int cask, bool tap)
        {
            const float step = 2f * Mathf.PI / Staves, half = Length * 0.5f;
            float spin = Chance(cask, 0, 9) * step;
            Vector3 Way(float a) => new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            float Along(int row) => (row / (float)Rows * 2f - 1f) * half;
            for (int s = 0; s < Staves; s++)
            {
                wood.PictureFrom = new Vector2(4f * Chance(cask, s, 1), 4f * Chance(cask, s, 2));
                float from = spin + s * step, to = from + step, worn = 0.06f * step, proud = 0.0025f * Chance(cask, s, 3);   // none is quite flush with the next
                // Across a stave: down in the joint, up on it, and down in the next joint.
                (float angle, float sunk)[] across = { (from, 0.005f), (from + worn, 0f), (to - worn, 0f), (to, 0.005f) };
                for (int r = 0; r < Rows; r++)
                    for (int c = 0; c < 3; c++)
                    {
                        (Vector3, Vector3, Vector2) Corner(int row, int k)
                        {
                            float z = Along(row), thick = Thick(z) + proud - across[k].sunk, slope = (Thick(z + 0.01f) - Thick(z - 0.01f)) / 0.02f;
                            Vector3 facing = Way((from + to) * 0.5f) + Vector3.back * slope;
                            if (c != 1) facing += Way(from + Mathf.PI * 0.5f) * (c == 0 ? -0.7f : 0.7f);
                            return (at + Way(across[k].angle) * thick + Vector3.forward * z, facing, new Vector2(z, thick * (across[k].angle - from)));
                        }
                        wood.Quad(Corner(r, c), Corner(r, c + 1), Corner(r + 1, c + 1), Corner(r + 1, c));
                    }
                // Its ends, and inside them as far as the head.
                foreach (float end in new[] { -1f, 1f })
                {
                    float outer = End - 0.002f, inner = End - StaveThick;
                    Vector3 z = Vector3.forward * (end * half), let = Vector3.forward * (end * (half - Let));
                    wood.Face(Vector3.forward * end, at + Way(from) * outer + z, at + Way(to) * outer + z, at + Way(to) * inner + z, at + Way(from) * inner + z);
                    wood.Face(-Way((from + to) * 0.5f), at + Way(from) * inner + z, at + Way(to) * inner + z, at + Way(to) * inner + let, at + Way(from) * inner + let);
                }
            }
            foreach (float end in new[] { -1f, 1f }) Head(wood, at + Vector3.forward * (end * (half - Let)), end, cask);
            foreach (float z in new[] { 0.475f, 0.37f, 0.215f })
                foreach (float end in new[] { -1f, 1f }) Hoop(hoops, at, end * z * Length, z > 0.4f ? 0.045f : 0.036f, cask);
            if (!tap) return;
            // The tap, low in the front head: a turned peg with a key across it.
            Vector3 mouth = at + new Vector3(0f, -End + 0.105f, half - Let);
            wood.PictureFrom = new Vector2(1.7f, 0.3f * cask);
            wood.Rod(mouth, mouth + Vector3.forward * 0.13f, 0.017f, 0.003f, 10);
            wood.Rod(mouth + new Vector3(0f, -0.004f, 0.085f), mouth + new Vector3(0f, 0.06f, 0.085f), 0.009f, 0.002f, 8);
            wood.Rod(mouth + new Vector3(-0.032f, 0.06f, 0.085f), mouth + new Vector3(0.032f, 0.06f, 0.085f), 0.009f, 0.002f, 8);
        }

        // A head of five boards, each cut to the round, with a dark line between two of them.
        private static void Head(MeshPen pen, Vector3 at, float end, int cask)
        {
            const float round = End - StaveThick + 0.002f;
            const int boards = 5;
            float slant = 40f * (Chance(cask, 0, 5) - 0.5f) * Mathf.Deg2Rad;
            Vector3 right = new Vector3(Mathf.Cos(slant), Mathf.Sin(slant), 0f), up = new Vector3(-right.y, right.x, 0f);
            for (int b = 0; b < boards; b++)
            {
                float low = Mathf.Lerp(-round, round, (float)b / boards) + (b > 0 ? 0.002f : 0f), high = Mathf.Lerp(-round, round, (b + 1f) / boards) - (b < boards - 1 ? 0.002f : 0f);
                pen.PictureFrom = new Vector2(3f * Chance(cask, b, 6), 3f * Chance(cask, b + (end > 0f ? 0 : 9), 7));
                // Its longer edge first, so that the grain runs along the board; then round by the one end, the shorter edge and the other end.
                (float longer, float shorter) = Mathf.Abs(low) < Mathf.Abs(high) ? (low, high) : (high, low);
                var outline = new List<Vector3>();
                void Add(float y, float side)
                {
                    Vector3 p = at + right * (side * Mathf.Sqrt(Mathf.Max(0f, round * round - y * y))) + up * y;
                    if (outline.Count == 0 || (outline[outline.Count - 1] - p).magnitude > 0.002f) outline.Add(p);
                }
                Add(longer, -1f);
                for (int i = 0; i <= 4; i++) Add(Mathf.Lerp(longer, shorter, i / 4f), 1f);
                for (int i = 0; i < 4; i++) Add(Mathf.Lerp(shorter, longer, i / 4f), -1f);
                pen.Face(Vector3.forward * end, outline.ToArray());
            }
            var ring = new Vector3[Staves];
            for (int i = 0; i < Staves; i++) ring[i] = at - Vector3.forward * (end * 0.006f) + new Vector3(Mathf.Cos(i * 2f * Mathf.PI / Staves), Mathf.Sin(i * 2f * Mathf.PI / Staves), 0f) * round;
            pen.Face(Vector3.forward * end, ring);
        }

        // An iron band round the cask, laid along the slope of its staves.
        private static void Hoop(MeshPen pen, Vector3 at, float along, float wide, int cask)
        {
            const float thick = 0.0035f;
            const int around = Staves * 2;
            pen.PictureFrom = new Vector2(Chance(cask, (int)(along * 100f) + 60, 8), 0.37f);
            float back = along - wide * 0.5f, front = along + wide * 0.5f, low = Thick(back) + 0.003f, high = Thick(front) + 0.003f;
            var line = new[] { (z: back, r: low - 0.008f), (z: back, r: low + thick), (z: front, r: high + thick), (z: front, r: high - 0.008f) };
            for (int i = 0; i < around; i++)
                for (int k = 0; k < 3; k++)
                {
                    Vector2 way = new Vector2(line[k + 1].z - line[k].z, line[k + 1].r - line[k].r), off = new Vector2(-way.y, way.x).normalized;   // along the cask, and out from it
                    (Vector3, Vector3, Vector2) Corner(int turn, int p)
                    {
                        float a = 2f * Mathf.PI * turn / around;
                        var out_ = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                        return (at + out_ * line[p].r + Vector3.forward * line[p].z, out_ * off.y + Vector3.forward * off.x, new Vector2(line[p].z + line[p].r, a * high));
                    }
                    pen.Quad(Corner(i, k), Corner(i + 1, k), Corner(i + 1, k + 1), Corner(i, k + 1));
                }
        }

        // Two beams across, and on them blocks that keep the casks from rolling.
        private static void Cradle(MeshPen pen)
        {
            float half = Belly * 3f + Apart + 0.03f;
            Vector2[] places = Places();
            for (int i = 0; i < 2; i++)
            {
                float z = Length * 0.5f + (i - 0.5f) * BeamsApart;
                pen.PictureFrom = new Vector2(0.4f + 1.3f * i, 0.9f * i);
                pen.Bar(new[] { new Vector3(-half, Beam * 0.5f, z), new Vector3(half, Beam * 0.5f, z) }, Vector3.up, Beam, Beam, 0.007f);
                float thick = Thick(z - Length * 0.5f);
                foreach (float x in new[] { places[0].x - 0.27f, places[0].x + 0.27f, -0.27f, 0.27f, places[2].x - 0.27f, places[2].x + 0.27f })
                {
                    // A wedge with its slope to the cask: from the beam up to where it touches.
                    float middle = Mathf.Abs(x) < 0.3f ? 0f : x < 0f ? places[0].x : places[2].x, side = Mathf.Sign(x - middle);
                    float Under(float off) => places[0].y - Mathf.Sqrt(Mathf.Max(0f, thick * thick - off * off));
                    pen.PictureFrom = new Vector2(0.21f + 1.7f * i, x);
                    const float inner = 0.17f, outer = 0.33f;
                    const int parts = 4;
                    Vector3 deep = Vector3.forward * 0.045f;
                    Vector3 On(int part, bool top)
                    {
                        float off = Mathf.Lerp(inner, outer, (float)part / parts);
                        return new Vector3(middle + side * off, top ? Under(off) - 0.0015f : Beam - 0.002f, z);
                    }
                    for (int p = 0; p < parts; p++)
                    {
                        Vector3 a = On(p, false), b = On(p + 1, false), c = On(p + 1, true), d = On(p, true);
                        pen.Face(Vector3.forward, a + deep, b + deep, c + deep, d + deep);
                        pen.Face(Vector3.back, a - deep, b - deep, c - deep, d - deep);
                        pen.Face(new Vector3(-side * 0.5f, 1f, 0f), d - deep, d + deep, c + deep, c - deep);
                    }
                    pen.Face(new Vector3(side, 0f, 0f), On(parts, false) - deep, On(parts, false) + deep, On(parts, true) + deep, On(parts, true) - deep);
                    pen.Face(new Vector3(-side, 0f, 0f), On(0, false) - deep, On(0, false) + deep, On(0, true) + deep, On(0, true) - deep);
                }
            }
        }
    }
}
