using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Game;
using Gravelight.Loot;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>The trapped coffer's slow match and its pot of powder lie on the coffer that the game shows: nothing of them hangs in the air or is in the wood. And the shears are shears.</summary>
    public sealed class TrapMatchTests
    {
        // How far a thing that lies on another may be from it, metres: neither the coffer's iron nor a laid cord is quite even.
        private const float Touching = 0.002f;

        private GameObject _root;
        private Transform _visual;
        private LootConfig _loot;

        [SetUp]
        public void SetUp()
        {
            _loot = AssetDatabase.LoadAssetAtPath<LootConfig>("Assets/Gravelight/Config/LootConfig.asset");
            Assume.That(_loot != null && _loot.TrapChestModel != null && _loot.TrapMatchModel != null && _loot.ShearsModel != null, "the game has the coffer, its match and the shears");
            _root = new GameObject("Coffer");
            LootInteractable coffer = LootBuilder.Build(_root.transform, new[] { new LootSpot(LootKind.TrappedChest, "Trapped coffer", Vector3.zero, 0f) }, _loot, null, Vector3.zero, 4f, true).Loot.Single();
            _visual = coffer.transform.Find("Visual");
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        // The coffer alone, without its cords and without the block that is bumped into.
        private ModelSurface Coffer()
        {
            Transform lid = _visual.GetComponentsInChildren<Transform>().First(t => t.name == LootInteractable.LidName), model = lid;
            while (model.parent != _visual) model = model.parent;
            return new ModelSurface(model.gameObject);
        }

        private GameObject Fuse() => Object.Instantiate(_loot.TrapMatchModel, _visual);

        private static Vector3[] Points(GameObject of, string part)
        {
            Transform it = of.transform.Find(part);
            Assert.IsNotNull(it, part);
            return System.Array.ConvertAll(it.GetComponent<MeshFilter>().sharedMesh.vertices, it.TransformPoint);
        }

        [Test]
        public void TheMatch_LiesOnTheLedge_FromTheLitEndToThePot()
        {
            using ModelSurface coffer = Coffer();
            GameObject fuse = Fuse();
            Vector3[] points = Points(fuse, TrapRig.MatchPart);
            Vector2[] along = fuse.transform.Find(TrapRig.MatchPart).GetComponent<MeshFilter>().sharedMesh.uv2;
            Assert.AreEqual(points.Length, along.Length, "each point knows how far along the match it is");
            Assert.AreEqual(0f, along.Min(a => a.x), 1e-4f);
            Assert.AreEqual(1f, along.Max(a => a.x), 1e-4f);
            int rings = 0;
            float before = float.MaxValue;
            foreach (IGrouping<float, Vector3> ring in points.Select((p, i) => (p, along[i].x)).GroupBy(p => p.x, p => p.p).OrderBy(g => g.Key))
            {
                Vector3 middle = ring.Aggregate(Vector3.zero, (sum, p) => sum + p) / ring.Count();
                Assert.Less(middle.x, before + 1e-4f, "it burns from the left to the right of who stands before it");
                before = middle.x;
                if (ring.Key > 0.9f) break;   // from there it goes up and into the pot
                float under = ring.Min(p => p.y), behind = ring.Min(p => p.z);
                Assert.IsTrue(coffer.Meets(middle + Vector3.up * 0.02f, Vector3.down, 0.1f, out RaycastHit ledge), $"there is a ledge under it at {middle:F3}");
                Assert.AreEqual(ledge.point.y, under, Touching, $"it lies on the ledge at {middle:F3}");
                if (coffer.Meets(middle + Vector3.forward * 0.05f, Vector3.back, 0.2f, out RaycastHit lid)) Assert.Less(lid.point.z, behind + 0.0005f, $"it is clear of the lid at {middle:F3}");
                rings++;
            }
            Assert.Greater(rings, 100, "all of it was looked at");
        }

        [Test]
        public void ThePot_IsStrappedToTheLedge_AndTheMatchEndsInItsPowder()
        {
            using ModelSurface coffer = Coffer();
            GameObject fuse = Fuse();
            Vector3[] pot = Points(fuse, "Pot"), powder = Points(fuse, "Powder");
            Vector3 middle = powder.Aggregate(Vector3.zero, (sum, p) => sum + p) / powder.Length;
            // The strap's two ears are its outermost points.
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3[] ear = pot.Where(p => (p.x - middle.x) * side > 0.045f && Mathf.Abs(p.y - middle.y) < 0.03f && Mathf.Abs(p.x - middle.x) < 0.07f).ToArray();
                Assert.IsNotEmpty(ear, "the strap has two ears");
                float back = ear.Min(p => p.z);
                Vector3 at = ear.First(p => p.z == back);
                Assert.IsTrue(coffer.Meets(new Vector3(at.x, at.y, at.z + 0.05f), Vector3.back, 0.2f, out RaycastHit wood), "the coffer is behind it");
                Assert.AreEqual(wood.point.z, back, Touching, "the strap lies on the ledge's face");
            }
            Vector3[] match = Points(fuse, TrapRig.MatchPart);
            Vector2[] along = fuse.transform.Find(TrapRig.MatchPart).GetComponent<MeshFilter>().sharedMesh.uv2;
            Vector3 end = match.Where((p, i) => along[i].x > 0.9999f).Aggregate(Vector3.zero, (sum, p) => sum + p) / along.Count(a => a.x > 0.9999f);
            Assert.Less(Vector3.Distance(end, middle), 0.012f, "the match ends in the powder");
            Assert.Less(end.y, powder.Max(p => p.y) + 0.001f, "the match ends in the powder");
        }

        [Test]
        public void TheShears_OpenAndShut()
        {
            GameObject shears = Object.Instantiate(_loot.ShearsModel, _root.transform);
            Transform[] halves = shears.GetComponentsInChildren<Transform>();
            float Gap(float turned)
            {
                foreach (Transform half in halves)
                    if (half.name.StartsWith("Left")) half.localRotation = Quaternion.Euler(0f, 0f, turned);
                    else if (half.name.StartsWith("Right")) half.localRotation = Quaternion.Euler(0f, 0f, -turned);
                Vector3[] left = Points(shears, "LeftBlade"), right = Points(shears, "RightBlade");
                float high = left.Max(p => p.y);
                bool There(Vector3 p) => p.y > high - 0.05f && p.y < high - 0.01f;   // where a cord lies between them, short of their points
                return right.Where(There).Min(p => p.x) - left.Where(There).Max(p => p.x);
            }
            Assert.Less(Gap(0f), 0.0005f, "shut, the blades have passed each other");
            Assert.Greater(Gap(4.6f), 0.02f, "open, a cord goes between them");
        }
    }
}
