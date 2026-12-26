using System.Collections.Generic;
using Gravelight.Combat;
using Gravelight.Core;
using Gravelight.Player;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>
    /// The wizard's fireball in flight: moves straight, bursts on the first thing it touches
    /// (or at the end of its range) and damages everything in the blast.
    /// </summary>
    public sealed class FireballProjectile : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        // The light of its burst: how long it lasts, seconds, how far it reaches, and how far back from what was struck it hangs, metres.
        private const float BurstSeconds = 0.7f, BurstReach = 14f, BurstOff = 1f;
        // The ball of light in the middle of its flames, as a share of the ball that strikes.
        private const float Heart = 0.8f;
        private readonly List<IDamageable> _targets = new List<IDamageable>();

        private FighterController _owner;
        private Vector3 _velocity;
        private float _radius;
        private float _rangeLeft;
        private float _blastRadius;
        private float _damage;
        private Color _color;
        private bool _done;

        /// <summary>The flame picture, or null when the plain ball is shown.</summary>
        public Gravelight.Game.Flipbook Flame { get; private set; }
        /// <summary>The last burst's picture, or null when the plain burst was shown.</summary>
        public static Gravelight.Game.Flipbook LastExplosion { get; private set; }

        /// <summary>Raised when it bursts, with the point and how many targets it hit.</summary>
        public event System.Action<Vector3, int> OnBurst;

        /// <summary>Launches a fireball.</summary>
        public static FireballProjectile Launch(FighterController owner, Vector3 from, Vector3 direction, float speed, float range,
            float radius, float blastRadius, float damage, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Gravelight.Game.RuntimeLit.Apply(go.GetComponent<Renderer>());
            go.name = "Fireball";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = from;
            go.transform.localScale = Vector3.one * radius * 2f;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, color);
            go.GetComponent<Renderer>().SetPropertyBlock(block);
            var p = go.AddComponent<FireballProjectile>();
            p._owner = owner;
            p._velocity = direction.normalized * speed;
            p._radius = radius;
            p._rangeLeft = range;
            p._blastRadius = blastRadius;
            p._damage = damage;
            p._color = color;
            Gravelight.Game.FxLibrary fx = Gravelight.Game.FxLibrary.Instance;
            if (fx != null && fx.Fireball != null)
            {
                // Flames round a white-hot heart in place of the plain ball, and a tail of light along its way.
                go.GetComponent<Renderer>().enabled = false;
                var holder = new GameObject("Flame").transform;
                holder.SetParent(go.transform, false);
                holder.localScale = Vector3.one / (radius * 2f);
                p.Flame = Gravelight.Game.Flipbook.Make(holder, fx.Fireball, fx.FireballColumns, fx.FireballRows, radius * 2f * fx.FireballSize, fx.FireballFramesPerSecond, true);
                Gravelight.Game.SpellGlow.Ball(holder, color, radius * 2f * Heart, Candela(fx.FireballLumens));
            }
            return p;
        }

        private static float Candela(float lumens) =>
            UnityEngine.Rendering.LightUnitUtils.LumenToCandela(lumens, UnityEngine.Rendering.LightUnitUtils.SphereSolidAngle);

        private void Update()
        {
            if (_done) return;
            float step = Mathf.Min(_velocity.magnitude * Time.deltaTime, _rangeLeft);
            Vector3 dir = _velocity.normalized;
            Vector3 from = transform.position;
            bool enemy = Enemies.EnemyHits.FirstAlong(from, from + dir * step, _radius, out _, out float along);
            float enemyDistance = enemy ? along * step : float.MaxValue;
            bool wall = Physics.SphereCast(from, _radius, dir, out RaycastHit hit, step, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                        && !hit.collider.transform.IsChildOf(_owner.transform)
                        && hit.collider.GetComponentInParent<Enemies.BanditAI>() == null;
            if (wall && hit.distance < enemyDistance)
            {
                Burst(from + dir * hit.distance);
                return;
            }
            if (enemy)
            {
                Burst(from + dir * enemyDistance);
                return;
            }
            transform.position += dir * step;
            _rangeLeft -= step;
            if (_rangeLeft <= 0f) Burst(transform.position);
        }

        private void Burst(Vector3 point)
        {
            _done = true;
            SkillTargets.Gather(point, _blastRadius, _owner, _targets);
            foreach (IDamageable t in _targets) t.ReceiveHit(new Hit(_damage, point, _owner.gameObject, DamageKind.Fire));
            Gravelight.Game.FxLibrary fx = Gravelight.Game.FxLibrary.Instance;
            if (fx != null && fx.Explosion != null)
            {
                var holder = new GameObject("FireballBurst").transform;
                holder.position = point;
                LastExplosion = Gravelight.Game.Flipbook.Make(holder, fx.Explosion, fx.ExplosionColumns, fx.ExplosionRows, _blastRadius * 2f * fx.ExplosionSize, fx.ExplosionFramesPerSecond, false);
                LastExplosion.Fill(_blastRadius, Enemies.BloodFx.FloorUnder(point));
                if (fx.ExplosionLumens > 0f) Gravelight.Game.SpellGlow.Gleam(point - _velocity.normalized * BurstOff, _color, Candela(fx.ExplosionLumens), BurstSeconds, BurstReach);
                Destroy(holder.gameObject, fx.ExplosionColumns * fx.ExplosionRows / fx.ExplosionFramesPerSecond + 0.2f);
            }
            else SpellFx.Burst(point, _blastRadius, _color, 0.25f);
            OnBurst?.Invoke(point, _targets.Count);
            Destroy(gameObject);
        }
    }
}
