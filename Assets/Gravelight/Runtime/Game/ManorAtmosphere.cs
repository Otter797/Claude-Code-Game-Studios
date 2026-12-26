using Gravelight.Config;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.Game
{
    /// <summary>
    /// The manor's global HDRP volume, built from an <see cref="AtmosphereConfig"/> when the scene
    /// starts: fixed exposure, volumetric fog and a dark gradient night sky. The profile is made at
    /// runtime so the saved scene needs no extra asset.
    /// </summary>
    [RequireComponent(typeof(Volume))]
    public sealed class ManorAtmosphere : MonoBehaviour
    {
        [SerializeField] private AtmosphereConfig _config;
        private VolumeProfile _profile;

        /// <summary>The config this volume was built from.</summary>
        public AtmosphereConfig Config => _config;

        /// <summary>Sets the config; call before the scene runs (the builders do).</summary>
        public void Configure(AtmosphereConfig config)
        {
            _config = config;
            if (isActiveAndEnabled && Application.isPlaying) Apply();
        }

        private void Awake()
        {
            if (_config != null) Apply();
        }

        private void OnDestroy()
        {
            if (_profile != null) Destroy(_profile);
        }

        private void Apply()
        {
            AtmosphereConfig a = _config;
            if (_profile == null) _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _profile.components.Clear();

            Exposure exposure = _profile.Add<Exposure>(true);
            exposure.mode.Override(ExposureMode.Fixed);
            exposure.fixedExposure.Override(a.ExposureEv100);

            Fog fog = _profile.Add<Fog>(true);
            fog.enabled.Override(true);
            fog.enableVolumetricFog.Override(true);
            fog.meanFreePath.Override(a.FogMeanFreePath);
            fog.albedo.Override(a.FogAlbedo);
            fog.baseHeight.Override(0f);
            fog.maximumHeight.Override(a.FogMaximumHeight);
            fog.anisotropy.Override(a.FogAnisotropy);
            fog.multipleScatteringIntensity.Override(a.FogMultipleScattering);
            fog.depthExtent.Override(48f);
            fog.globalLightProbeDimmer.Override(a.FogSkyLight);

            VisualEnvironment env = _profile.Add<VisualEnvironment>(true);
            env.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
            if (a.NightSky != null)
            {
                env.skyType.Override((int)SkyType.HDRI);
                HDRISky photo = _profile.Add<HDRISky>(true);
                photo.hdriSky.Override(a.NightSky);
                photo.exposure.Override(a.NightSkyExposure);
                photo.rotation.Override(a.NightSkyRotation);
            }
            else
            {
                env.skyType.Override((int)SkyType.Gradient);
                GradientSky sky = _profile.Add<GradientSky>(true);
                sky.top.Override(a.SkyTop * a.SkyIntensity);
                sky.middle.Override(a.SkyMiddle * a.SkyIntensity);
                sky.bottom.Override(a.SkyBottom * a.SkyIntensity);
                sky.gradientDiffusion.Override(1.5f);
            }

            IndirectLightingController indirect = _profile.Add<IndirectLightingController>(true);
            indirect.indirectDiffuseLightingMultiplier.Override(a.AmbientBoost);

            if (a.Grade) AddGrade(a);

            var volume = GetComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = _profile;
        }

        // The camera look: tonemapping, ambient occlusion, colour grade, vignette, bloom and grain.
        private void AddGrade(AtmosphereConfig a)
        {
            Tonemapping tone = _profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            ScreenSpaceAmbientOcclusion ao = _profile.Add<ScreenSpaceAmbientOcclusion>(true);
            ao.intensity.Override(a.AmbientOcclusion);
            ao.radius.Override(a.AmbientOcclusionRadius);

            ColorAdjustments color = _profile.Add<ColorAdjustments>(true);
            color.saturation.Override(a.Saturation);
            color.contrast.Override(a.Contrast);
            color.colorFilter.Override(a.ColorFilter);

            Vignette vignette = _profile.Add<Vignette>(true);
            vignette.intensity.Override(a.Vignette);
            vignette.smoothness.Override(0.45f);

            Bloom bloom = _profile.Add<Bloom>(true);
            bloom.intensity.Override(a.Bloom);
            bloom.scatter.Override(0.6f);

            FilmGrain grain = _profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Medium3);
            grain.intensity.Override(a.FilmGrain);

            if (a.ContactShadows)
            {
                ContactShadows contact = _profile.Add<ContactShadows>(true);
                contact.enable.Override(true);
                contact.length.Override(0.3f);
            }
        }
    }
}
