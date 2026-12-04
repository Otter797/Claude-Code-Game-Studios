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

        /// <summary>The clip playing now (for tests and evidence).</summary>
        public string Playing => _playing;

        /// <summary>
        /// Puts <paramref name="config"/>'s model under <paramref name="enemy"/>, sized and grounded,
        /// and hides the greybox renderers passed in. Returns null when the config has no model.
        /// </summary>
        public static EnemyModel Attach(BanditAI enemy, BanditConfig config, Renderer[] greybox)
        {
            if (config.Model == null) return null;
            GameObject model = Game.ModelFit.Place(config.Model, enemy.transform, Game.ModelFit.Measure.LongestHorizontal, config.ModelLength, config.ModelYaw,
                measurePart: string.IsNullOrEmpty(config.ModelMeasurePart) ? null : config.ModelMeasurePart, keepAnimation: true);
            foreach (Renderer r in greybox)
                if (r != null) r.enabled = false;

            var em = enemy.gameObject.AddComponent<EnemyModel>();
            em._ai = enemy;
            em._animation = model.GetComponentInChildren<Animation>();
            em._model = model;
            em._greybox = greybox;
            return em;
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
            if (_animation == null || _ai == null || _ai.Config == null) return;
            BanditConfig c = _ai.Config;
            _idle = Find(c.IdleClip, WrapMode.Loop);
            _walk = Find(c.WalkClip, WrapMode.Loop);
            _run = Find(c.RunClip, WrapMode.Loop);
            _attack = Find(c.AttackClip, WrapMode.ClampForever);
            _hit = Find(c.HitClip, WrapMode.ClampForever);
            _death = Find(c.DeathClip, WrapMode.ClampForever);
            _animation.playAutomatically = false;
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

            switch (_ai.CurrentState)
            {
                case BanditAI.State.Dead:
                    Play(_death);
                    break;
                case BanditAI.State.Stagger:
                    Play(_hit);
                    break;
                case BanditAI.State.WindUp:
                case BanditAI.State.Strike:
                case BanditAI.State.Lunge:
                case BanditAI.State.Grab:
                    Play(_attack);
                    break;
                default:
                    float run = _ai.Config != null ? _ai.Config.MoveSpeed * 0.6f : 3f;
                    Play(_speed > run ? _run : _speed > 0.3f ? _walk : _idle);
                    break;
            }
        }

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
