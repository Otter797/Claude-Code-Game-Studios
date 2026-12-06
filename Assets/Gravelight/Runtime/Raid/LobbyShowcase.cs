using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.Raid
{
    /// <summary>
    /// The lobby's showcase: one item model standing upright and turning, filmed into a texture the
    /// lobby screen shows. The stage sits far below the map on its own layer with its own lights and
    /// a local volume (fixed exposure), so the map's lights, fog and exposure never touch it and it
    /// never shows in the game camera. The camera renders only while the lobby is showing.
    /// <example><code>
    /// var showcase = LobbyShowcase.Create(transform);
    /// showcase.Show(raidConfig.ModelFor("longsword"));
    /// showcase.SetVisible(true);
    /// rawImage.texture = showcase.Texture;
    /// </code></example>
    /// </summary>
    public sealed class LobbyShowcase : MonoBehaviour
    {
        /// <summary>The layer the stage, its lights and its volume live on.</summary>
        public const int Layer = 31;
        /// <summary>The texture's size in pixels.</summary>
        public const int TextureWidth = 640, TextureHeight = 768;
        private static readonly Vector3 Stage = new Vector3(0f, -2000f, 0f);

        [Tooltip("How fast the item turns, degrees a second.")]
        [SerializeField] private float _degreesPerSecond = 28f;
        [Tooltip("The exposure the stage is filmed at (EV100). Higher = darker.")]
        [SerializeField] private float _exposure = 9.2f;

        private RenderTexture _texture;
        private Camera _camera;
        private Transform _turntable;
        private GameObject _shownPrefab, _shown;
        private string _shownParts;

        /// <summary>What the camera films; show it on a RawImage.</summary>
        public Texture Texture => _texture;

        /// <summary>The prefab on show, or null.</summary>
        public GameObject Showing => _shownPrefab;

        /// <summary>Builds the stage, its camera, lights and volume under <paramref name="parent"/> (camera off).</summary>
        public static LobbyShowcase Create(Transform parent)
        {
            var go = new GameObject("LobbyShowcase") { layer = Layer };
            go.transform.SetParent(parent, false);
            go.transform.position = Stage;
            var showcase = go.AddComponent<LobbyShowcase>();
            showcase.Build();
            return showcase;
        }

        /// <summary>
        /// Puts <paramref name="prefab"/> on the turntable (null = an empty stage), showing only the
        /// parts named by <paramref name="keepOnly"/> (comma-separated fragments; null shows all).
        /// </summary>
        public void Show(GameObject prefab, string keepOnly = null)
        {
            if (string.IsNullOrEmpty(keepOnly)) keepOnly = null;
            if (prefab == _shownPrefab && keepOnly == _shownParts) return;
            if (_shown != null) Destroy(_shown);
            _shownPrefab = prefab;
            _shownParts = keepOnly;
            _shown = null;
            if (prefab == null) return;

            _turntable.localRotation = Quaternion.identity;   // the upright turn below is worked out in the stage's own axes
            var holder = new GameObject("Item");
            holder.transform.SetParent(_turntable, false);
            GameObject model = Game.ModelFit.Place(prefab, holder.transform, Game.ModelFit.Measure.Longest, 1f, 0f, keepOnly);
            foreach (Collider c in model.GetComponentsInChildren<Collider>()) Destroy(c);
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            StandUpright(holder.transform, model.GetComponentsInChildren<Renderer>());
            _shown = holder;
        }

        /// <summary>Films (and turns) only while the lobby shows.</summary>
        public void SetVisible(bool visible)
        {
            if (_camera != null) _camera.enabled = visible && _shown != null;
        }

        private void Update()
        {
            if (_camera != null && _camera.enabled)
                _turntable.Rotate(0f, _degreesPerSecond * Time.unscaledDeltaTime, 0f, Space.World);
        }

        private void OnDestroy()
        {
            if (_camera != null) _camera.targetTexture = null;
            if (_texture != null) _texture.Release();
            Destroy(_texture);
        }

        private void Build()
        {
            _texture = new RenderTexture(TextureWidth, TextureHeight, 24) { name = "LobbyShowcase", antiAliasing = 1 };
            _turntable = new GameObject("Turntable") { layer = Layer }.transform;
            _turntable.SetParent(transform, false);

            var camGo = new GameObject("ShowcaseCamera") { layer = Layer };
            camGo.transform.SetParent(transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0.28f, -2.5f);
            camGo.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);
            _camera = camGo.AddComponent<Camera>();
            _camera.fieldOfView = 30f;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 10f;
            _camera.cullingMask = 1 << Layer;
            _camera.targetTexture = _texture;
            _camera.depth = -10f;
            var hd = camGo.AddComponent<HDAdditionalCameraData>();
            hd.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color;
            hd.backgroundColorHDR = new Color(0.035f, 0.028f, 0.022f);
            hd.volumeLayerMask = 1 << Layer;
            hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            _camera.enabled = false;

            // Key, fill and a warm rim, all short-ranged so nothing else is lit.
            MakeLight("Key", new Vector3(1.4f, 1.3f, -1.6f), 14000f, new Color(1f, 0.93f, 0.82f));
            MakeLight("Fill", new Vector3(-1.8f, 0.4f, -1.2f), 4500f, new Color(0.78f, 0.84f, 1f));
            MakeLight("Rim", new Vector3(0.2f, 1.2f, 1.6f), 10000f, new Color(1f, 0.72f, 0.4f));

            // A local volume around the stage only: the game camera is never inside it.
            var volumeGo = new GameObject("ShowcaseVolume") { layer = Layer };
            volumeGo.transform.SetParent(transform, false);
            var box = volumeGo.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = Vector3.one * 12f;
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = false;
            volume.priority = 50f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            Exposure exposure = profile.Add<Exposure>(true);
            exposure.mode.value = ExposureMode.Fixed;
            exposure.fixedExposure.value = _exposure;
            volume.sharedProfile = profile;
        }

        private void MakeLight(string name, Vector3 at, float lumens, Color color)
        {
            var go = new GameObject(name) { layer = Layer };
            go.transform.SetParent(transform, false);
            go.transform.localPosition = at;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.lightUnit = LightUnit.Lumen;
            light.intensity = lumens;
            light.range = 6f;
            light.color = color;
            light.shadows = LightShadows.None;
            go.AddComponent<HDAdditionalLightData>().volumetricDimmer = 0f;
        }

        // Turns the holder so the item's longest side stands up and its broad face looks at the
        // camera, centred on the turntable.
        private static void StandUpright(Transform holder, Renderer[] parts)
        {
            if (parts.Length == 0) return;
            Bounds b = Encapsulate(parts);
            Vector3[] axes = { Vector3.right, Vector3.up, Vector3.forward };
            float[] lengths = { b.size.x, b.size.y, b.size.z };
            System.Array.Sort(lengths, axes);                   // shortest first
            Vector3 longest = axes[2], second = axes[1];
            // up = longest, right = second, so forward (to or from the camera) is the thinnest side.
            Quaternion own = Quaternion.LookRotation(Vector3.Cross(second, longest), longest);
            holder.localRotation = Quaternion.Inverse(own) * holder.localRotation;
            b = Encapsulate(parts);
            holder.position -= b.center - holder.parent.position;
        }

        private static Bounds Encapsulate(Renderer[] parts)
        {
            Bounds b = parts[0].bounds;
            foreach (Renderer r in parts) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
