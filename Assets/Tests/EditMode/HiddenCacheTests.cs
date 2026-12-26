using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Game;
using Gravelight.Loot;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>What hides a hidden cache (a tapestry, a heap of loose stones, a picture), where it sits and how a heap is moved aside.</summary>
    public class HiddenCacheTests
    {
        private const float Tolerance = 0.002f;
        private static readonly Vector3 SpotAt = new Vector3(3f, 0f, -2f);

        private readonly List<Object> _made = new List<Object>();
        private Transform _parent;
        private LootConfig _config;

        [SetUp]
        public void SetUp()
        {
            _parent = new GameObject("Loot").transform;
            _made.Add(_parent.gameObject);
            _config = ScriptableObject.CreateInstance<LootConfig>();
            _made.Add(_config);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _made)
                if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        // A stand-in model: a box of this size, as wide (x), tall (y) and deep (z) as given.
        private GameObject Box(string name, Vector3 size)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.position = new Vector3(-40f, 0f, -40f);   // out of the way of what is built
            box.transform.localScale = size;
            _made.Add(box);
            return box;
        }

        // As the real ones are modelled: a rug lying on the floor, long from front to back; a low wide heap; an upright picture.
        private GameObject Rug() => Box("Rug", new Vector3(1.5f, 0.1f, 3f));
        private GameObject Rubble() => Box("Rubble", new Vector3(1.8f, 0.3f, 2f));
        private GameObject Board() => Box("Board", new Vector3(0.75f, 1f, 0.06f));

        // Builds one hidden cache called "name", turned "yaw", and returns its object.
        private Transform Build(string name, float yaw)
        {
            var spots = new[] { new LootSpot(LootKind.HiddenMechanism, name, SpotAt, yaw) };
            LootBuilder.Build(_parent, spots, _config, null, Vector3.zero, 4f, true);
            Transform spot = _parent.Find(name);
            Assert.IsNotNull(spot, "the spot was built");
            return spot;
        }

        [TestCase(0f)]
        [TestCase(90f)]
        [TestCase(180f)]
        public void ATapestry_HangsFlatAgainstItsWall_OffTheFloor(float yaw)
        {
            _config.TapestryModel = Rug();
            _config.PortraitModel = Board();

            Transform spot = Build("Old tapestry", yaw);

            Transform cloth = spot.Find("Visual/Tapestry");
            Assert.IsNotNull(cloth, "a spot called a tapestry shows one");
            Assert.IsNull(spot.Find("Visual/Portrait"), "and not the framed picture");
            Bounds b = ModelFit.LocalBounds(spot, cloth.gameObject);
            Assert.AreEqual(_config.TapestryHeight, b.size.y, Tolerance, "the rug's long side hangs down, as tall as the config says");
            Assert.AreEqual(_config.TapestryHeight * 0.5f, b.size.x, Tolerance, "its short side runs along the wall");
            Assert.Less(b.size.z, 0.1f, "flat on the wall, not sticking out into the room");
            Assert.AreEqual(_config.TapestryBottom, b.min.y, Tolerance, "its bottom edge off the floor");
            Assert.AreEqual(-LootBuilder.WallBehind + WallHang.Gap, b.min.z, Tolerance, "its back just off the wall's face");
            Assert.AreEqual(0f, b.center.x, Tolerance, "in the middle of its spot");
            Vector3 hinge = spot.Find("Visual").localPosition;
            Assert.AreEqual(b.min.x, hinge.x, Tolerance, "hinged on its left edge");
            Assert.AreEqual(-LootBuilder.WallBehind, hinge.z, Tolerance, "the hinge on the wall's face: drawn aside, it swings into the room");
        }

        [Test]
        public void ATapestrySpot_WithNoTapestryModel_ShowsThePicture()
        {
            _config.PortraitModel = Board();

            Transform spot = Build("Old tapestry", 0f);

            Assert.IsNotNull(spot.Find("Visual/Portrait"), "the picture stands in");
            Assert.IsNull(spot.Find("Visual/Tapestry"));
        }

        [TestCase(0f)]
        [TestCase(90f)]
        public void LooseStones_LieOnTheFloor_AgainstTheirWall(float yaw)
        {
            _config.LooseStonesModel = Rubble();
            _config.PortraitModel = Board();
            _config.LooseStonesSink = 0f;
            _config.LooseStonesInset = 0f;

            Transform spot = Build("Loose stones", yaw);

            Transform heap = spot.Find("Visual/" + LootInteractable.HeapName);
            Assert.IsNotNull(heap, "a spot called loose stones shows a heap");
            Assert.IsNull(spot.Find("Visual/Portrait"), "and not the framed picture");
            Bounds b = ModelFit.LocalBounds(spot, heap.gameObject);
            Assert.AreEqual(0f, b.min.y, Tolerance, "on the floor");
            Assert.AreEqual(_config.LooseStonesWidth, b.size.x, Tolerance, "as wide along the wall as the config says");
            Assert.AreEqual(-LootBuilder.WallBehind + WallHang.Gap, b.min.z, Tolerance, "its back just off the wall's face");
            Assert.AreEqual(0f, b.center.x, Tolerance, "in the middle of its spot");
        }

        [Test]
        public void AScannedHeap_HasItsGroundUnderTheFloor_AndIsHeapedIntoTheWall()
        {
            _config.LooseStonesModel = Rubble();
            _config.LooseStonesSink = 0.2f;
            _config.LooseStonesInset = 0.5f;

            Transform spot = Build("Loose stones", 0f);

            Bounds b = ModelFit.LocalBounds(spot, spot.Find("Visual/" + LootInteractable.HeapName).gameObject);
            Assert.AreEqual(-0.2f * b.size.y, b.min.y, Tolerance, "the lowest fifth, the scan's own ground, lies under the floor");
            Assert.Greater(b.max.y, 0.1f, "the stones show above it");
            Assert.AreEqual(-LootBuilder.WallBehind + WallHang.Gap, b.center.z, Tolerance, "its middle on the wall's face: half the heap shows, against the wall");
        }

        [TestCase(0f)]
        [TestCase(90f)]
        public void OpeningLooseStones_DragsTheHeapAlongTheWall_NotIntoIt(float yaw)
        {
            _config.LooseStonesModel = Rubble();
            Transform spot = Build("Loose stones", yaw);
            Transform visual = spot.Find("Visual");
            GameObject heap = visual.Find(LootInteractable.HeapName).gameObject;
            Bounds before = ModelFit.LocalBounds(spot, heap);

            Assert.IsTrue(LootInteractable.SlideHeap(visual));

            Bounds after = ModelFit.LocalBounds(spot, heap);
            Assert.Greater(after.center.x - before.center.x, before.size.x * 0.7f, "dragged aside by most of its own width");
            Assert.AreEqual(before.min.z, after.min.z, Tolerance, "its back still on the wall's face: turning it pushed no corner through");
            Assert.AreEqual(before.min.y, after.min.y, Tolerance, "still on the floor");
            Assert.AreEqual(0f, Quaternion.Angle(Quaternion.identity, visual.localRotation), 0.01f, "the heap moved, the spot did not swing like a picture");
        }

        // The game's own heap and its candle. A candle stands in front of every loot spot; the heap reaches out to
        // where it would stand, and a flame at its edge burns the stones out white.
        [Test]
        public void TheCandleOfLooseStones_StandsWellClearOfTheHeap_AndAPicturesWhereItDid()
        {
            var game = UnityEditor.AssetDatabase.LoadAssetAtPath<LootConfig>("Assets/Gravelight/Config/LootConfig.asset");
            Assume.That(game != null && game.LooseStonesModel != null, "the game's loot config has its heap");
            var stones = new LootSpot(LootKind.HiddenMechanism, "Loose stones", SpotAt, 90f);
            var picture = new LootSpot(LootKind.HiddenMechanism, "Portrait", SpotAt, 90f);
            LootBuilder.Build(_parent, new[] { stones }, game, null, Vector3.zero, 4f, true);
            Transform spot = _parent.Find(stones.Name);
            Bounds heap = ModelFit.LocalBounds(spot, spot.Find("Visual/" + LootInteractable.HeapName).gameObject);

            Vector3 byStones = spot.InverseTransformPoint(ManorLighting.CandleSpot(stones));
            Vector3 byPicture = spot.InverseTransformPoint(ManorLighting.CandleSpot(picture));

            Assert.AreEqual(0f, byStones.x, Tolerance, "in front of the heap's middle");
            Assert.AreEqual(0f, byStones.y, Tolerance, "on the floor");
            Assert.Greater(byStones.z - heap.max.z, 0.5f, "well clear of the heap's front");
            Assert.AreEqual(0f, byPicture.x, Tolerance);
            Assert.AreEqual(ManorLighting.CandleAhead, byPicture.z, Tolerance, "what hangs on the wall keeps its candle where it was");
        }

        [Test]
        public void OnlyAHiddenCacheCalledStones_IsAHeap()
        {
            Assert.IsTrue(LootBuilder.IsHeap(new LootSpot(LootKind.HiddenMechanism, "Loose stones", SpotAt, 0f)));
            Assert.IsFalse(LootBuilder.IsHeap(new LootSpot(LootKind.HiddenMechanism, "Old tapestry", SpotAt, 0f)));
            Assert.IsFalse(LootBuilder.IsHeap(new LootSpot(LootKind.HiddenMechanism, null, SpotAt, 0f)));
            Assert.IsFalse(LootBuilder.IsHeap(new LootSpot(LootKind.RitualSkulls, "Stone altar", SpotAt, 0f)), "the name tells what hides a hidden cache only");
        }

        [Test]
        public void WithNoHeap_NothingIsDragged()
        {
            _config.PortraitModel = Board();
            Transform spot = Build("Portrait", 0f);
            Transform visual = spot.Find("Visual");
            Vector3 at = visual.Find("Portrait").position;

            Assert.IsFalse(LootInteractable.SlideHeap(visual), "a picture is not a heap");
            Assert.IsFalse(LootInteractable.SlideHeap(null), "nothing at all");

            Assert.AreEqual(at, visual.Find("Portrait").position);
        }
    }
}
