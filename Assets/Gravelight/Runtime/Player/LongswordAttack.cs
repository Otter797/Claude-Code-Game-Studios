using System;
using System.Collections.Generic;
using Gravelight.Combat;
using Gravelight.Config;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Player
{
    /// <summary>
    /// The fighter's longsword: a buffered 3-step LMB combo with windup, active and
    /// recovery phases. Hits are a sphere-and-arc scan from the eyes during the active
    /// window, each target hit at most once per swing. Also animates the placeholder
    /// first-person sword (idle, block, swing poses) until real arms arrive.
    /// </summary>
    public sealed class LongswordAttack : MonoBehaviour
    {
        private enum Phase { Idle, Windup, Active, Recovery }

        private struct Pose
        {
            public Vector3 Position;
            public Quaternion Rotation;
            public Pose(Vector3 p, Vector3 euler) { Position = p; Rotation = Quaternion.Euler(euler); }
        }

        private static readonly Pose IdlePose = new Pose(new Vector3(0.32f, -0.38f, 0.55f), new Vector3(35f, 0f, -15f));
        private static readonly Pose BlockPose = new Pose(new Vector3(0.05f, -0.12f, 0.55f), new Vector3(10f, 0f, 82f));

        [SerializeField] private LongswordConfig _config;
        [SerializeField] private FighterController _owner;
        [SerializeField] private Transform _viewModel;

        private readonly HashSet<IDamageable> _hitThisSwing = new HashSet<IDamageable>();
        private readonly Collider[] _overlap = new Collider[32];
        private ComboModel _combo;
        private Phase _phase;
        private float _phaseTime;
        private float _bufferTimer;
        private int _step;
        private bool _initialized;

        /// <summary>Raised when a swing starts, with its combo step (0-based).</summary>
        public event Action<int> OnSwingStarted;

        /// <summary>Raised for each target a swing hits.</summary>
        public event Action<IDamageable, DamageResult> OnHitLanded;

        /// <summary>No swing in progress.</summary>
        public bool IsIdle => _phase == Phase.Idle;
        /// <summary>The blade is in its damaging window.</summary>
        public bool IsActive => _phase == Phase.Active;
        /// <summary>A dodge may cancel the swing (anything but the active window).</summary>
        public bool CanBeInterruptedByDodge => _phase != Phase.Active;
        /// <summary>Combo step of the current or last swing (0-based).</summary>
        public int CurrentStep => _step;

        /// <summary>Wires dependencies (used by ArenaBuilder).</summary>
        public void Configure(LongswordConfig config, FighterController owner, Transform viewModel)
        {
            _config = config;
            _owner = owner;
            _viewModel = viewModel;
            if (Application.isPlaying) Initialize();
        }

        /// <summary>The weapon tuning in use.</summary>
        public LongswordConfig Weapon => _config;

        /// <summary>Changes the melee weapon (class change): daggers, staff, longsword.</summary>
        public void SetWeapon(LongswordConfig config)
        {
            if (config == null) return;
            Cancel();
            _config = config;
            _initialized = false;
            if (Application.isPlaying) Initialize();
        }

        /// <summary>Buffers an attack request for InputBufferTime seconds.</summary>
        public void RequestAttack()
        {
            if (_initialized) _bufferTimer = _config.InputBufferTime;
        }

        /// <summary>Interrupts the swing and breaks the combo (hit, guard break, dodge, death).</summary>
        public void Cancel()
        {
            _phase = Phase.Idle;
            _phaseTime = 0f;
            _bufferTimer = 0f;
            _combo?.Reset();
        }

        private void Awake()
        {
            if (_config != null) Initialize();
        }

        private void Initialize()
        {
            if (_initialized || _config == null || _owner == null || _config.Steps == null || _config.Steps.Length == 0) return;
            _combo = new ComboModel(_config.Steps.Length, _config.ComboWindow);
            _initialized = true;
        }

        private void Update()
        {
            if (!_initialized || _owner.Stamina == null) return;
            float dt = Time.deltaTime;
            _bufferTimer -= dt;
            _phaseTime += dt;

            if (_owner.IsDead)
            {
                _phase = Phase.Idle;
                UpdatePose(dt);
                return;
            }

            SwingStep s = _config.Steps[_step];
            switch (_phase)
            {
                case Phase.Windup:
                    if (_phaseTime >= s.Windup) Enter(Phase.Active);
                    break;
                case Phase.Active:
                    ScanForHits(s);
                    if (_phaseTime >= s.Active) Enter(Phase.Recovery);
                    break;
                case Phase.Recovery:
                    if (_phaseTime >= s.Recovery)
                    {
                        _combo.EndAttack(Time.time);
                        Enter(Phase.Idle);
                    }
                    else if (_bufferTimer > 0f && _phaseTime >= s.Recovery * _config.RecoveryCancelPoint)
                    {
                        _combo.EndAttack(Time.time);
                        TryStartSwing();
                    }
                    break;
            }

            if (_phase == Phase.Idle && _bufferTimer > 0f) TryStartSwing();
            UpdatePose(dt);
        }

        private void TryStartSwing()
        {
            if (!_owner.CanAttack || !_owner.Stamina.CanStartAction) return;
            int step = _combo.PeekStep(Time.time);
            if (!_owner.Stamina.TrySpend(_config.Steps[step].StaminaCost)) return;
            _combo.BeginAttack(Time.time);
            _step = step;
            _bufferTimer = 0f;
            _hitThisSwing.Clear();
            Enter(Phase.Windup);
            OnSwingStarted?.Invoke(step);
        }

        private void Enter(Phase phase)
        {
            _phase = phase;
            _phaseTime = 0f;
        }

        private void ScanForHits(SwingStep s)
        {
            Vector3 origin = _owner.Eyes.position;
            int count = Physics.OverlapSphereNonAlloc(origin, s.Reach, _overlap, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var target = _overlap[i].GetComponentInParent<IDamageable>();
                if (target == null || ReferenceEquals(target, _owner) || target.IsDead || _hitThisSwing.Contains(target)) continue;

                Vector3 to = _overlap[i].bounds.center - origin;
                to.y = 0f;
                if (to.sqrMagnitude > 0.0001f && Vector3.Angle(_owner.transform.forward, to) > s.ArcDegrees * 0.5f) continue;

                _hitThisSwing.Add(target);
                float damage = s.Damage * _owner.Modifiers.DamageDealt;
                if (target is Component body)
                {
                    // Backstab: how far the attacker is round from where the target faces.
                    Vector3 fromTarget = _owner.transform.position - body.transform.position;
                    fromTarget.y = 0f;
                    if (fromTarget.sqrMagnitude > 0.0001f) damage *= _owner.Modifiers.BackstabFor(Vector3.Angle(body.transform.forward, fromTarget));
                }
                if (_owner.Modifiers.AmbushDamage > 1f && _owner.ConsumeAmbush()) damage *= _owner.Modifiers.AmbushDamage;
                DamageResult result = target.ReceiveHit(new Hit(damage, _owner.transform.position, _owner.gameObject));
                OnHitLanded?.Invoke(target, result);
            }
        }

        private void UpdatePose(float dt)
        {
            if (_viewModel == null) return;
            SwingStep s = _config.Steps[_step];
            Pose windup = WindupPose(s.Direction);
            Pose strike = StrikePose(s.Direction);

            switch (_phase)
            {
                case Phase.Windup:
                    Blend(windup, s.Windup > 0f ? Mathf.Clamp01(_phaseTime / s.Windup) : 1f);
                    break;
                case Phase.Active:
                    float t = Mathf.Clamp01(_phaseTime / s.Active);
                    _viewModel.localPosition = Vector3.Lerp(windup.Position, strike.Position, t);
                    _viewModel.localRotation = Quaternion.Slerp(windup.Rotation, strike.Rotation, t);
                    break;
                default:
                    Pose rest = _owner.IsBlocking ? BlockPose : IdlePose;
                    float k = 1f - Mathf.Exp(-14f * dt);
                    _viewModel.localPosition = Vector3.Lerp(_viewModel.localPosition, rest.Position, k);
                    _viewModel.localRotation = Quaternion.Slerp(_viewModel.localRotation, rest.Rotation, k);
                    break;
            }
        }

        private void Blend(Pose target, float t)
        {
            _viewModel.localPosition = Vector3.Lerp(_viewModel.localPosition, target.Position, t);
            _viewModel.localRotation = Quaternion.Slerp(_viewModel.localRotation, target.Rotation, t);
        }

        private static Pose WindupPose(int direction)
        {
            if (direction == 0) return new Pose(new Vector3(0.2f, 0.12f, 0.3f), new Vector3(-45f, 0f, -5f));
            float side = direction > 0 ? 1f : -1f;
            return new Pose(new Vector3(0.5f * side, -0.08f, 0.4f), new Vector3(15f, 0f, -75f * side));
        }

        private static Pose StrikePose(int direction)
        {
            if (direction == 0) return new Pose(new Vector3(0.05f, -0.45f, 0.6f), new Vector3(100f, 0f, -5f));
            float side = direction > 0 ? 1f : -1f;
            return new Pose(new Vector3(-0.45f * side, -0.3f, 0.5f), new Vector3(80f, 0f, 70f * side));
        }
    }
}
