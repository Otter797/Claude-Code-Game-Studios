using System.Collections.Generic;
using UnityEngine;

namespace Gravelight.Loot
{
    /// <summary>
    /// The front of a thing as a hand feels it that goes along it: how far out it reaches at each place. It is measured once, from the shapes
    /// that one sees, so that fingers lie on them. All is told in the frame that it is measured in, metres: x across, y up, and z out to who
    /// is before it. Main thread only.
    /// <example><code>
    /// TouchField front = TouchField.Measure(new Pose(at, facing), shapes, new Rect(-0.4f, 1.1f, 0.8f, 1.2f));
    /// float z = front.Rests(new Vector2(0.1f, 1.7f), 0.008f);   // where the middle of a fingertip comes to lie
    /// </code></example>
    /// </summary>
    public sealed class TouchField
    {
        // How finely it is measured, metres; and how far behind its deepest place there is a wall.
        private const float Cell = 0.004f, Wall = 0.008f;
        // A ball that rests on it touches it somewhere on these rings: shares of its radius, and places on each.
        private static readonly float[] Rings = { 0.5f, 0.75f, 0.92f };
        private const int Spokes = 8;

        private static readonly List<Vector3> Points = new List<Vector3>();
        private static readonly List<int> Corners = new List<int>();

        private readonly float[] _out;
        private readonly short[] _whose;
        private readonly int _wide, _high;
        private float _behind;
        private int[] _nearest;   // for each cell the nearest one where a fingertip lies well, or -1

        /// <summary>Where it was measured from, in the world.</summary>
        public Pose Frame { get; }
        /// <summary>What was measured of it. Beyond is a wall.</summary>
        public Rect Area { get; }

        private TouchField(Pose frame, Rect area)
        {
            (Frame, Area) = (frame, area);
            (_wide, _high) = (Mathf.Max(1, Mathf.CeilToInt(area.width / Cell)), Mathf.Max(1, Mathf.CeilToInt(area.height / Cell)));
            (_out, _whose) = (new float[_wide * _high], new short[_wide * _high]);
            for (int i = 0; i < _out.Length; i++) (_out[i], _whose[i]) = (float.NegativeInfinity, -1);
        }

        /// <summary>Measures what <paramref name="shapes"/> show to who looks at them against the z of <paramref name="frame"/>.</summary>
        public static TouchField Measure(Pose frame, IReadOnlyList<MeshFilter> shapes, Rect area)
        {
            var field = new TouchField(frame, area);
            Matrix4x4 to = Matrix4x4.TRS(frame.position, frame.rotation, Vector3.one).inverse;
            for (int i = 0; i < shapes.Count; i++) field.Draw(shapes[i].sharedMesh, to * shapes[i].transform.localToWorldMatrix, (short)i);
            float deepest = float.PositiveInfinity;
            foreach (float z in field._out)
                if (z > float.NegativeInfinity) deepest = Mathf.Min(deepest, z);
            field._behind = float.IsInfinity(deepest) ? 0f : deepest - Wall;
            for (int i = 0; i < field._out.Length; i++)
                if (float.IsNegativeInfinity(field._out[i])) field._out[i] = field._behind;
            return field;
        }

        /// <summary>
        /// Leaves only so much of it to be felt. Between that and beyond it, fingers go on as if it went on there, only deeper: they do not
        /// fall into each gap.
        /// </summary>
        /// <param name="felt">Whether a place is felt, by which of the shapes is there and how far out it reaches.</param>
        /// <param name="deeper">How much deeper it is where nothing is felt, metres.</param>
        /// <param name="inside">How far a fingertip stays from the rim of what is felt, metres, see <see cref="Nearest"/>.</param>
        public void Keep(System.Func<int, float, bool> felt, float deeper, float inside)
        {
            var own = new bool[_out.Length];
            for (int i = 0; i < own.Length; i++) own[i] = _whose[i] >= 0 && felt(_whose[i], _out[i]);
            int[] near = Spread(own);
            for (int i = 0; i < own.Length; i++)
            {
                if (own[i]) continue;
                _whose[i] = -1;
                _out[i] = near[i] < 0 ? _behind : _out[near[i]] - deeper;
            }
            var within = new bool[own.Length];
            bool any = false;
            for (int y = 0; y < _high; y++)
                for (int x = 0; x < _wide; x++) any |= within[y * _wide + x] = IsWithin(own, x, y, Mathf.RoundToInt(inside / Cell));
            _nearest = any ? Spread(within) : near;
        }

