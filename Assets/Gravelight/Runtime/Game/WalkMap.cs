using System.Collections.Generic;
using System.Diagnostics;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// Finds out by touch where in a level one can walk: it feels every patch of floor for walls, furniture and shut doors, a few
    /// patches at a time so that no frame waits for it, and keeps what it found as a <see cref="WalkGrid"/>. Whoever walks is left
    /// out of it. Also says which doorways are shut, so that nobody plans to go through them. Main thread only.
    /// <example><code>
    /// var map = new WalkMap(navigator.Graph);
    /// while (!map.Advance(1.5)) yield return null;
    /// </code></example>
    /// </summary>
    public sealed class WalkMap
    {
        /// <summary>How wide a patch is, metres.</summary>
        public const float Patch = 0.3f;
        /// <summary>How much room is asked for on every side of whoever walks, metres. (Enemies are 0.35 to a side.)</summary>
        public const float Room = 0.42f;
        // What is lower than this is stepped over, and what begins higher than that is walked under, metres.
        private const float Step = 0.3f, Head = 1.7f;
        // How far under the level the ground may be, metres. Behind the walls of a tunnel there is none.
        private const float Ground = 0.4f;
        // How far before and behind a doorway one has to be able to walk for it to be open, and how far to either side of its middle it is tried.
        private const float Threshold = 0.9f, Beside = 0.75f;

        private readonly ManorGraph _rooms;
        private readonly Collider[] _touched = new Collider[16];
        private readonly List<RectInt> _toFeel = new List<RectInt>();
        private readonly Stopwatch _watch = new Stopwatch();
        private int _next;

        /// <summary>A map of the rooms of <paramref name="rooms"/>; nothing is felt out yet.</summary>
        public WalkMap(ManorGraph rooms)
        {
            _rooms = rooms;
            float minX = 0f, minZ = 0f, maxX = Patch, maxZ = Patch;
            for (int i = 0; i < rooms.Rooms.Count; i++)
            {
                RoomRect r = rooms.Rooms[i];
                minX = i == 0 ? r.MinX : Mathf.Min(minX, r.MinX);
                minZ = i == 0 ? r.MinZ : Mathf.Min(minZ, r.MinZ);
                maxX = i == 0 ? r.MaxX : Mathf.Max(maxX, r.MaxX);
                maxZ = i == 0 ? r.MaxZ : Mathf.Max(maxZ, r.MaxZ);
            }
            Grid = new WalkGrid(minX, minZ, Patch, Mathf.Max(1, Mathf.CeilToInt((maxX - minX) / Patch)), Mathf.Max(1, Mathf.CeilToInt((maxZ - minZ) / Patch)));
            Again();
        }

        /// <summary>Where one can walk. Not to be trusted before <see cref="Ready"/>.</summary>
        public WalkGrid Grid { get; }
        /// <summary>True once the whole level has been felt out. It stays true while a part of it is felt out again.</summary>
        public bool Ready { get; private set; }
        /// <summary>True when there is nothing left to feel out.</summary>
        public bool Done => _toFeel.Count == 0;
        /// <summary>Goes up whenever something new has been found out, so that whoever is on his way looks again.</summary>
        public int Version { get; private set; }
        /// <summary>How long feeling out has taken in all, milliseconds (for tests and the log).</summary>
        public double Milliseconds { get; private set; }

        /// <summary>Has the whole level felt out anew.</summary>
        public void Again()
        {
            _toFeel.Clear();
            _next = 0;
            _toFeel.Add(new RectInt(0, 0, Grid.Columns, Grid.Rows));
        }

        /// <summary>Has what lies within <paramref name="reach"/> metres of a place felt out anew: a door has opened there.</summary>
        public void Again(Vector3 at, float reach)
        {
            int left = Mathf.Max(0, Grid.ColumnOf(at.x - reach)), low = Mathf.Max(0, Grid.RowOf(at.z - reach));
            int right = Mathf.Min(Grid.Columns - 1, Grid.ColumnOf(at.x + reach)), high = Mathf.Min(Grid.Rows - 1, Grid.RowOf(at.z + reach));
            if (right >= left && high >= low) _toFeel.Add(new RectInt(left, low, right - left + 1, high - low + 1));
        }

        /// <summary>Feels on for about so many milliseconds, a few patches at the least. True when all is done.</summary>
        public bool Advance(double milliseconds)
        {
            if (Done) return true;
            _watch.Restart();
            Physics.SyncTransforms();   // what was moved in this frame is felt where it stands now
            while (_toFeel.Count > 0)
            {
                RectInt part = _toFeel[0];
                int patches = part.width * part.height;
                while (_next < patches)
                {
                    int column = part.x + _next % part.width, row = part.y + _next / part.width;
                    Grid.Set(column, row, CanStand(Grid.XOf(column), Grid.ZOf(row)));
                    _next++;
                    // The clock costs as much as a patch does: not looked at every time.
                    if ((_next & 15) != 0 || _watch.Elapsed.TotalMilliseconds < milliseconds) continue;
                    Milliseconds += _watch.Elapsed.TotalMilliseconds;
                    return false;
                }
                _toFeel.RemoveAt(0);
                _next = 0;
            }
            for (int door = 0; door < _rooms.Doors.Count; door++) _rooms.SetShut(door, !IsOpen(_rooms.Doors[door]));
            Milliseconds += _watch.Elapsed.TotalMilliseconds;
            Ready = true;
            Version++;
            return true;
        }

        /// <summary>Feels out all that is left at once (tests, and tools without frames).</summary>
        public void Finish() => Advance(double.MaxValue);

        /// <summary>What was found, in a few words for the log.</summary>
        public override string ToString()
        {
            int free = 0, shut = 0;
            for (int row = 0; row < Grid.Rows; row++)
                for (int column = 0; column < Grid.Columns; column++)
                    if (Grid.IsFree(column, row)) free++;
            for (int door = 0; door < _rooms.Doors.Count; door++)
                if (_rooms.IsShut(door)) shut++;
            return $"{free * Patch * Patch:0} m2 to walk on, {shut} of {_rooms.Doors.Count} doorways shut, {Milliseconds:0} ms";
        }

        // Whether somebody has room to stand there: in a room of the level, on the ground, and touching nothing but others who walk.
        private bool CanStand(float x, float z)
        {
            if (_rooms.RoomAt(x, z) < 0) return false;
            if (!Physics.Raycast(new Vector3(x, Step, z), Vector3.down, Step + Ground, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            var feet = new Vector3(x, Step + Room, z);
            var head = new Vector3(x, Head - Room, z);
            if (!Physics.CheckCapsule(feet, head, Room, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return true;
            int n = Physics.OverlapCapsuleNonAlloc(feet, head, Room, _touched, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (!(_touched[i] is CharacterController)) return false;
            return true;
        }

        // Whether one can walk through a doorway, somewhere between its posts.
        private bool IsOpen(ManorDoor door)
        {
            for (float off = 0f; off <= Beside; off += Patch * 0.5f)
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = door.X + (door.WallAlongZ ? 0f : off * side), z = door.Z + (door.WallAlongZ ? off * side : 0f);
                    float dx = door.WallAlongZ ? Threshold : 0f, dz = door.WallAlongZ ? 0f : Threshold;
                    if (Grid.Clear(x - dx, z - dz, x + dx, z + dz)) return true;
                }
            return false;
        }
    }
}
