using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// Scene component that holds the level's room-and-door map (<see cref="ManorGraph"/>)
    /// and answers "where should I walk to reach that point?" for enemies.
    /// Main thread only.
    /// <example><code>
    /// Vector3 way = navigator.Steer(transform.position, target.position, out bool sameRoom);
    /// </code></example>
    /// </summary>
    public sealed class ManorNavigator : MonoBehaviour
    {
        [SerializeField] private ManorConfig _config;

        private ManorGraph _graph;

        /// <summary>The map, built on first use.</summary>
        public ManorGraph Graph => _graph ??= Build(_config);

        /// <summary>The layout this map was built from.</summary>
        public ManorConfig Layout => _config;

        /// <summary>Sets the layout (used by ManorBuilder).</summary>
        public void Configure(ManorConfig config)
        {
            _config = config;
            _graph = null;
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

        /// <summary>Point to walk toward to reach <paramref name="to"/> from <paramref name="from"/>.</summary>
        public Vector3 Steer(Vector3 from, Vector3 to, out bool sameRoom)
        {
            sameRoom = Graph.NextWaypoint(from.x, from.z, to.x, to.z, out float x, out float z);
            return new Vector3(x, from.y, z);
        }

        /// <summary>Name of the room at <paramref name="position"/>, or null outside every room.</summary>
        public string RoomName(Vector3 position)
        {
            int room = Graph.RoomAt(position.x, position.z);
            return room >= 0 ? Graph.Rooms[room].Name : null;
        }
    }
}
