using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>Makes a torch's light breathe and gutter with smooth noise, each torch out of step with the rest.</summary>
    [RequireComponent(typeof(Light))]
    public sealed class TorchFlicker : MonoBehaviour
    {
        [SerializeField] private float _baseIntensity = 900f;
        [SerializeField] private float _amount = 0.22f;
        [SerializeField] private float _speed = 7f;
        [SerializeField] private float _seed;
        [SerializeField] private bool _crackles = true;
        private Light _light;

        /// <summary>True for a burning torch, which plays the fire loop; candles and lanterns flicker silently.</summary>
        public bool Crackles => _crackles;

        /// <summary>Sets the steady intensity, how much and how fast it flickers, and whether it plays the fire loop.</summary>
        public void Configure(float baseIntensity, float amount, float speed, float seed, bool crackles = true)
        {
            _baseIntensity = baseIntensity;
            _amount = amount;
            _speed = speed;
            _seed = seed;
            _crackles = crackles;
        }

        private void Awake() => _light = GetComponent<Light>();

        private void Update()
        {
            float t = FlameTime.Now * _speed;
            // Two octaves: a slow breath plus a quick gutter.
            float n = Mathf.PerlinNoise(_seed, t * 0.35f) * 0.65f + Mathf.PerlinNoise(_seed + 17.3f, t) * 0.35f;
            _light.intensity = _baseIntensity * (1f + (n - 0.5f) * 2f * _amount);
        }
    }
}
