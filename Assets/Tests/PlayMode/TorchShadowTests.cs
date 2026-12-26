using System.Collections;
using System.Linq;
using Gravelight.Combat;
using Gravelight.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.TestTools;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>
    /// Torches keep their shadows, and only a few of the pictures these are made of are drawn anew each frame, or a quarter of the
    /// frame goes into them (2026-12-25). Whoever moves must have their shadow with them all the same, and what is taken away
    /// must not leave its shadow behind. A lamp hangs in the middle of a closed box, and a camera beside it looks at one side.
    /// </summary>
    public sealed class TorchShadowTests
    {
        private static readonly Vector3[] Ways = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        private static readonly Vector3 Lamp = new Vector3(0f, 10f, 0f);
        // How far the sides of the box and a body in it are from the lamp, and how far beside the lamp the camera is, metres.
        private const float Side = 4f, Near = 2f, Beside = 1f;
        // A lit side is at least so bright in the picture, and one in shadow at most (0 to 1): it is 0.8 and 0.15.
        private const float Lit = 0.6f, Dark = 0.3f;

        private GameObject _root;
        private VolumeProfile _look;
        private Camera _eye;
        private RenderTexture _picture;
        private Texture2D _read;
        private bool _compilesLater;
        private int _quality;

        [SetUp]
        public void SetUp()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("no graphics card to draw shadows with");
            _compilesLater = UnityEditor.ShaderUtil.allowAsyncCompilation;
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            _quality = QualitySettings.GetQualityLevel();
            _root = new GameObject("Map");
            foreach (Vector3 way in Ways) Box(Lamp + way * (Side + 0.5f), Vector3.one * (Side * 2f + 2f) - Abs(way) * (Side * 2f + 1f));

            // Black but for the lamp, and always as bright.
            _look = ScriptableObject.CreateInstance<VolumeProfile>();
            _look.Add<Exposure>(true).mode.Override(ExposureMode.Fixed);
            _look.Add<VisualEnvironment>(true).skyType.Override(0);
            var volume = new GameObject("Look").AddComponent<Volume>();
            volume.transform.SetParent(_root.transform);
            volume.priority = 1000f;
            volume.sharedProfile = _look;

            _picture = new RenderTexture(64, 64, 24);
            _read = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            _eye = new GameObject("Eye") { tag = "MainCamera" }.AddComponent<Camera>();
            _eye.transform.SetParent(_root.transform);
            _eye.targetTexture = _picture;
            _eye.fieldOfView = 40f;
            _eye.nearClipPlane = 0.05f;
        }

        [TearDown]
        public void TearDown()
        {
            if (_root == null) return;
            UnityEditor.ShaderUtil.allowAsyncCompilation = _compilesLater;
            QualitySettings.SetQualityLevel(_quality, true);
            _eye.targetTexture = null;
            Object.Destroy(_root);
            Object.Destroy(_look);
            Object.Destroy(_picture);
            Object.Destroy(_read);
        }

        private static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        private Transform Box(Vector3 at, Vector3 size)
        {
            Transform box = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            box.SetParent(_root.transform);
            box.position = at;
            box.localScale = size;
            return box;
        }

        // The lamp, and the part that draws "pictures" of its shadow a frame.
        private HDAdditionalLightData Light(int pictures)
        {
            _root.AddComponent<TorchShadows>().Configure(pictures);
            return Hang(Lamp);
        }

        private HDAdditionalLightData Hang(Vector3 at)
        {
            var light = new GameObject("Lamp").AddComponent<Light>();
            light.transform.SetParent(_root.transform);
            light.transform.position = at;
            light.type = LightType.Point;
            light.range = 10f;
            light.shadows = LightShadows.Soft;
            HDAdditionalLightData hd = light.TryGetComponent(out HDAdditionalLightData has) ? has : light.gameObject.AddComponent<HDAdditionalLightData>();
            light.intensity = 100f;
            hd.SetShadowResolutionOverride(false);   // like the game's torches
            return hd;
        }

        private void LookAlong(Vector3 way)
        {
            Vector3 aside = Mathf.Abs(way.y) > 0.5f ? Vector3.right : Vector3.up;
            _eye.transform.position = Lamp + aside * Beside;
            _eye.transform.rotation = Quaternion.LookRotation(Lamp + way * Side - _eye.transform.position, aside);
        }

        // How bright the middle of the picture is: the spot of the side straight across from the lamp.
        private float Look()
        {
            _eye.Render();
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = _picture;
            _read.ReadPixels(new Rect(28, 28, 8, 8), 0, 0);
            RenderTexture.active = before;
            return _read.GetPixels().Average(c => c.grayscale);
        }

        private IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
                _eye.Render();
            }
        }

        [UnityTest]
        public IEnumerator WhoeverMoves_HasTheirShadowWithThem([ValueSource(nameof(Ways))] Vector3 way)
        {
            HDAdditionalLightData lamp = Light(1);
            var body = new GameObject("Body").AddComponent<HitBody>().transform;
            body.SetParent(_root.transform);
            Transform ball = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
            ball.SetParent(body);
            ball.localPosition = Vector3.up;
            ball.localScale = Vector3.one * 0.6f;
            body.position = new Vector3(50f, 0f, 0f);
            LookAlong(way);
            yield return Frames(12);
            Assert.AreEqual(ShadowUpdateMode.OnDemand, lamp.shadowUpdateMode, "the lamp keeps its shadow");
            Assert.Greater(Look(), Lit, "nobody is there");

            body.position = Lamp + way * Near - Vector3.up;
            yield return null;
            Assert.Less(Look(), Dark, "somebody has just come there");

            body.position = new Vector3(50f, 0f, 0f);
            yield return Frames(6);
            Assert.Greater(Look(), Lit, "they have gone again, and every picture has had its turn");
        }

        [UnityTest]
        public IEnumerator WhatIsTakenAway_LeavesNoShadow()
        {
            Light(2);
            Transform crate = Box(Lamp + Vector3.forward * Near, Vector3.one * 0.6f);
            LookAlong(Vector3.forward);
            yield return Frames(12);
            Assert.Less(Look(), Dark, "a crate stands there");
            Object.Destroy(crate.gameObject);
            yield return Frames(4);
            Assert.Greater(Look(), Lit, "it is gone, and every picture has had its turn");
        }

        // Each level has its own size for these pictures and its own room for them; one that finds no room lets its light through walls.
        [UnityTest]
        public IEnumerator WhenAnotherQualityLevelIsChosen_EveryLampStillKeepsItsShadow([Values("Balanced", "Performant")] string quality)
        {
            const int Lamps = 27;   // as many as the manor has
            QualitySettings.SetQualityLevel(System.Array.IndexOf(QualitySettings.names, "High Fidelity"), true);
            _root.AddComponent<TorchShadows>().Configure(12);
            HDAdditionalLightData[] lamps = Enumerable.Range(0, Lamps).Select(i => Hang(Lamp + Quaternion.Euler(0f, i * 360f / Lamps, 0f) * Vector3.forward * 3f)).ToArray();
            LookAlong(Vector3.forward);
            yield return Frames(4);
            Assert.AreEqual(Lamps, lamps.Count(HDCachedShadowManager.instance.LightHasBeenPlacedInAtlas), "lamps with room for their shadows at first");
            QualitySettings.SetQualityLevel(System.Array.IndexOf(QualitySettings.names, quality), true);
            yield return Frames(4);
            Assert.AreEqual(Lamps, lamps.Count(HDCachedShadowManager.instance.LightHasBeenPlacedInAtlas), "lamps with room for their shadows at " + quality);
        }

        [UnityTest]
        public IEnumerator WithNoLimit_EveryShadowIsDrawnEachFrame()
        {
            HDAdditionalLightData lamp = Light(0);
            LookAlong(Vector3.forward);
            yield return Frames(3);
            Assert.AreEqual(ShadowUpdateMode.EveryFrame, lamp.shadowUpdateMode);
        }
    }
}
