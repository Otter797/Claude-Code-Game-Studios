using System.Collections.Generic;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Draws a model in code, all in one mesh: round tubes, bars with flat sides and cut edges, and plain faces. Its pictures
    /// are laid on in metres, so a material's tiling says how much of it a picture covers.
    /// </summary>
    internal sealed class MeshPen
    {
        private readonly List<Vector3> _points = new List<Vector3>(), _normals = new List<Vector3>();
        private readonly List<Vector2> _picture = new List<Vector2>();
        private readonly List<int> _corners = new List<int>();

        /// <summary>Where on its picture what is drawn next begins, metres: so that of two stones side by side each shows its own patch.</summary>
        internal Vector2 PictureFrom;
        /// <summary>How far the picture on a bar moves round it for each metre along it: on a long bar it does not come round again then.</summary>
        internal float PictureSlant;

        /// <summary>A round tube along <paramref name="path"/>, as thick at each of its points as <paramref name="radius"/> says.</summary>
        internal void Tube(IReadOnlyList<Vector3> path, IReadOnlyList<float> radius, int around)
        {
            int first = _points.Count;
            Vector3 side = Vector3.zero;
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 along = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                if (along == Vector3.zero) throw new System.ArgumentException("a tube's path stands still at its point " + i);
                if (i == 0) side = Vector3.Cross(along, Mathf.Abs(along.y) < 0.9f ? Vector3.up : Vector3.right);
                side = Vector3.ProjectOnPlane(side, along).normalized;   // carried along, so the tube does not wring
                Vector3 other = Vector3.Cross(along, side);
                // Where it grows thicker it faces back, and where it narrows ahead.
                int before = Mathf.Max(i - 1, 0), after = Mathf.Min(i + 1, path.Count - 1);
                float length = (path[after] - path[before]).magnitude, swells = radius[after] - radius[before];
                for (int k = 0; k < around; k++)
                {
                    float a = 2f * Mathf.PI * k / around;
                    Vector3 normal = side * Mathf.Cos(a) + other * Mathf.Sin(a);
                    Vector3 p = path[i] + normal * radius[i];
                    _points.Add(p);
                    _normals.Add((normal * length - along * swells).normalized);
                    _picture.Add(PictureFrom + new Vector2(p.x, p.y));
                }
            }
            for (int i = 0; i + 1 < path.Count; i++)
                for (int k = 0; k < around; k++)
                {
                    int a = first + i * around + k, b = first + i * around + (k + 1) % around;
                    _corners.AddRange(new[] { a, b, a + around, b, b + around, a + around });
                }
        }

        /// <summary>
        /// A skin closed round like that of a bag: <paramref name="at"/> says where it is, for a share of the way round it and one of the way from its
        /// first ring to its last. Seen from the last ring its outside goes round against the clock. Its picture is laid on once round and once along.
        /// </summary>
        internal void Skin(System.Func<float, float, Vector3> at, int around, int along)
        {
            const float near = 0.002f;
            int first = _points.Count, row = around + 1;
            for (int i = 0; i <= along; i++)
                for (int k = 0; k <= around; k++)
                {
                    float u = k / (float)around, v = i / (float)along, facing = Mathf.Clamp(v, 3f * near, 1f - 3f * near);   // where it comes to a point it faces as it does just before that
                    Vector3 round = at(Mathf.Repeat(u + near, 1f), facing) - at(Mathf.Repeat(u - near, 1f), facing), on = at(u, facing + near) - at(u, facing - near);
                    _points.Add(at(u, v));
                    _normals.Add(Vector3.Cross(round, on).normalized);
                    _picture.Add(PictureFrom + new Vector2(u, v));
                    if (i == 0 || k == 0) continue;
                    int c = first + i * row + k;
                    _corners.AddRange(new[] { c - row - 1, c - row, c, c - row - 1, c, c - 1 });
                }
        }

        /// <summary>A round bar with flat ends, the edges of its ends cut off by <paramref name="cut"/>.</summary>
        internal void Rod(Vector3 from, Vector3 to, float radius, float cut, int around)
        {
            Vector3 along = (to - from).normalized, side = Vector3.Cross(along, Mathf.Abs(along.y) < 0.9f ? Vector3.up : Vector3.right).normalized, other = Vector3.Cross(along, side);
            Vector3 Out(int k) => side * Mathf.Cos(2f * Mathf.PI * k / around) + other * Mathf.Sin(2f * Mathf.PI * k / around);
            void Band(Vector3 a, float wideA, Vector3 b, float wideB)
            {
                int first = _points.Count;
                float high = (b - a).magnitude, start = (a - from).magnitude;
                for (int k = 0; k <= around; k++)
                {
                    Vector3 normal = (Out(k) * high + along * (wideA - wideB)).normalized;
                    foreach (bool end in new[] { false, true })
                    {
                        _points.Add(end ? b + Out(k) * wideB : a + Out(k) * wideA);
                        _normals.Add(normal);
                        _picture.Add(PictureFrom + new Vector2(end ? start + high : start, 2f * Mathf.PI * radius * k / around));
                    }
                    if (k == 0) continue;
                    int at = first + k * 2;
                    bool turned = Vector3.Dot(Vector3.Cross(_points[at - 1] - _points[at - 2], _points[at] - _points[at - 2]), normal) < 0f;
                    _corners.AddRange(turned ? new[] { at - 2, at, at - 1, at - 1, at, at + 1 } : new[] { at - 2, at - 1, at, at - 1, at + 1, at });
                }
            }
            Vector3 low = from + along * cut, top = to - along * cut;
            Band(from, radius - cut, low, radius);
            Band(low, radius, top, radius);
            Band(top, radius, to, radius - cut);
            var ring = new Vector3[around];
            foreach (bool end in new[] { false, true })
            {
                for (int k = 0; k < around; k++) ring[k] = (end ? to : from) + Out(k) * (radius - cut);
                Face(end ? along : -along, ring);
            }
        }

        /// <summary>
        /// A round thing turned on a lathe, standing at <paramref name="foot"/>: from its foot up, <paramref name="line"/> says how
        /// far out it reaches and how high that is. Bends of less than fifty degrees are drawn round. A ring goes from its outer
        /// foot over its top to its inner one.
        /// </summary>
        internal void Turned(Vector3 foot, IReadOnlyList<Vector2> line, int around)
        {
            const float round = 50f;
            Vector2 end = line[line.Count - 1];
            if (line[0].y == end.y && line[0].x < end.x && line[0].x > 0.001f) throw new System.ArgumentException("a ring drawn from the inside out faces into itself, and is not seen");
            Vector2 Facing(int stretch)
            {
                Vector2 d = line[stretch + 1] - line[stretch];
                return new Vector2(d.y, -d.x).normalized;
            }
            // How a point of a stretch faces: half way to the stretch next to it, if the bend there is a round one.
            Vector2 At(int point, int stretch)
            {
                int next = point == stretch ? stretch - 1 : stretch + 1;
                Vector2 own = Facing(stretch);
                if (next < 0 || next > line.Count - 2) return own;
                Vector2 other = Facing(next);
                return Vector2.Angle(own, other) < round ? (own + other).normalized : own;
            }
            float length = 0f;
            for (int s = 0; s + 1 < line.Count; s++)
            {
                float next = length + (line[s + 1] - line[s]).magnitude;
                Vector2 low = At(s, s), high = At(s + 1, s);
                for (int k = 0; k < around; k++)
                {
                    (Vector3 at, Vector3 facing, Vector2 picture) Corner(int turn, Vector2 p, Vector2 facing, float along)
                    {
                        float a = 2f * Mathf.PI * turn / around;
                        var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        return (foot + way * p.x + Vector3.up * p.y, way * facing.x + Vector3.up * facing.y, new Vector2(a * Mathf.Max(line[s].x, line[s + 1].x), along));
                    }
                    Quad(Corner(k, line[s], low, length), Corner(k + 1, line[s], low, length), Corner(k + 1, line[s + 1], high, next), Corner(k, line[s + 1], high, next));
                }
                length = next;
            }
        }

        /// <summary>
        /// A board sawn to a shape, <paramref name="thick"/> through, its edges taken off by <paramref name="cut"/>. From its foot
        /// up, <paramref name="rows"/> say how far it reaches to the left and to the right of <paramref name="at"/>; the grain runs up it.
        /// </summary>
        internal void Board(Vector3 at, Vector3 across, Vector3 up, float thick, float cut, params (float high, float left, float right)[] rows)
        {
            Vector3 front = Vector3.Cross(across, up).normalized;
            float half = thick * 0.5f;
            int last = rows.Length - 1;
            float Reach(int i, bool right) => right ? rows[i].right : rows[i].left;
            Vector3 Point(int i, float reach, float off) => at + up * rows[i].high + across * reach + front * off;
            // The way an edge faces at a row: square to the line from the row below to the row above.
            Vector3 Edge(int i, bool right)
            {
                int a = Mathf.Max(i - 1, 0), b = Mathf.Min(i + 1, last);
                float rise = rows[b].high - rows[a].high, out_ = Reach(b, right) - Reach(a, right);
                return right ? (across * rise - up * out_).normalized : (-across * rise + up * out_).normalized;
            }
            for (int i = 0; i < last; i++)
                foreach (float side in new[] { 1f, -1f })
                {
                    (Vector3, Vector3, Vector2) Flat(int row, bool right)
                    {
                        float reach = Reach(row, right) + (right ? -cut : cut);
                        return (Point(row, reach, half * side), front * side, new Vector2(rows[row].high, reach));
                    }
                    Quad(Flat(i, false), Flat(i, true), Flat(i + 1, true), Flat(i + 1, false));
                    foreach (bool right in new[] { false, true })
                    {
                        (Vector3, Vector3, Vector2) Worn(int row, bool outer)
                        {
                            float reach = Reach(row, right) + (outer ? 0f : right ? -cut : cut);
                            return (Point(row, reach, (outer ? half - cut : half) * side), front * side + Edge(row, right), new Vector2(rows[row].high, reach + (outer ? cut : 0f)));
                        }
                        Quad(Worn(i, false), Worn(i + 1, false), Worn(i + 1, true), Worn(i, true));
                        if (side < 0f) continue;
                        (Vector3, Vector3, Vector2) Side(int row, float off) => (Point(row, Reach(row, right), off), Edge(row, right), new Vector2(rows[row].high, off));
                        Quad(Side(i, half - cut), Side(i + 1, half - cut), Side(i + 1, cut - half), Side(i, cut - half));
                    }
                }
            foreach (int end in new[] { 0, last })
            {
                float l = rows[end].left, r = rows[end].right, near = half - cut;
                if (r - l < cut * 2f) continue;
                Face(end == 0 ? -up : up, Point(end, l + cut, half), Point(end, r - cut, half), Point(end, r, near), Point(end, r, -near), Point(end, r - cut, -half), Point(end, l + cut, -half), Point(end, l, -near), Point(end, l, near));
            }
        }

        /// <summary>A flat face. Its <paramref name="corners"/> go round it either way; it faces <paramref name="outward"/>.</summary>
        internal void Face(Vector3 outward, params Vector3[] corners)
        {
            Vector3 normal = Vector3.zero;
            for (int i = 1; i + 1 < corners.Length; i++) normal += Vector3.Cross(corners[i] - corners[0], corners[i + 1] - corners[0]);
            bool turned = Vector3.Dot(normal, outward) < 0f;
            normal = (turned ? -normal : normal).normalized;
            Vector3 right = (corners[1] - corners[0]).normalized, up = Vector3.Cross(normal, right);
            int first = _points.Count;
            foreach (Vector3 c in corners)
            {
                _points.Add(c);
                _normals.Add(normal);
                _picture.Add(PictureFrom + new Vector2(Vector3.Dot(c, right), Vector3.Dot(c, up)));
            }
            for (int i = 1; i + 1 < corners.Length; i++) _corners.AddRange(new[] { first, first + (turned ? i + 1 : i), first + (turned ? i : i + 1) });
        }

        /// <summary>A face of four corners in order round it, each with the way it faces there and its place on the picture.</summary>
        internal void Quad(params (Vector3 at, Vector3 facing, Vector2 picture)[] corners)
        {
            int first = _points.Count;
            Vector3 seen = Vector3.zero;
            foreach ((Vector3 at, Vector3 facing, Vector2 picture) in corners)
            {
                _points.Add(at);
                _normals.Add(facing.normalized);
                _picture.Add(PictureFrom + picture);
                seen += facing;
            }
            for (int i = 1; i + 1 < corners.Length; i++)
            {
                Vector3 normal = Vector3.Cross(corners[i].at - corners[0].at, corners[i + 1].at - corners[0].at);
                if (normal.sqrMagnitude < 1e-14f) continue;
                bool turned = Vector3.Dot(normal, seen) < 0f;
                _corners.AddRange(new[] { first, first + (turned ? i + 1 : i), first + (turned ? i : i + 1) });
            }
        }

        /// <summary>
        /// A bar along <paramref name="path"/>, <paramref name="wide"/> across and <paramref name="thick"/> the way
        /// <paramref name="up"/> points, its long edges cut off by <paramref name="cut"/>.
        /// </summary>
        /// <param name="ring">The path ends where it began: the bar is joined up.</param>
        internal void Bar(IReadOnlyList<Vector3> path, Vector3 up, float wide, float thick, float cut, bool ring = false)
        {
            float a = wide * 0.5f, b = thick * 0.5f;
            Vector2[] outline =
            {
                new Vector2(a - cut, b), new Vector2(a, b - cut), new Vector2(a, cut - b), new Vector2(a - cut, -b),
                new Vector2(cut - a, -b), new Vector2(-a, cut - b), new Vector2(-a, b - cut), new Vector2(cut - a, b),
            };
            int n = path.Count, last = n - 1;
            Vector3 Along(int i) => ring && (i == 0 || i == last)
                ? ((path[1] - path[0]).normalized + (path[last] - path[last - 1]).normalized).normalized
                : (path[Mathf.Min(i + 1, last)] - path[Mathf.Max(i - 1, 0)]).normalized;
            float round = 0f;
            for (int e = 0; e < outline.Length; e++)
            {
                Vector2 from = outline[e], to = outline[(e + 1) % outline.Length];
                Vector2 off = new Vector2(to.y - from.y, from.x - to.x).normalized;
                if (Vector2.Dot(off, from + to) < 0f) off = -off;
                float length = 0f;
                int first = _points.Count;
                for (int i = 0; i < n; i++)
                {
                    if (i > 0) length += (path[i] - path[i - 1]).magnitude;
                    Vector3 along = Along(i), side = Vector3.Cross(up, along).normalized, over = Vector3.Cross(along, side);
                    foreach (Vector2 p in new[] { from, to })
                    {
                        _points.Add(path[i] + side * p.x + over * p.y);
                        _normals.Add(side * off.x + over * off.y);
                        _picture.Add(PictureFrom + new Vector2(length, round + (p == from ? 0f : (to - from).magnitude) + length * PictureSlant));
                    }
                    if (i == 0) continue;
                    int k = first + i * 2;
                    bool turned = Vector3.Dot(Vector3.Cross(_points[k - 1] - _points[k - 2], _points[k] - _points[k - 2]), _normals[k]) < 0f;
                    _corners.AddRange(turned ? new[] { k - 2, k, k - 1, k - 1, k, k + 1 } : new[] { k - 2, k - 1, k, k - 1, k + 1, k });
                }
                round += (to - from).magnitude;
            }
            if (ring) return;
            foreach (int end in new[] { 0, last })
            {
                Vector3 along = Along(end), side = Vector3.Cross(up, along).normalized, over = Vector3.Cross(along, side);
                Face(end == 0 ? -along : along, System.Array.ConvertAll(outline, p => path[end] + side * p.x + over * p.y));
            }
        }

        /// <summary>All that was drawn, as a mesh.</summary>
        internal Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(_points);
            mesh.SetNormals(_normals);
            mesh.SetUVs(0, _picture);
            mesh.SetTriangles(_corners, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }
    }
}
