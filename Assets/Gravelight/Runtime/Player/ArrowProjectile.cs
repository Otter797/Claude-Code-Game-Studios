using Gravelight.Combat;
using Gravelight.Core;
using Gravelight.Enemies;
using UnityEngine;

namespace Gravelight.Player
{
    /// <summary>
    /// An arrow in flight: falls under gravity, damages the first thing it hits that can be
    /// damaged, and sticks in walls for a while.
    /// </summary>
    public sealed class ArrowProjectile : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private const float HitRadius = 0.1f;

        private FighterController _owner;
        private Vector3 _velocity;
        private float _gravity;
        private float _damage;
        private float _life;
        private float _stuckLife;
        private bool _stuck;

        /// <summary>Raised on hitting something that can be damaged, with the result.</summary>
        public event System.Action<IDamageable, DamageResult> OnHit;

        /// <summary>Looses an arrow.</summary>
        public static ArrowProjectile Loose(FighterController owner, Vector3 from, Vector3 velocity, float damage, float gravity,
            float lifetime, float stuckLifetime, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Arrow";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = from;
            go.transform.localScale = new Vector3(0.03f, 0.03f, 0.75f);
            go.transform.rotation = Quaternion.LookRotation(velocity);
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, color);
            go.GetComponent<Renderer>().SetPropertyBlock(block);
            var arrow = go.AddComponent<ArrowProjectile>();
            arrow._owner = owner;
            arrow._velocity = velocity;
            arrow._gravity = gravity;
            arrow._damage = damage;
            arrow._life = lifetime;
            arrow._stuckLife = stuckLifetime;
            return arrow;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_stuck)
            {
                _stuckLife -= dt;
                if (_stuckLife <= 0f) Destroy(gameObject);
                return;
            }

            _life -= dt;
            if (_life <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            _velocity += Vector3.down * (_gravity * dt);
            Vector3 step = _velocity * dt;
            float distance = step.magnitude;
            if (distance > 0f)
            {
                Vector3 from = transform.position;
                // Enemies: exact test against their bodies. Walls: physics.
                bool enemy = EnemyHits.FirstAlong(from, from + step, HitRadius, out BanditAI bandit, out float along);
                float enemyDistance = enemy ? along * distance : float.MaxValue;
                bool wall = Physics.SphereCast(from, HitRadius, step / distance, out RaycastHit hit, distance,
                                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                            && (_owner == null || !hit.collider.transform.IsChildOf(_owner.transform))
                            && hit.collider.GetComponentInParent<BanditAI>() == null;
                if (wall && hit.distance < enemyDistance)
                {
                    transform.position = from + step / distance * hit.distance;
                    _stuck = true;
                    return;
                }
                if (enemy)
                {
                    float damage = _damage * (_owner != null ? _owner.Modifiers.DamageDealt : 1f);
                    DamageResult result = bandit.ReceiveHit(new Hit(damage, _owner != null ? _owner.transform.position : from,
                        _owner != null ? _owner.gameObject : null));
                    OnHit?.Invoke(bandit, result);
                    Destroy(gameObject);
                    return;
                }
            }

            transform.position += step;
            if (_velocity.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(_velocity);
        }
    }
}
