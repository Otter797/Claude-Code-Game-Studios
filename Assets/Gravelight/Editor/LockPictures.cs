using System.Collections.Generic;
using System.Linq;
using Gravelight.Game;
using Gravelight.Loot;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The pictures of the strongbox's lock for the screen on which it is worked (see <see cref="SafeLockView"/>): the front of the
    /// box close up, and its dial and the handle on it, each by itself on nothing, for they turn there. They are photographs of the
    /// model that stands in the house (see <see cref="Strongbox"/>), taken when they are missing or out of date.
    /// </summary>
    public static class LockPictures
    {
        /// <summary>Where the pictures are saved.</summary>
        public const string FrontPath = Dir + "strongbox_front.jpg", DialPath = Dir + "strongbox_dial.png", HandlePath = Dir + "strongbox_handle.png", ShadowPath = Dir + "strongbox_handle_shadow.png";

        private const string Dir = "Assets/Gravelight/Textures/Locks/";
        // Raised whenever the box, the light or the filming below changes, so that they are taken again.
        private const string Stamp = "strongbox-lock-v5";

        // How many texels the pictures are wide; how many times finer they are filmed, and how often.
        private const int FrontPixels = 1600, DialPixels = 1024, HandlePixels = 512, Fine = 2, Takes = 12;
        // The shadow of the handle is that many times coarser than the handle, and its edge is soft over this many of its texels.
        private const int ShadowCoarse = 4;
        private const float ShadowSoft = 2.4f;
        // Seen from as near as this, wood and iron show finer grain than their pictures hold: they are laid on this much smaller.
        private const float NearWood = 2.2f, NearIron = 1.4f;
        // The light: a lantern that whoever is at the box holds up close to its lock on their left, and what little there is all round. Lux,
        // and candela for each square metre; how far off the lantern is and how wide its flame and its panes are, metres.
        private const float Lantern = 11f, Around = 0.5f, LanternAway = 0.62f, LanternWide = 0.05f;
        private static readonly Vector3 LanternSide = new Vector3(0.42f, 0.5f, 0.76f).normalized;   // who stands before the box has +X on the left
        private static readonly Color LanternColour = new Color(1f, 0.91f, 0.8f), AroundColour = new Color(0.86f, 0.9f, 1f);
        // How bright the film comes out.
        private const float Bright = 0.23f;

        /// <summary>Takes the pictures when they are missing or out of date. False when there is no strongbox to take them of.</summary>
        public static bool Build(bool force = false)
        {
            if (!force && new[] { FrontPath, DialPath, HandlePath, ShadowPath }.All(path => ModelMaterials.IsMade(path, Stamp))) return true;
            GameObject box = Strongbox.Build();
            if (box == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return false;
            bool async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;   // or it shows what is not compiled yet
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var stage = new GameObject("LockPictures");
            var near = new List<Material>();
            try
            {
                stage.transform.position = new Vector3(0f, -900f, 0f);   // far from whatever is in the scene
                Transform lantern = Lit(stage.transform, profile);
                Transform shown = Object.Instantiate(box, stage.transform).transform;
                foreach (Renderer r in shown.GetComponentsInChildren<Renderer>())
                    r.sharedMaterials = r.sharedMaterials.Select(m => Near(m, near)).ToArray();
                Transform dial = shown.Find(Strongbox.DialName), handle = shown.Find(Strongbox.HandleName);
                dial.gameObject.SetActive(false);
                handle.gameObject.SetActive(false);
                int high = Mathf.RoundToInt(FrontPixels * SafeLockView.FrontSize.y / SafeLockView.FrontSize.x);
                Save(FrontPath, FrontPixels, high, false, Filmed(shown, stage.transform, lantern, SafeLockView.FrontSize.y * 0.5f / SafeLockView.PerMetre, FrontPixels, high, false));

                foreach (Transform part in shown) part.gameObject.SetActive(part == dial);
                Save(DialPath, DialPixels, DialPixels, true, Filmed(shown, stage.transform, lantern, Strongbox.DialRadius, DialPixels, DialPixels, true));
                foreach (Transform part in shown) part.gameObject.SetActive(part == handle);
                Color[] turned = Filmed(shown, stage.transform, lantern, SafeLockView.HandleSize * 0.5f / SafeLockView.PerMetre, HandlePixels, HandlePixels, true);
                Save(HandlePath, HandlePixels, HandlePixels, true, turned);
                int across = Mathf.RoundToInt(HandlePixels / ShadowCoarse * SafeLockView.ShadowSize / SafeLockView.HandleSize);
                Save(ShadowPath, across, across, true, Shadow(turned, HandlePixels, across));
                return true;
            }
            finally
            {
                Object.DestroyImmediate(stage);
                Object.DestroyImmediate(profile);
                near.ForEach(Object.DestroyImmediate);
                ShaderUtil.allowAsyncCompilation = async;
            }
        }

        /// <summary>One of the pictures, or null.</summary>
        public static Sprite Of(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

        private static Material Near(Material of, List<Material> made)
        {
            Material near = Object.Instantiate(of);
            made.Add(near);
            string path = AssetDatabase.GetAssetPath(of);
            float finer = path == Strongbox.OakPath ? NearWood : path == Strongbox.IronPath ? NearIron : 1f;
            near.SetTextureScale("_BaseColorMap", of.GetTextureScale("_BaseColorMap") * finer);
            if (path == Strongbox.BrassPath) near.SetColor("_BaseColor", Color.white);   // it is darkened only for the candle that burns before it in the house
            return near;
        }

        // Lights the stage. The lantern is what it gives back.
        private static Transform Lit(Transform stage, VolumeProfile profile)
        {
            Exposure exposure = profile.Add<Exposure>(true);
            exposure.mode.Override(ExposureMode.Fixed);
            exposure.fixedExposure.Override(0f);
            profile.Add<Fog>(true).enabled.Override(false);
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.None);
            profile.Add<Bloom>(true).intensity.Override(0f);
            VisualEnvironment around = profile.Add<VisualEnvironment>(true);
            around.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
            around.skyType.Override((int)SkyType.Gradient);
            GradientSky sky = profile.Add<GradientSky>(true);
            sky.top.Override(AroundColour * Around);
            sky.middle.Override(AroundColour * (Around * 0.45f));
            sky.bottom.Override(AroundColour * (Around * 0.12f));
            sky.exposure.Override(0f);
            ScreenSpaceAmbientOcclusion corners = profile.Add<ScreenSpaceAmbientOcclusion>(true);
            corners.intensity.Override(1.2f);
            corners.radius.Override(0.06f);
            var volume = new GameObject("Around").AddComponent<Volume>();
            volume.transform.SetParent(stage, false);
            volume.isGlobal = true;
            volume.priority = 1000f;
            volume.sharedProfile = profile;

            var lantern = new GameObject("Lantern").AddComponent<Light>();
            lantern.transform.SetParent(stage, false);
            lantern.transform.localRotation = Quaternion.LookRotation(-LanternSide);
            lantern.type = LightType.Spot;
            lantern.spotAngle = 90f;
            lantern.innerSpotAngle = 10f;
            lantern.range = 5f;
            var hd = lantern.gameObject.AddComponent<HDAdditionalLightData>();
            hd.lightlayersMask = FireHolder.Everything;
            hd.shapeRadius = 0.02f;
            hd.SetShadowResolutionOverride(true);
            hd.SetShadowResolution(2048);
            lantern.lightUnit = LightUnit.Candela;
            lantern.intensity = Lantern * LanternAway * LanternAway;
            lantern.color = LanternColour;
            lantern.shadows = LightShadows.Soft;
            return lantern.transform;
        }

        // The box from straight before the middle of its dial, "half" metres up and down from there. It is filmed many times over, with the
        // eye a part of a texel and the lantern a part of its width elsewhere each time: so edges and shadows come out soft. What turns on
        // the screen is lit from all sides, for its light must not turn with it: it and the eye go round before the lantern.
        private static Color[] Filmed(Transform box, Transform stage, Transform lantern, float half, int width, int height, bool turns)
        {
            var eye = new GameObject("Eye").AddComponent<Camera>();
            eye.transform.SetParent(stage, false);
            eye.orthographic = true;
            eye.orthographicSize = half;
            eye.nearClipPlane = 0.05f;
            eye.farClipPlane = 3f;
            var hd = eye.gameObject.AddComponent<HDAdditionalCameraData>();
            hd.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color;
            hd.volumeLayerMask = ~0;
            hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.None;
            var film = new RenderTexture(width * Fine, height * Fine, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
            eye.targetTexture = film;
            var sum = new Color[width * height];
            float texel = 2f * half / (height * Fine);
            Vector3 aside = Vector3.Cross(LanternSide, Vector3.up).normalized, above = Vector3.Cross(aside, LanternSide);
            try
            {
                for (int take = 0; take < Takes; take++)
                {
                    Quaternion turn = turns ? Quaternion.AngleAxis(360f * take / Takes, Vector3.forward) : Quaternion.identity;
                    box.localRotation = turn;
                    box.localPosition = Strongbox.DialAt - turn * Strongbox.DialAt;
                    eye.transform.localRotation = Quaternion.LookRotation(Vector3.back, turn * Vector3.up);
                    Vector3 hair = new Vector3((take * 0.7549f + 0.5f) % 1f - 0.5f, (take * 0.5698f + 0.5f) % 1f - 0.5f, 0f) * texel;
                    eye.transform.localPosition = Strongbox.DialAt + Vector3.forward * 1.5f + eye.transform.localRotation * hair;
                    float round = take * 2.39996f, reach = LanternWide * 0.5f * Mathf.Sqrt((take + 0.5f) / Takes);
                    lantern.localPosition = Strongbox.DialAt + LanternSide * LanternAway + (aside * Mathf.Cos(round) + above * Mathf.Sin(round)) * reach;
                    // Where the ground behind it shows through, white is lighter than black: that says how much of each texel it covers.
                    Color[] onBlack = ManorKitSheet.Capture(eye, hd, film, Color.black), onWhite = turns ? ManorKitSheet.Capture(eye, hd, film, Color.white) : null;
                    float ground = turns ? Ground(onWhite, onBlack) : 1f;
                    for (int i = 0; i < onBlack.Length; i++)
                    {
                        Color c = onBlack[i];
                        int at = i / (width * Fine) / Fine * width + i % (width * Fine) / Fine;
                        sum[at] += new Color(Mathf.Max(0f, c.r), Mathf.Max(0f, c.g), Mathf.Max(0f, c.b), turns ? 1f - Mathf.Clamp01((onWhite[i].g - c.g) / ground) : 1f);
                    }
                }
            }
            finally
            {
                eye.targetTexture = null;
                Object.DestroyImmediate(eye.gameObject);
                Object.DestroyImmediate(film);
                box.localRotation = Quaternion.identity;
                box.localPosition = Vector3.zero;
            }
            for (int i = 0; i < sum.Length; i++) sum[i] /= Takes * Fine * Fine;
            return sum;
        }

        // What a thing leaves dark behind it, given how much of each texel it covers: coarser, with a soft edge, and with room for that edge all round.
        private static Color[] Shadow(Color[] thing, int size, int across)
        {
            int coarse = size / ShadowCoarse, room = (across - coarse) / 2, far = Mathf.CeilToInt(ShadowSoft * 2.5f);
            var cover = new float[across * across];
            for (int i = 0; i < thing.Length; i++) cover[(i / size / ShadowCoarse + room) * across + i % size / ShadowCoarse + room] += thing[i].a / (ShadowCoarse * ShadowCoarse);
            float[] weights = Enumerable.Range(-far, 2 * far + 1).Select(k => Mathf.Exp(-k * k / (2f * ShadowSoft * ShadowSoft))).ToArray();
            float all = weights.Sum();
            float[] Softer(float[] from, int step)   // one way at a time
            {
                var to = new float[from.Length];
                for (int i = 0; i < to.Length; i++)
                    for (int k = -far; k <= far; k++)
                    {
                        int at = (step == 1 ? i % across : i / across) + k;
                        if (at >= 0 && at < across) to[i] += from[i + k * step] * weights[k + far] / all;
                    }
                return to;
            }
            return Softer(Softer(cover, 1), across).Select(dark => new Color(0f, 0f, 0f, dark)).ToArray();
        }

        // How bright the white ground comes out: the most that it adds anywhere.
        private static float Ground(Color[] onWhite, Color[] onBlack)
        {
            float most = 0f;
            for (int i = 0; i < onWhite.Length; i++) most = Mathf.Max(most, onWhite[i].g - onBlack[i].g);
            return most > 0.05f ? most : float.MaxValue;   // nothing of it shows
        }

        private static void Save(string path, int width, int height, bool cover, Color[] film)
        {
            // As a film takes it: what is dark goes darker, and what is bright comes near to white by degrees.
            byte Shown(float light)
            {
                light *= Bright;
                light = light * (2.51f * light + 0.03f) / (light * (2.43f * light + 0.59f) + 0.14f);
                return MadeSurface.Byte(Mathf.LinearToGammaSpace(Mathf.Clamp01(light)));
            }
            Color32[] texels = film.Select(c =>
            {
                float all = cover ? c.a : 1f;
                return all < 1f / 255f ? new Color32(0, 0, 0, 0) : new Color32(Shown(c.r / all), Shown(c.g / all), Shown(c.b / all), MadeSurface.Byte(all));
            }).ToArray();
            ModelMaterials.SavePicture(path, texels, width, height, true, cover, TextureWrapMode.Clamp, Stamp, fine: true);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = true;   // it is shown smaller than it is, and turns
            importer.SaveAndReimport();
        }
    }
}
