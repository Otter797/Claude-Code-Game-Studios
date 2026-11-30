using System.Collections.Generic;
using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// Three rooms in a row, west to east: Hall [0,10]x[0,10], Gallery [10,20]x[0,10],
    /// Library [20,30]x[0,10], with doors at (10,5) and (20,5). A fourth room, Vault, sits
    /// north of the Hall [0,10]x[10,20] with no door.
    /// </summary>
    public class ManorGraphTests
    {
        private const float PassThrough = 1.2f;
        private const float Depth = 2f;
        private const int Hall = 0, Gallery = 1, Library = 2, Vault = 3;

        private static ManorGraph Graph(bool vaultDoor = false)
        {
            var rooms = new List<RoomRect>
            {
                new RoomRect("Hall", 0f, 0f, 10f, 10f),
                new RoomRect("Gallery", 10f, 0f, 20f, 10f),
                new RoomRect("Library", 20f, 0f, 30f, 10f),
                new RoomRect("Vault", 0f, 10f, 10f, 20f),
            };
            var doors = new List<(float, float)> { (10f, 5f), (20f, 5f) };
            if (vaultDoor) doors.Add((5f, 10f));
            return new ManorGraph(rooms, doors, PassThrough, Depth);
        }

        [Test]
        public void Doors_OnSharedEdges_LinkTheirRooms()
        {
            ManorGraph g = Graph();
            Assert.AreEqual(2, g.Doors.Count);
            Assert.AreEqual(0, g.UnlinkedDoors.Count);
            Assert.AreEqual(Hall, g.Doors[0].RoomA);
            Assert.AreEqual(Gallery, g.Doors[0].RoomB);
            Assert.IsTrue(g.Doors[0].WallAlongZ);
        }

        [Test]
        public void Door_NotOnAnyEdge_IsReportedUnlinked()
        {
            var rooms = new List<RoomRect> { new RoomRect("A", 0f, 0f, 10f, 10f), new RoomRect("B", 10f, 0f, 20f, 10f) };
            var g = new ManorGraph(rooms, new List<(float, float)> { (5f, 5f) });
            Assert.AreEqual(0, g.Doors.Count);
            Assert.AreEqual(1, g.UnlinkedDoors.Count);
        }

        [Test]
        public void RoomAt_FindsRoom_AndMinusOneOutside()
        {
            ManorGraph g = Graph();
            Assert.AreEqual(Gallery, g.RoomAt(15f, 5f));
            Assert.AreEqual(-1, g.RoomAt(50f, 50f));
            Assert.AreEqual(Library, g.NearestRoom(50f, 5f));
        }

        [Test]
        public void NextWaypoint_SameRoom_IsTheTarget()
        {
            ManorGraph g = Graph();
            Assert.IsTrue(g.NextWaypoint(2f, 2f, 8f, 7f, out float x, out float z));
            Assert.AreEqual(8f, x);
            Assert.AreEqual(7f, z);
        }

        [Test]
        public void NextWaypoint_FarFromDoor_AimsAtTheDoor()
        {
            ManorGraph g = Graph();
            Assert.IsFalse(g.NextWaypoint(2f, 5f, 15f, 5f, out float x, out float z));
            Assert.AreEqual(10f, x);
            Assert.AreEqual(5f, z);
        }

        [Test]
        public void NextWaypoint_AtDoor_AimsThroughIntoTheNextRoom()
        {
            ManorGraph g = Graph();
            Assert.IsFalse(g.NextWaypoint(9.5f, 5f, 15f, 8f, out float x, out float z));
            Assert.AreEqual(10f + Depth, x);
            Assert.AreEqual(5f, z);
        }

        [Test]
        public void NextWaypoint_TwoRoomsAway_TakesTheFirstDoorOfThePath()
        {
            ManorGraph g = Graph();
            g.NextWaypoint(2f, 5f, 25f, 5f, out float x, out float z);
            Assert.AreEqual(10f, x);
            Assert.AreEqual(5f, z);
            Assert.AreEqual(2, g.DoorsBetween(Hall, Library));
        }

        [Test]
        public void NextWaypoint_Unreachable_ReturnsTargetAndTrue()
        {
            ManorGraph g = Graph();
            Assert.IsTrue(g.NextWaypoint(5f, 5f, 5f, 15f, out float x, out float z));
            Assert.AreEqual(5f, x);
            Assert.AreEqual(15f, z);
            Assert.AreEqual(-1, g.DoorsBetween(Hall, Vault));
        }

        [Test]
        public void NextWaypoint_DoorOnNorthWall_PassesThroughAlongZ()
        {
            ManorGraph g = Graph(vaultDoor: true);
            Assert.IsFalse(g.NextWaypoint(5f, 9.4f, 5f, 15f, out float x, out float z));
            Assert.AreEqual(5f, x);
            Assert.AreEqual(10f + Depth, z);
        }
    }
}
