using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Game;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// The undercity's stone where it goes round a corner. Along two edges of the free pillars, in two corners of most rooms and on some
    /// of the piers the stone and its mirror image met, like a blot on folded paper (2026-12-26). These look at the shafts made for the
    /// pillars, and at every edge of every pillar and every wall of the map as it is built.
    /// </summary>
    public sealed class StoneRoundCornersTests
    {
        private const string Map = "Assets/Gravelight/Scenes/UndercityGreybox.unity";
        private const float Half = PillarShafts.KitWide * 0.5f + PillarShafts.Proud;
        private static readonly Vector3[] Middles = { new Vector3(-PillarShafts.Off, 0f, -PillarShafts.Off), new Vector3(PillarShafts.Off, 0f, -PillarShafts.Off), new Vector3(-PillarShafts.Off, 0f, PillarShafts.Off), new Vector3(PillarShafts.Off, 0f, PillarShafts.Off) };
        // The edges of a pillar, by the two sides that meet there: each to the left of the other as one looks at the edge.
        private static readonly (Vector3 left, Vector3 right)[] Edges =
        {
            (Vector3.back, Vector3.right), (Vector3.right, Vector3.forward), (Vector3.forward, Vector3.left), (Vector3.left, Vector3.back),
        };
        private readonly List<Object> _made = new List<Object>();
        private Scene _scene;
        private Transform _root;

        [TearDown]
        public void Clear()
        {
            _made.ForEach(Object.DestroyImmediate);
            _made.Clear();
            if (_root != null) EditorSceneManager.CloseScene(_scene, true);
            _root = null;
        }

        private Mesh Shafts()
        {
            Mesh shafts = PillarShafts.Make();
            _made.Add(shafts);
            return shafts;
        }

        // The rooms of the built map: the holder of each one's piece of the kit, with what it is.
        private List<(KitTile tile, Transform holder)> Rooms()
        {
            _scene = EditorSceneManager.OpenScene(Map, OpenSceneMode.Additive);
            _root = _scene.GetRootGameObjects().Select(g => g.transform).First(t => t.Find("Structure") != null);
            var layout = ScriptableObject.CreateInstance<ManorConfig>();
            _made.Add(layout);
            UndercityLayout.Fill(layout);
            Transform structure = _root.Find("Structure");
            return layout.KitTiles.Where(t => !t.Hall)
                .Select(t => (t, structure.Cast<Transform>().First(h => Vector3.Distance(h.position, t.Position) < 0.1f && h.Find("Piece") != null))).ToList();
        }

        [Test]
        public void TheStone_LiesOnTheShafts_InMetres_TheRightWayRound()
        {
            Mesh shafts = Shafts();
            Vector3[] at = shafts.vertices, facing = shafts.normals;
            Vector2[] picture = shafts.uv;
            int[] corners = shafts.triangles;
            for (int t = 0; t < corners.Length; t += 3)
            {
                int a = corners[t], b = corners[t + 1], c = corners[t + 2];
                Vector3 across = Vector3.Cross(at[b] - at[a], at[c] - at[a]);
                Vector2 u = picture[b] - picture[a], v = picture[c] - picture[a];
                Assert.Greater(Vector3.Dot(across.normalized, facing[a]), 0.999f, "it faces the way it is seen from");
                Vector3 middle = Middles.OrderBy(m => Vector3.Distance(m, new Vector3(at[a].x, 0f, at[a].z))).First();
                Assert.Greater(Vector3.Dot(facing[a], new Vector3(at[a].x + at[b].x + at[c].x, 0f, at[a].z + at[b].z + at[c].z) / 3f - middle), 0.3f, "and that is outside");
                // The same size on the stone as on its picture, which is laid on by height, so that it is a little stretched where the cut
                // runs out; and not turned over, or it would be the mirror image after all.
                float upright = Mathf.Sqrt(1f - facing[a].y * facing[a].y);
                Assert.Greater(upright, 0.94f, "nowhere stretched by more than a hair");
                Assert.AreEqual(across.magnitude * upright, u.y * v.x - u.x * v.y, across.magnitude * 0.005f + 1e-6f, $"at {at[a]}");
            }
        }

        [Test]
        public void TheShafts_AreClosedAllRound_AndGoRoundTheKits()
        {
            Mesh shafts = Shafts();
            Vector3[] at = shafts.vertices;
            int[] corners = shafts.triangles;
            (int, int, int) Spot(Vector3 p) => (Mathf.RoundToInt(p.x * 10000f), Mathf.RoundToInt(p.y * 10000f), Mathf.RoundToInt(p.z * 10000f));
            var open = new HashSet<((int, int, int), (int, int, int))>();
            for (int t = 0; t < corners.Length; t += 3)
                for (int k = 0; k < 3; k++)
                {
                    (int, int, int) from = Spot(at[corners[t + k]]), to = Spot(at[corners[t + (k + 1) % 3]]);
                    if (!open.Remove((to, from))) Assert.IsTrue(open.Add((from, to)), $"two triangles on the same side of one line, at {from}");
                }
            Assert.AreEqual(32, open.Count, "only the feet and the heads of the four are open: four lines each");
            Assert.IsTrue(open.All(line => line.Item1.Item2 == line.Item2.Item2), "and those are level");
            Assert.Less(shafts.bounds.min.y, PillarShafts.KitFoot - 0.02f, "into the kit's foot");
            Assert.Greater(shafts.bounds.max.y, PillarShafts.KitHead + 0.02f, "and its head");

            // The kit's edges, where these are cut off: still behind the stone.
            float cutAt = (2f * Half - PillarShafts.Cut) / Mathf.Sqrt(2f), kitsEdge = PillarShafts.KitWide / Mathf.Sqrt(2f);
            Assert.Greater(cutAt - kitsEdge, 0.0025f, "how far the kit's edge lies behind the cut one, metres");
        }

        [Test]
        public void TheStone_RunsOnRoundThreeEdges_AndBeginsAgainAtTheOneThatLooksIntoTheCorner()
        {
            Mesh shafts = Shafts();
            Vector3[] at = shafts.vertices, facing = shafts.normals;
            Vector2[] picture = shafts.uv;
            var begins = new HashSet<float>();
            foreach (Vector3 middle in Middles)
            {
                // Half way up, on a flat side, close to its edges: what the picture shows there.
                float On(Vector3 side, Vector3 edge)
                {
                    var points = Enumerable.Range(0, at.Length).Where(i => Vector3.Distance(facing[i], side) < 0.01f && Vector3.Distance(new Vector3(at[i].x, 0f, at[i].z), middle) < 0.7f && at[i].y > 1f && at[i].y < 3.3f - PillarShafts.Cut).ToArray();
                    Assert.IsNotEmpty(points, $"a side that looks {side} at {middle}");
                    return picture[points.OrderByDescending(i => Vector3.Dot(at[i] - middle, edge)).First()].x;
                }
                foreach ((Vector3 left, Vector3 right) in Edges)
                {
                    float step = On(right, left) - On(left, right), slant = PillarShafts.Cut * Mathf.Sqrt(2f);
                    bool outward = Vector3.Dot((left + right).normalized, middle.normalized) > 0.99f;
                    if (outward)
                    {
                        Assert.Less(step, -1f, $"the edge at {middle} that looks into the corner: here it begins again");
                        begins.Add(On(right, left));
                    }
                    else Assert.AreEqual(slant, step, 0.001f, $"the edge at {middle} between the sides that look {left} and {right}: it runs on across the cut");
                }
            }
            Assert.AreEqual(4, begins.Count, "each of the four begins at another place of the picture");
        }

        [Test]
        public void NoEdgeOfAPillar_ShowsTheStoneAndItsMirrorImage()
        {
            int looked = 0;
            var mirrored = new List<string>();
            foreach ((KitTile tile, Transform holder) in Rooms())
            {
                LetRaysFind(holder);
                foreach (Vector3 middle in Middles)
                    foreach ((Vector3 left, Vector3 right) in Edges)
                    {
                        // As far to the left of the edge as to the right of it: does the picture show the same there?
                        const float Out = PillarShafts.KitWide * 0.5f;
                        Vector3 at = tile.Position + middle + Vector3.up * 2f;
                        float most = new[] { 0.15f, 0.25f, 0.35f }.Max(d => Apart(Shown(holder, at + right * (Out - d) + left, left), Shown(holder, at + left * (Out - d) + right, right)));
                        if (most < 0.03f) mirrored.Add($"{tile.Stone} room at {tile.Position}, pillar at {middle}, edge to {left + right}");
                        looked++;
                    }
            }
            Assert.AreEqual(9 * 16, looked, "edges looked at");
            Assert.IsEmpty(mirrored, $"{mirrored.Count} of {looked} edges");
        }

        [Test]
        public void NoEdgeOfTheWalls_ShowsTheStonesAndTheirMirrorImage()
        {
            // The face of a wall, how far a pier stands out from it and to either side of its middle, and where along the wall the piers are, from the middle of the room.
            const float Wall = UndercityLayout.Cell * 0.5f, Out = 0.35f;
            float[] piers = { -2f, 2f };
            int corners = 0, edges = 0;
            var mirrored = new List<string>();
            foreach ((KitTile tile, Transform holder) in Rooms())
            {
                LetRaysFind(holder);
                Vector3 middle = tile.Position + Vector3.up * 2f;
                void Look(string what, float[] far, System.Func<float, Vector3> one, Vector3 oneLooks, System.Func<float, Vector3> other, Vector3 otherLooks)
                {
                    float most = far.Max(d => Apart(Shown(holder, one(d) + oneLooks * 1.2f, oneLooks), Shown(holder, other(d) + otherLooks * 1.2f, otherLooks)));
                    if (most < 0.15f) mirrored.Add($"{tile.Stone} room at {tile.Position}, {what}: {most:0.00} of its picture apart");
                }
                for (int i = 0; i < 4; i++)
                {
                    // Into the room from a wall, and along it.
                    Vector3 into = Quaternion.Euler(0f, 90f * i, 0f) * Vector3.forward, along = Quaternion.Euler(0f, 90f * i, 0f) * Vector3.right;
                    Vector3 corner = middle + (along - into) * Wall;
                    Look($"corner to {along - into}", new[] { 0.15f, 0.3f, 0.7f, 1.1f, 1.5f }, d => corner - along * d, into, d => corner + into * d, -along);
                    corners++;
                    foreach (float pier in piers)
                        foreach (float side in new[] { -1f, 1f })
                        {
                            Vector3 edge = middle - into * (Wall - Out) + along * (pier + side * Out);
                            Look($"pier at {edge}", new[] { 0.08f, 0.16f, 0.24f, 0.32f }, d => edge - along * (side * d), into, d => edge - into * d, along * side);
                            edges++;
                        }
                }
            }
            Assert.AreEqual((9 * 4, 9 * 16), (corners, edges), "corners and edges of piers looked at");
            Assert.IsEmpty(mirrored, $"{mirrored.Count} of {corners + edges}");
        }

        // What there is to see has to be there for a ray as well, in the parts it is drawn in.
        private static void LetRaysFind(Transform room)
        {
            foreach (MeshRenderer seen in room.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled))
            {
                if (!seen.TryGetComponent(out MeshCollider solid)) solid = seen.gameObject.AddComponent<MeshCollider>();
                solid.sharedMesh = seen.GetComponent<MeshFilter>().sharedMesh;
            }
            Physics.SyncTransforms();
        }

        // How far apart two places of a picture that repeats are, along or up, as a share of it.
        private static float Apart(Vector2 a, Vector2 b) => Mathf.Max(Mathf.Abs(Mathf.DeltaAngle(a.x * 360f, b.x * 360f)), Mathf.Abs(Mathf.DeltaAngle(a.y * 360f, b.y * 360f))) / 360f;

        // Which place of its picture the stone shows on what looks one way, before a place in a room.
        private static Vector2 Shown(Transform room, Vector3 before, Vector3 looks)
        {
            RaycastHit[] hits = Physics.RaycastAll(before, -looks, 2f).Where(h => h.transform.IsChildOf(room) && h.collider.GetComponent<Renderer>() is Renderer r && r.enabled).OrderBy(h => h.distance).ToArray();
            Assert.IsNotEmpty(hits, $"nothing before {before} that looks {looks}");
            RaycastHit hit = hits[0];
            Assert.Greater(Vector3.Dot(hit.normal, looks), 0.99f, $"what is before {before} does not look {looks}");
            Mesh mesh = ((MeshCollider)hit.collider).sharedMesh;
            int part = Enumerable.Range(0, mesh.subMeshCount).First(i => hit.triangleIndex * 3 < mesh.GetSubMesh(i).indexStart + mesh.GetSubMesh(i).indexCount);
            Material stone = hit.collider.GetComponent<Renderer>().sharedMaterials[part];
            Vector2 moved = stone.GetTextureOffset("_BaseColorMap"), scale = stone.GetTextureScale("_BaseColorMap");
            // Laid on from the side (triplanar), or in the measure of the shape itself.
            Vector2 place = stone.GetFloat("_UVBase") > 4.5f ? new Vector2(Mathf.Abs(looks.x) > 0.5f ? hit.point.z : hit.point.x, hit.point.y) * stone.GetFloat("_TexWorldScale") : hit.textureCoord;
            return place * scale + moved;
        }

        [Test]
        public void EveryRoomsShafts_AreOfTheStoneOfItsWalls()
        {
            foreach ((KitTile tile, Transform holder) in Rooms())
            {
                Transform shafts = holder.Find(PillarShafts.Name);
                Assert.IsNotNull(shafts, $"{tile.Stone} room");
                Material worn = shafts.GetComponent<Renderer>().sharedMaterial;
                Material[] walls = holder.Find("Piece").GetComponentsInChildren<Renderer>().Where(r => r.enabled).SelectMany(r => r.sharedMaterials).Distinct().Where(m => m.GetTexture("_BaseColorMap") == worn.GetTexture("_BaseColorMap") && m.GetColor("_BaseColor") == worn.GetColor("_BaseColor")).ToArray();
                Assert.IsNotEmpty(walls, $"{tile.Stone} room: {worn.name} is on no wall of it");
                Assert.AreEqual(walls[0].GetFloat("_TexWorldScale"), worn.GetTextureScale("_BaseColorMap").x, 0.0001f, $"{worn.name}: as large as on the walls");
                Assert.AreEqual(walls[0].GetFloat("_SmoothnessRemapMin"), worn.GetFloat("_SmoothnessRemapMin"), 0.0001f, $"{worn.name}: as wet as the walls");
                Assert.AreEqual(0f, worn.GetFloat("_UVBase"), worn.name);
            }
        }

        [Test]
        public void NothingThatStandsInARoom_SticksInTheShafts()
        {
            var stuck = new List<string>();
            List<(KitTile tile, Transform holder)> rooms = Rooms();
            Renderer[] things = _root.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled && !r.transform.IsChildOf(_root.Find("Structure"))).ToArray<Renderer>();
            Assert.Greater(things.Length, 200, "things in the map");
            foreach ((KitTile tile, _) in rooms)
                foreach (Vector3 middle in Middles)
                {
                    var shaft = new Bounds(tile.Position + middle + Vector3.up * 2f, new Vector3(2f * Half - 0.01f, 2.7f, 2f * Half - 0.01f));
                    foreach (Renderer thing in things.Where(r => r.bounds.Intersects(shaft)))
                    {
                        if (!thing.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null || !filter.sharedMesh.isReadable) continue;
                        int inside = filter.sharedMesh.vertices.Count(p => shaft.Contains(thing.transform.TransformPoint(p)));
                        if (inside > 0) stuck.Add($"{thing.transform.parent.name}/{thing.name} in the {tile.Stone} room at {tile.Position + middle}: {inside} points");
                    }
                }
            Assert.IsEmpty(stuck);
        }
    }
}
