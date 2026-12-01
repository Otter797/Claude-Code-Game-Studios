using System.Collections.Generic;
using Gravelight.Enemies;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>The ranger's Volley in the air: waves of arrows wounding every enemy in the circle (no stagger).</summary>
    public sealed class VolleyRain : MonoBehaviour
    {
        private static readonly Color ArrowColor = new Color(0.45f, 0.35f, 0.22f);
        private readonly List<BanditAI> _inArea = new List<BanditAI>();

        private float _radius;
        private float _damage;
        private int _wavesLeft;
        private float _interval;
        private float _timer;

        /// <summary>Total damage dealt so far (for tests).</summary>
        public float DamageDealt { get; private set; }

        /// <summary>Starts a volley on the floor at <paramref name="centre"/>.</summary>
        public static VolleyRain Begin(Vector3 centre, float radius, float delay, int waves, float interval, float damagePerWave)
        {
            var rain = new GameObject("VolleyRain").AddComponent<VolleyRain>();
            rain.transform.position = centre;
            rain._radius = radius;
            rain._damage = damagePerWave;
            rain._wavesLeft = waves;
            rain._interval = interval;
            rain._timer = delay;
            return rain;
        }

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = _interval;

            Vector3 c = transform.position;
            for (int i = 0; i < 6; i++)
            {
                Vector2 o = Random.insideUnitCircle * _radius;
                Vector3 ground = c + new Vector3(o.x, 0.05f, o.y);
                SpellFx.Bolt(ground + new Vector3(0.6f, 3f, 0.6f), ground, ArrowColor, 0.15f);
            }

            _inArea.Clear();
            float sqr = _radius * _radius;
            foreach (BanditAI b in BanditAI.Living)
            {
                Vector3 d = b.transform.position - c;
                d.y = 0f;
                if (d.sqrMagnitude <= sqr) _inArea.Add(b);
            }
            foreach (BanditAI b in _inArea)
            {
                b.Wound(_damage, c + Vector3.up * 5f);
                DamageDealt += _damage;
            }

            if (--_wavesLeft <= 0) Destroy(gameObject);
        }
    }
}
