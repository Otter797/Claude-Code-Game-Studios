using Gravelight.Combat;
using Gravelight.Core;
using Gravelight.Player;
using UnityEngine;

namespace Gravelight.Enemies
{
    /// <summary>
    /// A cultist's bolt: flies straight at where the player was, hurts the player on contact
    /// (it can be blocked from the front, or dodged through) and fizzles on walls.
    /// </summary>
    public sealed class EnemyBolt : MonoBehaviour
    {
        private const float Radius = 0.18f;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private FighterController _target;
        private GameObject _caster;
        private Vector3 _origin;
        private Vector3 _velocity;
        private float _damage;
        private float _life = 3f;

        /// <summary>Raised with the launch point whenever a cultist casts (for sound). Main thread only.</summary>
        public static event System.Action<Vector3> Launched;

        /// <summary>True once it hit the player.</summary>
        public bool HitPlayer { get; private set; }

        /// <summary>Launches a bolt from <paramref name="from"/> toward <paramref name="aim"/>.</summary>
        public static EnemyBolt Launch(GameObject caster, FighterController target, Vector3 from, Vector3 aim, float speed, float damage, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "EnemyBolt";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = from;
            go.transform.localScale = Vector3.one * Radius * 2f;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, color);
            go.GetComponent<Renderer>().SetPropertyBlock(block);
            var bolt = go.AddComponent<EnemyBolt>();
            bolt._caster = caster;
            bolt._target = target;
            bolt._origin = from;
            bolt._velocity = (aim - from).normalized * speed;
            bolt._damage = damage;
            Launched?.Invoke(from);
            return bolt;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _life -= dt;
            if (_life <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            Vector3 from = transform.position;
            Vector3 to = from + _velocity * dt;
            if (_target != null && !_target.IsDead)
            {
                Vector3 p = _target.transform.position;
                var cc = _target.GetComponent<CharacterController>();
                float height = cc != null ? cc.height : 1.8f;
                if (SegmentMath.SweepHitsUprightCapsule(from.x, from.y, from.z, to.x, to.y, to.z, Radius, p.x, p.y, p.z, height, 0.35f, out _))
                {
                    _target.ReceiveHit(new Hit(_damage, _origin, _caster, DamageKind.Lightning));
                    HitPlayer = true;
                    Destroy(gameObject);
                    return;
                }
            }
            Vector3 step = to - from;
            if (Physics.SphereCast(from, Radius, step.normalized, out RaycastHit hit, step.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && hit.collider.GetComponentInParent<BanditAI>() == null && hit.collider.GetComponentInParent<FighterController>() == null)
            {
                Destroy(gameObject);
                return;
            }
            transform.position = to;
        }
    }
}
