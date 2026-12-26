using System.Collections.Generic;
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
        private static readonly int GltfBaseColorId = Shader.PropertyToID("baseColorFactor");

        private FighterController _owner;
        private RangerSkillsConfig _config;
        private ManorNavigator _navigator;
        private readonly WalkWay _way = new WalkWay();
        private CharacterController _controller;
        private float _life;
        private float _biteTimer;
        private float _fall;
        private Animation _animation;
        private string _idle, _run, _bite, _playing;
        private float _biteAnim;

        private static readonly List<WolfCompanion> AllOut = new List<WolfCompanion>();

        /// <summary>Every wolf that is out.</summary>
        public static IReadOnlyList<WolfCompanion> Out => AllOut;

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

            var wolf = go.AddComponent<WolfCompanion>();
            if (config.WolfModel != null)
            {
                // The real wolf, smaller than the hounds and tinted warm so it reads as a friend.
                GameObject model = ModelFit.Place(config.WolfModel, go.transform, ModelFit.Measure.LongestHorizontal, config.WolfModelLength, 0f, keepAnimation: true);
                ModelFit.Swap(model, config.WolfModelSwaps);
                var tint = new MaterialPropertyBlock();
                tint.SetColor(GltfBaseColorId, config.WolfModelTint);
                foreach (Renderer r in model.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(tint);
                wolf._animation = model.GetComponentInChildren<Animation>();
                if (wolf._animation != null)
                {
                    wolf._animation.playAutomatically = false;
                    wolf._idle = wolf.Find(config.WolfIdleClip, WrapMode.Loop);
                    wolf._run = wolf.Find(config.WolfRunClip, WrapMode.Loop);
                    wolf._bite = wolf.Find(config.WolfBiteClip, WrapMode.ClampForever);
                }
            }
            else
            {
                var block = new MaterialPropertyBlock();
                block.SetColor(BaseColorId, config.WolfColor);
                Part(go.transform, PrimitiveType.Capsule, new Vector3(0f, 0.5f, 0f), new Vector3(0.45f, 0.5f, 0.45f), Quaternion.Euler(90f, 0f, 0f), block);
                Part(go.transform, PrimitiveType.Cube, new Vector3(0f, 0.7f, 0.55f), new Vector3(0.25f, 0.25f, 0.35f), Quaternion.identity, block);
            }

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
            Gravelight.Game.RuntimeLit.Apply(p.GetComponent<Renderer>());
            Destroy(p.GetComponent<Collider>());
            p.transform.SetParent(parent, false);
            p.transform.localPosition = pos;
            p.transform.localScale = scale;
            p.transform.localRotation = rot;
            p.GetComponent<Renderer>().SetPropertyBlock(block);
        }

        private void OnEnable() => AllOut.Add(this);
        private void OnDisable() => AllOut.Remove(this);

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
                if (_navigator != null) way = _navigator.Walk(_way, transform.position, goal, dt, out _, out _);
                Vector3 dir = way - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.0001f) velocity = dir.normalized * _config.WolfSpeed;
            }
            // Its nose goes first: toward the goal, or along the way round something.
            Vector3 nose = velocity.sqrMagnitude > 0.01f ? velocity : to;
            if (nose.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(nose), 720f * dt);

            if (Target != null && to.magnitude <= _config.WolfBiteRange && _biteTimer <= 0f)
            {
                Target.Wound(_config.WolfBiteDamage * _owner.Modifiers.DamageDealt, transform.position);
                Bites++;
                _biteTimer = _config.WolfBiteInterval;
                _biteAnim = 0.6f;
                _playing = null;   // restart the bite even if it was the last clip
            }
            Animate(velocity.magnitude, dt);

            Footing.Move(_controller, velocity, ref _fall, -20f, dt);
        }

        private string Find(string suffix, WrapMode wrap)
        {
            if (string.IsNullOrEmpty(suffix)) return null;
            foreach (AnimationState s in _animation)
            {
                if (!s.name.EndsWith(suffix)) continue;
                s.wrapMode = wrap;
                return s.name;
            }
            return null;
        }

        // Idle, run or bite on the model (no-op for the greybox wolf).
        private void Animate(float speed, float dt)
        {
            if (_animation == null) return;
            _biteAnim -= dt;
            string clip = _biteAnim > 0f && _bite != null ? _bite : speed > 0.5f ? _run : _idle;
            if (clip == null || clip == _playing) return;
            _playing = clip;
            _animation[clip].time = 0f;
            _animation.CrossFade(clip, 0.12f);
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
