using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.EditorTools;
using Gravelight.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>The manor's furniture: known models, inside rooms, clear of doors, chests, loot and enemy starts.</summary>
    public sealed class DecorTests
    {
        private const float DoorClearance = 1.6f;
        private const float ThingClearance = 0.9f;
        // From a hung picture's middle to a wall torch. Nearer, the torch burns the picture white; fitting the
        // picture between the wall's timbers can also shift it half a metre along the wall.
        private const float TorchClearance = 1.2f;
        private const int EveryTorchPlace = 8;

        private ManorConfig _layout;
        private DecorCatalog _catalog;

        [SetUp]
        public void SetUp()
        {
            _layout = ScriptableObject.CreateInstance<ManorConfig>();
            _catalog = AssetDatabase.LoadAssetAtPath<DecorCatalog>("Assets/Gravelight/Config/DecorCatalog.asset");
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_layout);

        [Test]
        public void EverySpot_NamesACatalogueModel()
        {
            Assume.That(_catalog, Is.Not.Null, "the decor catalogue is written by the map builder");
            foreach (DecorSpot spot in _layout.Decor)
            {
                Assert.IsTrue(_catalog.TryFind(spot.Id, out DecorEntry entry), spot.Id + " is not in the catalogue");
                Assert.IsNotNull(entry.Model, spot.Id + " has no model");
                Assert.Greater(entry.Size, 0f, spot.Id + " has no size");
            }
        }

        // As modelled each rock set is a row of rocks to pick from; the catalogue's loose rocks are the scattered ones.
        [TestCase(StoneHeap.LooseA)]
        [TestCase(StoneHeap.LooseB)]
        public void LooseRocks_AreTheScatteredOnes_SetIntoTheFloorByTheirBedding(string id)
        {
            Assume.That(_catalog, Is.Not.Null, "the decor catalogue is written by the map builder");
            Assert.IsTrue(_catalog.TryFind(id, out DecorEntry entry), id + " is not in the catalogue");
            Assert.AreEqual(StoneHeap.PathOf(id), AssetDatabase.GetAssetPath(entry.Model), "the made scatter, not the rock set's own row of rocks");
            Assert.AreEqual(StoneHeap.Buried(entry.Model), entry.Sink, 1e-4f, "sunk by what its rocks bed under their own floor");
            Assert.Greater(entry.Sink, 0.1f);
        }

        [Test]
        public void EverySpot_StandsInsideARoom_OrBehindAGate()
        {
            int outside = 0;
            foreach (DecorSpot spot in _layout.Decor)
            {
                if (LootRules.RoomAt(_layout, spot.Position) != null) continue;
                Assert.IsTrue(BehindAGate(spot.Position, out _, out _), $"{spot.Id} at {spot.Position} is in no room, and behind no gate");
                outside++;
            }
            Assert.Greater(outside, 10, "pieces behind the gates");
        }

        // How far from the middle of a gate things may stand that belong to what one sees through it: to the side, and out of the house, metres.
        private const float GateSide = 10.5f, GateDeep = 13f;

        // Whether a place is outside the house, in front of one of its gates; which one, and which way leads out of it.
        private bool BehindAGate(Vector3 at, out ManorOpening gate, out Vector3 outward)
        {
            foreach (ManorOpening exit in _layout.Exits)
                foreach (ManorRoom room in _layout.Rooms)
                {
                    Vector2 off = exit.Position - room.Center, half = room.Size * 0.5f;
                    if (Mathf.Abs(off.x) > half.x + 0.01f || Mathf.Abs(off.y) > half.y + 0.01f) continue;
                    outward = Mathf.Abs(off.x) > half.x - 0.01f ? Vector3.right * Mathf.Sign(off.x) : Vector3.forward * Mathf.Sign(off.y);
                    Vector3 from = at - new Vector3(exit.Position.x, at.y, exit.Position.y);
                    float deep = Vector3.Dot(from, outward);
                    if (deep < 0f || deep > GateDeep || (from - outward * deep).magnitude > GateSide) continue;
                    gate = exit;
                    return true;
                }
            (gate, outward) = (default, default);
            return false;
        }

        [Test]
        public void HungPicturesAndMirrors_KeepClearOfTheWallTorches()
        {
            var atmosphere = ScriptableObject.CreateInstance<AtmosphereConfig>();
            atmosphere.TorchesPerRoom = EveryTorchPlace;   // wherever the room could have one, however many it lights
            try
            {
                int hung = 0;
                foreach (DecorSpot spot in _layout.Decor)
                {
                    if (!WallHang.IsHung(spot.Id)) continue;
                    hung++;
                    string roomName = LootRules.RoomAt(_layout, spot.Position);
                    ManorRoom room = System.Array.Find(_layout.Rooms, r => r.Name == roomName);
                    var at = new Vector2(spot.Position.x, spot.Position.z);
                    foreach (ManorLighting.TorchSpot torch in ManorLighting.TorchSpots(_layout, room, atmosphere))
                    {
                        float apart = Vector2.Distance(at, new Vector2(torch.Position.x, torch.Position.z));
                        Assert.GreaterOrEqual(apart, TorchClearance,
                            $"{spot.Id} at {spot.Position} in the {roomName} hangs {apart:0.00} m from the wall torch at {torch.Position}");
                    }
                }
                Assert.Greater(hung, 0, "the manor has pictures on its walls");
            }
            finally
            {
                Object.DestroyImmediate(atmosphere);
            }
        }

        [Test]
        public void FloorPieces_KeepClearOfDoorsAndExits()
        {
            var openings = new List<ManorOpening>(_layout.AllDoors());   // the postern too
            openings.AddRange(_layout.Exits);
            foreach (DecorSpot spot in _layout.Decor)
            {
                if (spot.Position.y > 1f || spot.Id == "carpet") continue;   // hung on a wall, or flat on the floor
                foreach (ManorOpening o in openings)
                {
                    float d = Vector2.Distance(new Vector2(spot.Position.x, spot.Position.z), o.Position);
                    Assert.Greater(d, DoorClearance, $"{spot.Id} at {spot.Position} stands in the doorway '{o.Name}'");
                }
            }
        }

        [Test]
        public void FloorPieces_KeepClearOfChestsLootAndEnemies()
        {
            foreach (DecorSpot spot in _layout.Decor)
            {
                if (spot.Position.y > 1f || spot.Rest || spot.Id == "carpet") continue;
                var at = new Vector2(spot.Position.x, spot.Position.z);
                foreach (ChestSpot c in _layout.Chests)
                    Assert.Greater(Vector2.Distance(at, new Vector2(c.Position.x, c.Position.z)), ThingClearance, $"{spot.Id} at {spot.Position} is on a chest");
                foreach (LootSpot l in _layout.LootSpots)
                    if (l.Kind != LootKind.Pickpocket)
                        Assert.Greater(Vector2.Distance(at, new Vector2(l.Position.x, l.Position.z)), ThingClearance, $"{spot.Id} at {spot.Position} is on '{l.Name}'");
                foreach (Vector3 b in _layout.Bandits)
                    Assert.Greater(Vector2.Distance(at, new Vector2(b.x, b.z)), ThingClearance, $"{spot.Id} at {spot.Position} is on an enemy's start");
                foreach (DressingSpot d in _layout.Dressing)
                    Assert.Greater(Vector2.Distance(at, new Vector2(d.Position.x, d.Position.z)), 0.6f, $"{spot.Id} at {spot.Position} is on a barrel or crate");
                foreach (Vector2 p in _layout.Pillars)
                    Assert.Greater(Vector2.Distance(at, p), 1.2f, $"{spot.Id} at {spot.Position} is in a pillar");
            }
        }

        [Test]
        public void FloorPieces_StandClearOfTheirRoomsWalls()
        {
            Assume.That(_catalog, Is.Not.Null, "the decor catalogue is written by the map builder");
            // The brick cladding stands this far inside each wall line; a piece past it shows through the wall.
            const float brick = 0.45f;
            var root = new GameObject("Root").transform;
            Transform decor = DecorBuilder.Build(root, _layout.Decor, _catalog);
            var problems = new List<string>();
            foreach (Transform holder in decor)
            {
                if (holder.position.y > 1f || holder.name == "carpet" || holder.name.StartsWith("web_") || holder.name == "wall_alcove" || holder.name == "broom") continue;   // flat, hung, set into the wall, or leaning on it
                ManorRoom room = default;
                foreach (ManorRoom r in _layout.Rooms)
                    if (r.Name == LootRules.RoomAt(_layout, holder.position)) room = r;
                Bounds b = new Bounds(holder.position, Vector3.zero);
                foreach (Renderer r in holder.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                if (room.Name == null)
                {
                    // It stands outside, behind a gate: clear of the wall from there.
                    if (!BehindAGate(holder.position, out ManorOpening gate, out Vector3 outward)) continue;
                    float into = _layout.WallThickness * 0.5f + Vector3.Dot(outward, new Vector3(gate.Position.x, 0f, gate.Position.y) - b.center) + Vector3.Dot(b.extents, new Vector3(Mathf.Abs(outward.x), 0f, Mathf.Abs(outward.z)));
                    if (into > 0.03f) problems.Add($"{holder.name} at {holder.position} goes {into:0.00} m into the house's wall beside the {gate.Name}");
                    continue;
                }
                float east = b.max.x - (room.Center.x + room.Size.x * 0.5f - brick), west = (room.Center.x - room.Size.x * 0.5f + brick) - b.min.x;
                float north = b.max.z - (room.Center.y + room.Size.y * 0.5f - brick), south = (room.Center.y - room.Size.y * 0.5f + brick) - b.min.z;
                float over = Mathf.Max(Mathf.Max(east, west), Mathf.Max(north, south));
                if (over > 0.03f)
                    problems.Add($"{holder.name} at {holder.position} goes {over:0.00} m into the {(over == east ? "east" : over == west ? "west" : over == north ? "north" : "south")} wall of the {room.Name}");
            }
            Object.DestroyImmediate(root.gameObject);
            Assert.IsEmpty(problems, string.Join("; ", problems));
        }

        [Test]
        public void BloodFloor_IsTheGroundUnderABody_NotTheBody()
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(500f, -0.25f, 500f);
            ground.transform.localScale = new Vector3(6f, 0.5f, 6f);
            var body = new GameObject("Body");
            body.transform.position = new Vector3(500f, 0f, 500f);
            var cc = body.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            Physics.SyncTransforms();
            float floor = Gravelight.Enemies.BloodFx.FloorUnder(new Vector3(500f, 1.85f, 500f));
            Object.DestroyImmediate(ground);
            Object.DestroyImmediate(body);
            Assert.AreEqual(0f, floor, 0.01f, "blood from a head hit lands on the floor, not on the enemy's head");
        }

        [Test]
        public void Matches_UnderstandsPrefixAndIndexFragments()
        {
            Assert.IsTrue(ModelFit.Matches("Victorian Bookcase Tall Books 2_Victorian Bookcase Tall_0", new[] { "^Victorian Bookcase Tall" }));
            Assert.IsFalse(ModelFit.Matches("Victorian Bookcase Small_Victorian Bookcase Tall_0", new[] { "^Victorian Bookcase Tall" }), "the small case only ends in the tall one's material name");
            Assert.IsTrue(ModelFit.Matches("defaultMaterial", new[] { "#3" }, 3));
            Assert.IsFalse(ModelFit.Matches("defaultMaterial", new[] { "#3" }, 4));
            Assert.IsTrue(ModelFit.Matches("Skull_low", new[] { "bone", " skull" }));
        }

        [Test]
        public void FlipbookFrames_RunLeftToRightFromTheTopRow()
        {
            Assert.AreEqual(new Vector2(0f, 0.875f), Flipbook.FrameOrigin(0, 8, 8));
            Assert.AreEqual(new Vector2(0.875f, 0.875f), Flipbook.FrameOrigin(7, 8, 8));
            Assert.AreEqual(new Vector2(0f, 0.75f), Flipbook.FrameOrigin(8, 8, 8));
            Assert.AreEqual(new Vector2(0.875f, 0f), Flipbook.FrameOrigin(63, 8, 8));
        }

        [Test]
        public void Build_PlacesSolidPiecesWithColliders_AndRestsThingsOnThem()
        {
            GameObject tableModel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            GameObject jugModel = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var catalog = ScriptableObject.CreateInstance<DecorCatalog>();
            catalog.Entries = new[]
            {
                new DecorEntry { Id = "table", Model = tableModel, Measure = ModelFit.Measure.Height, Size = 0.8f, Solid = true },
                new DecorEntry { Id = "jug", Model = jugModel, Measure = ModelFit.Measure.Height, Size = 0.2f },
            };
            var root = new GameObject("Root").transform;
            Transform decor = DecorBuilder.Build(root, new[]
            {
                new DecorSpot("table", 3f, 4f, 0f), new DecorSpot("jug", 3f, 4f, 0f, 0f, true), new DecorSpot("unknown", 0f, 0f, 0f),
            }, catalog);
            Assert.AreEqual(2, decor.childCount, "the unknown id is skipped");
            Assert.IsNotNull(decor.Find("table").GetComponent<BoxCollider>());
            Assert.IsNull(decor.Find("jug").GetComponent<Collider>());
            Assert.AreEqual(0.8f, decor.Find("jug").position.y, 0.02f, "the jug sits on the table top");
            foreach (Object o in new Object[] { root.gameObject, tableModel, jugModel, catalog }) Object.DestroyImmediate(o);
        }
    }
}
