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
        /// <summary>How bright a white wall in full light is at this exposure, nits. What glows brighter than this is brighter than white.</summary>
        public float WhiteNits => 1.2f * Mathf.Pow(2f, ExposureEv100);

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

        [Header("Night sky (photographed)")]
        [Tooltip("A real night sky (HDRI cubemap). Set = used instead of the gradient above, for the sky you see and its ambient light.")]
        public Cubemap NightSky;
        [Tooltip("Brightness of the photographed sky, in EV (each step doubles or halves it).")]
        public float NightSkyExposure = -3f;
        [Tooltip("Turns the photographed sky round, degrees (to put its moon where the moonlight comes from).")]
        public float NightSkyRotation = 0f;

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

        [Header("Reflections")]
        [Tooltip("On = every roofed room gets a reflection of itself, drawn once when the map loads. Off = polished metal indoors reflects only the night sky and draws black.")]
        public bool RoomReflections = true;
        [Tooltip("How strongly a room's reflection shows on metal (1 = as bright as the room).")]
        [Min(0f)] public float ReflectionStrength = 1f;
        [Tooltip("How far inside a room's walls its reflection fades in, metres.")]
        [Min(0.05f)] public float ReflectionBlend = 1f;
        [Tooltip("At most this many rooms get a reflection (the renderer shows 32 at once).")]
        [Range(0, 32)] public int MaxReflections = 28;

        [Header("Torches")]
        [Tooltip("How strong a torch's light is. In candela, whatever its name says: that is how a point light's strength is always set. So are the candles' and the lanterns'.")]
        [Min(0f)] public float TorchLumens = 1000f;
        [Tooltip("How far in front of its flame a torch's light stands, metres. The nearer it is to the wall that the torch hangs on, the whiter it burns that wall.")]
        [Min(0f)] public float TorchLightAhead = 1f;
        [Tooltip("How wide a torch's light is (its radius, metres): the wider, the gentler on what is close to it. Wider than half a metre, it takes the shine off steel.")]
        [Range(0f, 0.5f)] public float TorchLightRadius = 0.5f;
        [Tooltip("The most light a torch gives the wall it hangs on and the ceiling over it, lux: with more, they are burnt white. The rest of the room gets what it always got. 0 = no limit.")]
        [Min(0f)] public float TorchWallLux = 75f;
        public Color TorchColor = new Color(1f, 0.7f, 0.45f);
        [Min(1f)] public float TorchRange = 11f;
        [Tooltip("How much a torch lights the fog around it (0-1). High values turn the air white near torches.")]
        [Range(0f, 1f)] public float TorchFogDimmer = 0.12f;
        [Min(0.5f)] public float TorchHeight = 2.4f;
        [Tooltip("Most torches per room.")]
        [Min(0)] public int TorchesPerRoom = 4;
        [Tooltip("Least torches per room that cast shadows (expensive). A torch that hangs back to back with another room always does, or its light would shine through the wall.")]
        [Min(0)] public int ShadowedTorchesPerRoom = 1;
        [Tooltip("How many pictures of the torches' shadows are drawn anew each frame; a torch has six, one for each way. The others stay as they were until their turn comes, those with somebody in them first. 0 = all of them each frame (expensive).")]
        [Min(0)] public int ShadowPicturesPerFrame = 12;
        [Tooltip("Keep torches this far from a door or exit edge, metres.")]
        [Min(0f)] public float TorchDoorClearance = 1f;
        [Tooltip("Flame brightness, nits.")]
        [Min(0f)] public float FlameNits = 40f;

        [Tooltip("Put a floor lantern near the middle of every cell of an unlit room (the undercity's tunnels), so they are dark but not black.")]
        public bool LanternsInUnlitRooms;

        [Header("Candles at loot")]
        [Tooltip("A small candle beside every loot spot, so what is worth stealing sits in a pool of light. 0 = none.")]
        [Min(0f)] public float CandleLumens = 180f;
        [Min(0.5f)] public float CandleRange = 4f;
        [Tooltip("How wide the light of a candle, or of a lantern on the floor, is (its radius, metres): the wider, the gentler on what is close to it.")]
        [Range(0f, 0.5f)] public float SmallLightRadius = 0.3f;
        public Color CandleColor = new Color(1f, 0.72f, 0.45f);

        [Header("Flicker")]
        [Range(0f, 1f)] public float FlickerAmount = 0.22f;
        [Min(0.1f)] public float FlickerSpeed = 7f;

        [Header("Grade (camera look)")]
        [Tooltip("Turns on the grade below: ACES tonemapping, ambient occlusion, colour adjustments, vignette, bloom, grain. Off keeps the old look.")]
        public bool Grade;
        [Tooltip("Screen-space ambient occlusion strength (0-4): dark creases where walls meet floors.")]
        [Range(0f, 4f)] public float AmbientOcclusion = 1.5f;
        [Tooltip("Ambient occlusion radius, metres.")]
        [Range(0.25f, 5f)] public float AmbientOcclusionRadius = 1.5f;
        [Tooltip("Colour saturation offset (-100 to 100). Negative drains colour.")]
        [Range(-100f, 100f)] public float Saturation = -25f;
        [Tooltip("Contrast offset (-100 to 100).")]
        [Range(-100f, 100f)] public float Contrast = 18f;
        [Tooltip("Tint multiplied over the whole image.")]
        public Color ColorFilter = new Color(1f, 0.93f, 0.84f);
        [Tooltip("Darkens the screen edges (0-1).")]
        [Range(0f, 1f)] public float Vignette = 0.38f;
        [Tooltip("Glow around bright flames (0-1).")]
        [Range(0f, 1f)] public float Bloom = 0.25f;
        [Tooltip("Film grain (0-1).")]
        [Range(0f, 1f)] public float FilmGrain = 0.2f;
        [Tooltip("Screen-space contact shadows from torches: grounds props and bodies.")]
        public bool ContactShadows = true;

        [Tooltip("Version of the dark preset last written by the editor menu; the builder rewrites the look when it is older.")]
        [HideInInspector] public int LookVersion;
    }
}
