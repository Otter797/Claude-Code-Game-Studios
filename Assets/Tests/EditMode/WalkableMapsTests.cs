using System;
using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Game;
using Gravelight.Loot;
using Gravelight.Player;
using Gravelight.Raid;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravelight.Tests
{
    /// <summary>
    /// The two maps as they are built: with the gates open one can walk from where a raid begins to everything there is to take, to
    /// every way out and to every enemy, however full the rooms are.
    /// </summary>
    [TestFixture("AshfordManorGreybox")]
    [TestFixture("UndercityGreybox")]
    public class WalkableMapsTests
    {
        // The player's eyes, and how far off a thing can be used (RaidConfig.InteractRange is 2.4 m; a hand's breadth is kept in reserve).
        private const float Eyes = 1.65f, Reach = 2.3f;

        private readonly string _name;
        private Scene _scene;
        private GameObject[] _roots;
        private WalkMap _map;
        private bool[] _reached;
        private Vector3 _start;

        public WalkableMapsTests(string map) => _name = map;

        [OneTimeSetUp]
        public void Open()
        {
            _scene = EditorSceneManager.OpenScene($"Assets/Gravelight/Scenes/{_name}.unity", OpenSceneMode.Single);
            _roots = _scene.GetRootGameObjects();
            // Every gate and door open, as far as walking goes.
            foreach (Portcullis gate in All<Portcullis>()) gate.Open();
            foreach (LockedDoor door in All<LockedDoor>())
                foreach (Collider leaf in door.GetComponentsInChildren<Collider>()) leaf.enabled = false;
            Physics.SyncTransforms();
            ManorNavigator navigator = All<ManorNavigator>().First();
            navigator.FeelOut();
            _map = navigator.Map;
            _map.Finish();
            _start = All<FighterController>().First().transform.position;
            _reached = From(_start);
            Debug.Log($"[Gravelight] {_name}: {_map}");
        }

        [OneTimeTearDown]
        public void Close() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);

        private IEnumerable<T> All<T>() where T : Component => _roots.SelectMany(r => r.GetComponentsInChildren<T>(true));

        // Every patch one can walk to from a place.
        private bool[] From(Vector3 start)
        {
            WalkGrid grid = _map.Grid;
            var reached = new bool[grid.Columns * grid.Rows];
            Assert.IsTrue(grid.Nearest(start.x, start.z, out int column, out int row), $"nobody can stand at {start}");
            var next = new Queue<(int column, int row)>();
            next.Enqueue((column, row));
            reached[row * grid.Columns + column] = true;
            while (next.Count > 0)
            {
                (int c, int r) = next.Dequeue();
                foreach ((int dc, int dr) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    if (!grid.IsFree(c + dc, r + dr) || reached[(r + dr) * grid.Columns + c + dc]) continue;
                    reached[(r + dr) * grid.Columns + c + dc] = true;
                    next.Enqueue((c + dc, r + dr));
                }
            }
            return reached;
        }

        // Whether one can come so near to a thing that it can be used.
        private bool CanUse(Vector3 thing)
        {
            WalkGrid grid = _map.Grid;
            for (int row = grid.RowOf(thing.z - Reach); row <= grid.RowOf(thing.z + Reach); row++)
                for (int column = grid.ColumnOf(thing.x - Reach); column <= grid.ColumnOf(thing.x + Reach); column++)
                {
                    if (!grid.IsFree(column, row) || !_reached[row * grid.Columns + column]) continue;
                    if ((new Vector3(grid.XOf(column), Eyes, grid.ZOf(row)) - thing).magnitude <= Reach) return true;
                }
            return false;
        }

        private static string Tell(IEnumerable<string> what) => string.Join("\n", what);

        [Test]
        public void EveryRoom_CanBeWalkedTo()
        {
            ManorGraph rooms = All<ManorNavigator>().First().Graph;
            var bad = new List<string>();
            foreach (RoomRect room in rooms.Rooms)
            {
                int free = 0, reached = 0;
                WalkGrid grid = _map.Grid;
                for (int row = grid.RowOf(room.MinZ); row <= grid.RowOf(room.MaxZ); row++)
                    for (int column = grid.ColumnOf(room.MinX); column <= grid.ColumnOf(room.MaxX); column++)
                    {
                        if (!grid.IsFree(column, row)) continue;
                        free++;
                        if (_reached[row * grid.Columns + column]) reached++;
                    }
                float share = free * WalkMap.Patch * WalkMap.Patch / ((room.MaxX - room.MinX) * (room.MaxZ - room.MinZ));
                Debug.Log($"[Gravelight] {_name}, {room.Name}: {share:P0} of it is free to walk on");
                if (reached < free * 0.97f) bad.Add($"{room.Name}: only {reached} of its {free} free patches can be walked to");
            }
            Assert.IsEmpty(bad, Tell(bad));
        }

        [Test]
        public void EveryDoorway_IsOpen_WithTheGatesUp()
        {
            ManorGraph rooms = All<ManorNavigator>().First().Graph;
            string[] shut = Enumerable.Range(0, rooms.Doors.Count).Where(rooms.IsShut).Select(d => $"the doorway at {rooms.Doors[d].X}, {rooms.Doors[d].Z} is blocked").ToArray();
            Assert.IsEmpty(shut, Tell(shut));
        }

        [Test]
        public void EverythingToTake_AndEveryWayOut_CanBeWalkedTo()
        {
            var things = new List<(string name, Vector3 at)>();
            things.AddRange(All<LockedChest>().Select(c => ($"chest {c.name}", c.InteractPoint)));
            things.AddRange(All<ExitPoint>().Select(e => ($"exit {e.name}", e.InteractPoint)));
            things.AddRange(All<LootBarrel>().Select(b => ("barrel", b.InteractPoint)));
            things.AddRange(All<TreasurePickup>().Select(t => ($"treasure {t.name}", t.InteractPoint)));
            things.AddRange(All<LootInteractable>().Where(l => l.Kind != LootKind.Pickpocket).Select(l => ($"loot {l.name} ({l.Kind})", l.InteractPoint)));
            Assert.Greater(things.Count, 20);
            string[] bad = things.Where(t => !CanUse(t.at)).Select(t => $"{t.name} at {t.at} is out of reach").ToArray();
            Assert.IsEmpty(bad, Tell(bad));
        }

        [Test]
        public void NoEnemy_IsWalledIn()
        {
            var bad = new List<string>();
            foreach (BanditAI enemy in All<BanditAI>())
            {
                Vector3 at = enemy.transform.position;
                WalkGrid grid = _map.Grid;
                if (!grid.Nearest(at.x, at.z, out int column, out int row)) bad.Add($"{enemy.name} at {at} stands in something");
                else if (new Vector2(grid.XOf(column) - at.x, grid.ZOf(row) - at.z).magnitude > 0.45f) bad.Add($"{enemy.name} at {at} stands in something: the next free place is at {grid.XOf(column):0.0}, {grid.ZOf(row):0.0}");
                else if (!_reached[row * grid.Columns + column]) bad.Add($"{enemy.name} at {at} cannot get out");
            }
            Assert.IsEmpty(bad, Tell(bad));
        }

        // What a search costs on the longest ways there are; also a look at how long the enemies' first look may take.
        [Test]
        public void AcrossTheWholeMap_AWayIsFoundQuickly()
        {
            var way = new List<(float x, float z)>();
            var watch = new System.Diagnostics.Stopwatch();
            double worst = 0.0;
            int found = 0, tried = 0;
            foreach (ExitPoint exit in All<ExitPoint>())
            {
                Vector3 to = exit.transform.position;
                watch.Restart();
                bool there = _map.Grid.Find(_start.x, _start.z, to.x, to.z, way, 100000);
                watch.Stop();
                worst = Math.Max(worst, watch.Elapsed.TotalMilliseconds);
                tried++;
                if (there) found++;
                Debug.Log($"[Gravelight] {_name}: to {exit.name} {(there ? "there" : "as near as it goes")}, {way.Count} turns, {_map.Grid.Looked} patches looked at, {watch.Elapsed.TotalMilliseconds:0.0} ms");
            }
            Assert.AreEqual(tried, found);
            Assert.Less(worst, 60.0, "milliseconds for the longest way of all, which no enemy ever plans at once (they go from doorway to doorway)");
        }
    }
}
