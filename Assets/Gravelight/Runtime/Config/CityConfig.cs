using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>
    /// The city round the manor (designer, 2026-12-08: "a city in medieval times; the manor is merely a
    /// house in the city"). Seen over the gatehouse yard's walls and through its barred gate: a cobbled
    /// street, jettied timber-framed houses with lit windows, lanterns, rows of roofs and a church spire.
    /// Looks only: nothing here can be walked to. Metres unless stated.
    /// </summary>
    [CreateAssetMenu(menuName = "Gravelight/City Config", fileName = "CityConfig")]
    public sealed class CityConfig : ScriptableObject
    {
        [Tooltip("Off = no city; the yard keeps full-height walls.")]
        public bool Build = true;
        [Tooltip("Same seed, same city.")]
        public int Seed = 1187;

        [Header("Yard")]
        [Tooltip("Height of the yard's outer walls, low enough to see the houses beyond.")]
        [Min(2f)] public float YardWallHeight = 3.2f;
        [Tooltip("Width of the barred gate in the yard's street wall.")]
        [Min(1.5f)] public float GateWidth = 3.6f;
        [Min(2f)] public float GateHeight = 3.0f;

        [Header("Street")]
        [Min(3f)] public float StreetWidth = 8f;
        [Tooltip("How far the street runs each way from the gate.")]
        [Min(10f)] public float StreetHalfLength = 48f;

        [Header("Houses")]
        public Vector2 HouseWidth = new Vector2(5f, 8f);
        [Min(3f)] public float HouseDepth = 8f;
        [Tooltip("Storeys above the ground floor (inclusive range).")]
        public Vector2Int UpperStoreys = new Vector2Int(1, 3);
        [Min(2.4f)] public float StoreyHeight = 3.0f;
        [Tooltip("How far each storey juts out over the one below.")]
        [Min(0f)] public float Jetty = 0.45f;
        [Tooltip("Roof pitch, degrees.")]
        [Range(30f, 65f)] public float RoofPitch = 52f;
        [Min(0f)] public float Eaves = 0.5f;
        [Tooltip("Share of windows lit from inside (0-1).")]
        [Range(0f, 1f)] public float LitWindows = 0.35f;
        [Tooltip("Share of roofs thatched rather than slated (0-1).")]
        [Range(0f, 1f)] public float Thatched = 0.25f;
        [Tooltip("Rows of rooftops beyond the street, for depth.")]
        [Min(0)] public int BackRows = 2;

        [Header("Lights")]
        [Tooltip("A lantern on a bracket every this many metres along the street.")]
        [Min(4f)] public float LanternSpacing = 11f;
        [Tooltip("How strong a street lantern's light is. In candela, whatever its name says.")]
        [Min(0f)] public float LanternLumens = 500f;
        [Min(1f)] public float LanternRange = 9f;
        public Color LanternColor = new Color(1f, 0.62f, 0.32f);
        [Tooltip("Brightness of a lit window, nits.")]
        [Min(0f)] public float WindowNits = 6f;
        public Color WindowColor = new Color(1f, 0.6f, 0.28f);

        [Header("Church")]
        public Vector2 ChurchPosition = new Vector2(26f, -78f);
        [Min(5f)] public float TowerHeight = 20f;
        [Min(3f)] public float SpireHeight = 14f;
    }
}
