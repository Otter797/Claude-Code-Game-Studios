using Gravelight.Config;
using UnityEngine;

namespace Gravelight.Enemies
{
    /// <summary>
    /// Shows a real model on an enemy (build step 6) in place of its greybox shapes: fits it to the
    /// config's length, stands it on the ground, and plays legacy animation clips that follow the
    /// AI (idle, walk or run by speed, attack on wind-up, hit on stagger, death).
    /// </summary>
    public sealed class EnemyModel : MonoBehaviour
    {
        private const float CrossFade = 0.15f;

        [SerializeField] private BanditAI _ai;
        [SerializeField] private Animation _animation;
        [SerializeField] private GameObject _model;
        [SerializeField] private Renderer[] _greybox;
        private string _idle, _walk, _run, _attack, _hit, _death;
        private string _playing;
        private Vector3 _lastPosition;
        private float _speed;
        private float _standingHeight;
        private bool _dozes;
        private SleepPose _sleeps;

        private BodySkin _skin;
        private Transform[] _skinBones;

        /// <summary>The clip playing now (for tests and evidence).</summary>
        public string Playing => _playing;

        /// <summary>The places of the model's skin and the bones that hold them. False when it has none.</summary>
        public bool TrySkin(out BodySkin skin, out Transform[] bones)
        {
            BodySkin made = _ai != null && _ai.Config != null ? _ai.Config.Skin : null;
            if (made != _skin)
            {
                _skin = made;
                _skinBones = made != null && _model != null && _model.activeSelf ? made.Find(_model.transform) : null;
            }
            skin = _skin;
            bones = _skinBones;
            return bones != null && skin.Places.Length > 0;
        }

        /// <summary>
        /// Puts <paramref name="config"/>'s model under <paramref name="enemy"/>, sized and grounded,
        /// and hides the greybox renderers passed in. Returns null when the config has no model.
        /// </summary>
        public static EnemyModel Attach(BanditAI enemy, BanditConfig config, Renderer[] greybox)
        {
            if (config.Model == null) return null;
            GameObject model = Place(config, enemy.transform);
            foreach (Renderer r in greybox)
                if (r != null) r.enabled = false;

            var em = enemy.gameObject.AddComponent<EnemyModel>();
            em._ai = enemy;
            em._animation = model.GetComponentInChildren<Animation>();
            em._model = model;
            em._greybox = greybox;
            return em;
        }

        /// <summary>Stands <paramref name="config"/>'s model under <paramref name="parent"/>: sized, turned, soles on the floor.</summary>
        public static GameObject Place(BanditConfig config, Transform parent)
        {
            // Measure it square to the world: the fit reads world-aligned boxes, and an enemy that spawns
            // turned 45 degrees measured half again too wide and was shrunk (a thief stood 1.0 m tall).
            Quaternion facing = parent.rotation;
            parent.rotation = Quaternion.identity;
            GameObject model = Game.ModelFit.Place(config.Model, parent, Game.ModelFit.Measure.LongestHorizontal, config.ModelLength, config.ModelYaw,
                measurePart: string.IsNullOrEmpty(config.ModelMeasurePart) ? null : config.ModelMeasurePart, keepAnimation: true);
            model.transform.localPosition += Vector3.down * config.ModelSink;
            parent.rotation = facing;
            Game.ModelFit.Swap(model, config.ModelSwaps);
            return model;
        }

        /// <summary>True when any part of the model has lost its mesh (its source file is not in this copy of the project).</summary>
        public static bool MissingMesh(GameObject model)
        {
            foreach (SkinnedMeshRenderer r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r.sharedMesh == null) return true;
            foreach (MeshFilter f in model.GetComponentsInChildren<MeshFilter>(true))
                if (f.sharedMesh == null) return true;
            return false;
        }

        // Some model files may not be shared (see CREDITS.md), so a copy of the project can hold a
        // scene whose enemy has no mesh: show the greybox shapes again rather than nothing.
        private void Awake()
        {
            if (_model == null || !MissingMesh(_model)) return;
            _model.SetActive(false);
            _animation = null;
            if (_greybox != null)
                foreach (Renderer r in _greybox)
                    if (r != null) r.enabled = true;
        }

