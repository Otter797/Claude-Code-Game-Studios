using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Game;
using Gravelight.Raid;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// Barrels, crates and furniture stand at the walls. A layout names a place in a corner, and how deep a thing is only its
    /// model knows: in the undercity's rooms they all stood a metre out from the brick, on both sides (model audit,
    /// 2026-12-25), and its tombs, held off by the stone round a doorway, 40 cm.
    /// </summary>
    public sealed class AgainstWallsTests
    {
        // A thing is at a wall when no more than this is between the two (a framed wall's timbers stand 10 cm proud), metres;
        // and with a wall nearer than Near it is meant to be at it.
        private const float AtIt = 0.2f, Near = 1.3f;
        private const float Air = AgainstWalls.Air, Tolerance = 0.012f;
        // How far two things may reach into each other: their boxes are square and they are not.
        private const float Touching = 0.08f;

        private readonly List<Object> _made = new List<Object>();
        private Scene _scene;

        [TearDown]
        public void Clear()
        {
            _made.ForEach(Object.DestroyImmediate);
            _made.Clear();
            if (_scene.IsValid()) EditorSceneManager.CloseScene(_scene, true);
            _scene = default;
        }

        // ---- By themselves ----

        private Transform Room(params (Vector3 at, Vector3 size)[] blocks)
        {
            var structure = new GameObject("Structure").transform;
            structure.position = new Vector3(60f, 0f, 60f);
            _made.Add(structure.gameObject);
            foreach ((Vector3 at, Vector3 size) in blocks) Thing(PrimitiveType.Cube, structure, at, size);
            return structure;
        }

        private static GameObject Thing(PrimitiveType shape, Transform parent, Vector3 at, Vector3 size, float yaw = 0f)
        {
            GameObject thing = GameObject.CreatePrimitive(shape);
            thing.transform.SetParent(parent, false);
            thing.transform.localPosition = at;
            thing.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            thing.transform.localScale = size;
            return thing;
        }

        // A corner of a room: a wall at x = 0 and one at z = 0, the room beyond them.
        private static readonly (Vector3, Vector3)[] Corner =
        {
            (new Vector3(-0.25f, 1.5f, 3f), new Vector3(0.5f, 3f, 8f)), (new Vector3(3f, 1.5f, -0.25f), new Vector3(8f, 3f, 0.5f)),
        };

        [Test]
        public void AThingInACorner_GoesUpToBothItsWalls_WhicheverWayItIsTurned()
        {
            Transform structure = Room(Corner);
            GameObject crate = Thing(PrimitiveType.Cube, null, structure.position + new Vector3(1.2f, 0.3f, 1.5f), new Vector3(0.8f, 0.6f, 0.4f), 30f);
            GameObject barrel = Thing(PrimitiveType.Cylinder, null, structure.position + new Vector3(1.2f, 0.5f, 4f), new Vector3(0.7f, 0.5f, 0.7f), 45f);
            _made.Add(crate);
            _made.Add(barrel);
            Object.DestroyImmediate(barrel.GetComponent<Collider>());
            var square = barrel.AddComponent<BoxCollider>();   // as the maps' barrels have; it is wider than the barrel when that is turned
            square.size = new Vector3(1f, 2f, 1f);

            using (var walls = new AgainstWalls(structure))
            {
                walls.IntoCorner(crate.transform, crate);
                walls.IntoCorner(barrel.transform, barrel);
            }

            Bounds b = crate.GetComponent<Renderer>().bounds;
            Assert.AreEqual(Air, b.min.x - structure.position.x, Tolerance, "the crate's corner is at the one wall");
            Assert.AreEqual(Air, b.min.z - structure.position.z, Tolerance, "and at the other");
            Assert.AreEqual(Air, barrel.transform.position.x - 0.35f - structure.position.x, Tolerance, "a round thing goes up to a wall with its round side");
            Assert.AreEqual(4f, barrel.transform.position.z - structure.position.z, Tolerance, "a wall it stands nowhere near does not draw it");
            Assert.IsTrue(crate.GetComponent<Collider>().enabled && square.enabled, "they still block the way");
        }

        [Test]
        public void WhatStandsInTheWay_StopsIt_AndIsNotTakenForAWall()
        {
            Transform structure = Room(Corner);
            GameObject first = Thing(PrimitiveType.Cube, null, structure.position + new Vector3(0.45f, 0.4f, 0.45f), Vector3.one * 0.8f);
            GameObject second = Thing(PrimitiveType.Cube, null, structure.position + new Vector3(1.6f, 0.4f, 0.6f), Vector3.one * 0.8f);
            GameObject beyond = Thing(PrimitiveType.Cube, null, structure.position + new Vector3(2.5f, 0.4f, 0.6f), Vector3.one * 0.8f);
            _made.AddRange(new[] { first, second, beyond });
            Physics.SyncTransforms();

            using (var walls = new AgainstWalls(structure)) walls.IntoCorner(second.transform, second);

            Vector3 at = second.transform.position - structure.position;
            Assert.AreEqual(0.45f + 0.8f + Air, at.x, Tolerance, "beside the first, on the wall's side, though the one beyond is nearer than the wall");
            Assert.AreEqual(0.4f + Air, at.z, Tolerance);
        }

        // A wide piece's end was held off the wall by the stone round a doorway beside it.
        [Test]
        public void AWidePiece_StepsAside_WhereThatLetsItGoBack()
        {
            Transform structure = Room((new Vector3(0f, 1.5f, -0.25f), new Vector3(12f, 3f, 0.5f)), (new Vector3(-1.1f, 1.5f, 0.2f), new Vector3(0.5f, 3f, 0.4f)),
                (new Vector3(4f, 1.5f, 0.2f), new Vector3(0.5f, 3f, 0.4f)), (new Vector3(6f, 1.5f, 0.2f), new Vector3(0.5f, 3f, 0.4f)));
            GameObject tomb = Thing(PrimitiveType.Cube, null, structure.position + new Vector3(0f, 0.5f, 1.4f), new Vector3(2f, 1f, 1f));
            GameObject pent = Thing(PrimitiveType.Cube, null, structure.position + new Vector3(5f, 0.5f, 1.4f), new Vector3(2f, 1f, 1f));
            _made.Add(tomb);
            _made.Add(pent);

            using (var walls = new AgainstWalls(structure))
            {
                walls.Back(tomb.transform, tomb);
                walls.Back(pent.transform, pent);
            }

            Vector3 at = tomb.transform.position - structure.position;
            Assert.AreEqual(0.5f + Air, at.z, Tolerance, "it stands at the wall");
            Assert.That(at.x, Is.InRange(0.15f, 0.3f), "having stepped no further aside than it had to");
            at = pent.transform.position - structure.position;
            Assert.AreEqual(0.4f + 0.5f + Air, at.z, Tolerance, "where there is no room beside it, it stands before what is in its way");
            Assert.AreEqual(5f, at.x, Tolerance, "and does not step aside for nothing");
        }

        [Test]
        public void WhatLiesOnAThing_GoesWithIt()
        {
            Transform structure = Room(Corner);
            Transform root = new GameObject("Root").transform;
            root.position = structure.position;
            structure.SetParent(root, true);
            _made.Add(root.gameObject);
            GameObject table = GameObject.CreatePrimitive(PrimitiveType.Cube), mug = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var catalog = ScriptableObject.CreateInstance<DecorCatalog>();
            _made.AddRange(new Object[] { table, mug, catalog });
            table.transform.localScale = new Vector3(1.6f, 0.8f, 0.6f);
            catalog.Entries = new[]
            {
                new DecorEntry { Id = "table", Model = table, Measure = ModelFit.Measure.Width, Size = 1.6f, Solid = true },
                new DecorEntry { Id = "mug", Model = mug, Measure = ModelFit.Measure.Height, Size = 0.1f },
            };

            Transform decor = DecorBuilder.Build(root, new[]
            {
                new DecorSpot("table", new Vector3(2f, 0f, 1.2f), 0f, againstWall: true), new DecorSpot("table", new Vector3(1.4f, 0f, 3.5f), 90f, inCorner: true),
                new DecorSpot("mug", new Vector3(2.5f, 0f, 1.3f), 0f, rest: true), new DecorSpot("mug", new Vector3(1.4f, 0f, 4f), 0f, rest: true), new DecorSpot("mug", new Vector3(4f, 0f, 4f), 0f, rest: true),
            }, catalog);

            Assert.AreEqual(0.3f + Air, decor.GetChild(0).localPosition.z, Tolerance);
            Assert.AreEqual(0.3f + Air, decor.GetChild(1).localPosition.x, Tolerance);
            AssertAt(new Vector3(2.5f, 0.8f, 0.1f + 0.3f + Air), decor.GetChild(2).localPosition, "a mug is still where it stood on the table by the one wall");
            AssertAt(new Vector3(0.3f + Air, 0.8f, 4f), decor.GetChild(3).localPosition, "and on the one by the other");
            AssertAt(new Vector3(4f, 0f, 4f), decor.GetChild(4).localPosition, "one on the bare floor stays");
        }

        private static void AssertAt(Vector3 expected, Vector3 found, string what)
        {
            for (int i = 0; i < 3; i++) Assert.AreEqual(expected[i], found[i], Tolerance, $"{what}: {found:0.000}, not {expected:0.000}");
        }

        // ---- The maps as they are built ----

        private Transform Open(string map)
        {
            _scene = EditorSceneManager.OpenScene($"Assets/Gravelight/Scenes/{map}.unity", OpenSceneMode.Additive);
            Physics.SyncTransforms();
            return _scene.GetRootGameObjects().Select(g => g.transform).First(t => t.Find("Structure") != null);
        }

        // Its walls as they are drawn: their timbers and trims block nothing.
        private List<Collider> Drawn(Transform structure)
        {
            var drawn = new List<Collider>();
            foreach (MeshRenderer r in structure.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled || !r.TryGetComponent(out MeshFilter f) || f.sharedMesh == null) continue;
                var copy = new GameObject(r.name);
                _made.Add(copy);
                copy.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                copy.transform.localScale = r.transform.lossyScale;
                var c = copy.AddComponent<MeshCollider>();
                c.sharedMesh = f.sharedMesh;
                drawn.Add(c);
            }
            Physics.SyncTransforms();
            return drawn;
        }

        private static Bounds ShownBounds(Transform thing)
        {
            Renderer[] shown = thing.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
            Bounds b = shown[0].bounds;
            foreach (Renderer r in shown) b.Encapsulate(r.bounds);
            return b;
        }

        private static readonly Vector3[] Ways = { Vector3.left, Vector3.right, Vector3.back, Vector3.forward };

        private static float Gap(Transform thing, Vector3 way, List<Collider> walls) => Gap(thing, way, walls, out _);

        // How far it is from the outermost point of a thing on one side to the wall, or a pier of it, behind any part of that side;
        // and whether there is wall within reach behind all of it. (Beside a doorway only the stone round that is.)
        private static float Gap(Transform thing, Vector3 way, List<Collider> walls, out bool wall)
        {
            int near = 0, looks = 0;
            const float inside = 0.2f;
            const int across = 6;
            Vector3 least = Vector3.one * float.MaxValue, most = Vector3.one * float.MinValue;
            foreach (MeshFilter f in thing.GetComponentsInChildren<MeshFilter>())
            {
                if (!f.TryGetComponent(out Renderer r) || !r.enabled) continue;
                foreach (Vector3 v in f.sharedMesh.vertices)
                {
                    Vector3 at = f.transform.TransformPoint(v);
                    least = Vector3.Min(least, at);
                    most = Vector3.Max(most, at);
                }
            }
            Vector3 middle = (least + most) * 0.5f, half = (most - least) * 0.5f, side = Vector3.Cross(Vector3.up, way);
            Vector3 face = middle + way * (Mathf.Abs(Vector3.Dot(half, way)) - inside);
            float gap = float.MaxValue;
            foreach (float high in new[] { 0.1f, 0.5f, 0.9f })
                for (int i = -across; i <= across; i++)
                {
                    Vector3 from = face + side * (Mathf.Abs(Vector3.Dot(half, side)) * 0.95f * i / across);
                    var ray = new Ray(new Vector3(from.x, Mathf.Lerp(Mathf.Max(least.y, 0f), most.y, high), from.z), way);
                    float found = float.MaxValue;
                    foreach (Collider c in walls)
                        if (c.bounds.SqrDistance(ray.origin) < 9f && c.Raycast(ray, out RaycastHit hit, 3f)) found = Mathf.Min(found, hit.distance - inside);
                    gap = Mathf.Min(gap, found);
                    looks++;
                    if (found < Near) near++;
                }
            wall = near > looks * 0.9f;
            return gap;
        }

        [TestCase("AshfordManorGreybox")]
        [TestCase("UndercityGreybox")]
        public void BarrelsAndCrates_StandAtTheirWalls_NotAStepOutFromThem(string map)
        {
            Transform root = Open(map);
            List<Collider> walls = Drawn(root.Find("Structure"));
            var others = new[] { "Dressing", "Decor", "Raid", "Loot" }.Select(root.Find).Where(t => t != null).SelectMany(t => t.GetComponentsInChildren<Collider>()).Where(c => !c.isTrigger).ToList();
            var wrong = new List<string>();
            foreach (Transform thing in root.Find("Dressing"))
            {
                Bounds b = ShownBounds(thing);
                foreach (Vector3 way in Ways)
                {
                    float gap = Gap(thing, way, walls, out bool wall);
                    if (gap <= AtIt || !wall) continue;
                    // Something else may stand between it and the wall.
                    Bounds between = b;
                    between.Encapsulate(b.center + way * (Mathf.Abs(Vector3.Dot(b.extents, way)) + gap));
                    if (others.Exists(o => !o.transform.IsChildOf(thing) && o.bounds.Intersects(between))) continue;
                    wrong.Add($"{thing.name} at {thing.position:0.0} stands {gap:0.00} m from the wall on its {way:0} side");
                }
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        // The rooms down there are furnished by hand: a stool stands at its table and a bucket where somebody put it down. What
        // is meant for a wall or for a corner has to reach it.
        [Test]
        public void WhatIsMeantForAWallInTheUndercity_StandsAtOne()
        {
            var layout = AssetDatabase.LoadAssetAtPath<ManorConfig>("Assets/Gravelight/Config/UndercityLayout.asset");
            Transform root = Open("UndercityGreybox");
            List<Collider> walls = Drawn(root.Find("Structure"));
            var wrong = new List<string>();
            int looked = 0;
            foreach (DecorSpot spot in layout.Decor.Where(s => s.AgainstWall || s.InCorner))
            {
                Transform piece = root.Find("Decor").Cast<Transform>().Where(t => t.name == spot.Id).OrderBy(t => (t.position - spot.Position).sqrMagnitude).First();
                Assert.Less((piece.position - spot.Position).magnitude, 2f, spot.Id + " is where it was put");
                looked++;
                float gap = Ways.Min(way => Gap(piece, way, walls));
                if (gap > AtIt) wrong.Add($"{piece.name} at {piece.position:0.0} stands {gap:0.00} m from the nearest wall");
            }
            Assert.Greater(looked, 30);
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        // An upright box: its middle, half its size, and which way it is turned.
        private readonly struct Block
        {
            public readonly string Name;
            private readonly Vector3 _at, _half, _right, _forward;

            public Block(BoxCollider c)
            {
                Transform t = c.transform;
                Name = $"{c.name} at {t.position:0.0}";
                _at = t.TransformPoint(c.center);
                Vector3 s = t.lossyScale;
                _half = new Vector3(Mathf.Abs(c.size.x * s.x), Mathf.Abs(c.size.y * s.y), Mathf.Abs(c.size.z * s.z)) * 0.5f;
                _right = t.right;
                _forward = t.forward;
            }

            // How deep two of them reach into each other seen from above (0 = not at all, or one is over the other).
            public float Shared(in Block o)
            {
                if (Mathf.Abs(_at.y - o._at.y) >= _half.y + o._half.y - 0.02f) return 0f;
                float least = float.MaxValue;
                foreach (Vector3 axis in new[] { _right, _forward, o._right, o._forward })
                    least = Mathf.Min(least, Along(axis) + o.Along(axis) - Mathf.Abs(Vector3.Dot(o._at - _at, axis)));
                return Mathf.Max(0f, least);
            }

            private float Along(Vector3 axis) => Mathf.Abs(Vector3.Dot(_right, axis)) * _half.x + Mathf.Abs(Vector3.Dot(_forward, axis)) * _half.z;
        }

        [TestCase("AshfordManorGreybox")]
        [TestCase("UndercityGreybox")]
        public void NothingStandsInAnother_WhereTheMapHasMovedThem(string map)
        {
            Transform root = Open(map);
            var blocks = new List<(Transform owner, Block block)>();
            foreach (string group in new[] { "Dressing", "Decor", "Raid", "Loot" })
                foreach (Transform thing in root.Find(group))
                    foreach (BoxCollider c in thing.GetComponentsInChildren<BoxCollider>())
                        if (c.enabled && !c.isTrigger && Vector3.Dot(c.transform.up, Vector3.up) > 0.99f) blocks.Add((thing, new Block(c)));
            var wrong = new List<string>();
            for (int i = 0; i < blocks.Count; i++)
                for (int j = i + 1; j < blocks.Count; j++)
                {
                    if (blocks[i].owner == blocks[j].owner) continue;
                    bool seated = blocks[i].owner.name.StartsWith("chair") != blocks[j].owner.name.StartsWith("chair");   // a chair goes in under its table
                    float deep = blocks[i].block.Shared(blocks[j].block);
                    if (deep > (seated ? 0.35f : Touching)) wrong.Add($"{blocks[i].block.Name} and {blocks[j].block.Name} share {deep:0.00} m");
                }
            Assert.Greater(blocks.Count, 20);
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        // They were measured after they had been turned on their spots: a barrel's box reached 15 cm beyond the barrel, and crates of one kind came in five sizes.
        [TestCase("AshfordManorGreybox")]
        [TestCase("UndercityGreybox")]
        public void ABarrelOrCrate_BlocksTheWayWhereItIs_AndIsOfOneSizeHoweverItIsTurned(string map)
        {
            var wrong = new List<string>();
            var highs = new Dictionary<string, float>();
            foreach (Transform thing in Open(map).Find("Dressing"))
            {
                var box = thing.GetComponent<BoxCollider>();
                Vector3 least = Vector3.one * float.MaxValue, most = Vector3.one * float.MinValue;
                foreach (MeshFilter f in thing.GetComponentsInChildren<MeshFilter>())
                    foreach (Vector3 v in f.sharedMesh.vertices)
                    {
                        Vector3 at = thing.InverseTransformPoint(f.transform.TransformPoint(v));
                        least = Vector3.Min(least, at);
                        most = Vector3.Max(most, at);
                    }
                Vector3 size = most - least;
                for (int i = 0; i < 3; i++)
                    if (Mathf.Abs(box.size[i] - size[i]) > 0.02f) wrong.Add($"{thing.name} at {thing.position:0.0} is {size:0.00} and its box {box.size:0.00}");
                if (!highs.TryGetValue(thing.name, out float high)) highs[thing.name] = size.y;
                else if (Mathf.Abs(high - size.y) > 0.01f) wrong.Add($"{thing.name} at {thing.position:0.0} is {size.y:0.00} m high, another {high:0.00}");
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        [TestCase("AshfordManorGreybox")]
        [TestCase("UndercityGreybox")]
        public void ATreasureThatLayOnACrate_LiesOnItStill(string map)
        {
            Transform root = Open(map);
            var layout = map.StartsWith("Undercity") ? ScriptableObject.CreateInstance<ManorConfig>() : AssetDatabase.LoadAssetAtPath<ManorConfig>("Assets/Gravelight/Config/ManorConfig.asset");
            if (map.StartsWith("Undercity"))
            {
                _made.Add(layout);
                UndercityLayout.Fill(layout);
            }
            int meant = layout.TreasureSpots.Count(t => layout.Dressing.Any(d => d.Kind == DressingKind.Crate && Vector3.Distance(d.Position, t.Position) < 0.05f));
            TreasurePickup[] treasures = root.GetComponentsInChildren<TreasurePickup>();
            int onCrates = 0;
            foreach (TreasurePickup t in treasures)
                foreach (Transform crate in root.Find("Dressing"))
                {
                    if (crate.name != "Crate" || !crate.TryGetComponent(out BoxCollider box)) continue;
                    Vector3 local = crate.InverseTransformPoint(t.transform.position) - box.center;
                    if (Mathf.Abs(local.x) > box.size.x * 0.4f || Mathf.Abs(local.z) > box.size.z * 0.4f) continue;
                    Assert.AreEqual(box.size.y * 0.5f, local.y, 0.03f, $"{t.name} is on the top of the crate at {crate.position:0.0}");
                    onCrates++;
                }
            Assert.Greater(meant, 2, "some are meant to lie on crates");
            Assert.AreEqual(meant, onCrates, "how many lie on crates");
        }
    }
}
