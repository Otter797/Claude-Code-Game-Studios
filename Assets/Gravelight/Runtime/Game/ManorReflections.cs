using Gravelight.Config;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.Game
{
    /// <summary>
    /// Gives every roofed room a reflection of itself. Without one, what shines indoors has only the night sky to
    /// reflect: polished metal (brass, a blade, a mirror) draws black, and a boarded floor shows the moon through the
    /// roof. Each room's reflection is drawn once, when the map loads, a face a frame.
    /// </summary>
    public static class ManorReflections
    {
        // The box reaches this far past the walls, so two rooms' reflections fade into each other in a doorway.
        private const float Overlap = 0.5f;
        // It begins this far under the floor, and ends this far over the ceiling: on its very edge a box gives nothing at all.
        private const float PastFloor = 0.3f;
        // Under the floor and over the ceiling it fades over this little.
        private const float FloorBlend = 0.05f;

        /// <summary>
        /// Builds one probe a roofed room under a "Reflections" object on <paramref name="parent"/>;
        /// returns it (null when the atmosphere turns reflections off or there are no rooms).
        /// </summary>
        public static Transform Build(Transform parent, ManorConfig layout, AtmosphereConfig a)
        {
            if (a == null || !a.RoomReflections || layout == null || layout.Rooms == null || layout.Rooms.Length == 0) return null;
            var holder = new GameObject("Reflections").transform;
            holder.SetParent(parent, false);
            int built = 0;
            foreach (ManorRoom room in layout.Rooms)
            {
                if (built >= a.MaxReflections) break;
                if (a.OpenRooms != null && System.Array.IndexOf(a.OpenRooms, room.Name) >= 0) continue;   // the sky is what it should reflect
                var go = new GameObject("Reflection_" + room.Name);
                go.transform.SetParent(holder, false);
                float height = ManorCeilings.Top(layout, room);
                go.transform.localPosition = new Vector3(room.Center.x, height * 0.5f, room.Center.y);
                var probe = go.AddComponent<HDAdditionalReflectionData>();
                probe.mode = ProbeSettings.Mode.Realtime;
                probe.realtimeMode = ProbeSettings.RealtimeMode.OnEnable;
                probe.timeSlicing = true;
                probe.multiplier = a.ReflectionStrength;
                probe.lightLayers = FireHolder.Everything;
                InfluenceVolume box = probe.influenceVolume;
                box.shape = InfluenceShape.Box;
                box.boxSize = Size(room, height);
                float blend = Mathf.Min(a.ReflectionBlend, Mathf.Min(room.Size.x, room.Size.y) * 0.25f);
                box.boxBlendDistancePositive = new Vector3(blend, FloorBlend, blend);
                box.boxBlendDistanceNegative = new Vector3(blend, FloorBlend, blend);
                built++;
            }
            return holder;
        }

        /// <summary>The box a room's reflection covers: the room, <paramref name="height"/> metres high, and a little past its floor, its ceiling and its walls.</summary>
        public static Vector3 Size(ManorRoom room, float height) =>
            new Vector3(room.Size.x + Overlap * 2f, height + PastFloor * 2f, room.Size.y + Overlap * 2f);
    }
}
