using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Game;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>The undercity layout generated from its text plan: joined up, and nothing placed in rock.</summary>
    public class UndercityLayoutTests
    {
        private ManorConfig _layout;
        private GameObject _navGo;
        private ManorNavigator _nav;

        [SetUp]
        public void SetUp()
        {
            _layout = ScriptableObject.CreateInstance<ManorConfig>();
            UndercityLayout.Fill(_layout);
            _navGo = new GameObject("Nav");
            _nav = _navGo.AddComponent<ManorNavigator>();
            _nav.Configure(_layout);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_navGo);
            Object.DestroyImmediate(_layout);
        }

        private bool InARoom(Vector3 p, float inside = 0.3f)
        {
            string room = _nav.RoomName(p);
            return !string.IsNullOrEmpty(room) && room != UndercityLayout.TunnelName
                   && _layout.Rooms.Any(r => r.Name == room
                                             && Mathf.Abs(p.x - r.Center.x) <= r.Size.x * 0.5f - inside
                                             && Mathf.Abs(p.z - r.Center.y) <= r.Size.y * 0.5f - inside);
        }

        [Test]
        public void Plan_HasNineRoomsTenTunnelsAndFourExits()
        {
            Assert.AreEqual(9, _layout.Rooms.Count(r => r.Name != UndercityLayout.TunnelName));
            Assert.AreEqual(10, _layout.Rooms.Count(r => r.Name == UndercityLayout.TunnelName));
            Assert.AreEqual(4, _layout.Exits.Length);
            Assert.AreEqual(19, _layout.KitTiles.Length, "one kit piece per cell");
            Assert.AreEqual(9, _layout.Rooms.Where(r => r.Name != UndercityLayout.TunnelName).Select(r => r.Name).Distinct().Count(), "room names are unique");
        }

        [Test]
        public void EveryDoor_JoinsTwoCells_AndEveryCellIsReachableFromTheStart()
        {
            ManorGraph graph = _nav.Graph;
            Assert.AreEqual(0, graph.UnlinkedDoors.Count, "every door sits on a wall two cells share");

            // Flood from the start room through the doors.
            int start = graph.RoomAt(_layout.PlayerSpawn.x, _layout.PlayerSpawn.z);
            Assert.GreaterOrEqual(start, 0, "the player starts inside a room");
            var seen = new HashSet<int> { start };
            var open = new Queue<int>();
            open.Enqueue(start);
            while (open.Count > 0)
            {
                int room = open.Dequeue();
                foreach (ManorDoor door in graph.Doors)
                {
                    int other = door.RoomA == room ? door.RoomB : door.RoomB == room ? door.RoomA : -1;
                    if (other >= 0 && seen.Add(other)) open.Enqueue(other);
                }
            }
            Assert.AreEqual(_layout.Rooms.Length, seen.Count, "no cell is cut off");
        }

        [Test]
        public void Chests_Enemies_AndLoot_StandInsideRooms_NotTunnelsOrRock()
        {
            foreach (ChestSpot chest in _layout.Chests) Assert.IsTrue(InARoom(chest.Position), $"chest at {chest.Position}");
            foreach (Vector3 enemy in _layout.Bandits) Assert.IsTrue(InARoom(enemy), $"enemy at {enemy}");
            foreach (LootSpot loot in _layout.LootSpots)
            {
                if (loot.Position != Vector3.zero) Assert.IsTrue(InARoom(loot.Position, 0.1f), $"{loot.Name} at {loot.Position}");   // some of it hangs on a wall
                if (loot.CluePosition != Vector3.zero) Assert.IsTrue(InARoom(loot.CluePosition), $"{loot.Name} clue");
            }
            foreach (DressingSpot prop in _layout.Dressing) Assert.IsTrue(InARoom(prop.Position), $"dressing at {prop.Position}");
            foreach (TreasureSpot treasure in _layout.TreasureSpots) Assert.IsTrue(InARoom(treasure.Position), $"{treasure.ItemId} at {treasure.Position}");
            foreach (Vector3 hunter in _layout.HunterSpawns) Assert.IsTrue(InARoom(hunter), $"hunter at {hunter}");
        }

        // As in the manor (DecorTests): a floor piece this close to a chest, a cache or an enemy's start stands on it.
        private const float ThingClearance = 0.9f;

        [Test]
        public void FloorDecor_KeepsClearOfChestsLootAndEnemies()
        {
            var problems = new List<string>();
            foreach (DecorSpot spot in _layout.Decor)
            {
                if (spot.Position.y > 1f || spot.Rest) continue;   // hung on a wall, or set down on another piece
                var at = new Vector2(spot.Position.x, spot.Position.z);
                foreach (ChestSpot c in _layout.Chests)
                    if (Vector2.Distance(at, new Vector2(c.Position.x, c.Position.z)) <= ThingClearance)
                        problems.Add($"{spot.Id} at {spot.Position} is on the chest at {c.Position}");
                foreach (LootSpot l in _layout.LootSpots)
                    if (l.Kind != LootKind.Pickpocket && Vector2.Distance(at, new Vector2(l.Position.x, l.Position.z)) <= ThingClearance)
                        problems.Add($"{spot.Id} at {spot.Position} is on '{l.Name}'");
                foreach (Vector3 b in _layout.Bandits)
                    if (Vector2.Distance(at, new Vector2(b.x, b.z)) <= ThingClearance)
                        problems.Add($"{spot.Id} at {spot.Position} is on an enemy's start");
            }
            Assert.IsEmpty(problems, string.Join("; ", problems));
        }

        // A loose treasure lies on the floor or on a crate: a floor piece this close stands on it, and the
        // treasure comes to rest on top of the piece.
        private const float TreasureClearance = 0.6f;

        [Test]
        public void FloorDecor_KeepsOffTheLooseTreasures()
        {
            var problems = new List<string>();
            foreach (DecorSpot spot in _layout.Decor)
            {
                if (spot.Position.y > 1f || spot.Rest) continue;   // hung on a wall, or set down on another piece
                var at = new Vector2(spot.Position.x, spot.Position.z);
                foreach (TreasureSpot t in _layout.TreasureSpots)
                    if (Vector2.Distance(at, new Vector2(t.Position.x, t.Position.z)) <= TreasureClearance)
                        problems.Add($"{spot.Id} at {spot.Position} is on the loose treasure '{t.ItemId}'");
            }
            Assert.IsEmpty(problems, string.Join("; ", problems));
        }

        [Test]
        public void Enemies_HaveAKindEach_TheSleeperIsABandit_AndTheStartRoomIsEmpty()
        {
            Assert.AreEqual(_layout.Bandits.Length, _layout.BanditKinds.Length);
            foreach (int sleeper in _layout.SleepingBandits) Assert.AreEqual(EnemyKind.Bandit, _layout.BanditKinds[sleeper]);
            string startRoom = _nav.RoomName(_layout.PlayerSpawn);
            Assert.IsFalse(_layout.Bandits.Any(b => _nav.RoomName(b) == startRoom), "nobody waits in the start room");
            var perRoom = _layout.Bandits.GroupBy(b => _nav.RoomName(b)).Select(g => g.Count());
            Assert.LessOrEqual(perRoom.Max(), 3, "encounters stay at one to three");
        }

        [Test]
        public void EveryClass_HasLootOnlyItCanOpen()
        {
            var kinds = new HashSet<LootKind>(_layout.LootSpots.Select(l => l.Kind));
            CollectionAssert.IsSubsetOf(new[] { LootKind.Safe, LootKind.Pickpocket }, kinds, "rogue");
            CollectionAssert.IsSubsetOf(new[] { LootKind.TrappedChest, LootKind.HiddenMechanism }, kinds, "ranger");
            CollectionAssert.IsSubsetOf(new[] { LootKind.AlchemistSeal, LootKind.RitualSkulls }, kinds, "wizard");
            CollectionAssert.Contains(kinds, LootKind.PuzzleBox, "fighter");
            CollectionAssert.IsSubsetOf(new[] { LootKind.RuneVault, LootKind.CursedRelic }, kinds, "anyone");
        }
    }
}
