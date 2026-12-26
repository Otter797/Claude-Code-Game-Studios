using Gravelight.Core;
using Gravelight.Game;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Gravelight.Tests
{
    /// <summary>
    /// Feeling out where one can walk (WalkMap), in two rooms of six by six metres with a doorway two metres wide between them.
    /// </summary>
    public class WalkMapTests
    {
        private const float Door = 6f, Middle = 3f;

        private ManorGraph _rooms;
        private WalkMap _map;

        [SetUp]
        public void SetUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            Solid("Floor", new Vector3(6f, -0.25f, 3f), new Vector3(12f, 0.5f, 6f));
            Solid("Wall", new Vector3(Door, 1.5f, 1f), new Vector3(0.5f, 3f, 2f));
            Solid("Wall", new Vector3(Door, 1.5f, 5f), new Vector3(0.5f, 3f, 2f));
            _rooms = new ManorGraph(new[] { new RoomRect("Left", 0f, 0f, 6f, 6f), new RoomRect("Right", 6f, 0f, 12f, 6f) }, new (float, float)[] { (Door, Middle) });
            _map = new WalkMap(_rooms);
        }

        [TearDown]
        public void TearDown() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);

        private static GameObject Solid(string name, Vector3 middle, Vector3 size, bool trigger = false)
        {
            var go = new GameObject(name);
            go.transform.position = middle;
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            box.isTrigger = trigger;
            return go;
        }

        private bool Free(float x, float z) => _map.Grid.IsFree(_map.Grid.ColumnOf(x), _map.Grid.RowOf(z));

        private void Feel()
        {
            Physics.SyncTransforms();
            _map.Finish();
        }

        [Test]
        public void OneCanWalkInTheRooms_AndThroughTheDoorway_ButNotIntoTheWall()
        {
            Assert.IsFalse(_map.Ready);
            Feel();
            Assert.IsTrue(_map.Ready);
            Assert.IsTrue(Free(2f, 2f) && Free(10f, 5f), "in the middle of the rooms");
            Assert.IsTrue(Free(Door, Middle), "in the doorway");
            Assert.IsFalse(Free(Door, 1f), "in the wall");
            Assert.IsFalse(Free(Door - 0.5f, 1f), "so near to the wall that a shoulder would be in it");
            Assert.IsFalse(Free(-1f, 3f) || Free(13f, 3f), "outside, where there is no floor");
            Assert.IsFalse(_rooms.IsShut(0));
        }

        [Test]
        public void ATableIsInTheWay_ACarpet_ALampAndAnUnseenTrap_AreNot()
        {
            Solid("Table", new Vector3(2f, 0.4f, 2f), new Vector3(1f, 0.8f, 1f));
            Solid("Stool", new Vector3(4.2f, 0.24f, 4.8f), new Vector3(0.45f, 0.48f, 0.45f));
            Solid("Carpet", new Vector3(9f, 0.02f, 3f), new Vector3(3f, 0.04f, 3f));
            Solid("Lamp", new Vector3(9f, 2.4f, 3f), new Vector3(1f, 1f, 1f));
            Solid("Trap", new Vector3(4.2f, 0.5f, 1.2f), new Vector3(1f, 1f, 1f), trigger: true);
            Feel();
            Assert.IsFalse(Free(2f, 2f), "on the table");
            Assert.IsFalse(Free(2.75f, 2f), "a hand's breadth from its edge");
            Assert.IsTrue(Free(3.2f, 2f), "beside it");
            Assert.IsFalse(Free(4.2f, 4.8f), "on the stool");
            Assert.IsTrue(Free(9f, 3f), "on the carpet and under the lamp");
            Assert.IsTrue(Free(4.2f, 1.2f), "on the trap");
        }

        [Test]
        public void WhereThereIsNoGround_NobodyCanStand()
        {
            // A room of the plan that is bigger than its floor, as the Undercity's tunnels are.
            var rooms = new ManorGraph(new[] { new RoomRect("Wide", 0f, 0f, 12f, 12f) }, new (float, float)[0]);
            var map = new WalkMap(rooms);
            Physics.SyncTransforms();
            map.Finish();
            Assert.IsTrue(map.Grid.IsFree(map.Grid.ColumnOf(3f), map.Grid.RowOf(3f)));
            Assert.IsFalse(map.Grid.IsFree(map.Grid.ColumnOf(3f), map.Grid.RowOf(9f)), "past the edge of the floor");
        }

        [Test]
        public void WhoeverWalksThere_IsNotInTheWay()
        {
            var somebody = new GameObject("Somebody");
            somebody.transform.position = new Vector3(3f, 0f, 3f);
            var body = somebody.AddComponent<CharacterController>();
            body.height = 1.8f;
            body.center = new Vector3(0f, 0.9f, 0f);
            Feel();
            Assert.IsTrue(Free(3f, 3f));
        }

        [Test]
        public void AShutDoor_IsKnown_AndNoWayLeadsThroughIt_UntilItOpens()
        {
            GameObject leaf = Solid("Leaf", new Vector3(Door, 1.2f, Middle), new Vector3(0.1f, 2.4f, 2f));
            Feel();
            Assert.IsTrue(_rooms.IsShut(0));
            Assert.IsTrue(_rooms.NextWaypoint(1f, 3f, 11f, 3f, out float x, out _), "it cannot be reached");
            Assert.AreEqual(11f, x, 1e-4f);
            int before = _map.Version;

            leaf.transform.position += new Vector3(-0.95f, 0f, -1f);
            leaf.transform.Rotate(0f, 90f, 0f);   // and the physics have not heard of it yet
            Assert.IsTrue(_map.Done, "nobody looks again by himself");
            _map.Again(new Vector3(Door, 0f, Middle), 3f);
            Assert.IsTrue(_map.Ready, "and while a part is felt out the rest is still known");
            _map.Finish();
            Assert.IsFalse(_rooms.IsShut(0));
            Assert.Greater(_map.Version, before);
            Assert.IsFalse(_rooms.NextWaypoint(1f, 3f, 11f, 3f, out x, out _), "through the door now");
            Assert.AreEqual(Door, x, 1e-4f);
        }

        [Test]
        public void FeltOutALittleAtATime_ItIsTheSameMap()
        {
            Solid("Table", new Vector3(2f, 0.4f, 2f), new Vector3(1f, 0.8f, 1f));
            Physics.SyncTransforms();
            int turns = 1;
            while (!_map.Advance(0.0)) turns++;
            Assert.Greater(turns, 10, "it stops when its time is over");
            Assert.IsTrue(_map.Ready);
            var at_once = new WalkMap(_rooms);
            at_once.Finish();
            for (int row = 0; row < _map.Grid.Rows; row++)
                for (int column = 0; column < _map.Grid.Columns; column++)
                    Assert.AreEqual(at_once.Grid.IsFree(column, row), _map.Grid.IsFree(column, row), $"patch {column}, {row}");
        }

        [Test]
        public void AWalker_GoesRoundATable_AndStandsStillBeforeAShutDoor()
        {
            Solid("Table", new Vector3(3f, 0.4f, 3f), new Vector3(1f, 0.8f, 3f));
            Solid("Leaf", new Vector3(Door, 1.2f, Middle), new Vector3(0.1f, 2.4f, 2f));
            var way = new WalkWay();
            var from = new Vector3(1.5f, 0f, 3f);
            Assert.AreEqual(5f, way.Toward(_map, from, new Vector3(5f, 0f, 3f), 0.02f, out bool open).x, 1e-4f, "straight on while nothing is known");
            Assert.IsTrue(open);
            Feel();

            Vector3 at = Walk(way, from, new Vector3(5f, 0f, 3f), 200, out bool wentRound);
            Assert.IsTrue(wentRound);
            Assert.Less((at - new Vector3(5f, 0f, 3f)).magnitude, 0.3f, "it got there");

            Vector3 goal = new Vector3(9f, 0f, 3f);
            at = Walk(new WalkWay(), at, goal, 200, out _);
            Assert.AreEqual(5.4f, at.x, 0.3f, "up to the door");
            Assert.AreEqual(3f, at.z, 0.5f);
        }

        // Steps of eight centimetres; every one has to be on a free patch.
        private Vector3 Walk(WalkWay way, Vector3 at, Vector3 goal, int steps, out bool wentRound)
        {
            wentRound = false;
            for (int i = 0; i < steps; i++)
            {
                Vector3 next = way.Toward(_map, at, goal, 0.02f, out bool open);
                wentRound |= !open;
                at = Vector3.MoveTowards(at, next, 0.08f);
                Assert.IsTrue(Free(at.x, at.z), $"it walks into something at {at}");
            }
            return at;
        }
    }
}
