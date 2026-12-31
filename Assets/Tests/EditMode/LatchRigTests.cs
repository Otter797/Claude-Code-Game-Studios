using System.Linq;
using Gravelight.Config;
using Gravelight.Loot;
using Gravelight.Raid;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>The game's own hidden mechanisms, as they are felt: where their catch may be, how they give, and how they stand once they are open.</summary>
    public class LatchRigTests
    {
        private const int Catches = 150;
        // How deep it is pressed, metres.
        private const float Deep = 0.008f;

        private GameObject _root;
        private LootConfig _loot;

        [SetUp]
        public void SetUp()
        {
            _loot = AssetDatabase.LoadAssetAtPath<LootConfig>("Assets/Gravelight/Config/LootConfig.asset");
            Assume.That(_loot != null, "the game has a loot config");
            _root = new GameObject("Hidden");
            Random.InitState(7);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        private LootInteractable Build(string name) =>
            LootBuilder.Build(_root.transform, new[] { new LootSpot(LootKind.HiddenMechanism, name, new Vector3(3f, 0f, -2f), 90f) }, _loot, null, Vector3.zero, 4f, true).Loot.Single();

        private LatchRig Fit(string name) => LatchRig.Fit(Build(name).transform.Find("Visual"), _loot, null);

        [TestCase("Portrait", "Portrait")]
        [TestCase("Nailed portrait", "Portrait")]
        [TestCase("Bookshelf", "BookcaseDoor")]
        [TestCase("Old tapestry", "Tapestry")]
        [TestCase("Loose stones", "Heap")]
        public void ItsCatch_IsWhereTheHandCanGo(string name, string kind)
        {
            LatchRig rig = Fit(name);
            Assert.AreEqual(kind, rig.Place.Part, "it is felt as what it is");
            Assert.Greater(Mathf.Min(rig.Area.width, rig.Area.height), 0.4f, "there is room to search, metres");
            var places = Enumerable.Range(0, Catches).Select(_ => rig.Hide()).ToArray();
            foreach (Vector2 at in places)
            {
                Assert.IsTrue(rig.Area.Contains(at), $"{at:F3} is within its area");
                Assert.GreaterOrEqual(rig.Front.Whose(at), 0, $"there is something of it at {at:F3}");
                Assert.Less(Vector2.Distance(at, rig.Front.Nearest(at)), _loot.LatchReach, $"the hand gets to {at:F3}");
            }
            Assert.Greater(places.Max(p => p.x) - places.Min(p => p.x), rig.Area.width * 0.7f, "it may be on either side");
            Assert.Greater(places.Max(p => p.y) - places.Min(p => p.y), rig.Area.height * 0.7f, "and high or low");
        }

        [Test]
        public void ThePortraitsCatch_IsInItsFrame()
        {
            LatchRig rig = Fit("Portrait");
            Transform painting = rig.GetComponentsInChildren<MeshFilter>().Single(f => f.name == "Painting").transform;
            Bounds shows = painting.GetComponent<MeshFilter>().sharedMesh.bounds;
            for (int i = 0; i < Catches; i++)
            {
                Vector3 at = painting.InverseTransformPoint(rig.At(rig.Hide()));
                at.z = shows.center.z;
                Assert.IsFalse(shows.Contains(at), "it is not in the picture itself");
            }
        }

        [TestCase("Portrait")]
        [TestCase("Bookshelf")]
        [TestCase("Old tapestry")]
        public void ItGives_WhereItIsPressed_AndComesBack(string name)
        {
            LatchRig rig = Fit(name);
            Vector2 at = new Vector2(rig.Area.xMax, rig.Area.yMax), over = new Vector2(rig.Area.xMin, rig.Area.yMin);
            rig.Press(at, Deep);
            Assert.That(-rig.Moved(at).z, Is.InRange(Deep * 0.7f, Deep * 1.05f), "how far it goes in there, metres");
            Assert.Less(-rig.Moved(over).z, Deep * 0.25f, "at its other corner it hardly does");
            rig.Leave();
            Assert.Less(rig.Moved(at).magnitude, 1e-5f, "it is as it was");
        }

        [Test]
        public void OfTheStones_OnlyThatGives_WhichIsPressed()
        {
            LatchRig rig = Fit("Loose stones");
            MeshRenderer[] stones = rig.transform.Find(LootInteractable.HeapName).GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled).ToArray();
            Assert.Greater(stones.Length, 5);
            Vector3[] lay = stones.Select(s => s.bounds.center).ToArray();
            Vector2 at = rig.Front.Nearest(rig.Area.center);
            rig.Press(at, Deep);
            Assert.AreEqual(1, stones.Where((s, i) => Vector3.Distance(s.bounds.center, lay[i]) > Deep * 0.2f).Count(), "one stone moves");
            Assert.AreEqual(0, stones.Where((s, i) => Vector3.Distance(s.bounds.center, lay[i]) is > 1e-5f and < Deep * 0.2f).Count(), "and no other");
            rig.Leave();
            for (int i = 0; i < stones.Length; i++) Assert.Less(Vector3.Distance(lay[i], stones[i].bounds.center), 1e-5f, stones[i].name);
        }

        [TestCase("Portrait")]
        [TestCase("Bookshelf")]
        [TestCase("Old tapestry")]
        [TestCase("Loose stones")]
        public void OnceOpen_ItStandsAsOneThatWasNeverFelt(string name)
        {
            LootInteractable felt = Build(name), other = Build(name);
            LatchRig rig = LatchRig.Fit(felt.transform.Find("Visual"), _loot, null);
            Same(felt, other, "nothing of it is moved by taking hold of it");
            rig.Press(rig.Front.Nearest(rig.Area.center), Deep);
            rig.Settle();
            Assert.IsTrue(rig.Open);
            felt.ShowOpened();
            Assert.IsFalse(rig.transform.Find("Plug") != null && rig.transform.Find("Plug").gameObject.activeSelf, "what stopped up the hole is gone");
            other.ShowOpened();
            Same(felt, other, "open");
        }

        private static void Same(LootInteractable one, LootInteractable two, string what)
        {
            Transform[] first = one.GetComponentsInChildren<Transform>(), second = two.GetComponentsInChildren<Transform>();
            CollectionAssert.AreEqual(second.Select(t => t.name), first.Select(t => t.name), what);
            for (int i = 0; i < first.Length; i++)
            {
                Assert.Less(Vector3.Distance(second[i].localPosition, first[i].localPosition), 1e-4f, $"{what}: where {first[i].name} is");
                Assert.Less(Quaternion.Angle(second[i].localRotation, first[i].localRotation), 0.05f, $"{what}: how {first[i].name} is turned");
            }
        }
    }
}
