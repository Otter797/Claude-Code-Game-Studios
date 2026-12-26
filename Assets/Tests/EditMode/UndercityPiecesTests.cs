using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.EditorTools;
using Gravelight.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.Tests.EditMode
{
    /// <summary>What was made for the rooms under the city: it fits where it is built in, and it is whole.</summary>
    public sealed class UndercityPiecesTests
    {
        // Between two piers of a wall: how wide, and how far the piers stand into the room, metres.
        private const float Bay = 3.2f, Pier = 0.4f;
        private ManorConfig _layout;
        private readonly List<Object> _made = new List<Object>();

        [SetUp]
        public void Lay()
        {
            _layout = ScriptableObject.CreateInstance<ManorConfig>();
            _made.Add(_layout);
            UndercityLayout.Fill(_layout);
        }

        [TearDown]
        public void Clear()
        {
            _made.ForEach(Object.DestroyImmediate);
            _made.Clear();
        }

        private static Bounds Box(GameObject piece, System.Predicate<MeshFilter> of = null)
        {
            Bounds? box = null;
            foreach (MeshFilter part in piece.GetComponentsInChildren<MeshFilter>(true))
            {
                if (of != null && !of(part)) continue;
                foreach (Vector3 p in part.sharedMesh.vertices)
                {
                    Vector3 at = part.transform.TransformPoint(p);
                    if (box == null) box = new Bounds(at, Vector3.zero);
                    else
                    {
                        Bounds grown = box.Value;
                        grown.Encapsulate(at);
                        box = grown;
                    }
                }
            }
            return box.Value;
        }

        [Test]
        public void ABoneWall_FillsABay_AndNoBoneSticksIntoTheBricks()
        {
            Bounds wall = Box(BoneWall.Build(BoneWall.Wall));
            Assert.Less(wall.size.x, Bay - 0.02f, "between the piers");
            Assert.Greater(wall.size.x, Bay - 0.1f, "and no gap beside it to look into");
            Assert.GreaterOrEqual(wall.min.z, 0f, "its back");
            Assert.Less(wall.max.z, Pier + 0.03f, "flush with the feet of the piers");
        }

        [Test]
        public void TheBonesOfAWall_LieCloseTogether()
        {
            // What shows between them is the dark behind. Rays straight at the front, a finger's breadth apart, over the rows of bones.
            GameObject wall = Object.Instantiate(BoneWall.Build(BoneWall.Wall));
            _made.Add(wall);
            MeshFilter bones = wall.GetComponentsInChildren<MeshFilter>().First(f => f.name == "Bones");
            var surface = bones.gameObject.AddComponent<MeshCollider>();
            surface.sharedMesh = bones.sharedMesh;
            Physics.SyncTransforms();
            int all = 0, dark = 0;
            for (float x = -1.45f; x < 1.45f; x += 0.013f)
                for (float y = BoneWall.Foot + 0.05f; y < BoneWall.Foot + 0.38f; y += 0.013f, all++)
                    if (!surface.Raycast(new Ray(new Vector3(x, y, 1f), Vector3.back), out RaycastHit _, 1f)) dark++;
            Assert.Less((float)dark / all, 0.14f, "share of the lowest rows that is no bone");
        }

        [Test]
        public void EveryWholeSkull_IsDarkInside()
        {
            // Those of the uppermost row stand free: whoever looks one in the eye must not see the wall behind it.
            GameObject wall = Object.Instantiate(BoneWall.Build(BoneWall.Wall));
            _made.Add(wall);
            Bounds box = Box(wall);
            var surfaces = new List<MeshCollider>();
            foreach (MeshFilter part in wall.GetComponentsInChildren<MeshFilter>())
            {
                var surface = part.gameObject.AddComponent<MeshCollider>();
                surface.sharedMesh = part.sharedMesh;
                surfaces.Add(surface);
            }
            Physics.SyncTransforms();
            int all = 0, through = 0;
            for (float x = -1.3f; x < 1.3f; x += 0.011f)
                for (float y = box.max.y - 0.115f; y < box.max.y - 0.075f; y += 0.01f)
                {
                    // At the height of their eyes, where there is a skull at all: one that is seen from behind.
                    if (!surfaces.Exists(s => s.Raycast(new Ray(new Vector3(x, y, -1f), Vector3.forward), out RaycastHit _, 3f))) continue;
                    all++;
                    if (!surfaces.Exists(s => s.Raycast(new Ray(new Vector3(x, y, 1f), Vector3.back), out RaycastHit _, 3f))) through++;
                }
            Assert.Greater(all, 300, "rays that a skull is in the way of");
            Assert.Less((float)through / all, 0.05f, "share of them that comes out at the back");
        }

        [Test]
        public void TheEndsOfBones_AreClosedShapes_ThickerThanTheirShafts()
        {
            for (int shape = 0; shape < OldBones.Shapes; shape++)
            {
                OldBones.Bone whole = OldBones.Whole(shape, (shape + 1) % OldBones.Shapes, 0.4f);
                Bounds box = whole.Box();
                Assert.AreEqual(0.4f, box.size.z, 0.004f, $"{shape}: how long it is");
                float Across(float from, float to) => whole.At.Where(p => p.z <= from && p.z >= to).Max(p => Mathf.Abs(p.x));
                Assert.Greater(Across(0f, -0.05f), 1.8f * Across(-0.17f, -0.23f), $"{shape}: its end against the middle of its shaft");
                // Every edge has a face on either side, but for the seams of its picture: count by place, not by point.
                var edges = new Dictionary<(Vector3Int, Vector3Int), int>();
                Vector3Int Place(int i) => Vector3Int.RoundToInt(whole.At[i] * 100000f);
                for (int t = 0; t < whole.Corners.Length; t += 3)
                    for (int k = 0; k < 3; k++)
                    {
                        Vector3Int a = Place(whole.Corners[t + k]), b = Place(whole.Corners[t + (k + 1) % 3]);
                        if (a == b) continue;
                        (Vector3Int, Vector3Int) edge = (a.x, a.y, a.z).CompareTo((b.x, b.y, b.z)) < 0 ? (a, b) : (b, a);
                        edges[edge] = edges.TryGetValue(edge, out int n) ? n + 1 : 1;
                    }
                Assert.AreEqual(0, edges.Count(e => e.Value != 2), $"{shape}: edges with a hole beside them, of {edges.Count}");
            }
        }

        [Test]
        public void NobodyGetsThroughTheBarsOfTheCell()
        {
            Assert.LessOrEqual(CellCage.Bars(0f, 1.53f).Prepend(0f).Append(1.53f).Zip(CellCage.Bars(0f, 1.53f).Append(1.53f), (a, b) => b - a).Max(), CellCage.Pitch + 0.001f);
            GameObject cell = CellCage.Build();
            Bounds iron = Box(cell, part => part.name == "Iron");
            Assert.AreEqual(4f, iron.size.x, 0.08f, "from the middle of one pier to that of the next");
            Assert.Less(iron.min.z, Pier - 0.05f, "its sides run into them");
        }

        [Test]
        public void TheCasks_LieOnTheBeamsAndOnEachOther_NotInEachOther()
        {
            Vector2[] places = CaskRack.Places();
            for (int i = 0; i < places.Length; i++)
                for (int j = i + 1; j < places.Length; j++) Assert.GreaterOrEqual(Vector2.Distance(places[i], places[j]), 2f * CaskRack.Belly, $"casks {i} and {j}");
            foreach (Vector2 upper in places.Where(p => p.y > 1f))
                Assert.AreEqual(2, places.Count(p => p.y < 1f && Vector2.Distance(p, upper) < 2f * CaskRack.Belly + 0.006f), "each of the upper ones lies on two of those below");
            Bounds box = Box(CaskRack.Build());
            Assert.Less(box.size.x, Bay, "between the piers");
            Assert.AreEqual(0f, box.min.y, 0.001f, "its beams stand on the floor");
        }

        [Test]
        public void TheDrainAndTheBasin_FitBetweenThePiers()
        {
            foreach (string id in WaterWorks.Ids)
            {
                Bounds box = Box(WaterWorks.Build(id));
                Assert.Less(box.size.x, Bay - 0.1f, id);
                Assert.GreaterOrEqual(box.min.z, -0.001f, id + ": its back");
            }
            Assert.Less(WaterWorks.WaterHigh, WaterWorks.BasinHigh - 0.05f, "the water stays inside");
        }

        [Test]
        public void APuddle_IsDryAtTheEdgeOfItsPicture_AndWetInTheMiddle()
        {
            const int steps = 64;
            for (int shape = 0; shape < 4; shape++)
            {
                Vector2 from = StandingWater.ShapeAt(shape);
                int wet = 0;
                for (int i = 0; i < steps; i++)
                    for (int j = 0; j < steps; j++)
                    {
                        var at = new Vector2((i + 0.5f) / steps, (j + 0.5f) / steps);
                        (Color32 colour, Color32 mask, float _) = WaterWorks.PuddleAt(from.x + at.x / StandingWater.Across, from.y + at.y / StandingWater.Across);
                        bool edge = i == 0 || j == 0 || i == steps - 1 || j == steps - 1;
                        if (edge) Assert.IsTrue(colour.a < 6 && mask.b < 6, $"shape {shape} at {at}: its square edge would show ({colour.a}, {mask.b})");
                        if (mask.b > 200) wet++;
                    }
                Assert.Greater(wet / (float)(steps * steps), 0.15f, $"shape {shape}: share that is under water");
            }
        }

        [Test]
        public void EveryPuddle_LiesOnAFloor_AndIsThrownStraightDownOnIt()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<DecorCatalog>("Assets/Gravelight/Config/DecorCatalog.asset");
            Assert.IsNotNull(catalog.Water, "the catalogue's water");
            Assert.Greater(_layout.Puddles.Length, 20);
            foreach (PuddleSpot p in _layout.Puddles)
            {
                Assert.AreEqual(0f, p.Position.y, 0.001f);
                bool inside = _layout.Rooms.Any(r => Mathf.Abs(p.Position.x - r.Center.x) + 0.3f * p.Size <= (r.Name == UndercityLayout.TunnelName ? 6.5f : 6f) && Mathf.Abs(p.Position.z - r.Center.y) + 0.3f * p.Size <= (r.Name == UndercityLayout.TunnelName ? 6.5f : 6f));
                Assert.IsTrue(inside, $"the puddle at {p.Position}");
            }
            var root = new GameObject("Root");
            _made.Add(root);
            Transform water = StandingWater.Build(root.transform, _layout.Puddles, catalog.Water, 30f);
            Assert.AreEqual(_layout.Puddles.Length, water.childCount);
            foreach (DecalProjector decal in water.GetComponentsInChildren<DecalProjector>())
            {
                Assert.Less(Vector3.Angle(decal.transform.forward, Vector3.down), 0.1f, "which way it is thrown");
                Assert.AreEqual(Vector3.zero, decal.pivot, "the floor is in the middle of it");
                Assert.Less(decal.size.z, 0.12f, "it does not reach up to anybody's shins");
            }
            Assert.IsNull(StandingWater.Build(root.transform, _layout.Puddles, null, 30f), "without the picture there is no water");
        }

        [Test]
        public void WhatIsBuiltInUnderTheCity_StandsBetweenThePiersOfItsWall()
        {
            // Every wall has its bays about its middle and four metres to either side of that. (The manor's rooms are not like that.)
            string[] builtIn = { BoneWall.Wall, WaterWorks.Drain, WaterWorks.Basin, CaskRack.Id, CellCage.Id };
            int seen = 0;
            foreach (DecorSpot spot in _layout.Decor.Where(s => builtIn.Contains(s.Id)))
            {
                ManorRoom room = _layout.Rooms.First(r => Mathf.Abs(spot.Position.x - r.Center.x) <= 6f && Mathf.Abs(spot.Position.z - r.Center.y) <= 6f);
                Vector3 off = spot.Position - new Vector3(room.Center.x, 0f, room.Center.y), facing = Quaternion.Euler(0f, spot.Yaw, 0f) * Vector3.forward;
                Assert.Less(Vector3.Dot(off, facing), -4.5f, $"{spot.Id} in the {room.Name} has its back to a wall");
                float along = Mathf.Abs(Vector3.Dot(off, Vector3.Cross(facing, Vector3.up)));
                Assert.IsTrue(along < 0.02f || Mathf.Abs(along - 4f) < 0.02f, $"{spot.Id} in the {room.Name} is {along:0.00} m along its wall");
                bool open = _layout.Doors.Concat(_layout.Exits).Any(d => Vector2.Distance(d.Position, new Vector2(room.Center.x, room.Center.y) - new Vector2(facing.x, facing.z) * 6f) < 0.1f);
                Assert.IsFalse(open && along < 0.02f, $"{spot.Id} stands in the {room.Name}'s way out");
                seen++;
            }
            Assert.Greater(seen, 12);
        }
    }
}
