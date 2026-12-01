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
            env.skyType.Override((int)SkyType.Gradient);
            env.skyAmbientMode.Override(SkyAmbientMode.Dynamic);

            GradientSky sky = _profile.Add<GradientSky>(true);
            sky.top.Override(a.SkyTop * a.SkyIntensity);
            sky.middle.Override(a.SkyMiddle * a.SkyIntensity);
            sky.bottom.Override(a.SkyBottom * a.SkyIntensity);
            sky.gradientDiffusion.Override(1.5f);

            IndirectLightingController indirect = _profile.Add<IndirectLightingController>(true);
            indirect.indirectDiffuseLightingMultiplier.Override(a.AmbientBoost);

            var volume = GetComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = _profile;
        }
    }
}
