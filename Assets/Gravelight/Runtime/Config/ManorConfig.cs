using System;
using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>A rectangular greybox room. Centre and size are on the ground plane (x east, y = world z north).</summary>
    [Serializable]
    public struct ManorRoom
    {
        public string Name;
        public Vector2 Center;
        public Vector2 Size;

        public ManorRoom(string name, Vector2 center, Vector2 size)
        {
            Name = name;
            Center = center;
            Size = size;
        }
    }

    /// <summary>A gap in a wall (x, world z), for a door between rooms or an exit to the outside.</summary>
    [Serializable]
    public struct ManorOpening
    {
        public string Name;
        public Vector2 Position;
        [Min(0.5f)] public float Width;

        public ManorOpening(string name, Vector2 position, float width)
        {
            Name = name;
            Position = position;
            Width = width;
        }
    }

    /// <summary>
    /// Layout of the greybox Ashford Manor (brief Reference D, first pass): rooms, the doors
    /// between them, the four candidate exits (RaidConfig.OpenExitCount are open each raid),
    /// chests, pillars and bandit groups. Encounters stay at 1-3 bandits per room.
    /// </summary>
    [CreateAssetMenu(menuName = "Gravelight/Manor Config", fileName = "ManorConfig")]
    public sealed class ManorConfig : ScriptableObject
    {
        [Header("Structure")]
        [Min(1f)] public float WallHeight = 4.5f;
        [Min(0.1f)] public float WallThickness = 0.5f;

        public ManorRoom[] Rooms =
        {
            new ManorRoom("Gatehouse", new Vector2(0f, -36f), new Vector2(12f, 12f)),
            new ManorRoom("Great Hall", new Vector2(0f, -18f), new Vector2(24f, 24f)),
            new ManorRoom("Portrait Gallery", new Vector2(22f, -22f), new Vector2(20f, 8f)),
            new ManorRoom("Library", new Vector2(22f, -10f), new Vector2(20f, 16f)),
            new ManorRoom("Servants' Wing", new Vector2(-22f, -20f), new Vector2(20f, 12f)),
            new ManorRoom("Crypt", new Vector2(-22f, -6f), new Vector2(20f, 16f)),
            new ManorRoom("Chapel", new Vector2(0f, 2f), new Vector2(16f, 16f)),
            new ManorRoom("Treasury", new Vector2(20f, 6f), new Vector2(16f, 16f)),
        };

        public ManorOpening[] Doors =
        {
            new ManorOpening("Gatehouse - Great Hall", new Vector2(0f, -30f), 3f),
            new ManorOpening("Great Hall - Gallery", new Vector2(12f, -22f), 2.5f),
            new ManorOpening("Gallery - Library", new Vector2(26f, -18f), 2.5f),
            new ManorOpening("Great Hall - Library", new Vector2(12f, -10f), 2.5f),
            new ManorOpening("Great Hall - Servants' Wing", new Vector2(-12f, -20f), 2.5f),
            new ManorOpening("Servants' Wing - Crypt", new Vector2(-26f, -14f), 2.5f),
            new ManorOpening("Great Hall - Chapel", new Vector2(0f, -6f), 3f),
            new ManorOpening("Library - Treasury", new Vector2(20f, -2f), 2.5f),
        };

        [Tooltip("Candidate exits on outer walls. RaidConfig.OpenExitCount of them, picked at random, are open each raid.")]
        public ManorOpening[] Exits =
        {
            new ManorOpening("Servants' Gate", new Vector2(-32f, -20f), 2.2f),
            new ManorOpening("Crypt Tunnel", new Vector2(-32f, -4f), 2.2f),
            new ManorOpening("Chapel Door", new Vector2(0f, 10f), 2.2f),
            new ManorOpening("Gallery Window", new Vector2(32f, -22f), 2.2f),
        };

        [Header("Contents")]
        public Vector2[] Pillars = { new Vector2(-6f, -22f), new Vector2(6f, -22f), new Vector2(-6f, -12f), new Vector2(6f, -12f) };
        public Vector3 PillarSize = new Vector3(1.2f, 4.5f, 1.2f);

        public ChestSpot[] Chests =
        {
            new ChestSpot(new Vector3(-4.5f, 0f, -41.2f), 0f),
            new ChestSpot(new Vector3(-11.3f, 0f, -28f), 90f),
            new ChestSpot(new Vector3(31.3f, 0f, -24.8f), -90f),
            new ChestSpot(new Vector3(30f, 0f, -2.7f), 180f),
            new ChestSpot(new Vector3(-20f, 0f, -25.3f), 0f),
            new ChestSpot(new Vector3(-14f, 0f, 1.3f), 180f),
            new ChestSpot(new Vector3(6f, 0f, 9.3f), 180f),
            new ChestSpot(new Vector3(16f, 0f, 13.3f), 180f),
            new ChestSpot(new Vector3(24f, 0f, 13.3f), 180f),
        };

        [Tooltip("Bandit start positions. Keep each room to 1-3 (the brief's fair fight).")]
        public Vector3[] Bandits =
        {
            new Vector3(2f, 0f, -33f),
            new Vector3(-5f, 0f, -16f), new Vector3(5f, 0f, -16f),
            new Vector3(24f, 0f, -22f), new Vector3(28f, 0f, -21f),
            new Vector3(22f, 0f, -8f),
            new Vector3(-24f, 0f, -18f), new Vector3(-20f, 0f, -22f), new Vector3(-27f, 0f, -22f),
            new Vector3(-22f, 0f, -6f), new Vector3(-18f, 0f, -2f),
            new Vector3(-3f, 0f, 4f), new Vector3(3f, 0f, 4f),
            new Vector3(17f, 0f, 8f), new Vector3(21f, 0f, 10f), new Vector3(25f, 0f, 6f),
        };

        [Header("Player")]
        public Vector3 PlayerSpawn = new Vector3(0f, 0f, -40f);
        public float PlayerYaw = 0f;
        [Tooltip("Where the B debug key spawns extra bandits (relative to nothing: world positions).")]
        public Vector3[] ExtraBanditSpawns = { new Vector3(-9f, 0f, -26f), new Vector3(9f, 0f, -26f) };

        [Header("Enemy steering")]
        [Tooltip("How close to a door an enemy gets before it aims through it.")]
        [Min(0.2f)] public float DoorPassThroughDistance = 1.2f;
        [Tooltip("How far past a door the through-point is.")]
        [Min(0.5f)] public float DoorExitDepth = 2f;

        [Header("Greybox colours")]
        public Color FloorColor = new Color(0.30f, 0.29f, 0.28f);
        public Color WallColor = new Color(0.45f, 0.44f, 0.42f);
        public Color ClosedExitColor = new Color(0.25f, 0.25f, 0.27f);
    }
}
