using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// Hides a dense prop's renderers when the camera is far away (photo-scanned models can have
    /// hundreds of thousands of triangles). Checks a few times a second, not every frame.
    /// </summary>
    public sealed class DistanceCull : MonoBehaviour
    {
        private const float CheckInterval = 0.25f;

        [SerializeField] private float _distance = 14f;
        private Renderer[] _renderers;
        private float _timer;
        private bool _visible = true;
        private Transform _camera;

        /// <summary>Sets how far away the prop stays visible, metres.</summary>
        public void Configure(float distance) => _distance = distance;

        private void Awake() => _renderers = GetComponentsInChildren<Renderer>(true);

        private void Update()
        {
            _timer -= Time.unscaledDeltaTime;
            if (_timer > 0f) return;
            _timer = CheckInterval;
            if (_camera == null)
            {
                Camera main = Camera.main;
                if (main == null) return;
                _camera = main.transform;
            }
            bool visible = (_camera.position - transform.position).sqrMagnitude <= _distance * _distance;
            if (visible == _visible) return;
            _visible = visible;
            for (int i = 0; i < _renderers.Length; i++)
                if (_renderers[i] != null) _renderers[i].enabled = visible;
        }
    }
}
