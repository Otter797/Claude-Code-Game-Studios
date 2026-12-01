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
        private readonly List<IDamageable> _targets = new List<IDamageable>();

        private FighterController _owner;
        private Vector3 _velocity;
        private float _radius;
        private float _rangeLeft;
        private float _blastRadius;
        private float _damage;
        private Color _color;
        private bool _done;

        /// <summary>Raised when it bursts, with the point and how many targets it hit.</summary>
        public event System.Action<Vector3, int> OnBurst;

        /// <summary>Launches a fireball.</summary>
        public static FireballProjectile Launch(FighterController owner, Vector3 from, Vector3 direction, float speed, float range,
            float radius, float blastRadius, float damage, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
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
            return p;
        }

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
            SpellFx.Burst(point, _blastRadius, _color, 0.25f);
            OnBurst?.Invoke(point, _targets.Count);
            Destroy(gameObject);
        }
    }
}
