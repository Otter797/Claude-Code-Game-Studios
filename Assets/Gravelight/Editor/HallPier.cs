using System.Collections.Generic;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// What carries the Great Hall's girders: an eight-sided pier of dressed stone, made entirely here. A square foot, a moulded
    /// base, courses of stones whose joints fall over the middles of those below, and a moulded head as wide as the foot. (They
    /// were plain blocks in the boards of an old door.) It stands on y = 0.
    /// </summary>
    public static class HallPier
    {
        /// <summary>How wide it is at its foot and at its head, and how high, metres.</summary>
        public const float Width = 1.2f, Height = 3.72f;
        /// <summary>How high its square foot is, and how wide the shaft is between two of its sides, metres.</summary>
        public const float FootHeight = 0.34f, ShaftWidth = 1f;

        /// <summary>Where it is saved.</summary>
        public const string PrefabPath = MadeModel.Folder + "/hall_pier.prefab";
        private const string MeshPath = MadeModel.Folder + "/hall_pier_mesh.asset";
        // Raised whenever the shape below changes, so that it is made again.
        private const string Stamp = "hall-pier-v1";

        private const int Sides = 8;
        private const float ShaftFoot = 0.62f, ShaftHead = 3.12f;
        private const int Courses = 7;
        // The joints: how deep, and how much of a stone's edge is worn into them; how far out of line a stone may stand; how much of
        // the corners between two sides is worn off. Metres.
        private const float JointDeep = 0.009f, JointWide = 0.011f, Uneven = 0.0025f, Arris = 0.013f;

        /// <summary>The pier, made when missing or out of date. Null without the stone it is made of.</summary>
        public static GameObject Build(bool force = false)
        {
            Material stone = StoneAltar.Stone();
            if (stone == null) return null;
            if (MadeModel.IsMade(PrefabPath, Stamp, out GameObject made) && !force) return made;
            return MadeModel.SavePrefab(PrefabPath, "Pier", MadeModel.Save(Shape(), MeshPath), new[] { stone }, Quaternion.identity, Vector3.one, Stamp);
        }

        /// <summary>The pier's mesh.</summary>
        public static Mesh Shape()
        {
            var pen = new MeshPen();
            const float half = Width * 0.5f, shaft = ShaftWidth * 0.5f;
            Course(pen, 4, half, 0f, FootHeight, 0);
            Broach(pen, half, FootHeight, 0.565f, 0.44f);

            var up = new Vector2(0f, 1f);
            var down = new Vector2(0f, -1f);
            var outward = new Vector2(1f, 0f);
            Vector2 At(float off, float high) => new Vector2(off, high);
            // The base: a thick roll, a hollow and a thin roll.
            Moulding(pen, 1, Flat(At(0.565f, 0.44f), At(0.565f, 0.47f), outward), Flat(At(0.565f, 0.47f), At(0.535f, 0.47f), up),
                Round(At(0.535f, 0.505f), 0.035f, -90f, 90f), Flat(At(0.535f, 0.54f), At(0.535f, 0.55f), outward), Hollow(At(0.535f, 0.58f), 0.03f, 0.03f, -90f, -180f),
                Round(At(0.505f, 0.6f), 0.02f, -90f, 90f), Flat(At(0.505f, ShaftFoot), At(shaft - JointDeep, ShaftFoot), up));
            for (int i = 0; i < Courses; i++)
                Course(pen, Sides, shaft, Mathf.Lerp(ShaftFoot, ShaftHead, (float)i / Courses), Mathf.Lerp(ShaftFoot, ShaftHead, (i + 1f) / Courses), i + 1);
            // The head: a roll, a bell that opens upward, a roll, and a block with its upper edge cut back.
            Moulding(pen, 2, Flat(At(shaft - JointDeep, ShaftHead), At(shaft, ShaftHead), down), Round(At(shaft, 3.145f), 0.025f, -90f, 90f),
                Hollow(At(0.575f, 3.17f), 0.075f, 0.25f, 180f, 90f), Flat(At(0.575f, 3.42f), At(0.588f, 3.42f), down), Flat(At(0.588f, 3.42f), At(0.588f, 3.45f), outward), Flat(At(0.588f, 3.45f), At(0.57f, 3.45f), up),
                Round(At(0.57f, 3.48f), 0.03f, -90f, 90f), Flat(At(0.57f, 3.51f), At(0.578f, 3.51f), down), Hollow(At(half, 3.51f), half - 0.578f, 0.03f, 180f, 90f),
                Flat(At(half, 3.54f), At(half, 3.69f), outward), Flat(At(half, 3.69f), At(half - 0.03f, Height), new Vector2(1f, 1f).normalized));
            pen.PictureFrom = new Vector2(0.4f, 0.1f);
            var top = new Vector3[Sides];
            for (int i = 0; i < Sides; i++) top[i] = Corner(Sides, i, half - 0.03f, Height);
            pen.Face(Vector3.up, top);
            return pen.ToMesh("HallPier");
        }

        // The way a side faces, and the way to its right as one looks at it from outside the pier... counted round.
        private static Vector3 Facing(int sides, int side) => Quaternion.Euler(0f, 360f * side / sides, 0f) * Vector3.forward;

        // The corner after a side, where it meets the next.
        private static Vector3 Corner(int sides, int side, float off, float high)
        {
            Vector3 facing = Facing(sides, side);
            return facing * off + Vector3.Cross(Vector3.up, facing) * (off * Mathf.Tan(Mathf.PI / sides)) + Vector3.up * high;
        }

        // A number for something of a stone, 0..1.
        private static float Chance(int course, int stone, int what) => RingNoise.At(course * 3f, stone * 5f, what * 7f, 997, 997);

        /// <summary>
        /// One course: four stones that go round as many corners as there are, and meet in the middles of sides; in the next course
        /// those middles are the sides between.
        /// </summary>
        private static void Course(MeshPen pen, int sides, float off, float low, float high, int number)
        {
            int corners = sides / 4;
            for (int stone = 0; stone < 4; stone++)
            {
                pen.PictureFrom = new Vector2(Chance(number, stone, 1), Chance(number, stone, 2));   // each shows its own patch of the stone's picture
                float o = off + (Chance(number, stone, 3) - 0.5f) * 2f * Uneven, half = o * Mathf.Tan(Mathf.PI / sides);
                int first = stone * corners + number % corners;
                // Round the stone: which side a place is on, how far from that side's middle, and how deep.
                var round = new List<(int side, float along, float deep)> { (first, 0f, JointDeep), (first, JointWide, 0f) };
                for (int c = 0; c < corners; c++)
                {
                    round.Add((first + c, half - Arris, 0f));
                    round.Add((first + c + 1, Arris - half, 0f));
                }
                round.Add((first + corners, -JointWide, 0f));
                round.Add((first + corners, 0f, JointDeep));
                var rows = new[] { (low, JointDeep), (low + JointWide, 0f), (high - JointWide, 0f), (high, JointDeep) };

                Vector3 Place((int side, float along, float deep) at, (float high, float deep) row)
                {
                    Vector3 facing = Facing(sides, at.side);
                    return facing * (o - Mathf.Max(at.deep, row.deep)) + Vector3.Cross(Vector3.up, facing) * at.along + Vector3.up * row.high;
                }
                for (int i = 0; i + 1 < round.Count; i++)
                    for (int r = 0; r + 1 < rows.Length; r++)
                        pen.Face(Facing(sides, round[i].side) + Facing(sides, round[i + 1].side), Place(round[i], rows[r]), Place(round[i + 1], rows[r]), Place(round[i + 1], rows[r + 1]), Place(round[i], rows[r + 1]));
            }
        }

        // From the top of the square foot in to the eight sides over it: a slope on each side, and one on each corner.
        private static void Broach(MeshPen pen, float half, float low, float off, float high)
        {
            pen.PictureFrom = new Vector2(0.21f, 0.63f);
            half -= JointDeep;
            for (int i = 0; i < 4; i++)
            {
                Vector3 facing = Facing(4, i), corner = Corner(4, i, half, low);
                pen.Face(facing + Vector3.up, Corner(4, i + 3, half, low), corner, Corner(8, i * 2, off, high), Corner(8, i * 2 + 7, off, high));
                pen.Face(facing + Facing(4, i + 1) + Vector3.up, corner, Corner(8, i * 2, off, high), Corner(8, i * 2 + 1, off, high));
            }
        }

        // ---- Mouldings: lines followed round the eight sides. A point of one is (how far out, how high), and faces the way it says. ----

        private static List<(Vector2 at, Vector2 facing)> Flat(Vector2 from, Vector2 to, Vector2 facing) => new List<(Vector2, Vector2)> { (from, facing), (to, facing) };

        // A roll about a middle, from one angle to another (0 = outward, 90 = up).
        private static List<(Vector2 at, Vector2 facing)> Round(Vector2 middle, float radius, float from, float to)
        {
            var line = new List<(Vector2, Vector2)>();
            const int parts = 7;
            for (int i = 0; i <= parts; i++)
            {
                float a = Mathf.Lerp(from, to, (float)i / parts) * Mathf.Deg2Rad;
                var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                line.Add((middle + way * radius, way));
            }
            return line;
        }

        // The same hollowed out, wider one way than the other: it faces its middle.
        private static List<(Vector2 at, Vector2 facing)> Hollow(Vector2 middle, float wide, float high, float from, float to)
        {
            var line = new List<(Vector2, Vector2)>();
            const int parts = 7;
            for (int i = 0; i <= parts; i++)
            {
                float a = Mathf.Lerp(from, to, (float)i / parts) * Mathf.Deg2Rad;
                line.Add((middle + new Vector2(Mathf.Cos(a) * wide, Mathf.Sin(a) * high), -new Vector2(Mathf.Cos(a) / wide, Mathf.Sin(a) / high).normalized));
            }
            return line;
        }

        private static void Moulding(MeshPen pen, int which, params List<(Vector2 at, Vector2 facing)>[] lines)
        {
            float length = 0f;
            foreach (List<(Vector2 at, Vector2 facing)> line in lines)
                for (int k = 0; k + 1 < line.Count; k++)
                {
                    (Vector2 at, Vector2 facing) a = line[k], b = line[k + 1];
                    float next = length + (b.at - a.at).magnitude;
                    for (int side = 0; side < Sides; side++)
                    {
                        Vector3 facing = Facing(Sides, side);
                        Vector3 Way(Vector2 n) => facing * n.x + Vector3.up * n.y;
                        // Every side has its own patch of the picture, and it runs on up the moulding.
                        pen.PictureFrom = new Vector2(Chance(which, side, 5), Chance(which, side, 6));
                        float wideA = a.at.x * Mathf.Tan(Mathf.PI / Sides), wideB = b.at.x * Mathf.Tan(Mathf.PI / Sides);
                        pen.Quad((Corner(Sides, side + Sides - 1, a.at.x, a.at.y), Way(a.facing), new Vector2(-wideA, length)), (Corner(Sides, side, a.at.x, a.at.y), Way(a.facing), new Vector2(wideA, length)),
                            (Corner(Sides, side, b.at.x, b.at.y), Way(b.facing), new Vector2(wideB, next)), (Corner(Sides, side + Sides - 1, b.at.x, b.at.y), Way(b.facing), new Vector2(-wideB, next)));
                    }
                    length = next;
                }
        }
    }
}