        // Whether all around it is felt too.
        private bool IsWithin(bool[] own, int x, int y, int far)
        {
            int aslant = Mathf.RoundToInt(far * 0.7f);
            bool Has(int dx, int dy) => x + dx >= 0 && y + dy >= 0 && x + dx < _wide && y + dy < _high && own[(y + dy) * _wide + x + dx];
            return Has(0, 0) && Has(far, 0) && Has(-far, 0) && Has(0, far) && Has(0, -far) && Has(aslant, aslant) && Has(-aslant, aslant) && Has(aslant, -aslant) && Has(-aslant, -aslant);
        }

        // For each cell the nearest one of some, or -1. Each cell asks those beside it, from the lowest row up and down again.
        private int[] Spread(bool[] from)
        {
            var near = new int[from.Length];
            for (int i = 0; i < near.Length; i++) near[i] = from[i] ? i : -1;
            for (int y = 0; y < _high; y++) Pass(near, y, -1);
            for (int y = _high - 1; y >= 0; y--) Pass(near, y, 1);
            return near;
        }

        private void Pass(int[] near, int y, int before)
        {
            for (int x = 0; x < _wide; x++)
            {
                for (int side = -1; side <= 1; side++) Ask(near, x, y, x + side, y + before);
                Ask(near, x, y, x - 1, y);
            }
            for (int x = _wide - 1; x >= 0; x--) Ask(near, x, y, x + 1, y);
        }

        private void Ask(int[] near, int x, int y, int otherX, int otherY)
        {
            if (otherX < 0 || otherY < 0 || otherX >= _wide || otherY >= _high) return;
            int own = y * _wide + x, told = near[otherY * _wide + otherX];
            if (told < 0 || (near[own] >= 0 && Far(x, y, near[own]) <= Far(x, y, told))) return;
            near[own] = told;
        }

        private int Far(int x, int y, int cell)
        {
            int across = cell % _wide - x, up = cell / _wide - y;
            return across * across + up * up;
        }

        /// <summary>The place nearest to there where a fingertip lies well on it, see <see cref="Keep"/>.</summary>
        public Vector2 Nearest(Vector2 at)
        {
            if (_nearest == null) return at;
            int cell = Mathf.Clamp(Mathf.FloorToInt((at.y - Area.yMin) / Cell), 0, _high - 1) * _wide + Mathf.Clamp(Mathf.FloorToInt((at.x - Area.xMin) / Cell), 0, _wide - 1), near = _nearest[cell];
            return near < 0 || near == cell ? at : new Vector2(Area.xMin + (near % _wide + 0.5f) * Cell, Area.yMin + (near / _wide + 0.5f) * Cell);
        }

        private void Draw(Mesh mesh, Matrix4x4 to, short whose)
        {
            if (mesh == null) return;
            if (!mesh.isReadable)
            {
                Debug.LogWarning($"[Gravelight] {mesh.name} cannot be felt: its shape is not kept in the game.");
                return;
            }
            mesh.GetVertices(Points);
            for (int i = 0; i < Points.Count; i++) Points[i] = to.MultiplyPoint3x4(Points[i]);
            for (int part = 0; part < mesh.subMeshCount; part++)
            {
                if (mesh.GetTopology(part) != MeshTopology.Triangles) continue;
                mesh.GetTriangles(Corners, part);
                for (int c = 0; c + 2 < Corners.Count; c += 3) Face(Points[Corners[c]], Points[Corners[c + 1]], Points[Corners[c + 2]], whose);
            }
        }

