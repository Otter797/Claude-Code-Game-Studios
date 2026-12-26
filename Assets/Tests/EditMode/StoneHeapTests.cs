using System.Collections.Generic;
using Gravelight.EditorTools;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>How loose stones are let down into a heap: on the floor, on each other, never hanging in the air.</summary>
    public class StoneHeapTests
    {
        private const float Tolerance = 0.001f;
        // Stand-in stones: a slab and a block, and how far apart "beside" is.
        private static readonly Vector3 Slab = new Vector3(0.4f, 0.2f, 0.3f);
        private static readonly Vector3 Block = new Vector3(0.2f, 0.2f, 0.2f);
        private const float Apart = 1f;

        private GameObject _heap;
        private readonly List<GameObject> _stones = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            if (_heap != null) Object.DestroyImmediate(_heap);
            foreach (GameObject s in _stones) Object.DestroyImmediate(s);
            _stones.Clear();
        }

        // A stone as a box: its mesh keeps the size and an off-centre middle, as a model's would.
        private GameObject Box(Vector3 size, Vector3 meshCentre)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var mesh = Object.Instantiate(cube.GetComponent<MeshFilter>().sharedMesh);
            Vector3[] points = mesh.vertices;
            for (int i = 0; i < points.Length; i++) points[i] = Vector3.Scale(points[i], size) + meshCentre;
            mesh.vertices = points;
            mesh.RecalculateBounds();
            cube.GetComponent<MeshFilter>().sharedMesh = mesh;
            _stones.Add(cube);
            return cube;
        }

        private Bounds BoundsOf(int stone) => _heap.transform.GetChild(stone).GetComponentInChildren<Renderer>().bounds;

        // How far a stone this tall beds into what it comes down on.
        private static float Bed(float height) => height * StoneHeap.BedShare;

        [Test]
        public void AStone_ComesDownOnTheFloor_OverItsSpot_BeddedIn()
        {
            var at = new Vector2(0.3f, -0.2f);
            _heap = StoneHeap.Heap("heap", new[] { new StoneHeap.Stone { Source = Box(Slab, new Vector3(2f, 1f, -3f)), Size = Slab.x, At = at } });

            Assert.IsNotNull(_heap);
            Bounds b = BoundsOf(0);
            Assert.AreEqual(-Bed(Slab.y), b.min.y, Tolerance, "its underside is bedded into the floor by its share of the stone's height");
            Assert.AreEqual(at.x, b.center.x, Tolerance, "over its spot, wherever its mesh's middle was");
            Assert.AreEqual(at.y, b.center.z, Tolerance);
            Assert.AreEqual(Slab.x, b.size.x, Tolerance, "its longest side is the size asked for");
        }

        [Test]
        public void AStoneOverAnother_RestsOnIt_NotInItAndNotAboveIt()
        {
            _heap = StoneHeap.Heap("heap", new[]
            {
                new StoneHeap.Stone { Source = Box(Slab, Vector3.zero), Size = Slab.x },
                new StoneHeap.Stone { Source = Box(Block, Vector3.zero), Size = Block.x },
            });

            Assert.AreEqual(BoundsOf(0).max.y - Bed(Block.y), BoundsOf(1).min.y, Tolerance, "the second lies on the first, bedded in");
        }

        [Test]
        public void AStoneHalfOverAnother_RestsOnItsEdge()
        {
            _heap = StoneHeap.Heap("heap", new[]
            {
                new StoneHeap.Stone { Source = Box(Slab, Vector3.zero), Size = Slab.x },
                new StoneHeap.Stone { Source = Box(Block, Vector3.zero), Size = Block.x, At = new Vector2(Slab.x * 0.5f, 0f) },
            });

            Assert.AreEqual(BoundsOf(0).max.y - Bed(Block.y), BoundsOf(1).min.y, Tolerance, "it cannot sink through the half that is under it");
        }

        [Test]
        public void AStoneBesideAnother_ComesDownToTheFloor()
        {
            _heap = StoneHeap.Heap("heap", new[]
            {
                new StoneHeap.Stone { Source = Box(Slab, Vector3.zero), Size = Slab.x },
                new StoneHeap.Stone { Source = Box(Block, Vector3.zero), Size = Block.x, At = new Vector2(Apart, 0f) },
            });

            Assert.AreEqual(-Bed(Block.y), BoundsOf(1).min.y, Tolerance, "nothing is under it but the floor");
        }

        [Test]
        public void ATurnedStone_StillTouchesDown_AndAThirdRestsOnTheHigherOfTwo()
        {
            _heap = StoneHeap.Heap("heap", new[]
            {
                new StoneHeap.Stone { Source = Box(Slab, Vector3.zero), Size = Slab.x, Turn = new Vector3(30f, 45f, 10f) },
                new StoneHeap.Stone { Source = Box(Block, Vector3.zero), Size = Block.x, At = new Vector2(Apart, 0f) },
                new StoneHeap.Stone { Source = Box(new Vector3(Apart + 0.2f, 0.05f, 0.1f), Vector3.zero), Size = Apart + 0.2f, At = new Vector2(Apart * 0.5f, 0f) },
            });

            Bounds tilted = BoundsOf(0), low = BoundsOf(1), plank = BoundsOf(2);
            Assert.AreEqual(-Bed(tilted.size.y), tilted.min.y, Tolerance, "a stone turned onto a corner comes down on that corner");
            Assert.Greater(tilted.max.y, low.max.y, "the tilted slab stands higher than the block");
            Assert.Less(plank.min.y, tilted.max.y, "a plank across both comes down onto the higher one");
            Assert.Greater(plank.min.y, low.max.y, "and so stays clear above the lower one");
        }

        [Test]
        public void Buried_IsTheShareOfTheHeapUnderItsOwnFloor_SoSinkingItSetsThatFloorOnTheGround()
        {
            _heap = StoneHeap.Heap("heap", new[]
            {
                new StoneHeap.Stone { Source = Box(Slab, Vector3.zero), Size = Slab.x },
                new StoneHeap.Stone { Source = Box(Block, Vector3.zero), Size = Block.x },
            });
            float height = BoundsOf(1).max.y - BoundsOf(0).min.y;

            float share = StoneHeap.Buried(_heap);

            Assert.AreEqual(Bed(Slab.y) / height, share, Tolerance);
            // Stood on its lowest point as a builder would, then sunk by that share: its own floor is the ground again.
            var room = new GameObject("Room").transform;
            try
            {
                _heap.transform.SetParent(room, false);
                _heap.transform.localPosition = new Vector3(0f, Bed(Slab.y), 0f);
                Gravelight.Game.ModelFit.Sink(_heap, share);
                Assert.AreEqual(0f, _heap.transform.localPosition.y, Tolerance);
            }
            finally
            {
                _heap.transform.SetParent(null, false);
                Object.DestroyImmediate(room.gameObject);
            }
            Assert.AreEqual(0f, StoneHeap.Buried(null));
        }

        [Test]
        public void Heap_IsNull_WhenAStoneHasNoMeshOrNoSize()
        {
            var empty = new GameObject("NoMesh");
            _stones.Add(empty);
            Assert.IsNull(StoneHeap.Heap("heap", new[] { new StoneHeap.Stone { Source = empty, Size = 0.3f } }));
            Assert.IsNull(StoneHeap.Heap("heap", new[] { new StoneHeap.Stone { Source = Box(Block, Vector3.zero), Size = 0f } }));
            Assert.IsNull(StoneHeap.Heap("heap", new[] { new StoneHeap.Stone { Source = null, Size = 0.3f } }));
        }

        [Test]
        public void TheGamesHeap_IsALowMoundOfSeveralStones_OnTheFloor()
        {
            var made = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(StoneHeap.PrefabPath);
            Assume.That(made, Is.Not.Null, "the heap is made by the map builder, from the rock set");

            _heap = Object.Instantiate(made);
            Renderer[] stones = _heap.GetComponentsInChildren<Renderer>();
            Bounds b = stones[0].bounds;
            foreach (Renderer r in stones) b.Encapsulate(r.bounds);
            Assert.GreaterOrEqual(stones.Length, 6, "a heap, not a stone or two");
            Assert.Less(b.min.y, 0f, "its stones are bedded into the floor");
            Assert.Greater(b.min.y, -0.12f, "not buried in it");
            Assert.Greater(b.size.y, b.size.x * 0.25f, "stones lie on stones: it is a mound");
            Assert.Less(b.size.y, b.size.x * 0.7f, "and not a tower");
            Assert.AreEqual(-b.min.y / b.size.y, StoneHeap.Buried(_heap), Tolerance, "what to sink it by is the share of it under its own floor");
        }

        // The lowest and the highest any point of a stone reaches, in its pile's own frame.
        private static (float lo, float hi) Reach(Transform pile, Transform stone)
        {
            float lo = float.PositiveInfinity, hi = float.NegativeInfinity;
            foreach (MeshFilter f in stone.GetComponentsInChildren<MeshFilter>())
            {
                Matrix4x4 toPile = pile.worldToLocalMatrix * f.transform.localToWorldMatrix;
                foreach (Vector3 v in f.sharedMesh.vertices)
                {
                    float y = toPile.MultiplyPoint3x4(v).y;
                    lo = Mathf.Min(lo, y);
                    hi = Mathf.Max(hi, y);
                }
            }
            return (lo, hi);
        }

        // As modelled a rock set is a row of rocks to pick from, all turned one way: placed whole it reads as rocks
        // laid out on a counter. The game's loose rocks are a set's rocks scattered. "rowDepth" is how deep the
        // set's own row is for its width: the scatter is no deeper, so it fits wherever the row was placed.
        [TestCase(StoneHeap.LooseA, 0.87f)]
        [TestCase(StoneHeap.LooseB, 0.64f)]
        public void TheGamesLooseRocks_LieScatteredOnTheFloor_WhereTheSetsRowFitted(string id, float rowDepth)
        {
            var made = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(StoneHeap.PathOf(id));
            Assert.IsNotNull(made, "the loose rocks are made by the map builder, from the rock set");

            _heap = Object.Instantiate(made);
            Assert.GreaterOrEqual(_heap.transform.childCount, 6, "several rocks");
            var turns = new HashSet<int>();
            foreach (Transform stone in _heap.transform)
            {
                (float lo, float hi) = Reach(_heap.transform, stone);
                Assert.AreEqual(-StoneHeap.BedShare * (hi - lo), lo, Tolerance, stone.name + " lies on the floor, bedded in: not on another rock, where it would hang over the floor");
                turns.Add(Mathf.RoundToInt(stone.localEulerAngles.y));
            }
            Assert.AreEqual(_heap.transform.childCount, turns.Count, "every rock is turned its own way");
            Renderer[] rocks = _heap.GetComponentsInChildren<Renderer>();
            Bounds b = rocks[0].bounds;
            foreach (Renderer r in rocks) b.Encapsulate(r.bounds);
            Assert.LessOrEqual(b.size.z / b.size.x, rowDepth, "no deeper for its width than the set's own row");
            Assert.Greater(StoneHeap.Buried(_heap), 0.1f, "its rocks are bedded under its own floor: the catalogue sinks it by that");
        }

        [Test]
        public void APileThatIsNotKnown_IsNotMade()
        {
            Assert.IsNull(StoneHeap.Build("no_such_pile"));
            Assert.IsNull(StoneHeap.Build((string)null));
        }
    }
}
