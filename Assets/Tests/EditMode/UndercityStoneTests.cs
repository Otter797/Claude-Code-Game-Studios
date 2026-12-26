using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Game;
using Gravelight.Loot;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// The undercity's rooms are all the same kit piece. In the same stone every one of them looked like the last (designer,
    /// 2026-12-08): each is built of its own now. These look at the plan, and at the map as it is built.
    /// </summary>
    public sealed class UndercityStoneTests
    {
        private const string Scene = "Assets/Gravelight/Scenes/UndercityGreybox.unity";
        private ManorConfig _layout;
        private Scene _scene;
        private Transform _root;

        [SetUp]
        public void Lay()
        {
            _layout = ScriptableObject.CreateInstance<ManorConfig>();
            UndercityLayout.Fill(_layout);
        }

        [TearDown]
        public void Clear()
        {
            Object.DestroyImmediate(_layout);
            if (_root != null) EditorSceneManager.CloseScene(_scene, true);
            _root = null;
        }

        private void Open()
        {
            _scene = EditorSceneManager.OpenScene(Scene, OpenSceneMode.Additive);
            _root = _scene.GetRootGameObjects().Select(g => g.transform).First(t => t.Find("Structure") != null);
        }

        private string NameOf(KitTile tile) => _layout.Rooms.First(r => r.Center == new Vector2(tile.Position.x, tile.Position.z)).Name;

        [Test]
        public void RoomsThatATunnelJoins_AreNotBuiltOfTheSameStone()
        {
            KitTile[] rooms = _layout.KitTiles.Where(t => !t.Hall).ToArray();
            int joined = 0;
            foreach (KitTile a in rooms)
                foreach (KitTile b in rooms)
                {
                    // Two cells apart along one axis, with a tunnel between them.
                    Vector3 way = b.Position - a.Position;
                    if (Mathf.Abs(way.magnitude - 2f * UndercityLayout.Cell) > 0.1f || !_layout.KitTiles.Any(t => t.Hall && Vector3.Distance(t.Position, (a.Position + b.Position) * 0.5f) < 0.1f)) continue;
                    Assert.AreNotEqual(a.Stone, b.Stone, $"{NameOf(a)} and {NameOf(b)}");
                    joined++;
                }
            Assert.GreaterOrEqual(joined, 16, "rooms seen from their neighbours");
            Assert.IsTrue(_layout.KitTiles.Where(t => t.Hall).All(t => t.Stone == StoneKind.Mossy), "the tunnels are all alike: one is lost in them");
            Assert.AreEqual(rooms.Length, rooms.Select(r => r.Stone).Distinct().Count(), "each room has its own");
        }

        [Test]
        public void EveryRoomOfTheBuiltMap_WearsItsOwnStone_AndNothingOfTheKits()
        {
            Open();
            var looks = new Dictionary<string, string>();
            Transform structure = _root.Find("Structure");
            foreach (KitTile tile in _layout.KitTiles)
            {
                Transform holder = structure.Cast<Transform>().First(t => Vector3.Distance(new Vector3(t.localPosition.x, 0f, t.localPosition.z), tile.Position) < 0.1f && t.Find("Piece") != null);
                Material[] worn = holder.GetComponentsInChildren<Renderer>().Where(r => r.enabled).SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct().ToArray();
                foreach (Material m in worn) Assert.IsTrue(m.name.StartsWith("Catacomb_"), $"{m.name} in the {NameOf(tile)} at {tile.Position}");
                foreach (Material m in worn) Assert.IsNotNull(m.GetTexture("_BaseColorMap"), $"{m.name}: its picture");
                Assert.GreaterOrEqual(worn.Length, tile.Hall ? 2 : 3, $"{NameOf(tile)}: walls and floor, and piers in a room");
                if (!tile.Hall) looks[NameOf(tile)] = string.Join(", ", worn.Select(m => m.name).OrderBy(n => n));
            }
            Assert.AreEqual(9, looks.Count);
            Assert.AreEqual(9, looks.Values.Distinct().Count(), "rooms that look alike:\n" + string.Join("\n", looks.Select(l => l.Key + ": " + l.Value)));
        }

        [Test]
        public void WhatStopsUpAHole_IsOfTheWallsOwnStone()
        {
            Open();
            int seen = 0;
            foreach (LootInteractable cache in _root.GetComponentsInChildren<LootInteractable>().Where(l => l.Kind == LootKind.HiddenMechanism))
            {
                Transform niche = cache.transform.Find(WallNiche.Name);
                Assert.IsNotNull(niche, cache.DisplayName);
                // The wall over the hole: a ray into it from the room.
                Vector3 into = -cache.transform.forward;
                Assert.IsTrue(Physics.Raycast(cache.transform.position + Vector3.up * 3.2f - into * 1.5f, into, out RaycastHit wall, 4f), cache.DisplayName);
                Material[] stones = wall.collider.GetComponentInParent<Transform>().GetComponentsInChildren<Renderer>().Concat(wall.collider.transform.parent.GetComponentsInChildren<Renderer>()).SelectMany(r => r.sharedMaterials).ToArray();
                // The walls that look east or west wear their stone lifted: what is in such a one is lifted too, or its courses would not run on.
                bool lifted = niche.GetComponent<Renderer>().sharedMaterials[0].GetTextureOffset("_BaseColorMap") != Vector2.zero;
                Assert.AreEqual(Mathf.Abs(into.x) > 0.5f, lifted, $"{cache.DisplayName}: lined with the stone of a wall that looks east or west");
                Assert.Contains(niche.GetComponent<Renderer>().sharedMaterials[0], stones, $"{cache.DisplayName}: what its hole is lined with");
                foreach (Transform plug in cache.GetComponentsInChildren<Transform>(true).Where(t => t.name == LootInteractable.PlugName))
                    Assert.AreSame(niche.GetComponent<Renderer>().sharedMaterials[0], plug.GetComponent<Renderer>().sharedMaterial, $"{cache.DisplayName}: what it is stopped up with");
                seen++;
            }
            Assert.GreaterOrEqual(seen, 2, "hidden caches");
        }

        [Test]
        public void WithoutStoneOfItsOwn_ARoomIsOfTheTunnels()
        {
            var made = new List<Object>();
            Material Of(string name)
            {
                var m = new Material(Shader.Find("Hidden/InternalErrorShader")) { name = name };
                made.Add(m);
                return m;
            }
            try
            {
                var m = new ArenaMaterials { CatacombWall = Of("wall"), CatacombFloor = Of("floor"), CatacombTrim = Of("trim") };
                Assert.AreSame(m.CatacombWall, m.StoneOf(StoneKind.Brick).Wall, "with none at all");
                Material brick = Of("brick");
                m.KitStones = new KitStone[(int)StoneKind.Brick + 1];
                m.KitStones[(int)StoneKind.Brick] = new KitStone(brick, null, null);
                Assert.AreSame(brick, m.StoneOf(StoneKind.Brick).Wall);
                Assert.AreSame(m.CatacombFloor, m.StoneOf(StoneKind.Brick).Floor, "it has no floor of its own");
                Assert.AreSame(m.CatacombTrim, m.StoneOf(StoneKind.PaleBlocks).Trim, "one that is not in the list");
            }
            finally
            {
                made.ForEach(Object.DestroyImmediate);
            }
        }
    }
}
