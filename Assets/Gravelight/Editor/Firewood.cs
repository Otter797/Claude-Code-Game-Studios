using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// A rack of firewood, made entirely here: short logs, round ones and quartered ones, dropped into it one on another and left
    /// to settle, so that each lies on those below it. Bark and ends are the chopping block's (see <see cref="ChoppingBlock"/>).
    /// It stands on y = 0 with the logs' ends to the front.
    /// </summary>
    public static class Firewood
    {
        /// <summary>The rack's id in the decor catalogue.</summary>
        public const string Id = "firewood";
        /// <summary>How much room there is between its uprights, how high it is stacked and how long its logs are, metres.</summary>
        public const float Wide = 1.2f, High = 0.68f, Length = 0.36f;
        /// <summary>How high above the floor the logs lie, on its two rails, metres.</summary>
        public const float Foot = 0.085f;
        /// <summary>Where the made rack is saved.</summary>
        public const string PrefabPath = MadeModel.Folder + "/firewood.prefab";

        // Raised whenever the shape below changes, so that it is made again.
        private const string Stamp = "firewood-v3";
        private const string SplitPath = "Assets/Gravelight/Materials/Decor/Firewood_Split.mat";
        private const int Around = 12, Arc = 6;

        /// <summary>A log of the stack: its outline (against the clock as one looks along -z, x to the right), and where that is.</summary>
        public sealed class Log
        {
            /// <summary>The middle of the outline, across from the rack's middle and up from the floor, metres.</summary>
            public Vector2 At;
            /// <summary>How far it is turned, degrees against the clock.</summary>
            public float Roll;
            /// <summary>The corners about its middle: first those of the edges with bark on, then the split ones.</summary>
            public readonly List<Vector2> Ring = new List<Vector2>();
            /// <summary>How many of its edges have bark on them.</summary>
            public int Barked;
            /// <summary>Where the tree's heart is, from the middle of the outline, and how thick the tree was.</summary>
            public Vector2 Heart;
            /// <summary>The radius of the tree it was cut from.</summary>
            public float Whole;
            /// <summary>The radius of the ring that goes round it.</summary>
            public float Radius;

            /// <summary>Its corners as they lie in the stack.</summary>
            public Vector2[] Lying() => Ring.ConvertAll(p => At + (Vector2)(Quaternion.Euler(0f, 0f, Roll) * p)).ToArray();
        }

        /// <summary>The rack, made when missing or out of date. Null outside HDRP.</summary>
        public static GameObject Build(bool force = false)
        {
            if (ChoppingBlock.Build() == null) return null;
            var bark = AssetDatabase.LoadAssetAtPath<Material>("Assets/Gravelight/Materials/Decor/Block_Bark.mat");
            var ends = AssetDatabase.LoadAssetAtPath<Material>("Assets/Gravelight/Materials/Decor/Block_Grain.mat");
            Material split = OakFurniture.LitAt(SplitPath), oak = OakFurniture.Oak();
            if (bark == null || ends == null || split == null || oak == null) return null;
            ManorArt.Oak(split, new Color(1.5f, 1.22f, 0.92f));   // wood that was never planed nor smoked
            if (!force && MadeModel.IsMade(PrefabPath, Stamp, out GameObject made)) return made;
            return MadeModel.SavePrefab(PrefabPath, Stamp,
                new MadeModel.Part("Logs", MadeModel.Save(Shape(Stack()), MadeModel.Folder + "/firewood_mesh.asset"), new[] { bark, ends, split }, Vector3.zero, Quaternion.identity, Vector3.one),
                new MadeModel.Part("Rack", MadeModel.Save(Rack(), MadeModel.Folder + "/firewood_rack.asset"), new[] { oak }, Vector3.zero, Quaternion.identity, Vector3.one));
        }

        private static float Chance(int log, int what) => RingNoise.At(log * 3f + 0.5f, what * 7f + 0.5f, 14.5f, 997, 997);

        // ---- The stack ----

        /// <summary>
        /// The logs as they lie. Each starts in the lowest place that is free for the ring round it; then all of them are let go,
        /// in a scene of their own, until they lie still.
        /// </summary>
        public static List<Log> Stack()
        {
            const float scale = 10f, step = 1f / 100f;   // what is as small as a log hardly touches in this engine: it is dropped ten times as large
            const int steps = 1500;
            List<Log> logs = Lay();
            Scene scene = EditorSceneManager.NewPreviewScene();
            try
            {
                PhysicsScene2D physics = scene.GetPhysicsScene2D();
                var rough = new PhysicsMaterial2D("wood") { friction = 0.55f, bounciness = 0f };
                void Wall(Vector2 at, Vector2 size)
                {
                    var wall = new GameObject("Wall");
                    SceneManager.MoveGameObjectToScene(wall, scene);
                    wall.transform.position = at * scale;
                    var box = wall.AddComponent<BoxCollider2D>();
                    box.size = size * scale;
                    box.sharedMaterial = rough;
                }
                Wall(new Vector2(0f, Foot - 0.1f), new Vector2(Wide + 1f, 0.2f));
                foreach (float side in new[] { -1f, 1f }) Wall(new Vector2(side * (Wide * 0.5f + 0.1f), 1f), new Vector2(0.2f, 3f));
                var bodies = new List<Rigidbody2D>();
                foreach (Log log in logs)
                {
                    var thing = new GameObject("Log");
                    SceneManager.MoveGameObjectToScene(thing, scene);
                    thing.transform.SetPositionAndRotation(log.At * scale, Quaternion.Euler(0f, 0f, log.Roll));
                    var body = thing.AddComponent<Rigidbody2D>();
                    body.angularDamping = 1.5f;
                    var outline = thing.AddComponent<PolygonCollider2D>();
                    outline.SetPath(0, log.Ring.ConvertAll(p => p * scale));
                    outline.sharedMaterial = rough;
                    bodies.Add(body);
                }
                for (int i = 0; i < steps; i++) physics.Simulate(step);
                for (int i = 0; i < logs.Count; i++)
                {
                    logs[i].At = bodies[i].position / scale;
                    logs[i].Roll = bodies[i].rotation;
                }
                Object.DestroyImmediate(rough);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
            return logs;
        }

        // Logs one after another, each at the lowest place where the ring round it is held: by the floor, by two others or by one and a
        // side. It stops at the first that would lie higher than the rack is filled.
        private static List<Log> Lay()
        {
            const float touch = 1e-4f, half = Wide * 0.5f;
            var laid = new List<Log>();
            for (int n = 0; n < 400; n++)
            {
                Log log = Cut(n);
                float r = log.Radius;
                var best = new Vector2(0f, float.MaxValue);
                void Try(Vector2 p)
                {
                    if (Mathf.Abs(p.x) > half - r + touch || p.y < Foot + r - touch || p.y > best.y - touch) return;
                    foreach (Log other in laid)
                        if ((other.At - p).magnitude < other.Radius + r - touch) return;
                    best = p;
                }
                Try(new Vector2(r - half, Foot + r));
                foreach (Log one in laid)
                {
                    float reach = one.Radius + r, up = one.At.y - Foot - r;
                    if (Mathf.Abs(up) < reach) Try(new Vector2(one.At.x + Mathf.Sqrt(reach * reach - up * up), Foot + r));
                    foreach (float side in new[] { r - half, half - r })
                    {
                        float off = side - one.At.x;
                        if (Mathf.Abs(off) < reach) Try(new Vector2(side, one.At.y + Mathf.Sqrt(reach * reach - off * off)));
                    }
                    foreach (Log two in laid)
                    {
                        Vector2 between = two.At - one.At;
                        float apart = between.magnitude, second = two.Radius + r;
                        if (between.x <= 0f || apart >= reach + second) continue;
                        float along = (reach * reach - second * second + apart * apart) / (2f * apart), rise = reach * reach - along * along;
                        if (rise > 0f) Try(one.At + between / apart * along + new Vector2(-between.y, between.x) / apart * Mathf.Sqrt(rise));
                    }
                }
                if (best.y + r > High * 1.36f) return laid;   // they lie so much closer once they have settled
                log.At = best;
                laid.Add(log);
            }
            return laid;
        }

        // What was cut: thin logs left whole, and thicker ones quartered.
        private static Log Cut(int n)
        {
            var log = new Log { Roll = Chance(n, 6) * 360f };
            float Rough(float degrees) => 1f + 0.09f * (RingNoise.At(n * 1.7f, degrees / 360f * 5f, 0.5f, 5, 997) - 0.8f);
            Vector2 Way(float degrees) => new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));
            if (Chance(n, 1) < 0.42f)
            {
                log.Whole = log.Radius = Mathf.Lerp(0.034f, 0.058f, Chance(n, 2));
                for (int i = 0; i < Around; i++) log.Ring.Add(Way(i * 360f / Around) * (log.Radius * Rough(i * 360f / Around)));
                log.Barked = Around;
                return log;
            }
            // The ring round a quarter goes through its three corners, 0.707 times as thick as the tree.
            log.Whole = Mathf.Lerp(0.066f, 0.098f, Chance(n, 2));
            log.Radius = log.Whole * 0.7071f;
            log.Heart = new Vector2(-0.5f, -0.5f) * log.Whole;
            for (int i = 0; i <= Arc; i++) log.Ring.Add(log.Heart + Way(90f * i / Arc) * (log.Whole * Mathf.Min(1f, Rough(90f * i / Arc))));
            log.Ring.Add(log.Heart);
            log.Barked = Arc;
            return log;
        }

        // ---- The shape ----

        /// <summary>The logs' mesh: bark, ends, and the faces that the axe laid open.</summary>
        public static Mesh Shape(List<Log> logs)
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var picture = new List<Vector2>();
            var corners = new[] { new List<int>(), new List<int>(), new List<int>() };
            for (int n = 0; n < logs.Count; n++)
            {
                Log log = logs[n];
                float half = Length * 0.5f * (0.92f + 0.1f * Chance(n, 3)), forward = 0.03f * (Chance(n, 4) - 0.5f);
                Quaternion turn = Quaternion.Euler(0f, 0f, log.Roll);
                void Corner(Vector2 p, float z, Vector3 normal, Vector2 uv)
                {
                    points.Add((Vector3)log.At + turn * new Vector3(p.x, p.y, 0f) + Vector3.forward * (forward + z));
                    normals.Add(turn * normal);
                    picture.Add(uv);
                }
                void Side(List<int> of, Vector2 a, Vector2 b, Vector2 facingA, Vector2 facingB, Vector2 uvA, Vector2 uvB, Vector2 along)
                {
                    int first = points.Count;
                    Corner(a, half, facingA, uvA + along);
                    Corner(b, half, facingB, uvB + along);
                    Corner(b, -half, facingB, uvB);
                    Corner(a, -half, facingA, uvA);
                    of.AddRange(new[] { first, first + 2, first + 1, first, first + 3, first + 2 });
                }

                List<Vector2> ring = log.Ring;
                // The bark's picture goes once round the block and as high as it: the logs show plates of the same size, but not the moss at its foot.
                const float about = 2f * Mathf.PI * ChoppingBlock.Radius;
                float round = Chance(n, 7), up = 0.16f + 0.05f * Chance(n, 8);
                for (int i = 0; i < ring.Count; i++)
                {
                    Vector2 a = ring[i], b = ring[(i + 1) % ring.Count];
                    float length = (b - a).magnitude;
                    if (i < log.Barked)
                    {
                        Side(corners[0], a, b, (a - log.Heart).normalized, (b - log.Heart).normalized, new Vector2(round, up), new Vector2(round + length / about, up), new Vector2(0f, half * 2f / ChoppingBlock.Height));
                        round += length / about;
                        continue;
                    }
                    Vector2 way = (b - a).normalized, facing = new Vector2(way.y, -way.x), from = new Vector2(3f * Chance(n, 9), 3f * Chance(n, 10 + i));
                    Side(corners[2], a, b, facing, facing, from, from + new Vector2(0f, length), new Vector2(half * 2f, 0f));
                }
                float spin = Chance(n, 20) * 2f * Mathf.PI, c = Mathf.Cos(spin), s = Mathf.Sin(spin);
                foreach (float end in new[] { 1f, -1f })
                {
                    int first = points.Count;
                    foreach (Vector2 p in ring)
                    {
                        // Its place among the rings of the tree it came from; the picture's edge is the bark.
                        Vector2 of = (p - log.Heart) / log.Whole * 0.495f;
                        Corner(p, half * end, Vector3.forward * end, new Vector2(0.5f + of.x * c - of.y * s, 0.5f + of.x * s + of.y * c));
                    }
                    for (int i = 1; i + 1 < ring.Count; i++) corners[1].AddRange(end > 0f ? new[] { first, first + i, first + i + 1 } : new[] { first, first + i + 1, first + i });
                }
            }
            var mesh = new Mesh { name = Id, subMeshCount = 3 };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, picture);
            for (int i = 0; i < 3; i++) mesh.SetTriangles(corners[i], i);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        // Two rails on blocks, and two uprights at either end that hold the logs in.
        private static Mesh Rack()
        {
            var pen = new MeshPen();
            const float thick = 0.045f, cut = 0.004f;
            float end = Wide * 0.5f + thick * 0.5f;
            for (int i = 0; i < 2; i++)
            {
                float z = (i == 0 ? -1f : 1f) * 0.1f;
                pen.PictureFrom = new Vector2(0.7f * i, 0.31f * i);
                pen.Bar(new[] { new Vector3(-end - 0.07f, Foot - thick * 0.5f, z), new Vector3(end + 0.07f, Foot - thick * 0.5f, z) }, Vector3.up, 0.05f, thick, cut);
                foreach (float side in new[] { -1f, 1f })
                {
                    pen.PictureFrom = new Vector2(1.3f + 0.4f * i, 0.5f + 0.2f * side);
                    pen.Bar(new[] { new Vector3(side * end, Foot, z), new Vector3(side * (end + 0.012f), High + 0.09f + 0.03f * i, z) }, Vector3.right, 0.048f, thick, cut);
                }
            }
            foreach (float side in new[] { -1f, 1f })
            {
                pen.PictureFrom = new Vector2(1.9f, 0.4f * side);
                pen.Bar(new[] { new Vector3(side * (end - 0.05f), (Foot - thick) * 0.5f, -0.17f), new Vector3(side * (end - 0.05f), (Foot - thick) * 0.5f, 0.17f) }, Vector3.up, 0.07f, Foot - thick, cut);
            }
            return pen.ToMesh("firewood_rack");
        }
    }
}
