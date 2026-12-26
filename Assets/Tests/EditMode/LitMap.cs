using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Game;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// A small map with one of each fire, lit by the game's own builder with plain cubes for models: a hall with torches
    /// and one thing to steal, which has a candle in front of it, and a dark tunnel with a lantern. For tests; call
    /// <see cref="Clear"/> when done.
    /// </summary>
    internal sealed class LitMap
    {
        /// <summary>What the names of the fires begin with.</summary>
        public const string Lantern = "Lantern", Candle = "Candle_", Torch = "Torch_";

        public readonly PropModels Props;
        public readonly Transform Root;
        private readonly List<Object> _made = new List<Object>();

        /// <summary>A map with every setting as a new one has it.</summary>
        public LitMap() : this(null, null) { }

        /// <summary>A map lit by these settings, and with these models, in place of new settings and plain cubes. They are copied first.</summary>
        public LitMap(AtmosphereConfig settings, PropModels props)
        {
            var layout = Made(ScriptableObject.CreateInstance<ManorConfig>());
            layout.Rooms = new[] { new ManorRoom("Hall", Vector2.zero, new Vector2(12f, 10f)), new ManorRoom("Tunnel", new Vector2(30f, 0f), new Vector2(4f, 4f)) };
            layout.Doors = layout.Exits = layout.PosternDoors = new ManorOpening[0];
            layout.UnlitRooms = new[] { "Tunnel" };
            layout.LootSpots = new[] { new LootSpot(LootKind.Safe, "Safe", new Vector3(0f, 0f, -4f), 0f) };
            AtmosphereConfig atmosphere = Made(settings != null ? Object.Instantiate(settings) : ScriptableObject.CreateInstance<AtmosphereConfig>());
            atmosphere.OpenRooms = new string[0];
            atmosphere.LanternsInUnlitRooms = true;
            Props = Made(props != null ? Object.Instantiate(props) : ScriptableObject.CreateInstance<PropModels>());
            if (props == null) Props.Lantern = Props.Candlestick = Props.WallTorch = Made(GameObject.CreatePrimitive(PrimitiveType.Cube));
            Root = Made(new GameObject("Root")).transform;
            ManorLighting.Build(Root, layout, atmosphere, new ArenaMaterials(), Props);
        }

        /// <summary>Has <paramref name="made"/> removed with the map.</summary>
        public T Made<T>(T made) where T : Object
        {
            _made.Add(made);
            return made;
        }

        public void Clear()
        {
            for (int i = _made.Count - 1; i >= 0; i--)
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            _made.Clear();
        }

        /// <summary>The first fire whose name begins with <paramref name="named"/>.</summary>
        public Transform Fire(string named)
        {
            foreach (Transform t in Root.GetComponentsInChildren<Transform>())
                if (t.name.StartsWith(named)) return t;
            Assert.Fail("the map has no " + named);
            return null;
        }

        /// <summary>The drop that stands for the flame of <paramref name="fire"/> until the map loads.</summary>
        public static Transform Flame(Transform fire)
        {
            foreach (Transform t in fire.GetComponentsInChildren<Transform>())
                if (t.name == "Flame") return t;
            Assert.Fail(fire.name + " has no flame");
            return null;
        }

        /// <summary>The parts of what holds <paramref name="fire"/>: all of it but the flame.</summary>
        public static List<Renderer> Holder(Transform fire)
        {
            var parts = new List<Renderer>();
            foreach (Renderer r in fire.GetComponentsInChildren<Renderer>())
                if (r.name != "Flame") parts.Add(r);
            Assert.IsNotEmpty(parts, fire.name + " has nothing that holds it");
            return parts;
        }
    }
}