        // What is nearest to who looks at it stays.
        private void Face(Vector3 a, Vector3 b, Vector3 c, short whose)
        {
            const float Edge = -1e-4f;
            float area = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y);
            if (Mathf.Abs(area) < 1e-12f) return;   // seen from the side
            int From(float least, float from) => Mathf.CeilToInt((least - from) / Cell - 0.5f);
            int To(float most, float from) => Mathf.FloorToInt((most - from) / Cell - 0.5f);
            int left = Mathf.Max(0, From(Mathf.Min(a.x, Mathf.Min(b.x, c.x)), Area.xMin)), right = Mathf.Min(_wide - 1, To(Mathf.Max(a.x, Mathf.Max(b.x, c.x)), Area.xMin));
            int low = Mathf.Max(0, From(Mathf.Min(a.y, Mathf.Min(b.y, c.y)), Area.yMin)), high = Mathf.Min(_high - 1, To(Mathf.Max(a.y, Mathf.Max(b.y, c.y)), Area.yMin));
            for (int y = low; y <= high; y++)
                for (int x = left; x <= right; x++)
                {
                    float px = Area.xMin + (x + 0.5f) * Cell - a.x, py = Area.yMin + (y + 0.5f) * Cell - a.y;
                    float v = (px * (c.y - a.y) - (c.x - a.x) * py) / area, w = ((b.x - a.x) * py - px * (b.y - a.y)) / area;
                    if (v < Edge || w < Edge || v + w > 1f - Edge) continue;
                    float z = a.z + v * (b.z - a.z) + w * (c.z - a.z);
                    int cell = y * _wide + x;
                    if (z > _out[cell]) (_out[cell], _whose[cell]) = (z, whose);
                }
        }

        /// <summary>A place that is told in its frame, in the world.</summary>
        public Vector3 World(Vector3 place) => Frame.position + Frame.rotation * place;

        /// <summary>A place in the world, in its frame.</summary>
        public Vector3 Here(Vector3 world) => Quaternion.Inverse(Frame.rotation) * (world - Frame.position);

        /// <summary>Which of the shapes one touches there, or -1.</summary>
        public int Whose(Vector2 at)
        {
            int x = Mathf.FloorToInt((at.x - Area.xMin) / Cell), y = Mathf.FloorToInt((at.y - Area.yMin) / Cell);
            return x < 0 || y < 0 || x >= _wide || y >= _high ? -1 : _whose[y * _wide + x];
        }

        /// <summary>How far out it reaches there.</summary>
        public float Out(Vector2 at)
        {
            float x = (at.x - Area.xMin) / Cell - 0.5f, y = (at.y - Area.yMin) / Cell - 0.5f;
            int left = Mathf.FloorToInt(x), low = Mathf.FloorToInt(y);
            x -= left;
            y -= low;
            return Mathf.Lerp(Mathf.Lerp(At(left, low), At(left + 1, low), x), Mathf.Lerp(At(left, low + 1), At(left + 1, low + 1), x), y);
        }

        /// <summary>How far out the middle of a ball is that lies on it there.</summary>
        public float Rests(Vector2 at, float radius)
        {
            float most = Out(at) + radius;
            foreach (float ring in Rings)
            {
                float far = ring * radius, high = Mathf.Sqrt(radius * radius - far * far);
                for (int i = 0; i < Spokes; i++)
                {
                    float a = 2f * Mathf.PI * i / Spokes;
                    most = Mathf.Max(most, Out(at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * far) + high);
                }
            }
            return most;
        }

        private float At(int x, int y) => x < 0 || y < 0 || x >= _wide || y >= _high ? _behind : _out[y * _wide + x];
    }
}
