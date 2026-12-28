using Gravelight.Config;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The dark dungeon look shared by every raid map: torches as the only real light, near-black
    /// shadow, warm-grey air that torchlight glows through, and a drained, contrasty grade.
    /// Each map's preset starts from <see cref="Common"/> and changes what differs.
    /// </summary>
    public static class DarkLook
    {
        /// <summary>Bump to rewrite the undercity's atmosphere on its next build.</summary>
        public const int UndercityVersion = 7;

        /// <summary>Bump to rewrite the manor's atmosphere on its next build.</summary>
        public const int ManorVersion = 8;

        /// <summary>Poly Haven's "Rogland Moonlit Night" (CC0), a photographed moonlit sky.</summary>
        public const string NightSkyPath = "Assets/Gravelight/Textures/Sky/rogland_moonlit_night_2k.hdr";

        /// <summary>The undercity: no sky at all, and lanterns in the tunnels so they are dark but not black.</summary>
        public static void Undercity(AtmosphereConfig a)
        {
            Common(a);
            a.LookVersion = UndercityVersion;
            a.OpenRooms = new string[0];
            a.MoonLux = 0f;
            a.FogMeanFreePath = 9f;
            a.FogMaximumHeight = 5f;
            a.LanternsInUnlitRooms = true;
            a.TorchLightAhead = 1.35f;   // the pale stone here burns white sooner than the manor's plaster
            a.TorchWallLux = 50f;
            UnityEditor.EditorUtility.SetDirty(a);
        }

        /// <summary>
        /// The manor: the gatehouse stays open to a cold, dim moon, so the courtyard reads blue
        /// and every room past it is warm torchlight and dark.
        /// </summary>
        public static void Manor(AtmosphereConfig a)
        {
            Common(a);
            a.LookVersion = ManorVersion;
            a.OpenRooms = new[] { "Gatehouse" };
            // A photographed moonlit sky over the city's roofs (null if the file is missing: gradient sky).
            a.NightSky = NightSky();
            a.NightSkyExposure = -1.2f;
            // The moon behind the manor, so its light rakes across the house fronts over the street.
            a.MoonEuler = new Vector3(30f, 195f, 0f);
            a.MoonLux = 14f;
            a.MoonFogDimmer = 0.6f;
            a.MoonColor = new Color(0.55f, 0.66f, 1f);
            a.FogMeanFreePath = 12f;
            a.FogMaximumHeight = 6f;
            a.LanternsInUnlitRooms = false;
            // The manor's rooms are bigger than the undercity's cells: more torches, a little more fill.
            a.TorchesPerRoom = 6;
            a.ShadowedTorchesPerRoom = 3;
            a.TorchRange = 10f;
            a.AmbientBoost = a.NightSky != null ? 1f : 3f;   // the photographed sky is brighter than the gradient
            UnityEditor.EditorUtility.SetDirty(a);
        }

        /// <summary>Imports the night sky HDRI as a cubemap and returns it (null when the file is missing).</summary>
        public static Cubemap NightSky()
        {
            var importer = UnityEditor.AssetImporter.GetAtPath(NightSkyPath) as UnityEditor.TextureImporter;
            if (importer == null) return null;
            if (importer.textureShape != UnityEditor.TextureImporterShape.TextureCube)
            {
                importer.textureShape = UnityEditor.TextureImporterShape.TextureCube;
                importer.generateCubemap = UnityEditor.TextureImporterGenerateCubemap.AutoCubemap;
                importer.textureCompression = UnityEditor.TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Cubemap>(NightSkyPath);
        }

        // What burns here burns yellow, in a torch as in a candle or a lantern: redder, whatever was brown came out the colour of blood.
        private static readonly Color Flame = new Color(1f, 0.72f, 0.45f);

        /// <summary>The lanterns of the street and the yard: the same flames as indoors. Those that somebody gave another colour keep it.</summary>
        public static void Street(CityConfig c)
        {
            if (c.LanternColor != new Color(1f, 0.62f, 0.32f)) return;   // the redder light they had until 2026-12-26
            c.LanternColor = Flame;
            c.LanternLumens *= 640f / 720f;   // as much less as the torches below
            UnityEditor.EditorUtility.SetDirty(c);
        }

        private static void Common(AtmosphereConfig a)
        {
            a.SkyIntensity = 0.25f;
            a.AmbientBoost = 1.5f;
            a.ExposureEv100 = 1.2f;
            a.FogAlbedo = new Color(0.5f, 0.46f, 0.4f);
            a.FogAnisotropy = 0.65f;
            a.FogMultipleScattering = 0.3f;
            a.FogSkyLight = 0f;
            a.RoofColor = new Color(0.08f, 0.08f, 0.08f);
            // A torch's light stands out in the room, not at its flame, where it burned the wall behind it white; from there
            // less of it does (compared side by side in 22 views of the manor, 2026-12-25: nearly as bright, an eighth as much burnt out).
            // Yellow light looks brighter than red: 640 of this are a little more than 720 of the redder light were, and burn out half as much more (2026-12-26).
            a.TorchLumens = 640f;
            a.TorchLightAhead = 1f;
            a.TorchLightRadius = 0.5f;
            // Even from there the wall behind it and the ceiling over it got four times this, and were still pale (four limits compared in 21
            // views of both maps, 2026-12-27: with 100 the stones by a torch are still washed out, with 45 a plastered wall looks flat).
            a.TorchWallLux = 75f;
            a.TorchColor = Flame;
            a.TorchRange = 8f;
            a.TorchFogDimmer = 0.55f;
            a.TorchesPerRoom = 3;
            a.ShadowedTorchesPerRoom = 3;
            a.FlickerAmount = 0.3f;
            a.CandleLumens = 70f;
            a.SmallLightRadius = 0.3f;
            a.Grade = true;
            a.AmbientOcclusion = 1.8f;
            a.Saturation = -30f;
            a.Contrast = 22f;
            a.ColorFilter = new Color(1f, 0.92f, 0.82f);
            a.Vignette = 0.42f;
            a.Bloom = 0.3f;
            a.FilmGrain = 0.22f;
            a.ContactShadows = true;
        }
    }
}
