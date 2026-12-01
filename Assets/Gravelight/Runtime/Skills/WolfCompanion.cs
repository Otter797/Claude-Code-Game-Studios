using Gravelight.Config;
using Gravelight.Enemies;
using Gravelight.Game;
using Gravelight.Player;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>
    /// The ranger's wolf: runs to the nearest enemy near the ranger and bites it (wounds, no stagger);
    /// with nothing to hunt it follows the ranger. Enemies ignore it. Leaves when its time is up.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class WolfCompanion : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private FighterController _owner;
        private RangerSkillsConfig _config;
        private ManorNavigator _navigator;
        private CharacterController _controller;
        private float _life;
        private float _biteTimer;
        private float _fall;

        /// <summary>Bites landed (for tests and the demo).</summary>
        public int Bites { get; private set; }
        /// <summary>The bandit it is after, or null.</summary>
        public BanditAI Target { get; private set; }

        /// <summary>Summons a wolf beside <paramref name="owner"/>.</summary>
        public static WolfCompanion Summon(FighterController owner, RangerSkillsConfig config)
        {
            var go = new GameObject("Wolf");
            go.transform.position = owner.transform.position + owner.transform.right * 1.2f;
            var cc = go.AddComponent<CharacterController>();
            cc.radius = 0.3f;
            cc.height = 0.9f;
            cc.center = new Vector3(0f, 0.45f, 0f);
            cc.minMoveDistance = 0f;
            cc.enabled = false;   // rebuild the capsule from the size just set
            cc.enabled = true;

            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, config.WolfColor);
            Part(go.transform, PrimitiveType.Capsule, new Vector3(0f, 0.5f, 0f), new Vector3(0.45f, 0.5f, 0.45f), Quaternion.Euler(90f, 0f, 0f), block);
            Part(go.transform, PrimitiveType.Cube, new Vector3(0f, 0.7f, 0.55f), new Vector3(0.25f, 0.25f, 0.35f), Quaternion.identity, block);

            var wolf = go.AddComponent<WolfCompanion>();
            wolf._owner = owner;
            wolf._config = config;
            wolf._controller = cc;
            wolf._life = config.WolfDuration;
            wolf._navigator = FindFirstObjectByType<ManorNavigator>();
            return wolf;
        }

        private static void Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Quaternion rot, MaterialPropertyBlock block)
        {
            GameObject p = GameObject.CreatePrimitive(type);
            Destroy(p.GetComponent<Collider>());
            p.transform.SetParent(parent, false);
            p.transform.localPosition = pos;
            p.transform.localScale = scale;
            p.transform.localRotation = rot;
            p.GetComponent<Renderer>().SetPropertyBlock(block);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _life -= dt;
            if (_life <= 0f || _owner == null || _owner.IsDead)
            {
                Destroy(gameObject);
                return;
            }
            _biteTimer -= dt;

            Target = FindPrey();
            Vector3 goal = Target != null ? Target.transform.position : _owner.transform.position;
            float stopAt = Target != null ? _config.WolfBiteRange * 0.8f : 2.5f;
            Vector3 to = goal - transform.position;
            to.y = 0f;

            Vector3 velocity = Vector3.zero;
            if (to.magnitude > stopAt)
            {
                Vector3 way = goal;
                if (_navigator != null) way = _navigator.Steer(transform.position, goal, out _);
                Vector3 dir = way - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.0001f) velocity = dir.normalized * _config.WolfSpeed;
            }
            if (to.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 720f * dt);

            if (Target != null && to.magnitude <= _config.WolfBiteRange && _biteTimer <= 0f)
            {
                Target.Wound(_config.WolfBiteDamage * _owner.Modifiers.DamageDealt, transform.position);
                Bites++;
                _biteTimer = _config.WolfBiteInterval;
            }

            if (_controller.isGrounded && _fall < 0f) _fall = -2f;
            _fall -= 20f * dt;
            _controller.Move((velocity + Vector3.up * _fall) * dt);
        }

        private BanditAI FindPrey()
        {
            BanditAI best = null;
            float bestSqr = _config.WolfHuntRadius * _config.WolfHuntRadius;
            Vector3 home = _owner.transform.position;
            foreach (BanditAI b in BanditAI.Living)
            {
                float sqr = (b.transform.position - home).sqrMagnitude;
                if (sqr > bestSqr || (!b.IsAware && sqr > 36f)) continue;
                bestSqr = sqr;
                best = b;
            }
            return best;
        }
    }
}
