using System;
using System.Collections.Generic;

namespace Gravelight.Core
{
    /// <summary>An axis-aligned room on the ground plane (x east, z north), in metres.</summary>
    public readonly struct RoomRect
    {
        public RoomRect(string name, float minX, float minZ, float maxX, float maxZ)
        {
            Name = name;
            MinX = Math.Min(minX, maxX);
            MaxX = Math.Max(minX, maxX);
            MinZ = Math.Min(minZ, maxZ);
            MaxZ = Math.Max(minZ, maxZ);
        }

        public string Name { get; }
        public float MinX { get; }
        public float MinZ { get; }
        public float MaxX { get; }
        public float MaxZ { get; }
        public float CenterX => (MinX + MaxX) * 0.5f;
        public float CenterZ => (MinZ + MaxZ) * 0.5f;

        /// <summary>True when (x, z) is inside or within <paramref name="margin"/> of the rect.</summary>
        public bool Contains(float x, float z, float margin = 0f) =>
            x >= MinX - margin && x <= MaxX + margin && z >= MinZ - margin && z <= MaxZ + margin;

        /// <summary>Squared distance from (x, z) to the rect (0 inside).</summary>
        public float SqrDistance(float x, float z)
        {
            float dx = x < MinX ? MinX - x : x > MaxX ? x - MaxX : 0f;
            float dz = z < MinZ ? MinZ - z : z > MaxZ ? z - MaxZ : 0f;
            return dx * dx + dz * dz;
        }
    }

    /// <summary>A doorway on the shared wall of two rooms.</summary>
    public readonly struct ManorDoor
    {
        public ManorDoor(int roomA, int roomB, float x, float z, bool wallAlongZ)
        {
            RoomA = roomA;
            RoomB = roomB;
            X = x;
            Z = z;
            WallAlongZ = wallAlongZ;
        }

        public int RoomA { get; }
        public int RoomB { get; }
        public float X { get; }
        public float Z { get; }
        /// <summary>True when the wall runs north-south (the door is crossed along x).</summary>
        public bool WallAlongZ { get; }
    }

    /// <summary>
    /// Room-and-door map of a greybox level, used to steer enemies through doorways
    /// instead of into walls. Rooms are axis-aligned rects; a door joins the two rooms
    /// whose edges it sits on. Pure C# (no UnityEngine) so EditMode tests drive it.
    /// Not thread-safe: the path search reuses buffers (main thread only).
    /// <example><code>
    /// var graph = new ManorGraph(rooms, doors);
    /// graph.NextWaypoint(fromX, fromZ, toX, toZ, out float wx, out float wz);
    /// </code></example>
    /// </summary>
    public sealed class ManorGraph
    {
        private const float EdgeTolerance = 0.3f;
        private readonly RoomRect[] _rooms;
        private readonly ManorDoor[] _doors;
        private readonly bool[] _shut;
        private readonly List<int>[] _doorsByRoom;
        private readonly int[] _cameFromDoor;
        private readonly Queue<int> _queue = new Queue<int>();

        /// <summary>Builds the map. Doors that do not sit on the shared edge of two rooms are reported in <see cref="UnlinkedDoors"/>.</summary>
        /// <param name="rooms">Room rects.</param>
        /// <param name="doorPoints">Door centres as (x, z) pairs.</param>
        /// <param name="passThroughDistance">How close to a door an enemy gets before it aims through it.</param>
        /// <param name="exitDepth">How far past a door the through-point is.</param>
        public ManorGraph(IReadOnlyList<RoomRect> rooms, IReadOnlyList<(float x, float z)> doorPoints,
            float passThroughDistance = 1.2f, float exitDepth = 2f)
        {
            if (rooms == null) throw new ArgumentNullException(nameof(rooms));
            if (doorPoints == null) throw new ArgumentNullException(nameof(doorPoints));
            _rooms = new RoomRect[rooms.Count];
            for (int i = 0; i < rooms.Count; i++) _rooms[i] = rooms[i];
            PassThroughDistance = passThroughDistance;
            ExitDepth = exitDepth;

            _doorsByRoom = new List<int>[_rooms.Length];
            for (int i = 0; i < _rooms.Length; i++) _doorsByRoom[i] = new List<int>();
            _cameFromDoor = new int[_rooms.Length];

            var doors = new List<ManorDoor>();
            var unlinked = new List<int>();
            for (int d = 0; d < doorPoints.Count; d++)
            {
                (float x, float z) = doorPoints[d];
                if (TryLink(x, z, out ManorDoor door))
                {
                    _doorsByRoom[door.RoomA].Add(doors.Count);
                    _doorsByRoom[door.RoomB].Add(doors.Count);
                    doors.Add(door);
                }
                else unlinked.Add(d);
            }
            _doors = doors.ToArray();
            _shut = new bool[_doors.Length];
            UnlinkedDoors = unlinked;
        }

        /// <summary>Rooms.</summary>
        public IReadOnlyList<RoomRect> Rooms => _rooms;
        /// <summary>Doors that joined two rooms.</summary>
        public IReadOnlyList<ManorDoor> Doors => _doors;
        /// <summary>Indices (into the constructor's list) of door points that joined no pair of rooms.</summary>
        public IReadOnlyList<int> UnlinkedDoors { get; }
        /// <summary>Distance from a door at which steering aims through it.</summary>
        public float PassThroughDistance { get; }
        /// <summary>Distance past a door of the through-point.</summary>
        public float ExitDepth { get; }

