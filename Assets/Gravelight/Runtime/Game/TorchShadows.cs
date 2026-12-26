using System.Collections.Generic;
using Gravelight.Combat;
using Gravelight.Skills;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.Game
{
    /// <summary>
    /// Draws the shadows of a map's torches a few at a time. A torch lights all round, so its shadow is six pictures, one for
    /// each way, and drawing those of every torch in sight anew took a quarter of each frame. Here a torch keeps the pictures it
    /// has, and each frame a few are drawn anew: first those with somebody in them, then those that have waited longest, which
    /// is how a door that has opened or a chest that is gone gets its shadow put right.
    /// </summary>
    public sealed class TorchShadows : MonoBehaviour
    {
        /// <summary>The pictures that make up one torch's shadow: right, left, up, down, forward and back, in the renderer's own order.</summary>
        public const int Faces = 6;
        // How much sooner a picture's turn comes with somebody in it.
        private const float Haste = 20f;
        // A ball round a body and what it holds: how high above the feet its middle is, and its radius, metres.
        private const float BodyMiddle = 1f, BodyRadius = 1.3f;

        [SerializeField] private int _perFrame = 12;

        private readonly Plane[] _view = new Plane[6];
        private readonly List<HDAdditionalLightData> _lights = new List<HDAdditionalLightData>();
        private float[] _drawn, _wait;
        private int _quality = -1;

        /// <summary>Sets how many pictures are drawn anew each frame; 0 = all of them.</summary>
        public void Configure(int perFrame) => _perFrame = perFrame;

        // After everyone has moved.
        private void LateUpdate()
        {
            Camera eye = Camera.main;
            if (eye == null || _perFrame <= 0) return;
            // Another quality level may have smaller pictures, and the renderer goes on with the old ones until each light starts afresh.
            if (_quality != QualitySettings.GetQualityLevel()) Keep();

            GeometryUtility.CalculateFrustumPlanes(eye, _view);
            float now = Time.unscaledTime;
            for (int i = 0; i < _lights.Count; i++)
            {
                HDAdditionalLightData light = _lights[i];
                bool ready = light != null && light.isActiveAndEnabled && InView(light) && HDCachedShadowManager.instance.LightHasBeenPlacedInAtlas(light);
                int busy = ready ? Busy(light) : 0;
                for (int face = 0; face < Faces; face++)
                    _wait[i * Faces + face] = !ready ? 0f : (now - _drawn[i * Faces + face]) * ((busy >> face & 1) != 0 ? Haste : 1f);
            }
            for (int n = 0; n < _perFrame; n++)
            {
                int next = 0;
                for (int i = 1; i < _wait.Length; i++)
                    if (_wait[i] > _wait[next]) next = i;
                if (_wait.Length == 0 || _wait[next] <= 0f) return;
                _lights[next / Faces].RequestSubShadowMapRendering(next % Faces);
                _wait[next] = 0f;
                _drawn[next] = now;
            }
        }

        private void OnDisable() => LetGo();

        // Has every light of the map that casts shadows all round keep them.
        private void Keep()
        {
            LetGo();
            _quality = QualitySettings.GetQualityLevel();
            foreach (Light light in transform.root.GetComponentsInChildren<Light>())
                if (light.type == LightType.Point && light.shadows != LightShadows.None && light.TryGetComponent(out HDAdditionalLightData hd)) _lights.Add(hd);
            foreach (HDAdditionalLightData light in _lights) light.shadowUpdateMode = ShadowUpdateMode.OnDemand;
            _drawn = new float[_lights.Count * Faces];
            _wait = new float[_drawn.Length];
        }

        private void LetGo()
        {
            foreach (HDAdditionalLightData light in _lights)
                if (light != null) light.shadowUpdateMode = ShadowUpdateMode.EveryFrame;
            _lights.Clear();
            _quality = -1;
        }

        private bool InView(HDAdditionalLightData light)
        {
            foreach (Plane side in _view)
                if (side.GetDistanceToPoint(light.transform.position) < -light.range) return false;
            return true;
        }

        // The pictures of a light that somebody is in, a bit for each.
        private static int Busy(HDAdditionalLightData light)
        {
            int faces = 0;
            for (int i = 0; i < HitBody.All.Count; i++) faces |= With(light, HitBody.All[i].transform.position);
            for (int i = 0; i < WolfCompanion.Out.Count; i++) faces |= With(light, WolfCompanion.Out[i].transform.position);
            return faces;
        }

        private static int With(HDAdditionalLightData light, Vector3 feet)
        {
            Vector3 to = feet + Vector3.up * BodyMiddle - light.transform.position;
            float reach = light.range + BodyRadius;
            return to.sqrMagnitude > reach * reach ? 0 : FacesOf(to, BodyRadius);
        }

        /// <summary>
        /// Which of a light's six pictures a ball shows in, a bit for each in the order of <see cref="Faces"/>. The ball is
        /// <paramref name="radius"/> metres wide each way and its middle stands <paramref name="to"/> from the light.
        /// </summary>
        public static int FacesOf(Vector3 to, float radius)
        {
            int faces = 0;
            float slack = radius * Mathf.Sqrt(2f);   // the sides of a picture stand at 45 degrees
            for (int face = 0; face < Faces; face++)
            {
                int axis = face / 2;
                float along = face % 2 == 0 ? to[axis] : -to[axis];
                float aside = Mathf.Max(Mathf.Abs(to[(axis + 1) % 3]), Mathf.Abs(to[(axis + 2) % 3]));
                if (along + slack >= aside) faces |= 1 << face;
            }
            return faces;
        }
    }
}
