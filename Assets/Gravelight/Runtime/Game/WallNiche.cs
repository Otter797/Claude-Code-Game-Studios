using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Loot;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravelight.Game
{
    /// <summary>
    /// The holes in the walls that hidden caches are hidden in. Behind the picture, the tapestry or the bookcase is a cupboard in
    /// the wall, as old houses have them, framed and lined; behind the loose stones is a hole that some of the wall's own stones
    /// stop up. In each is the casket that held the gold, open and empty by the time one sees it. (There was only the bare
    /// wall.) What one bumps into is still the whole wall.
    /// </summary>
    public static class WallNiche
    {
        /// <summary>What a cupboard is called. It stands under its cache, and stays when what hides it is moved aside.</summary>
        public const string Name = "Niche";
        /// <summary>What the casket in it is called.</summary>
        public const string CasketName = "Casket";

        // How far a hole stays inside the edges of what hides it, how wide and how high it is at most, and how deep, metres.
        private const float Cover = 0.12f, WideMost = 0.62f, HighMost = 0.84f, Deep = 0.3f;
        // Behind a bookcase it begins above the rail of the wall's timbers, and lies this far from the middle towards the bookcase
        // that stays: the timbers keep them both off the wall, and past the outer side of the one that opens one sees in behind it.
        private const float CaseFrom = 1.18f, CaseAside = 0.1f;
        // The hole behind a heap: the stones that stop it up, a course each from the floor up. How far to either side each reaches
        // and how high it is, and how far out of the wall's face it has worked, metres.
        private static readonly (float from, float to, float high, float proud)[] Stones = { (-0.28f, 0.2f, 0.16f, -0.006f), (-0.2f, 0.26f, 0.15f, 0.012f), (-0.14f, 0.15f, 0.12f, -0.012f) };
        // The frame: how wide its pieces are, how deep, how far behind the wall's face they stay, and how much of their edges is worn.
        private const float Bar = 0.05f, BarDeep = 0.06f, Behind = 0.001f, Worn = 0.008f;
        // A shelf in one that is high enough: from this height up, and how thick, metres.
        private const float ShelfFrom = 0.62f, ShelfAt = 0.58f, ShelfThick = 0.022f;
        // The casket: how wide, metres; how high it is with its lid up for its width; and the room its lid needs behind it.
        private const float CasketWide = 0.33f, CasketHigh = 1.05f, CasketBack = 0.035f;
        // Triangles count as the wall's face this near to it, metres, and when they face the room this squarely.
        private const float Near = 0.05f, Squarely = 0.7f;
        private const float Clear = 0.02f;   // kept to the timbers either side
        private const float SeenFrom = 14f;  // the casket is not drawn from further away, metres

        /// <summary>
        /// Cuts one behind each hidden cache of a map that is otherwise done: what hangs on a wall must hang where it will stay.
        /// Returns how many there are. Walls that have nothing to line a hole with are left whole.
        /// </summary>
        /// <param name="stoneAt">What the stone wall at a place is built of that looks a way; without it, all of them are of the catacombs' stone.</param>
        public static int CutAll(Transform root, ArenaMaterials m, LootConfig loot, System.Func<Vector3, Vector3, Material> stoneAt = null)
        {
            Transform structure = root.Find("Structure"), caches = root.Find("Loot");
            if (structure == null || caches == null || loot == null) return 0;
            Transform timbers = structure.Find("TimberFrame");
            bool framed = timbers != null;   // a wall of plaster between timbers; any other is stone
            Material lining = framed ? m.CeilingBoards : m.CatacombWall;
            if (lining == null) return 0;
            Material upright = framed ? m.FrameTimber : loot.CacheStone, level = framed ? m.FrameTimberLevel : loot.CacheStone;
            int cut = 0;
            foreach (Transform cache in caches)
            {
                if (!cache.TryGetComponent(out LootInteractable l) || l.Kind != LootKind.HiddenMechanism) continue;
                Material own = framed || stoneAt == null ? null : stoneAt(cache.position, cache.forward);
                if (own != null) lining = own;
                if (Cut(cache, structure, timbers, loot, new[] { lining, upright != null ? upright : lining, level != null ? level : lining })) cut++;
                else Debug.LogWarning($"[Gravelight] There is no hole behind {l.DisplayName}: no wall behind it, or no room between the wall's timbers.");
            }
            return cut;
        }

        private static bool Cut(Transform cache, Transform structure, Transform timbers, LootConfig loot, Material[] stuffs)
        {
            Transform visual = cache.Find("Visual");
            if (visual == null) return false;
            Transform door = visual.Find(LootInteractable.CaseDoorName);
            Bounds hides = ModelFit.ShownBounds(cache, (door != null ? door : visual).gameObject);
            if (hides.size == Vector3.zero) return false;

            bool heap = visual.Find(LootInteractable.HeapName) != null;
            float wide = Mathf.Min(WideMost, hides.size.x - Cover * 2f), bottom = Mathf.Max(hides.min.y + Cover, door != null ? CaseFrom : 0f), top = Mathf.Min(bottom + HighMost, hides.max.y - Cover);
            var hole = new Rect(hides.center.x - (door != null ? CaseAside : 0f) - wide * 0.5f, bottom, wide, top - bottom);
            Rect[] courses = heap ? Courses(hides.center.x) : null;
            if (heap) hole = Rect.MinMaxRect(Mathf.Min(courses[0].xMin, courses[1].xMin), 0f, Mathf.Max(courses[0].xMax, courses[1].xMax), courses[courses.Length - 1].yMax);

            var walls = new List<MeshFilter>();
            foreach (MeshFilter f in structure.GetComponentsInChildren<MeshFilter>())
                if ((timbers == null || !f.transform.IsChildOf(timbers)) && f.sharedMesh != null && f.TryGetComponent(out Renderer r) && r.enabled
                    && (!Application.isPlaying || f.sharedMesh.isReadable) && Overlaps(In(cache, r.bounds), hole)) walls.Add(f);
            if (!FaceAt(cache, walls, hole.center, out float face)) return false;

            if (timbers != null && !Between(cache, timbers, hides, face, ref hole)) return false;
            bool any = false;
            foreach (MeshFilter f in walls)
                foreach (Rect part in courses ?? new[] { hole })
                    if (Holed(f.sharedMesh, cache.worldToLocalMatrix * f.transform.localToWorldMatrix, part, face, out Mesh holed))
                    {
                        f.sharedMesh = holed;
                        any = true;
                    }
            if (!any) return false;

            Transform niche = Part(cache, Name, new Vector3(0f, 0f, face), courses != null ? Burrow(courses) : Cupboard(hole), courses != null ? new[] { stuffs[0] } : stuffs);
            // What it is stopped up with goes when the heap before it is dragged aside.
            if (courses != null) Part(visual, LootInteractable.PlugName, visual.InverseTransformPoint(cache.TransformPoint(0f, 0f, face)), Plug(courses), new[] { stuffs[0] });
            if (loot.TrapChestModel != null)
            {
                // It stands on a board as high as the sill of the frame, so that this does not hide its foot; or on the ground.
                float stands = courses != null ? 0f : hole.yMin + Bar - Worn, over = courses != null ? hole.yMax : HasShelf(hole) ? hole.yMin + hole.height * ShelfAt : hole.yMax - Bar;
                PutCasket(niche, loot, new Rect(hole.center.x, stands, courses != null ? Mathf.Min(courses[0].width, courses[1].width) : hole.width - Bar * 2f, over - stands));
            }
            return true;
        }

        private static Transform Part(Transform parent, string name, Vector3 at, Mesh mesh, Material[] stuffs)
        {
            var part = new GameObject(name).transform;
            part.SetParent(parent, false);
            part.localPosition = at;
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterials = stuffs;
            return part;
        }

        private static Rect[] Courses(float middle)
        {
            var courses = new Rect[Stones.Length];
            float foot = 0f;
            for (int i = 0; i < courses.Length; i++)
            {
                courses[i] = Rect.MinMaxRect(middle + Stones[i].from, foot, middle + Stones[i].to, foot + Stones[i].high);
                foot += Stones[i].high;
            }
            return courses;
        }

        // ---- Where it goes ----

        // A box of the world in the cache's own measure. Caches face along an axis of the world.
        private static Bounds In(Transform cache, Bounds world)
        {
            Vector3 half = cache.InverseTransformVector(world.extents);
            return new Bounds(cache.InverseTransformPoint(world.center), new Vector3(Mathf.Abs(half.x), Mathf.Abs(half.y), Mathf.Abs(half.z)) * 2f);
        }

        private static bool Overlaps(Bounds b, Rect hole) =>
            b.min.x < hole.xMax && b.max.x > hole.xMin && b.min.y < hole.yMax && b.max.y > hole.yMin && b.min.z < WallHang.Search && b.max.z > -WallHang.Search - Deep;

        // Moves the hole along the wall, behind what hides it, until it is clear of the timbers that stand on the wall.
        private static bool Between(Transform cache, Transform timbers, Bounds hides, float face, ref Rect hole)
        {
            var spans = new List<Vector2>();
            foreach (Transform t in timbers)
            {
                if (!t.TryGetComponent(out Renderer r)) continue;
                Bounds b = In(cache, r.bounds);
                if (b.min.z > face + Near || b.max.z < face || b.max.y <= hole.yMin || b.min.y >= hole.yMax) continue;
                spans.Add(new Vector2(b.min.x, b.max.x));
            }
            float reach = (hides.size.x - hole.width) * 0.5f - Cover * 0.5f;
            bool clear = WallHang.Between(hole.center.x, hole.width, spans, Clear, reach, out float at);
            hole.x = at - hole.width * 0.5f;
            return clear;
        }

        // Where the wall's face is behind a place: the nearest there is to the room.
        private static bool FaceAt(Transform cache, List<MeshFilter> walls, Vector2 place, out float face)
        {
            face = float.MinValue;
            foreach (MeshFilter f in walls)
            {
                Matrix4x4 stand = cache.worldToLocalMatrix * f.transform.localToWorldMatrix;
                Vector3[] points = f.sharedMesh.vertices;
                int[] corners = f.sharedMesh.triangles;
                for (int i = 0; i < corners.Length; i += 3)
                {
                    Vector3 a = stand.MultiplyPoint3x4(points[corners[i]]), b = stand.MultiplyPoint3x4(points[corners[i + 1]]), c = stand.MultiplyPoint3x4(points[corners[i + 2]]);
                    if (!FacesRoom(a, b, c, stand) || !Shares(a, b, c, place, out Vector3 share)) continue;
                    float z = a.z * share.x + b.z * share.y + c.z * share.z;
                    if (z < WallHang.Search && z > -WallHang.Search) face = Mathf.Max(face, z);
                }
            }
            return face > float.MinValue;
        }

        private static bool FacesRoom(Vector3 a, Vector3 b, Vector3 c, Matrix4x4 stand)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a) * Mathf.Sign(stand.determinant);
            return normal.z > Squarely * normal.magnitude && normal != Vector3.zero;
        }

        // How much of each corner of a triangle a place seen from the front has. False when it lies outside.
        private static bool Shares(Vector3 a, Vector3 b, Vector3 c, Vector2 p, out Vector3 share)
        {
            share = Vector3.zero;
            float whole = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y);
            if (Mathf.Abs(whole) < 1e-9f) return false;
            float v = ((p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y)) / whole, w = ((b.x - a.x) * (p.y - a.y) - (p.x - a.x) * (b.y - a.y)) / whole;
            share = new Vector3(1f - v - w, v, w);
            return share.x >= -1e-4f && v >= -1e-4f && w >= -1e-4f;
        }

        // ---- Cutting the wall ----

        // A corner of what is left of a triangle: where it is, seen from the front, and how much of each of the triangle's corners it has.
        private readonly struct Point
        {
            public readonly Vector2 At;
            public readonly Vector3 Share;
            public Point(Vector2 at, Vector3 share) => (At, Share) = (at, share);
            public static Point Between(Point a, Point b, float t) => new Point(Vector2.Lerp(a.At, b.At, t), Vector3.Lerp(a.Share, b.Share, t));
        }

        /// <summary>
        /// <paramref name="mesh"/> with a hole in those of its faces that lie in the wall's face: <paramref name="hole"/>, as it is
        /// seen from the front once <paramref name="stand"/> has put the mesh where it stands. The rest of it, and what is
        /// painted on it, stays as it was. False when none of it is there.
        /// </summary>
        private static bool Holed(Mesh mesh, Matrix4x4 stand, Rect hole, float face, out Mesh holed)
        {
            holed = null;
            Vector3[] points = mesh.vertices, normals = mesh.normals;
            Vector4[] tangents = mesh.tangents;
            Vector2[] uv = mesh.uv;
            int count = points.Length;
            var placed = new Vector3[count];
            for (int i = 0; i < count; i++) placed[i] = stand.MultiplyPoint3x4(points[i]);
            List<Vector3> newPoints = new List<Vector3>(points), newNormals = new List<Vector3>(normals);
            var newTangents = new List<Vector4>(tangents);
            var newUv = new List<Vector2>(uv);
            var parts = new List<int>[mesh.subMeshCount];
            bool any = false;
            for (int part = 0; part < parts.Length; part++)
            {
                int[] corners = mesh.GetTriangles(part);
                List<int> kept = parts[part] = new List<int>(corners.Length);
                for (int i = 0; i < corners.Length; i += 3)
                {
                    int ia = corners[i], ib = corners[i + 1], ic = corners[i + 2];
                    Vector3 a = placed[ia], b = placed[ib], c = placed[ic];
                    bool inFace = Mathf.Abs(a.z - face) < Near && Mathf.Abs(b.z - face) < Near && Mathf.Abs(c.z - face) < Near && FacesRoom(a, b, c, stand);
                    if (!inFace || Mathf.Max(a.x, b.x, c.x) <= hole.xMin || Mathf.Min(a.x, b.x, c.x) >= hole.xMax || Mathf.Max(a.y, b.y, c.y) <= hole.yMin || Mathf.Min(a.y, b.y, c.y) >= hole.yMax)
                    {
                        kept.AddRange(new[] { ia, ib, ic });
                        continue;
                    }
                    any = true;
                    var left = new List<Point> { new Point(a, Vector3.right), new Point(b, Vector3.up), new Point(c, Vector3.forward) };
                    // What is left of it on each side of the hole in turn; the last of it lies over the hole.
                    foreach ((Vector2 off, float edge) in new[] { (Vector2.left, -hole.xMin), (Vector2.right, hole.xMax), (Vector2.down, -hole.yMin), (Vector2.up, hole.yMax) })
                    {
                        List<Point> beyond = Side(left, off, edge, true);
                        for (int k = 1; k + 1 < beyond.Count; k++)
                            foreach (Point p in new[] { beyond[0], beyond[k], beyond[k + 1] })
                            {
                                kept.Add(newPoints.Count);
                                newPoints.Add(points[ia] * p.Share.x + points[ib] * p.Share.y + points[ic] * p.Share.z);
                                if (normals.Length == count) newNormals.Add((normals[ia] * p.Share.x + normals[ib] * p.Share.y + normals[ic] * p.Share.z).normalized);
                                if (tangents.Length == count)
                                {
                                    Vector4 t = tangents[ia] * p.Share.x + tangents[ib] * p.Share.y + tangents[ic] * p.Share.z;
                                    newTangents.Add(new Vector4(t.x, t.y, t.z, tangents[ia].w));
                                }
                                if (uv.Length == count) newUv.Add(uv[ia] * p.Share.x + uv[ib] * p.Share.y + uv[ic] * p.Share.z);
                            }
                        left = Side(left, off, edge, false);
                        if (left.Count < 3) break;
                    }
                }
            }
            if (!any) return false;
            holed = new Mesh { name = mesh.name, indexFormat = newPoints.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            holed.SetVertices(newPoints);
            if (normals.Length == count) holed.SetNormals(newNormals);
            if (tangents.Length == count) holed.SetTangents(newTangents);
            if (uv.Length == count) holed.SetUVs(0, newUv);
            holed.subMeshCount = parts.Length;
            for (int part = 0; part < parts.Length; part++) holed.SetTriangles(parts[part], part);
            holed.RecalculateBounds();
            return true;
        }

        // What of a face lies further along "off" than "edge", or the rest of it.
        private static List<Point> Side(List<Point> of, Vector2 off, float edge, bool beyond)
        {
            var side = new List<Point>(of.Count + 1);
            for (int i = 0; i < of.Count; i++)
            {
                Point a = of[i], b = of[(i + 1) % of.Count];
                float da = Vector2.Dot(a.At, off) - edge, db = Vector2.Dot(b.At, off) - edge;
                if (da > 0f == beyond) side.Add(a);
                if (da > 0f != db > 0f) side.Add(Point.Between(a, b, da / (da - db)));
            }
            return side;
        }

        // ---- What is in the hole ----

        // Flat faces of up to three stuffs. Pictures lie on them in metres.
        private sealed class Faces
        {
            private readonly List<Vector3> _points = new List<Vector3>(), _normals = new List<Vector3>();
            private readonly List<Vector2> _uv = new List<Vector2>();
            private readonly List<int>[] _parts;

            public Faces(int parts)
            {
                _parts = new List<int>[parts];
                for (int i = 0; i < parts; i++) _parts[i] = new List<int>();
            }

            // A face with these corners in order round it, seen from the way it faces.
            public void Add(int part, Vector3 facing, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int first = _points.Count;
                Vector3 across = (b - a).normalized, up = Vector3.Cross(facing.normalized, across);
                foreach (Vector3 p in new[] { a, b, c, d })
                {
                    _points.Add(p);
                    _normals.Add(facing.normalized);
                    _uv.Add(new Vector2(Vector3.Dot(p, across), Vector3.Dot(p, up)));
                }
                bool turned = Vector3.Dot(Vector3.Cross(b - a, c - a), facing) < 0f;
                _parts[part].AddRange(turned ? new[] { first, first + 2, first + 1, first, first + 3, first + 2 } : new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }

            // One that faces up or down, from x0 to x1 and from z0 to z1.
            public void Level(bool up, float x0, float x1, float y, float z0, float z1) =>
                Add(0, up ? Vector3.up : Vector3.down, new Vector3(x0, y, z0), new Vector3(x1, y, z0), new Vector3(x1, y, z1), new Vector3(x0, y, z1));

            // One that faces the room.
            public void Front(Rect r, float z) =>
                Add(0, Vector3.forward, new Vector3(r.xMin, r.yMin, z), new Vector3(r.xMax, r.yMin, z), new Vector3(r.xMax, r.yMax, z), new Vector3(r.xMin, r.yMax, z));

            // Its two upright sides, from z0 to z1: facing each other, or away from each other.
            public void Sides(Rect r, float z0, float z1, bool inward)
            {
                Add(0, inward ? Vector3.right : Vector3.left, new Vector3(r.xMin, r.yMin, z0), new Vector3(r.xMin, r.yMin, z1), new Vector3(r.xMin, r.yMax, z1), new Vector3(r.xMin, r.yMax, z0));
                Add(0, inward ? Vector3.left : Vector3.right, new Vector3(r.xMax, r.yMin, z0), new Vector3(r.xMax, r.yMin, z1), new Vector3(r.xMax, r.yMax, z1), new Vector3(r.xMax, r.yMax, z0));
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(_points);
                mesh.SetNormals(_normals);
                mesh.SetUVs(0, _uv);
                mesh.subMeshCount = _parts.Length;
                for (int part = 0; part < _parts.Length; part++) mesh.SetTriangles(_parts[part], part);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        private static bool HasShelf(Rect hole) => hole.height >= ShelfFrom;

        /// <summary>A cupboard in a hole, from the wall's face inward. Its lining, the uprights of its frame and the level pieces are apart.</summary>
        private static Mesh Cupboard(Rect hole)
        {
            var faces = new Faces(3);
            const float back = -Deep;
            faces.Front(hole, back);
            faces.Sides(hole, back, 0f, true);
            faces.Level(false, hole.xMin, hole.xMax, hole.yMax, back, 0f);
            faces.Level(true, hole.xMin, hole.xMax, hole.yMin, back, 0f);
            faces.Level(true, hole.xMin, hole.xMax, hole.yMin + Bar - Worn, back, -BarDeep);   // what is in it stands on this

            // The frame, cut on the slant where two of its pieces meet.
            Vector2[] Round(float within) => new[] { new Vector2(hole.xMin + within, hole.yMin + within), new Vector2(hole.xMax - within, hole.yMin + within), new Vector2(hole.xMax - within, hole.yMax - within), new Vector2(hole.xMin + within, hole.yMax - within) };
            Vector2[] outer = Round(0f), front = Round(Bar - Worn), inner = Round(Bar);
            Vector3[] ways = { Vector3.up, Vector3.left, Vector3.down, Vector3.right };   // into the opening, from its foot round
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4, part = i % 2 == 0 ? 2 : 1;
                Vector3 At(Vector2 p, float z) => new Vector3(p.x, p.y, z);
                faces.Add(part, Vector3.forward, At(outer[i], -Behind), At(outer[j], -Behind), At(front[j], -Behind), At(front[i], -Behind));
                faces.Add(part, Vector3.forward + ways[i], At(front[i], -Behind), At(front[j], -Behind), At(inner[j], -Behind - Worn), At(inner[i], -Behind - Worn));
                faces.Add(part, ways[i], At(inner[i], -Behind - Worn), At(inner[j], -Behind - Worn), At(inner[j], -BarDeep), At(inner[i], -BarDeep));
            }
            if (HasShelf(hole))
            {
                float y = hole.yMin + hole.height * ShelfAt, edge = -BarDeep - 0.012f;
                faces.Level(true, hole.xMin, hole.xMax, y + ShelfThick, back, edge);
                faces.Level(false, hole.xMin, hole.xMax, y, back, edge);
                faces.Front(new Rect(hole.xMin, y, hole.width, ShelfThick), edge);
            }
            return faces.ToMesh(Name);
        }

        // A hole that courses of stones have been taken out of: a course that is wider than the next has a ledge over it, or under it.
        private static Mesh Burrow(Rect[] courses)
        {
            var faces = new Faces(1);
            const float back = -Deep;
            for (int i = 0; i < courses.Length; i++)
            {
                Rect c = courses[i];
                faces.Front(c, back);
                faces.Sides(c, back, 0f, true);
                if (i == 0) faces.Level(true, c.xMin, c.xMax, c.yMin + 0.002f, back, 0f);
                if (i == courses.Length - 1)
                {
                    faces.Level(false, c.xMin, c.xMax, c.yMax, back, 0f);
                    continue;
                }
                Rect next = courses[i + 1];
                faces.Level(next.xMin < c.xMin, Mathf.Min(c.xMin, next.xMin), Mathf.Max(c.xMin, next.xMin), c.yMax, back, 0f);
                faces.Level(next.xMax > c.xMax, Mathf.Min(c.xMax, next.xMax), Mathf.Max(c.xMax, next.xMax), c.yMax, back, 0f);
            }
            return faces.ToMesh(Name);
        }

        // The stones that stop it up: some have worked out of the wall's face a little, some in.
        private static Mesh Plug(Rect[] courses)
        {
            var faces = new Faces(1);
            const float back = -0.08f;
            for (int i = 0; i < courses.Length; i++)
            {
                Rect c = courses[i];
                float front = Stones[i].proud;
                faces.Front(c, front);
                faces.Sides(c, back, front, false);
                faces.Level(true, c.xMin, c.xMax, c.yMax, back, front);
                faces.Level(false, c.xMin, c.xMax, c.yMin, back, front);
            }
            return faces.ToMesh(LootInteractable.PlugName);
        }

        // Stands the casket in the hole, open. "inside": from the middle of where it stands, how wide and how high there is room.
        private static void PutCasket(Transform niche, LootConfig loot, Rect inside)
        {
            var holder = new GameObject(CasketName).transform;
            holder.SetParent(niche, false);
            float wide = Mathf.Min(CasketWide, inside.width * 0.8f, inside.height / CasketHigh);
            GameObject casket = ModelFit.Place(loot.TrapChestModel, holder, ModelFit.Measure.LongestHorizontal, wide, loot.TrapChestYaw);
            foreach (Collider c in casket.GetComponentsInChildren<Collider>()) c.enabled = false;
            Bounds b = ModelFit.LocalBounds(holder, casket);
            holder.localPosition = new Vector3(inside.x - b.center.x, inside.y - b.min.y, -Deep + CasketBack - b.min.z);
            LootInteractable.RaiseLid(holder);
            holder.gameObject.AddComponent<DistanceCull>().Configure(SeenFrom);
        }
    }
}