        /// <summary>Says whether a door (an index into <see cref="Doors"/>) is shut. No way leads through a shut one.</summary>
        public void SetShut(int door, bool shut) => _shut[door] = shut;

        /// <summary>True while a door is shut. All are open until something says otherwise.</summary>
        public bool IsShut(int door) => _shut[door];

        /// <summary>The room containing (x, z), or -1.</summary>
        public int RoomAt(float x, float z)
        {
            for (int i = 0; i < _rooms.Length; i++)
                if (_rooms[i].Contains(x, z)) return i;
            return -1;
        }

        /// <summary>The room containing (x, z), else the nearest one; -1 only when there are no rooms.</summary>
        public int NearestRoom(float x, float z)
        {
            int best = -1;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < _rooms.Length; i++)
            {
                float sqr = _rooms[i].SqrDistance(x, z);
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = i;
                }
            }
            return best;
        }

        /// <summary>True when the two points are in the same room (nearest room for points outside every rect).</summary>
        public bool SameRoom(float ax, float az, float bx, float bz) => NearestRoom(ax, az) == NearestRoom(bx, bz);

        /// <summary>
        /// The point to walk toward to get from (fromX, fromZ) to (toX, toZ): the target itself
        /// in the same room, else the next door on the shortest room path through open doors (and,
        /// when close to that door, a point just through it).
        /// </summary>
        /// <returns>True when the target is in the same room (no doors to cross) or unreachable.</returns>
        public bool NextWaypoint(float fromX, float fromZ, float toX, float toZ, out float wayX, out float wayZ)
        {
            wayX = toX;
            wayZ = toZ;
            int from = NearestRoom(fromX, fromZ);
            int to = NearestRoom(toX, toZ);
            if (from < 0 || to < 0 || from == to) return true;

            int firstDoor = FirstDoorOnPath(from, to);
            if (firstDoor < 0) return true;

            ManorDoor door = _doors[firstDoor];
            int next = door.RoomA == from ? door.RoomB : door.RoomA;
            float dx = fromX - door.X, dz = fromZ - door.Z;
            if (dx * dx + dz * dz > PassThroughDistance * PassThroughDistance)
            {
                wayX = door.X;
                wayZ = door.Z;
                return false;
            }

            RoomRect into = _rooms[next];
            if (door.WallAlongZ) wayX = door.X + Math.Sign(into.CenterX - door.X) * ExitDepth;
            else wayZ = door.Z + Math.Sign(into.CenterZ - door.Z) * ExitDepth;
            if (door.WallAlongZ) wayZ = door.Z;
            else wayX = door.X;
            return false;
        }

        /// <summary>Number of doors on the shortest room path between two rooms, or -1 when unreachable.</summary>
        public int DoorsBetween(int from, int to)
        {
            if (from == to) return 0;
            if (FirstDoorOnPath(from, to) < 0) return -1;
            int count = 0;
            int room = to;
            while (room != from)
            {
                ManorDoor d = _doors[_cameFromDoor[room]];
                room = d.RoomA == room ? d.RoomB : d.RoomA;
                count++;
            }
            return count;
        }

        // Breadth-first search over rooms from 'from'; returns the first door to take toward 'to'.
        private int FirstDoorOnPath(int from, int to)
        {
            for (int i = 0; i < _cameFromDoor.Length; i++) _cameFromDoor[i] = -2;
            _cameFromDoor[from] = -1;
            _queue.Clear();
            _queue.Enqueue(from);
            while (_queue.Count > 0)
            {
                int room = _queue.Dequeue();
                if (room == to) break;
                List<int> doors = _doorsByRoom[room];
                for (int k = 0; k < doors.Count; k++)
                {
                    ManorDoor d = _doors[doors[k]];
                    int other = d.RoomA == room ? d.RoomB : d.RoomA;
                    if (_shut[doors[k]] || _cameFromDoor[other] != -2) continue;
                    _cameFromDoor[other] = doors[k];
                    _queue.Enqueue(other);
                }
            }
            if (_cameFromDoor[to] == -2) return -1;

            int step = to;
            int doorIndex = -1;
            while (step != from)
            {
                doorIndex = _cameFromDoor[step];
                ManorDoor d = _doors[doorIndex];
                step = d.RoomA == step ? d.RoomB : d.RoomA;
            }
            return doorIndex;
        }

        private bool TryLink(float x, float z, out ManorDoor door)
        {
            door = default;
            int a = -1;
            bool aAlongZ = false;
            for (int i = 0; i < _rooms.Length; i++)
            {
                if (!OnEdge(_rooms[i], x, z, out bool alongZ)) continue;
                if (a < 0)
                {
                    a = i;
                    aAlongZ = alongZ;
                    continue;
                }
                if (alongZ != aAlongZ) continue;
                door = new ManorDoor(a, i, x, z, alongZ);
                return true;
            }
            return false;
        }

        private static bool OnEdge(RoomRect r, float x, float z, out bool wallAlongZ)
        {
            wallAlongZ = false;
            bool inZ = z >= r.MinZ - EdgeTolerance && z <= r.MaxZ + EdgeTolerance;
            bool inX = x >= r.MinX - EdgeTolerance && x <= r.MaxX + EdgeTolerance;
            if (inZ && (Math.Abs(x - r.MinX) <= EdgeTolerance || Math.Abs(x - r.MaxX) <= EdgeTolerance))
            {
                wallAlongZ = true;
                return true;
            }
            return inX && (Math.Abs(z - r.MinZ) <= EdgeTolerance || Math.Abs(z - r.MaxZ) <= EdgeTolerance);
        }
    }
}
