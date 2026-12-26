using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravelight.Tests.EditMode
{
    /// <summary>The manor's rooms under stone vaults, as they stand in the built map: stone from the floor up, right to the doorways, and nothing of it in anybody's way.</summary>
    public sealed class StoneRoomTests
    {
        private const string Map = "Assets/Gravelight/Scenes/AshfordManorGreybox.unity";

        private Scene _scene;
        private ManorConfig _layout;
        private Transform _root, _structure;

        [OneTimeSetUp]
        public void Open()
        {
            _scene = EditorSceneManager.OpenScene(Map, OpenSceneMode.Additive);
            _layout = AssetDatabase.LoadAssetAtPath<ManorConfig>("Assets/Gravelight/Config/ManorConfig.asset");
            _root = _scene.GetRootGameObjects().Select(g => g.transform).First(t => t.Find("Structure") != null);
            _structure = _root.Find("Structure");
        }

        [OneTimeTearDown]
        public void Close() => EditorSceneManager.CloseScene(_scene, true);

        private IEnumerable<ManorRoom> StoneRooms => _layout.Rooms.Where(r => _layout.IsStone(r.Name, out bool _));

        // The room between its walls' faces, as seen from above.
        private Rect Inside(ManorRoom r)
        {
            Vector2 half = (r.Size - Vector2.one * _layout.WallThickness) * 0.5f;
            return new Rect(r.Center - half, half * 2f);
        }

        // The doorways in the walls of a room: the middle of each in the wall's face, along the wall, into the room, how wide.
        private IEnumerable<(Vector2 at, Vector2 along, Vector2 into, float wide)> Doorways(ManorRoom r)
        {
            foreach (ManorOpening o in _layout.AllDoors().Concat(_layout.Exits))
            {
                (Vector2 at, float wide) = (o.Position, o.Width);
                Vector2 off = at - r.Center, half = r.Size * 0.5f;
                bool x = Mathf.Abs(Mathf.Abs(off.x) - half.x) < 0.3f && Mathf.Abs(off.y) < half.y, z = Mathf.Abs(Mathf.Abs(off.y) - half.y) < 0.3f && Mathf.Abs(off.x) < half.x;
                if (x == z) continue;
                Vector2 into = x ? new Vector2(-Mathf.Sign(off.x), 0f) : new Vector2(0f, -Mathf.Sign(off.y));
                Vector2 face = x ? new Vector2(r.Center.x - into.x * (half.x - _layout.WallThickness * 0.5f), at.y) : new Vector2(at.x, r.Center.y - into.y * (half.y - _layout.WallThickness * 0.5f));
                yield return (face, new Vector2(into.y, -into.x), into, wide);
            }
        }

        [Test]
        public void TheRoomsUnderVaults_AreTheStoneOnes()
        {
            CollectionAssert.AreEquivalent(new[] { "Crypt", "Chapel", "Treasury" }, StoneRooms.Select(r => r.Name));
            foreach (ManorRoom r in _layout.Rooms)
            {
                CeilingStyle style = _layout.CeilingFor(r.Name).Style;
                Assert.AreEqual(style == CeilingStyle.Barrel || style == CeilingStyle.Groin, _layout.IsStone(r.Name, out bool _), $"{r.Name}: a vault stands on stone, and only stone");
            }
        }

        [Test]
        public void NoOak_IsLeftOnAWallOfStone()
        {
            Transform frame = _structure.Find("TimberFrame");
            Assert.IsNotNull(frame, "the other rooms keep their oak");
            foreach (ManorRoom r in StoneRooms)
            {
                Rect inside = Inside(r);
                foreach (Renderer timber in frame.GetComponentsInChildren<Renderer>())
                {
                    Bounds b = timber.bounds;
                    bool within = b.max.x > inside.xMin + 0.01f && b.min.x < inside.xMax - 0.01f && b.max.z > inside.yMin + 0.01f && b.min.z < inside.yMax - 0.01f;
                    Assert.IsFalse(within, $"{r.Name}: {timber.name} at {b.center}");
                }
            }
        }

        [Test]
        public void EveryWall_IsStoneFromTheFloorToTheVault()
        {
            Transform work = _structure.Find(StoneWalls.Group);
            Assert.IsNotNull(work, "there is stonework");
            foreach (ManorRoom r in StoneRooms)
            {
                List<Bounds> blocks = work.GetComponentsInChildren<Renderer>().Where(b => b.name.StartsWith($"{StoneWalls.Lining}{r.Name}_")).Select(b => b.bounds).ToList();
                Assert.IsNotEmpty(blocks, r.Name + ": it has walls of blocks");
                List<(Vector2 at, Vector2 along, Vector2 into, float wide)> doors = Doorways(r).ToList();
                Rect inside = Inside(r);
                foreach (Vector2 outward in new[] { Vector2.up, Vector2.right, Vector2.down, Vector2.left })
                {
                    var along = new Vector2(outward.y, -outward.x);
                    float half = Mathf.Abs(Vector2.Dot(along, inside.size)) * 0.5f, off = Mathf.Abs(Vector2.Dot(outward, inside.size)) * 0.5f;
                    for (float s = -half + 0.04f; s <= half - 0.04f; s += 0.1f)
                        foreach (float y in new[] { 0.02f, 0.5f, 1.4f, 2.3f, 2.9f, 3.6f, 4.3f })
                        {
                            Vector2 at = r.Center + outward * off + along * s;
                            // The frame of a doorway hides a little on either side of it and over it.
                            if (doors.Any(d => Vector2.Dot(d.into, outward) < -0.9f && Mathf.Abs(Vector2.Dot(at - d.at, along)) < d.wide * 0.5f + 0.03f) && y < _layout.DoorHeight) continue;
                            var face = new Vector3(at.x - outward.x * StoneWalls.Proud * 0.5f, y, at.y - outward.y * StoneWalls.Proud * 0.5f);
                            Assert.IsTrue(blocks.Any(b => b.Contains(face)), $"{r.Name}: bare plaster at {face}");
                        }
                }
            }
        }

        [Test]
        public void EveryDoorway_HasAFrame_AndStaysOpen()
        {
            Transform work = _structure.Find(StoneWalls.Group);
            Assert.IsNotNull(work, "there is stonework");
            foreach (ManorRoom r in StoneRooms)
            {
                MeshFilter[] frames = work.GetComponentsInChildren<MeshFilter>().Where(f => f.name.StartsWith($"Frame_{r.Name}_")).ToArray();
                List<(Vector2 at, Vector2 along, Vector2 into, float wide)> doors = Doorways(r).ToList();
                Assert.IsNotEmpty(doors, r.Name);
                Assert.AreEqual(doors.Count, frames.Length, r.Name + ": one frame for each doorway");
                foreach ((Vector2 at, Vector2 along, Vector2 into, float wide) in doors)
                {
                    // Seen from the room's side, how far each of its points is from the doorway's middle, and how high.
                    List<Vector3> near = frames.SelectMany(f => f.sharedMesh.vertices.Select(v => f.transform.TransformPoint(v)))
                        .Where(p => Mathf.Abs(Vector2.Dot(new Vector2(p.x, p.z) - at, into)) < 0.7f && Mathf.Abs(Vector2.Dot(new Vector2(p.x, p.z) - at, along)) < wide * 0.5f + 1f).ToList();
                    Assert.IsNotEmpty(near, $"{r.Name}: a frame round the doorway at {at}");
                    foreach (float side in new[] { -1f, 1f })
                    {
                        float reaches = near.Where(p => p.y < 1.9f).Min(p => Mathf.Abs(Vector2.Dot(new Vector2(p.x, p.z) - at, along * side) - wide * 0.5f));
                        Assert.Less(reaches, 0.05f, $"{r.Name}, doorway at {at}: stones stand at its {(side < 0f ? "one" : "other")} side");
                    }
                    foreach (Vector3 p in near)
                    {
                        float across = Mathf.Abs(Vector2.Dot(new Vector2(p.x, p.z) - at, along));
                        if (across < wide * 0.5f - 0.05f) Assert.Greater(p.y, 2.05f, $"{r.Name}, doorway at {at}: a stone in the way at {p}");
                        if (across < 0.4f) Assert.Greater(p.y, _layout.DoorHeight - 0.05f, $"{r.Name}, doorway at {at}: a stone hangs low over its middle at {p}");
                    }
                }
            }
        }

        [Test]
        public void Stonework_BlocksNothing()
        {
            Transform work = _structure.Find(StoneWalls.Group);
            Assert.IsNotNull(work, "there is stonework");
            Assert.IsEmpty(work.GetComponentsInChildren<Collider>(true).Select(c => c.name));
        }

        [Test]
        public void NoTwoFloors_LieInOnePlace_AndNoneIsMissing()
        {
            Transform floors = _root.GetComponentsInChildren<Transform>().First(t => t.name == "Floor_Crypt").parent;
            List<(string name, Bounds b, Material of)> laid = floors.GetComponentsInChildren<Renderer>().Where(f => f.name.StartsWith("Floor_")).Select(f => (f.name, f.bounds, f.sharedMaterial)).ToList();
            for (int i = 0; i < laid.Count; i++)
                for (int k = i + 1; k < laid.Count; k++)
                {
                    if (laid[i].of == laid[k].of) continue;   // of one stuff they look the same whichever is seen
                    float x = Mathf.Min(laid[i].b.max.x, laid[k].b.max.x) - Mathf.Max(laid[i].b.min.x, laid[k].b.min.x), z = Mathf.Min(laid[i].b.max.z, laid[k].b.max.z) - Mathf.Max(laid[i].b.min.z, laid[k].b.min.z);
                    Assert.IsFalse(x > 0.01f && z > 0.01f, $"{laid[i].name} and {laid[k].name} show through each other");
                }
            foreach (ManorOpening d in _layout.AllDoors())
                foreach (float off in new[] { -0.2f, 0f, 0.2f })
                    foreach (Vector2 way in new[] { Vector2.right, Vector2.up })
                    {
                        Vector2 p = d.Position + way * off;
                        Assert.IsTrue(laid.Any(f => p.x >= f.b.min.x - 0.001f && p.x <= f.b.max.x + 0.001f && p.y >= f.b.min.z - 0.001f && p.y <= f.b.max.z + 0.001f), $"no floor in the doorway at {d.Position}");
                    }
        }

        [Test]
        public void AFloorOfStone_IsNotBoards_AndTheChapelsIsPale()
        {
            Material Of(string room) => _root.GetComponentsInChildren<Renderer>().First(f => f.name == "Floor_" + room).sharedMaterial;
            Assert.AreEqual(Of("Crypt"), Of("Treasury"));
            Assert.AreNotEqual(Of("Crypt"), Of("Chapel"));
            foreach (ManorRoom r in StoneRooms) Assert.AreNotEqual(Of("Great Hall"), Of(r.Name), r.Name);
        }

        [Test]
        public void WhatHangsInAStoneRoom_HangsBeforeItsBlocks()
        {
            Transform work = _structure.Find(StoneWalls.Group);
            Assert.IsNotNull(work, "there is stonework");
            int hung = 0;
            foreach (string group in new[] { "Decor", "Loot" })
                foreach (Transform piece in _root.Find(group))
                {
                    if (!WallHang.Hangs(piece) || !WallHang.TryBounds(piece, out Bounds b)) continue;
                    ManorRoom room = StoneRooms.FirstOrDefault(r => Inside(r).Contains(new Vector2(b.center.x, b.center.z)));
                    if (room.Name == null) continue;
                    hung++;
                    foreach (Renderer block in work.GetComponentsInChildren<Renderer>().Where(l => l.name.StartsWith(StoneWalls.Lining)))
                    {
                        Vector3 into = Vector3.Min(b.max, block.bounds.max) - Vector3.Max(b.min, block.bounds.min);
                        Assert.IsFalse(into.x > 0.001f && into.y > 0.001f && into.z > 0.001f, $"{room.Name}: {piece.name} at {b.center} is sunk in the wall");
                    }
                }
            Assert.Greater(hung, 0, "something hangs in a room of stone");
        }

        [Test]
        public void TheVaults_StandOnCorbels_AndHaveNoOldRibs()
        {
            foreach (ManorRoom r in StoneRooms)
            {
                Transform roof = _root.GetComponentsInChildren<Transform>().First(t => t.name == "Roof_" + r.Name && t.Find("Vault") != null);   // the roof over it is called that too
                Material dressed = _structure.Find(StoneWalls.Group).GetComponentsInChildren<Renderer>().First(f => f.name.StartsWith($"Frame_{r.Name}_")).sharedMaterial;
                foreach (string part in new[] { "Ribs", "Corbels", "Cornice" })
                {
                    Transform found = roof.Find(part);
                    Assert.IsNotNull(found, $"{r.Name}: {part}");
                    Assert.AreEqual(dressed, found.GetComponent<Renderer>().sharedMaterial, $"{r.Name}: its {part} are of the stone of its door frames");
                }
                Assert.Greater(roof.Find("Corbels").GetComponent<Renderer>().bounds.min.y, 3.5f, r.Name + ": its corbels are over everybody's head");
                Assert.IsFalse(roof.Cast<Transform>().Any(t => t.name.StartsWith("Plate_")), r.Name + ": no wall plate of the old kind");
            }
        }
    }
}
