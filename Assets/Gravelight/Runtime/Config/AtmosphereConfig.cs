using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>
    /// The manor's night look (build step 6): exposure, volumetric fog, the night sky, moonlight over
    /// the open gatehouse, roofs over the rest, and flickering torches. HDRP physical units:
    /// lux for the moon, lumens for torches, EV100 for exposure.
    /// </summary>
    [CreateAssetMenu(menuName = "Gravelight/Atmosphere Config", fileName = "AtmosphereConfig")]
    public sealed class AtmosphereConfig : ScriptableObject
    {
        [Header("Exposure")]
        [Tooltip("Fixed exposure, EV100. Lower is brighter.")]
        public float ExposureEv100 = 2.2f;

        [Header("Fog")]
        [Tooltip("Distance at which fog hides about 63% of what is behind it, metres.")]
        [Min(1f)] public float FogMeanFreePath = 55f;
        public Color FogAlbedo = new Color(0.4f, 0.45f, 0.55f);
        [Tooltip("Fog thins out above this height, metres.")]
        public float FogMaximumHeight = 6f;
        [Range(-1f, 1f)] public float FogAnisotropy = 0.3f;
        [Range(0f, 2f)] public float FogMultipleScattering = 0.1f;
        [Tooltip("How much the sky lights the fog (0-1). Low keeps interiors from glowing blue.")]
        [Range(0f, 1f)] public float FogSkyLight = 0.05f;

        [Header("Night sky (gradient)")]
        public Color SkyTop = new Color(0.015f, 0.025f, 0.07f);
        public Color SkyMiddle = new Color(0.04f, 0.06f, 0.12f);
        public Color SkyBottom = new Color(0.02f, 0.02f, 0.025f);
        [Tooltip("Also the ambient light every room gets (no baked GI yet), so keep it low.")]
        [Min(0f)] public float SkyIntensity = 1.4f;
        [Tooltip("Multiplies the sky's ambient light on surfaces only (not the visible sky): the cold fill in shadow.")]
        [Min(0f)] public float AmbientBoost = 40f;

        [Header("Moon")]
        [Min(0f)] public float MoonLux = 12f;
        [Tooltip("How much moonlight lights the fog (0-1).")]
        [Range(0f, 1f)] public float MoonFogDimmer = 0.5f;
        public Color MoonColor = new Color(0.62f, 0.72f, 1f);
        public Vector3 MoonEuler = new Vector3(38f, -40f, 0f);

        [Header("Roof")]
        [Tooltip("Rooms that stay open to the sky: no roof and no torches, lit by the moon.")]
        public string[] OpenRooms = { "Gatehouse" };
        public Color RoofColor = new Color(0.16f, 0.12f, 0.09f);

        [Header("Torches")]
        [Min(0f)] public float TorchLumens = 1000f;
        public Color TorchColor = new Color(1f, 0.7f, 0.45f);
        [Min(1f)] public float TorchRange = 11f;
        [Tooltip("How much a torch lights the fog around it (0-1). High values turn the air white near torches.")]
        [Range(0f, 1f)] public float TorchFogDimmer = 0.12f;
        [Min(0.5f)] public float TorchHeight = 2.4f;
        [Tooltip("Most torches per room.")]
        [Min(0)] public int TorchesPerRoom = 4;
        [Tooltip("Torches per room that cast shadows (shadowed point lights are expensive).")]
        [Min(0)] public int ShadowedTorchesPerRoom = 1;
        [Tooltip("Keep torches this far from a door or exit edge, metres.")]
        [Min(0f)] public float TorchDoorClearance = 1f;
        [Tooltip("Flame brightness, nits.")]
        [Min(0f)] public float FlameNits = 40f;

        [Header("Candles at loot")]
        [Tooltip("A small candle beside every loot spot, so what is worth stealing sits in a pool of light. 0 = none.")]
        [Min(0f)] public float CandleLumens = 180f;
        [Min(0.5f)] public float CandleRange = 4f;
        public Color CandleColor = new Color(1f, 0.72f, 0.45f);

        [Header("Flicker")]
        [Range(0f, 1f)] public float FlickerAmount = 0.22f;
        [Min(0.1f)] public float FlickerSpeed = 7f;
    }
}
