using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Gravelight.EditorTools
{
    /// <summary>A place inside something that is armoured, and the ways round it. Of an arm: its back, towards the thumb, and on towards the fingers.</summary>
    internal readonly struct ArmourFrame
    {
        internal readonly Vector3 At, Up, Across, Ahead;

        internal ArmourFrame(Vector3 at, Quaternion turned, float thumb)
        {
            At = at;
            (Up, Across, Ahead) = (turned * Vector3.up, turned * Vector3.right * thumb, turned * Vector3.forward);
        }

        /// <summary>So far off it, and so far round from the back of the arm towards the thumb, radians.</summary>
        internal Vector3 Way(float turn) => Up * Mathf.Cos(turn) + Across * Mathf.Sin(turn);
    }

    /// <summary>A net laid round a stretch of an arm or of a body: for each of its knots where it is seen from, which way, how far off that it is, and which joints hold it.</summary>
    internal sealed class ArmourNet
    {
        internal readonly int Round, On;
        internal readonly bool Closed;
        internal readonly ArmourFrame[,] From;
        internal readonly float[] Turn;
        internal readonly float[,] Off;
        internal readonly float[,][] Held;

        internal ArmourNet(int round, bool closed, int on)
        {
            (Round, Closed, On) = (round, closed, on);
            (From, Turn, Off, Held) = (new ArmourFrame[round, on], new float[round], new float[round, on], new float[round, on][]);
        }

        /// <summary>A net of so many knots round and along, for how far round a share of them is, degrees, and how far off and from where it lies there.</summary>
        internal static ArmourNet Laid(int round, bool closed, int along, Func<float, float> turn, Func<float, float, ArmourFrame> from, Func<float, float, float> off)
        {
            var net = new ArmourNet(round, closed, along);
            for (int i = 0; i < round; i++)
            {
                net.Turn[i] = turn(closed ? i / (float)round : i / (round - 1f)) * Mathf.Deg2Rad;
                for (int k = 0; k < along; k++) (net.From[i, k], net.Off[i, k]) = (from(net.Turn[i], k / (along - 1f)), off(net.Turn[i], k / (along - 1f)));
            }
            return net;
        }

        internal Vector3 At(int i, int k) => From[i, k].At + From[i, k].Way(Turn[i]) * Off[i, k];

        internal int Beside(int i) => Closed ? (i % Round + Round) % Round : Mathf.Clamp(i, 0, Round - 1);

        private int Along(int k) => Mathf.Clamp(k, 0, On - 1);

        private float Share(int k) => On > 1 ? k / (On - 1f) : 0f;

        // Each knot goes as far out as the farthest round it: nothing under it comes through.
        internal void Widen(int reach) => Each(Off, (old, i, k) =>
        {
            float most = 0f;
            for (int a = -reach; a <= reach; a++)
                for (int b = -reach; b <= reach; b++) most = Mathf.Max(most, old[Beside(i + a), Along(k + b)]);
            return most;
        });

        internal void Smooth(int times)
        {
            for (int t = 0; t < times; t++)
            {
                Each(Off, (old, i, k) => 0.25f * old[Beside(i - 1), k] + 0.5f * old[i, k] + 0.25f * old[Beside(i + 1), k]);
                Each(Off, (old, i, k) => 0.25f * old[i, Along(k - 1)] + 0.5f * old[i, k] + 0.25f * old[i, Along(k + 1)]);
            }
        }

        internal void Raise(Func<float, float, float> by) => Each(Off, (old, i, k) => old[i, k] + by(Turn[i], Share(k)));

        /// <summary>No knot lies farther out than so many times the middle one of its row.</summary>
        internal void Tame(float most)
        {
            for (int k = 0; k < On; k++)
            {
                float middle = Enumerable.Range(0, Round).Select(i => Off[i, k]).OrderBy(o => o).ElementAt(Round / 2);
                for (int i = 0; i < Round; i++) Off[i, k] = Mathf.Min(Off[i, k], middle * most);
            }
        }

        /// <summary>Brings each row nearer to a round one, by this share.</summary>
        internal void Rounder(float share)
        {
            for (int k = 0; k < On; k++)
            {
                float mean = Enumerable.Range(0, Round).Average(i => Off[i, k]);
                for (int i = 0; i < Round; i++) Off[i, k] = Mathf.Lerp(Off[i, k], mean, share);
            }
        }

        /// <summary>Lifts it until it lies so far over another net round the same joint, wherever there is one under it.</summary>
        internal void Over(ArmourNet under, float by)
        {
            for (int i = 0; i < Round; i++)
                for (int k = 0; k < On; k++)
                {
                    int n = under.Nearest(Turn[i] * Mathf.Rad2Deg);
                    float row = Vector3.Dot(From[i, k].At - under.From[n, 0].At, under.From[n, 0].Ahead) / Vector3.Dot(under.From[n, under.On - 1].At - under.From[n, 0].At, under.From[n, 0].Ahead) * (under.On - 1);
                    if (row < 0f || row > under.On) continue;
                    int a = Mathf.Min((int)row, under.On - 1);
                    Off[i, k] = Mathf.Max(Off[i, k], Mathf.Lerp(under.Off[n, a], under.Off[n, Mathf.Min(a + 1, under.On - 1)], row - a) + by);
                }
        }

        internal void LevelTo(int row) => Each(Off, (old, i, k) => old[i, row]);

        private void Each(float[,] on, Func<float[,], int, int, float> what)
        {
            var old = (float[,])on.Clone();
            for (int i = 0; i < Round; i++)
                for (int k = 0; k < On; k++) on[i, k] = what(old, i, k);
        }

        internal void HeldBy(int joint, int and = -1, float share = 0f)
        {
            var held = new float[Held[0, 0].Length];
            held[joint] = 1f - share;
            if (and >= 0) held[and] = share;
            for (int i = 0; i < Round; i++)
                for (int k = 0; k < On; k++) Held[i, k] = held;
        }

        /// <summary>It is stiff, and goes with the skin under it as that does on the whole.</summary>
        internal void HeldAlike()
        {
            var held = new float[Held[0, 0].Length];
            foreach (float[] h in Held)
                for (int j = 0; j < held.Length; j++) held[j] += h[j] / Held.Length;
            for (int i = 0; i < Round; i++)
                for (int k = 0; k < On; k++) Held[i, k] = held;
        }

        /// <summary>The rows from one to another, as a net of their own.</summary>
        internal ArmourNet Part(int from, int to)
        {
            var part = new ArmourNet(Round, Closed, to - from + 1);
            for (int i = 0; i < Round; i++)
            {
                part.Turn[i] = Turn[i];
                for (int k = from; k <= to; k++) (part.From[i, k - from], part.Off[i, k - from], part.Held[i, k - from]) = (From[i, k], Off[i, k], Held[i, k]);
            }
            return part;
        }

        /// <summary>The rows from one to another, as a net of their own that lies so far over this one.</summary>
        internal ArmourNet Lifted(int from, int to, float by)
        {
            ArmourNet part = Part(from, to);
            part.Raise((turn, s) => by);
            return part;
        }

        /// <summary>Which way it faces at a knot.</summary>
        internal Vector3 Facing(int i, int k)
        {
            Vector3 round = At(Beside(i + 1), k) - At(Beside(i - 1), k), along = At(i, Along(k + 1)) - At(i, Along(k - 1)), way = From[i, k].Way(Turn[i]);
            Vector3 facing = Vector3.Cross(round, along).normalized;
            if (facing == Vector3.zero) return way;     // where it runs together to a point
            return Vector3.Dot(facing, way) < 0f ? -facing : facing;
        }

        internal int Nearest(float degrees)
        {
            int best = 0;
            for (int i = 1; i < Round; i++)
                if (Mathf.Abs(Mathf.DeltaAngle(Turn[i] * Mathf.Rad2Deg, degrees)) < Mathf.Abs(Mathf.DeltaAngle(Turn[best] * Mathf.Rad2Deg, degrees))) best = i;
            return best;
        }
    }

    /// <summary>Builds pieces of armour out of nets: sheets with a thickness, rolled edges, rivets, straps and buckles, each of what it is made of.</summary>
    internal class ArmourPen
    {
        /// <summary>What the parts are made of, in the order of the materials on a piece.</summary>
        internal const int Hide = 0, Strap = 1, Brass = 2, Mail = 3, Steel = 4;

        /// <summary>The materials in that order, for clothes of this leather.</summary>
        internal static Material[] MadeOf(Material hide) => new[] { hide, ArmourCloth.Leather(), ArmourCloth.Brass(), ArmourCloth.Mail(), ArmourCloth.Steel() };

        protected readonly List<Vector3> Points = new List<Vector3>(), Facings = new List<Vector3>();
        protected readonly List<Vector2> Pictures = new List<Vector2>();
        protected readonly List<float[]> Helds = new List<float[]>();
        protected readonly SortedDictionary<int, List<int>> Corners = new SortedDictionary<int, List<int>>();

        protected int Add(Vector3 at, Vector3 facing, Vector2 picture, float[] held)
        {
            Points.Add(at);
            Facings.Add(facing);
            Pictures.Add(picture);
            Helds.Add(held);
            return Points.Count - 1;
        }

        protected void Quad(int material, int a, int b, int c, int d)
        {
            if (!Corners.TryGetValue(material, out List<int> corners)) Corners[material] = corners = new List<int>();
            Vector3 seen = Facings[a] + Facings[b] + Facings[c] + Facings[d];
            foreach ((int x, int y, int z) in new[] { (a, b, c), (a, c, d) })
            {
                Vector3 normal = Vector3.Cross(Points[y] - Points[x], Points[z] - Points[x]);
                if (normal.sqrMagnitude < 1e-16f) continue;
                corners.AddRange(Vector3.Dot(normal, seen) < 0f ? new[] { x, z, y } : new[] { x, y, z });
            }
        }

        /// <summary>A sheet of something where a net lies, so thick inwards.</summary>
        /// <param name="lined">Whether its inner side is ever seen.</param>
        /// <param name="wide">How far off its middle it is taken to be all along for its picture, metres: for what widens much, whose picture would lean. 0 = as it is.</param>
        /// <param name="hole">Where there is none of it.</param>
        internal void Sheet(ArmourNet net, int material, float thick, bool lined = true, float wide = 0f, Func<Vector3, bool> hole = null)
        {
            int columns = net.Closed ? net.Round + 1 : net.Round;
            int[,] over = new int[columns, net.On], under = new int[columns, net.On];
            float long_ = 0f;
            for (int k = 0; k < net.On; k++)
            {
                float off = 0f;
                for (int i = 0; i < net.Round; i++)
                {
                    off += net.Off[i, k] / net.Round;
                    if (k > 0) long_ += (net.At(i, k) - net.At(i, k - 1)).magnitude / net.Round;
                }
                if (wide > 0f) off = wide;
                for (int i = 0; i < columns; i++)
                {
                    int n = net.Beside(i);
                    float turn = i == net.Round ? net.Turn[0] + 2f * Mathf.PI : net.Turn[n];
                    Vector3 facing = net.Facing(n, k), at = net.At(n, k);
                    var picture = new Vector2(turn * off, long_);
                    over[i, k] = Add(at, facing, picture, net.Held[n, k]);
                    under[i, k] = lined || k == 0 || k == net.On - 1 ? Add(at - facing * thick, -facing, picture, net.Held[n, k]) : -1;
                }
            }
            for (int i = 0; i + 1 < columns; i++)
                for (int k = 0; k + 1 < net.On; k++)
                {
                    if (hole != null && hole((Points[over[i, k]] + Points[over[i + 1, k + 1]]) * 0.5f)) continue;
                    Quad(material, over[i, k], over[i + 1, k], over[i + 1, k + 1], over[i, k + 1]);
                    if (lined) Quad(material, under[i, k], under[i + 1, k], under[i + 1, k + 1], under[i, k + 1]);
                }
            // Its edges.
            void Edge(int ai, int ak, int bi, int bk, Vector3 out_)
            {
                int From(int v) => Add(Points[v], out_, Pictures[v], Helds[v]);
                Quad(material, From(over[ai, ak]), From(over[bi, bk]), From(under[bi, bk]), From(under[ai, ak]));
            }
            for (int i = 0; i + 1 < columns; i++)
            {
                Edge(i, 0, i + 1, 0, -net.From[net.Beside(i), 0].Ahead);
                Edge(i, net.On - 1, i + 1, net.On - 1, net.From[net.Beside(i), net.On - 1].Ahead);
            }
            if (net.Closed || !lined) return;
            for (int k = 0; k + 1 < net.On; k++)
            {
                Edge(0, k, 0, k + 1, (net.At(0, k) - net.At(1, k)).normalized);
                Edge(columns - 1, k, columns - 1, k + 1, (net.At(columns - 1, k) - net.At(columns - 2, k)).normalized);
            }
        }

        /// <summary>A round wire along a row of a net: a rolled edge, or a trim laid on.</summary>
        internal void Bead(ArmourNet net, int row, float thick, int material)
        {
            const int around = 8;
            int columns = net.Closed ? net.Round + 1 : net.Round;
            var made = new int[columns, around + 1];
            float long_ = 0f;
            for (int i = 0; i < columns; i++)
            {
                int n = net.Beside(i);
                Vector3 at = net.At(n, row), facing = net.Facing(n, row), along = (net.At(net.Beside(n + 1), row) - net.At(net.Beside(n - 1), row)).normalized, side = Vector3.Cross(along, facing).normalized;
                if (i > 0) long_ += (at - net.At(net.Beside(i - 1), row)).magnitude;
                for (int a = 0; a <= around; a++)
                {
                    float turn = 2f * Mathf.PI * a / around;
                    Vector3 out_ = facing * Mathf.Cos(turn) + side * Mathf.Sin(turn);
                    made[i, a] = Add(at + out_ * thick, out_, new Vector2(long_, turn * thick), net.Held[n, row]);
                }
            }
            for (int i = 0; i + 1 < columns; i++)
                for (int a = 0; a < around; a++) Quad(material, made[i, a], made[i + 1, a], made[i + 1, a + 1], made[i, a + 1]);
        }

        /// <summary>A rivet's round head on a net.</summary>
        internal void Rivet(ArmourNet net, float degrees, int row, float wide, int material)
        {
            int n = net.Nearest(degrees);
            Dome(net.At(n, row), net.Facing(n, row), wide, wide * 0.55f, net.Held[n, row], material);
        }

        private void Dome(Vector3 at, Vector3 out_, float wide, float high, float[] held, int material)
        {
            const int around = 10, up = 4;
            Vector3 side = Vector3.Cross(out_, Mathf.Abs(out_.y) < 0.9f ? Vector3.up : Vector3.right).normalized, other = Vector3.Cross(out_, side);
            var made = new int[around + 1, up + 1];
            for (int a = 0; a <= around; a++)
                for (int u = 0; u <= up; u++)
                {
                    float turn = 2f * Mathf.PI * a / around, rise = 0.5f * Mathf.PI * u / up;
                    Vector3 way = side * Mathf.Cos(turn) + other * Mathf.Sin(turn);
                    made[a, u] = Add(at + way * (wide * Mathf.Cos(rise)) + out_ * (high * Mathf.Sin(rise)), (way * (Mathf.Cos(rise) * high) + out_ * (Mathf.Sin(rise) * wide)).normalized, new Vector2(wide * Mathf.Cos(turn), wide * Mathf.Sin(turn) + u * 0.001f), held);
                }
            for (int a = 0; a < around; a++)
                for (int u = 0; u < up; u++) Quad(material, made[a, u], made[a + 1, u], made[a + 1, u + 1], made[a, u + 1]);
        }

        /// <summary>A brass buckle on a strap, with its tongue.</summary>
        internal void Buckle(ArmourNet strap, float degrees, float wide, int? at_ = null)
        {
            int n = strap.Nearest(degrees), row = at_ ?? strap.On / 2;
            Vector3 up = strap.Facing(n, row), along = strap.From[n, row].Ahead, round = Vector3.Cross(up, along).normalized, at = strap.At(n, row) + up * 0.0012f;
            float a = wide * 0.5f, b = a * 0.86f, cut = a * 0.3f;
            var pen = new MeshPen();
            Vector3 P(float x, float y) => at + along * x + round * y;
            pen.Bar(new[] { P(-a + cut, -b), P(a - cut, -b), P(a, -b + cut), P(a, b - cut), P(a - cut, b), P(-a + cut, b), P(-a, b - cut), P(-a, -b + cut), P(-a + cut, -b) }, up, 0.0026f, 0.0022f, 0.0006f, ring: true);
            pen.Bar(new[] { P(0f, -b) + up * 0.0008f, P(0f, 0f) + up * 0.0012f, P(0f, b) + up * 0.0008f }, up, 0.002f, 0.0016f, 0.0005f);
            Mesh made = pen.ToMesh("buckle");
            int first = Points.Count;
            Vector3[] points = made.vertices, facing = made.normals;
            Vector2[] picture = made.uv;
            for (int i = 0; i < points.Length; i++) Add(points[i], facing[i], picture[i], strap.Held[n, row]);
            if (!Corners.TryGetValue(Brass, out List<int> corners)) Corners[Brass] = corners = new List<int>();
            corners.AddRange(made.triangles.Select(c => first + c));
            Object.DestroyImmediate(made);
        }

        /// <summary>All that was built as one mesh, and what each part of that is made of.</summary>
        internal Mesh ToMesh(string name, out int[] materials)
        {
            var mesh = new Mesh { name = name, indexFormat = Points.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(Points);
            mesh.SetNormals(Facings);
            mesh.SetUVs(0, Pictures);
            materials = Corners.Keys.ToArray();
            mesh.subMeshCount = materials.Length;
            for (int m = 0; m < materials.Length; m++) mesh.SetTriangles(Corners[materials[m]], m);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
