using System.Collections.Generic;
using Gravelight.Enemies;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>The ranger's Volley in the air: waves of arrows wounding every enemy in the circle (no stagger).</summary>
    public sealed class VolleyRain : MonoBehaviour
    {
        private static readonly Color ArrowColor = new Color(0.45f, 0.35f, 0.22f);
        private const int PerWave = 6;
        // The arrows come from the archer's side: how far they lean, as a share of their height, and how much each differs.
        private const float Lean = 0.38f, Scatter = 0.08f;
        // The arrows of a wave set out this long before it wounds, and all land within so long after the first, seconds.
        private const float Ahead = 0.45f, Spread = 0.25f;
        private readonly List<BanditAI> _inArea = new List<BanditAI>();

        private float _radius;
        private float _damage;
        private int _wavesLeft;
        private float _interval;
        private float _timer;
        private bool _onTheirWay;
        private Vector3 _lean;

        /// <summary>Total damage dealt so far (for tests).</summary>
        public float DamageDealt { get; private set; }

        /// <summary>Starts a volley on the floor at <paramref name="centre"/>, shot from <paramref name="archer"/>.</summary>
        public static VolleyRain Begin(Vector3 centre, float radius, float delay, int waves, float interval, float damagePerWave, Vector3 archer)
        {
            var rain = new GameObject("VolleyRain").AddComponent<VolleyRain>();
            rain.transform.position = centre;
            rain._radius = radius;
            rain._damage = damagePerWave;
            rain._wavesLeft = waves;
            rain._interval = interval;
            rain._timer = delay;
            Vector3 back = Vector3.ProjectOnPlane(archer - centre, Vector3.up);
            rain._lean = back.normalized * Lean;
            return rain;
        }

        private void Update()
        {
            _timer -= Time.deltaTime;
            Vector3 c = transform.position;
            if (_timer <= Ahead && !_onTheirWay)
            {
                _onTheirWay = true;
                Shoot(c);
            }
            if (_timer > 0f) return;
            _timer = _interval;
            _onTheirWay = false;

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

        // The next wave's arrows: the first lands as it wounds, the others right after.
        private void Shoot(Vector3 centre)
        {
            for (int i = 0; i < PerWave; i++)
            {
                Vector2 o = Random.insideUnitCircle * _radius, turn = Random.insideUnitCircle * Scatter;
                Vector3 ground = centre + new Vector3(o.x, 0f, o.y), from = Vector3.up + _lean + new Vector3(turn.x, 0f, turn.y);
                if (!FallingArrow.Drop(ground, from, Mathf.Max(0f, _timer) + i * Spread / PerWave)) SpellFx.Bolt(ground + from * 3f, ground, ArrowColor, 0.15f);
            }
        }
    }
}
