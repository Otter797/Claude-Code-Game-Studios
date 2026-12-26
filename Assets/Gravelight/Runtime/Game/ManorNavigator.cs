using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// Scene component that holds the level's room-and-door map (<see cref="ManorGraph"/>) and, once the level is
    /// running, a map of where one can walk in it (<see cref="WalkMap"/>), and answers "where should I walk to reach
    /// that point?" for enemies. Main thread only.
    /// <example><code>
    /// Vector3 way = navigator.Steer(transform.position, target.position, out bool sameRoom);
    /// </code></example>
    /// </summary>
    public sealed class ManorNavigator : MonoBehaviour
    {
        // How long feeling out the floor may hold up a frame, milliseconds: about a second of frames for a whole level.
        private const double PerFrame = 1.5;
        // How far round an opened door the floor is felt out again, metres.
        private const float RoundADoor = 3f;
        // How far ahead somebody looks who is about to walk into something, metres.
        private const float Ahead = 0.4f;

        private static readonly List<ManorNavigator> Live = new List<ManorNavigator>();

        [SerializeField] private ManorConfig _config;

        private ManorGraph _graph;
        private WalkMap _map;

        /// <summary>The map, built on first use.</summary>
        public ManorGraph Graph => _graph ??= Build(_config);

        /// <summary>The layout this map was built from.</summary>
        public ManorConfig Layout => _config;

        /// <summary>Where one can walk; null until the level runs or <see cref="FeelOut"/> is called, and not ready at once.</summary>
        public WalkMap Map => _map;

        private void OnEnable() => Live.Add(this);
        private void OnDisable() => Live.Remove(this);
        private void Start() => FeelOut();

        private void Update()
        {
            if (_map == null || _map.Done) return;
            bool first = !_map.Ready;
            if (_map.Advance(PerFrame) && first) Debug.Log($"[Gravelight] The floor is felt out: {_map}.");
        }

        /// <summary>Has the whole floor felt out anew, over the next frames: call it when furniture was put in or taken away.</summary>
        public void FeelOut()
        {
            if (_map == null) _map = new WalkMap(Graph);
            else _map.Again();
        }

        /// <summary>Tells every level that is running that a door or a gate has opened there, so that its enemies know the way through.</summary>
        public static void DoorOpened(Vector3 at)
        {
            foreach (ManorNavigator level in Live) level._map?.Again(at, RoundADoor);
        }

        /// <summary>Sets the layout (used by ManorBuilder).</summary>
        public void Configure(ManorConfig config)
        {
            _config = config;
            _graph = null;
            _map = null;
        }

        /// <summary>Builds a map from a layout config.</summary>
        public static ManorGraph Build(ManorConfig config)
        {
            var rooms = new List<RoomRect>();
            var doors = new List<(float, float)>();
            if (config != null)
            {
                foreach (ManorRoom r in config.Rooms)
                    rooms.Add(new RoomRect(r.Name, r.Center.x - r.Size.x * 0.5f, r.Center.y - r.Size.y * 0.5f,
                        r.Center.x + r.Size.x * 0.5f, r.Center.y + r.Size.y * 0.5f));
                foreach (ManorOpening d in config.AllDoors()) doors.Add((d.Position.x, d.Position.y));
            }
            var graph = new ManorGraph(rooms, doors, config != null ? config.DoorPassThroughDistance : 1.2f,
                config != null ? config.DoorExitDepth : 2f);
            foreach (int i in graph.UnlinkedDoors)
                Debug.LogWarning($"[Gravelight] Manor door {i} at {config.AllDoors()[i].Position} is not on the shared wall of two rooms.");
            return graph;
        }

        /// <summary>
        /// Point to walk toward to reach <paramref name="to"/> from <paramref name="from"/>, whatever stands in between:
        /// the next doorway, or the goal itself in the same room (see <see cref="Walk"/>).
        /// </summary>
        public Vector3 Steer(Vector3 from, Vector3 to, out bool sameRoom)
        {
            sameRoom = Graph.NextWaypoint(from.x, from.z, to.x, to.z, out float x, out float z);
            return new Vector3(x, from.y, z);
        }

        /// <summary>
        /// Where to walk now to reach <paramref name="to"/> from <paramref name="from"/>, through the doorways on the way and
        /// round whatever stands in the rooms.
        /// </summary>
        /// <param name="way">The walker's own; it remembers which way round it was going.</param>
        /// <param name="sameRoom">True when the goal is in the same room, or cannot be reached at all.</param>
        /// <param name="open">True when nothing stands between it and the goal (or the next doorway), or it has come as near as one can.</param>
        /// <returns>A point to walk toward; <paramref name="from"/> itself when there is no getting nearer.</returns>
        public Vector3 Walk(WalkWay way, Vector3 from, Vector3 to, float dt, out bool sameRoom, out bool open) =>
            way.Toward(_map, from, Steer(from, to, out sameRoom), dt, out open);

        /// <summary>True when somebody at <paramref name="from"/> is about to walk into something in direction <paramref name="along"/> (of length 1).</summary>
        public bool Stops(Vector3 from, Vector3 along) =>
            _map != null && _map.Ready && !_map.Grid.Clear(from.x, from.z, from.x + along.x * Ahead, from.z + along.z * Ahead);

        /// <summary>Which way (of length 1) somebody gets clear of what he leans on; zero when he leans on nothing.</summary>
        public Vector3 Off(Vector3 at)
        {
            if (_map == null || !_map.Ready) return Vector3.zero;
            WalkGrid grid = _map.Grid;
            if (grid.IsFree(grid.ColumnOf(at.x), grid.RowOf(at.z)) || !grid.Nearest(at.x, at.z, out int column, out int row)) return Vector3.zero;
            return new Vector3(grid.XOf(column) - at.x, 0f, grid.ZOf(row) - at.z).normalized;
        }

        /// <summary>Name of the room at <paramref name="position"/>, or null outside every room.</summary>
        public string RoomName(Vector3 position)
        {
            int room = Graph.RoomAt(position.x, position.z);
            return room >= 0 ? Graph.Rooms[room].Name : null;
        }
    }
}