        private void Start()
        {
            _lastPosition = transform.position;
            if (_model != null) _standingHeight = _model.transform.localPosition.y;
            if (_animation == null || _ai == null || _ai.Config == null) return;
            BanditConfig c = _ai.Config;
            _idle = Find(c.IdleClip, WrapMode.Loop);
            _walk = Find(c.WalkClip, WrapMode.Loop);
            _run = Find(c.RunClip, WrapMode.Loop);
            _attack = Find(c.AttackClip, WrapMode.ClampForever);
            _hit = Find(c.HitClip, WrapMode.ClampForever);
            _death = Find(c.DeathClip, WrapMode.ClampForever);
            _animation.playAutomatically = false;
            // A body far away or out of view must still be posed when it comes into view: culled, it stood in its T-pose.
            _animation.cullingType = AnimationCullingType.AlwaysAnimate;
            Play(_idle, 0f);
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

        private void Update()
        {
            if (_animation == null) return;
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector3 moved = transform.position - _lastPosition;
            moved.y = 0f;
            _lastPosition = transform.position;
            _speed = Mathf.Lerp(_speed, moved.magnitude / dt, 1f - Mathf.Exp(-10f * dt));

            // A clip asked for while the model was inactive never started (the sleeping smuggler stood
            // in its T-pose): ask again.
            if (_playing != null && !_animation.isPlaying) _playing = null;

            switch (_ai.CurrentState)
            {
                case BanditAI.State.Dead:
                    Play(_death);
                    Settle();
                    break;
                case BanditAI.State.Stagger:
                    Play(_hit);
                    break;
                case BanditAI.State.WindUp:
                case BanditAI.State.Strike:
                case BanditAI.State.Lunge:
                case BanditAI.State.Grab:
                    Play(AttackClip());
                    break;
                default:
                    float run = _ai.Config != null ? _ai.Config.MoveSpeed * 0.6f : 3f;
                    Play(_speed > run ? _run : _speed > 0.3f ? _walk : _idle);
                    break;
            }
            Doze();
        }

        // Asleep on their feet they only nod: the idle clip goes slowly to and fro in a calm stretch of it. Woken, they go on from there.
        private void Doze()
        {
            if (_idle == null || _ai.Config == null) return;
            AnimationState idle = _animation[_idle];
            Vector2 calm = _ai.Config.SleepStretch;
            bool dozes = _ai.IsAsleep && _playing == _idle && calm.y > calm.x && calm.y <= idle.length;
            if (dozes) idle.time = Mathf.Lerp(calm.x, calm.y, 0.5f - 0.5f * Mathf.Cos(Time.time * 2f * Mathf.PI / _ai.Config.SleepNod));
            if (dozes != _dozes) idle.speed = dozes ? 0f : 1f;
            _dozes = dozes;
        }

        // Someone who sleeps on their feet does not stand as if to fight.
        private void LateUpdate()
        {
            if (_ai == null || _animation == null || _model == null) return;
            bool asleep = _ai.IsAsleep;
            if (_sleeps == null && !asleep) return;
            _sleeps ??= new SleepPose(_ai.transform, _model.transform);
            _sleeps.Stand(asleep, Time.deltaTime);
        }

        // The death clips were made for another body, so this one ends partly under the floor: lift it
        // as it falls, by the amount measured when the model was built, so it comes to rest on the floor.
        private void Settle()
        {
            float rise = _ai.Config != null ? _ai.Config.ModelDeathRise : 0f;
            if (rise <= 0f || _death == null || _model == null) return;
            AnimationState state = _animation[_death];
            float done = state != null && state.length > 0f ? Mathf.Clamp01(state.time / state.length) : 1f;
            Vector3 p = _model.transform.localPosition;
            p.y = _standingHeight + rise * Mathf.SmoothStep(0f, 1f, done);
            _model.transform.localPosition = p;
        }

        // The attack's own clip (a thief's stab or twin stab) when the model has it, else the config's.
        private string AttackClip()
        {
            EnemyAttack attack = _ai.CurrentAttack;
            string own = attack.Clip;
            if (string.IsNullOrEmpty(own)) return _attack;
            if (!_ownClips.TryGetValue(own, out string found)) _ownClips[own] = found = Find(own, WrapMode.ClampForever);
            if (found == null) return _attack;
            _animation[found].speed = StrikeSpeed(attack.ClipStrikeTime, attack.Windup);
            return found;
        }

        /// <summary>
        /// How fast to play an attack clip so the moment its blow lands (<paramref name="strikeTime"/>
        /// seconds in) meets the end of a <paramref name="windup"/>: a 0.7 s thrust on a 0.35 s windup plays
        /// at double speed. 1 when either is unknown; held between 0.5 and 4 so it never looks broken.
        /// </summary>
        public static float StrikeSpeed(float strikeTime, float windup)
            => strikeTime <= 0f || windup <= 0f ? 1f : Mathf.Clamp(strikeTime / windup, 0.5f, 4f);

        private readonly System.Collections.Generic.Dictionary<string, string> _ownClips = new System.Collections.Generic.Dictionary<string, string>();

        private void Play(string clip, float fade = CrossFade)
        {
            if (clip == null || clip == _playing) return;
            _playing = clip;
            if (fade <= 0f) _animation.Play(clip);
            else
            {
                _animation[clip].time = 0f;
                _animation.CrossFade(clip, fade);
            }
        }
    }
}
