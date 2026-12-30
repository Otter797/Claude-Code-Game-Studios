using System;
using System.Collections.Generic;
using System.Linq;
using Gravelight.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// A dark room, far from whatever is in the scene, in which a lock is photographed for the screen on which it is worked. It is lit
    /// by a lantern that whoever is at the lock holds up close to it on their left, and by what little there is all round.
    /// <example><code>
    /// using var studio = new LockStudio("LockPictures");
    /// Transform box = studio.Bring(prefab);
    /// LockStudio.Save(path, 1600, 1376, false, studio.Film(box, middle, frame, 1600, 1376, false), Stamp);
    /// </code></example>
    /// </summary>
    internal sealed class LockStudio : IDisposable
    {
        // How many times finer than its picture a thing is filmed, and how often.
        private const int Fine = 2, Takes = 12;
        // The shadow of a thing is that many times coarser than its picture, and its edge is soft over this many of its texels.
        private const int ShadowCoarse = 4;
        private const float ShadowSoft = 2.4f;
        // The light, lux and candela for each square metre; how far off the lantern is and how wide its flame and its panes are, metres.
        private const float Lantern = 11f, Around = 0.5f, LanternAway = 0.62f, LanternWide = 0.05f;
        private static readonly Vector3 LanternSide = new Vector3(0.42f, 0.5f, 0.76f).normalized;   // who stands before a lock has +X on the left
        private static readonly Color LanternColour = new Color(1f, 0.91f, 0.8f), AroundColour = new Color(0.86f, 0.9f, 1f);
        // How bright the film comes out.
        private const float Bright = 0.23f;

        private readonly GameObject _stage;
        private readonly Transform _lantern;
        private readonly List<Object> _made = new List<Object>();
        private readonly bool _async;

        /// <summary>There is nothing here to take pictures with.</summary>
        internal static bool Blind => SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null;

        internal LockStudio(string name)
        {
            _async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;   // or it shows what is not compiled yet
            _stage = new GameObject(name);
            _stage.transform.position = new Vector3(0f, -900f, 0f);
            _lantern = Lit();
        }

        /// <summary>Puts a copy of <paramref name="thing"/> on the stage.</summary>
        internal Transform Bring(GameObject thing) => Object.Instantiate(thing, _stage.transform).transform;

        /// <summary>Puts something on the stage that is made only for the pictures.</summary>
        internal Transform Bring(string name, params (Mesh mesh, Material material, Vector3 at, Quaternion turn)[] parts)
        {
            Transform whole = new GameObject(name).transform;
            whole.SetParent(_stage.transform, false);
            foreach ((Mesh mesh, Material material, Vector3 at, Quaternion turn) in parts)
            {
                _made.Add(mesh);
                var part = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer)).transform;
                part.SetParent(whole, false);
                part.SetLocalPositionAndRotation(at, turn);
                part.GetComponent<MeshFilter>().sharedMesh = mesh;
                part.GetComponent<MeshRenderer>().sharedMaterial = material;
            }
            return whole;
        }

        /// <summary>A material as it looks from close by: finer in its grain by so many times, for its picture was made to be seen from further off.</summary>
        internal Material Near(Material of, float finer)
        {
            Material near = Object.Instantiate(of);
            _made.Add(near);
            near.SetTextureScale("_BaseColorMap", of.GetTextureScale("_BaseColorMap") * finer);
            return near;
        }

        /// <summary>A surface painted for the pictures alone, <paramref name="pixels"/> wide and high for so many metres.</summary>
        internal Material Painted(MadeSurface.Painter paint, int pixels, float metres, TextureWrapMode wrap)
        {
            var colour = new Color32[pixels * pixels];
            var mask = new Color32[colour.Length];
            var high = new float[colour.Length];
            for (int i = 0; i < colour.Length; i++) (colour[i], mask[i], high[i]) = paint((i % pixels + 0.5f) / pixels, (i / pixels + 0.5f) / pixels);
            Texture2D Picture(Color32[] texels, bool colours)
            {
                var picture = new Texture2D(pixels, pixels, TextureFormat.RGBA32, true, !colours) { wrapMode = wrap, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
                _made.Add(picture);
                picture.SetPixels32(texels);
                picture.Apply(true);
                return picture;
            }
            var painted = new Material(Shader.Find("HDRP/Lit"));
            _made.Add(painted);
            painted.SetTexture("_BaseColorMap", Picture(colour, true));
            painted.SetTexture("_MaskMap", Picture(mask, false));
            painted.SetTexture("_NormalMap", Picture(MadeSurface.Tilt(high, pixels, pixels, metres, metres), false));
            HDMaterial.ValidateMaterial(painted);
            return painted;
        }

        /// <summary>
        /// A thing seen from straight before it. It is filmed many times over, with the eye a part of a texel and the lantern a part of
        /// its width elsewhere each time: so edges and shadows come out soft.
        /// </summary>
        /// <param name="middle">The point of the thing that the picture is measured from, and about which it turns.</param>
        /// <param name="frame">What the picture shows, metres from there: to the right as one sees it, and up.</param>
        /// <param name="turns">It turns on the screen, and its light must not turn with it: it is lit from all sides, going round before the lantern together with the eye. Its picture says how much of each texel it covers.</param>
        internal Color[] Film(Transform thing, Vector3 middle, Rect frame, int width, int height, bool turns)
        {
            var eye = new GameObject("Eye").AddComponent<Camera>();
            eye.transform.SetParent(_stage.transform, false);
            eye.orthographic = true;
            eye.orthographicSize = frame.height * 0.5f;
            eye.nearClipPlane = 0.05f;
            eye.farClipPlane = 3f;
            var hd = eye.gameObject.AddComponent<HDAdditionalCameraData>();
            hd.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color;
            hd.volumeLayerMask = ~0;
            hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.None;
            var film = new RenderTexture(width * Fine, height * Fine, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
            eye.targetTexture = film;
            var sum = new Color[width * height];
            float texel = frame.height / (height * Fine);
            var aim = new Vector3(-frame.center.x, frame.center.y, 0f);
            Vector3 aside = Vector3.Cross(LanternSide, Vector3.up).normalized, above = Vector3.Cross(aside, LanternSide);
            try
            {
                for (int take = 0; take < Takes; take++)
                {
                    Quaternion turn = turns ? Quaternion.AngleAxis(360f * take / Takes, Vector3.forward) : Quaternion.identity;
                    thing.localRotation = turn;
                    thing.localPosition = middle - turn * middle;
                    eye.transform.localRotation = Quaternion.LookRotation(Vector3.back, turn * Vector3.up);
                    Vector3 hair = new Vector3((take * 0.7549f + 0.5f) % 1f - 0.5f, (take * 0.5698f + 0.5f) % 1f - 0.5f, 0f) * texel;
                    eye.transform.localPosition = middle + turn * aim + Vector3.forward * 1.5f + eye.transform.localRotation * hair;
                    float round = take * 2.39996f, reach = LanternWide * 0.5f * Mathf.Sqrt((take + 0.5f) / Takes);
                    _lantern.localPosition = middle + LanternSide * LanternAway + (aside * Mathf.Cos(round) + above * Mathf.Sin(round)) * reach;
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
                thing.localRotation = Quaternion.identity;
                thing.localPosition = Vector3.zero;
            }
            for (int i = 0; i < sum.Length; i++) sum[i] /= Takes * Fine * Fine;
            return sum;
        }

        /// <summary>How many texels wide or high the picture of a shadow is, for a thing's picture of so many, with <paramref name="room"/> for its soft edge on either side.</summary>
        internal static int ShadowPixels(int thing, int room) => thing / ShadowCoarse + 2 * room;

        /// <summary>What a thing leaves dark behind it, given how much of each texel of its picture it covers: coarser, with a soft edge, and with <paramref name="room"/> for that edge all round.</summary>
        internal static Color[] Shadow(Color[] thing, int width, int room)
        {
            int across = ShadowPixels(width, room), up = ShadowPixels(thing.Length / width, room), far = Mathf.CeilToInt(ShadowSoft * 2.5f);
            var cover = new float[across * up];
            for (int i = 0; i < thing.Length; i++) cover[(i / width / ShadowCoarse + room) * across + i % width / ShadowCoarse + room] += thing[i].a / (ShadowCoarse * ShadowCoarse);
            float[] weights = Enumerable.Range(-far, 2 * far + 1).Select(k => Mathf.Exp(-k * k / (2f * ShadowSoft * ShadowSoft))).ToArray();
            float all = weights.Sum();
            float[] Softer(float[] from, int step)   // one way at a time
            {
                var to = new float[from.Length];
                for (int i = 0; i < to.Length; i++)
                    for (int k = -far; k <= far; k++)
                    {
                        int at = (step == 1 ? i % across : i / across) + k;
                        if (at >= 0 && at < (step == 1 ? across : up)) to[i] += from[i + k * step] * weights[k + far] / all;
                    }
                return to;
            }
            return Softer(Softer(cover, 1), across).Select(dark => new Color(0f, 0f, 0f, dark)).ToArray();
        }

        /// <summary>Saves what was filmed as a picture for the screen.</summary>
        /// <param name="cover">True when the film says how much of each texel the thing covers.</param>
        internal static void Save(string path, int width, int height, bool cover, Color[] film, string stamp)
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
            ModelMaterials.SavePicture(path, texels, width, height, true, cover, TextureWrapMode.Clamp, stamp, fine: true);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = true;   // it is shown smaller than it is, and turns
            importer.SaveAndReimport();
        }

        /// <summary>One of the pictures, or null.</summary>
        internal static Sprite Of(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

        public void Dispose()
        {
            Object.DestroyImmediate(_stage);
            foreach (Object made in _made) Object.DestroyImmediate(made);
            ShaderUtil.allowAsyncCompilation = _async;
        }

        // How bright the white ground comes out: the most that it adds anywhere.
        private static float Ground(Color[] onWhite, Color[] onBlack)
        {
            float most = 0f;
            for (int i = 0; i < onWhite.Length; i++) most = Mathf.Max(most, onWhite[i].g - onBlack[i].g);
            return most > 0.05f ? most : float.MaxValue;   // nothing of it shows
        }

        // Lights the stage. The lantern is what it gives back.
        private Transform Lit()
        {
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _made.Add(profile);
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
            volume.transform.SetParent(_stage.transform, false);
            volume.isGlobal = true;
            volume.priority = 1000f;
            volume.sharedProfile = profile;

            var lantern = new GameObject("Lantern").AddComponent<Light>();
            lantern.transform.SetParent(_stage.transform, false);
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
    }
}
