using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>Layout of the step-1 greybox room and its encounter.</summary>
    [CreateAssetMenu(menuName = "Gravelight/Arena Config", fileName = "ArenaConfig")]
    public sealed class ArenaConfig : ScriptableObject
    {
        [Header("Room")]
        public Vector2 RoomSize = new Vector2(24f, 24f);
        [Min(1f)] public float WallHeight = 4.5f;
        [Min(0.1f)] public float WallThickness = 0.5f;
        [Tooltip("Pillars (centre XZ) for breaking line of sight and splitting groups.")]
        public Vector2[] Pillars = { new Vector2(-5f, 3f), new Vector2(5f, 3f), new Vector2(-4f, -4f) };
        public Vector3 PillarSize = new Vector3(1.2f, 4.5f, 1.2f);

        [Header("Encounter")]
        public Vector3 PlayerSpawn = new Vector3(0f, 0f, -9f);
        [Tooltip("Bandits placed at start. The brief's fair fight is 1-3.")]
        public Vector3[] BanditSpawns = { new Vector3(-2.5f, 0f, 7f), new Vector3(0f, 0f, 9f), new Vector3(2.5f, 0f, 7f) };
        [Tooltip("Where the B key (and the demo) spawns extra bandits to test the Overwhelmed rule.")]
        public Vector3[] ExtraBanditSpawns = { new Vector3(-9f, 0f, -2f), new Vector3(9f, 0f, -2f) };

        [Header("Lighting")]
        [Tooltip("Directional light intensity (HDRP: lux). Tune on the PC with the exposure volume.")]
        [Min(0f)] public float SunIntensity = 6000f;
        public Vector3 SunEuler = new Vector3(55f, -30f, 0f);
        public Color SunColor = new Color(0.78f, 0.84f, 1f);
        [Tooltip("Shadowless fill light from the opposite side, so shadowed walls are not pitch black (HDRP: lux). 0 turns it off.")]
        [Min(0f)] public float FillIntensity = 1500f;
        public Vector3 FillEuler = new Vector3(40f, 150f, 0f);
        public Color FillColor = new Color(0.62f, 0.68f, 0.85f);

        [Header("Greybox colours")]
        public Color FloorColor = new Color(0.32f, 0.31f, 0.30f);
        public Color WallColor = new Color(0.45f, 0.44f, 0.42f);
        public Color PillarColor = new Color(0.38f, 0.37f, 0.36f);
        public Color BanditColor = new Color(0.55f, 0.22f, 0.18f);
        public Color BanditTelegraphColor = new Color(1f, 0.75f, 0.2f);
        public Color SwordColor = new Color(0.75f, 0.76f, 0.8f);
        [Tooltip("Placeholder steel. High smoothness mirrors the moonlight and blows out to white.")]
        [Range(0f, 1f)] public float SwordMetallic = 0.6f;
        [Range(0f, 1f)] public float SwordSmoothness = 0.35f;
    }
}
