using System;
using Gravelight.Combat;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Game;
using Gravelight.Player;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Gravelight.Enemies
{
    /// <summary>
    /// Bandit cutthroat melee AI. States: Idle -> Approach -> Circle -> CloseIn -> WindUp
    /// -> Strike -> Recover -> Circle, with Stagger on any hit and Dead at zero health.
    /// Only BanditConfig.MaxSimultaneousAttackers bandits hold an attack token at once;
    /// the rest circle. An aware bandit inside EngageRadius counts toward Overwhelmed.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class BanditAI : MonoBehaviour, IDamageable
    {
        /// <summary>AI states.</summary>
        public enum State { Idle, Approach, Circle, CloseIn, WindUp, Strike, Recover, Stagger, Dead, ReturnHome }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        // Shared buffer for line-of-sight raycasts (main thread only).
        private static readonly RaycastHit[] SightHits = new RaycastHit[16];

        [SerializeField] private BanditConfig _config;
        [SerializeField] private FighterController _target;
        [SerializeField] private Renderer[] _tintRenderers = Array.Empty<Renderer>();
        [SerializeField] private Transform _weaponArm;
        [SerializeField] private Color _baseColor = new Color(0.55f, 0.22f, 0.18f);
        [SerializeField] private Color _telegraphColor = new Color(1f, 0.75f, 0.2f);
        [SerializeField] private ManorNavigator _navigator;
        [SerializeField] private Vector3 _home;
        [SerializeField] private Vector3 _homeForward = Vector3.forward;

        private CharacterController _controller;
        private MaterialPropertyBlock _block;
        private bool _initialized;
        private float _stateTime;
        private float _attackCooldown;
        private float _circleSign = 1f;
        private float _circleFlipTimer;
        private float _verticalVelocity;
        private Vector3 _knockback;
        private bool _struckThisAttack;
        private bool _canSee = true;
        private float _sightTimer;
        private float _unseenTime;
        private Vector3 _lastSeen;

        /// <summary>Raised when the bandit dies.</summary>
        public event Action<BanditAI> OnDied;

        /// <summary>Health pool.</summary>
        public HealthModel Health { get; private set; }
        /// <summary>Current AI state.</summary>
        public State CurrentState { get; private set; }
        /// <summary>Has noticed the player.</summary>
        public bool IsAware { get; private set; }
        /// <summary>Had a clear line of sight to the player at the last check.</summary>
        public bool CanSeeTarget => _canSee;
        /// <summary>Where the bandit stood when placed; it walks back here after losing the player.</summary>
        public Vector3 Home => _home;
        /// <summary>Counted as engaged by the player's registry.</summary>
        public bool IsEngaged => _target != null && _target.Engagement != null && _target.Engagement.Tracker.IsEngaged(this);
        /// <summary>Telegraphing an attack (the player's cue to block or dodge).</summary>
        public bool IsWindingUp => CurrentState == State.WindUp;
        /// <inheritdoc />
        public bool IsDead => Health != null && Health.IsDead;

        /// <summary>Wires dependencies (used by ArenaBuilder in edit and play mode).</summary>
        public void Configure(BanditConfig config, FighterController target, Renderer[] tintRenderers,
            Transform weaponArm, Color baseColor, Color telegraphColor)
        {
            _config = config;
            _target = target;
            _tintRenderers = tintRenderers ?? Array.Empty<Renderer>();
            _weaponArm = weaponArm;
            _baseColor = baseColor;
            _telegraphColor = telegraphColor;
            _home = transform.position;
            _homeForward = transform.forward;
            if (Application.isPlaying) Initialize();
        }

        /// <summary>Uses a room-and-door map to walk through doorways (null = walk straight).</summary>
        public void SetNavigator(ManorNavigator navigator) => _navigator = navigator;

        /// <summary>Makes the bandit aware immediately (spawned mid-fight, or alerted by an ally).</summary>
        public void Alert()
        {
            IsAware = true;
            _unseenTime = 0f;
            // An alert says where the player is; an invisible player gives nothing away.
            if (_target != null && !_target.IsHidden) _lastSeen = _target.transform.position;
            else if (_target != null && _lastSeen == Vector3.zero) _lastSeen = transform.position;
        }

        // Bandits work in groups: the one that notices the player wakes the others nearby.
        private void AlertNearbyAllies()
        {
            if (_config.AllyAlertRadius <= 0f) return;
            float sqrRadius = _config.AllyAlertRadius * _config.AllyAlertRadius;
            Vector3 eye = transform.position + Vector3.up * _config.EyeHeight;
            foreach (BanditAI ally in FindObjectsByType<BanditAI>(FindObjectsSortMode.None))
            {
                if (ally == this || ally.IsDead || ally.IsAware) continue;
                if ((ally.transform.position - transform.position).sqrMagnitude > sqrRadius) continue;
                // A shout does not carry through walls.
                if (_config.RequireLineOfSight && !ClearLine(eye, ally.transform.position + Vector3.up * _config.EyeHeight, ally.transform)) continue;
                ally.Alert();
            }
        }

        private void Awake()
        {
            if (_config != null) Initialize();
        }

        private void Initialize()
        {
            if (_initialized || _config == null) return;
            _controller = GetComponent<CharacterController>();
            _block = new MaterialPropertyBlock();
            Health = new HealthModel(_config.MaxHealth);
            Health.OnDied += HandleDied;
            _attackCooldown = Random.Range(_config.AttackCooldown.x, _config.AttackCooldown.y) * 0.5f;
            _circleSign = Random.value < 0.5f ? -1f : 1f;
            _circleFlipTimer = Random.Range(_config.CircleFlipInterval.x, _config.CircleFlipInterval.y);
            SetTint(0f);
            _initialized = true;
        }

        private void Start()
        {
            if (_target == null) _target = FindFirstObjectByType<FighterController>();
        }

        private void OnDisable() => Registry?.Tracker.Disengage(this);

        private EngagementRegistry Registry => _target != null ? _target.Engagement : null;

        private void Update()
        {
            if (!_initialized || CurrentState == State.Dead) return;
            float dt = Time.deltaTime;
            _stateTime += dt;
            _attackCooldown -= dt;

            if (_target == null || _target.IsDead)
            {
                Registry?.Tracker.Disengage(this);
                if (CurrentState != State.Idle) Enter(State.Idle);
                Move(Vector3.zero, dt);
                return;
            }

            Vector3 toTarget = _target.transform.position - transform.position;
            toTarget.y = 0f;
            float distance = toTarget.magnitude;
            Vector3 dir = distance > 0.001f ? toTarget / distance : transform.forward;

            UpdateSight(dt, distance);
            if (!IsAware && distance <= _config.DetectionRadius && _canSee)
            {
                IsAware = true;
                _unseenTime = 0f;
                AlertNearbyAllies();
            }

            if (IsAware)
            {
                _unseenTime = _canSee ? 0f : _unseenTime + dt;
                if (_canSee) _lastSeen = _target.transform.position;
                bool chasing = CurrentState == State.Approach || CurrentState == State.Circle;
                if (chasing && _config.LoseInterestTime > 0f && _unseenTime >= _config.LoseInterestTime)
                {
                    IsAware = false;
                    Registry?.Tracker.ReleaseAttackToken(this);
                    Enter(State.ReturnHome);
                }
            }
            UpdateEngagement(distance);

            // Chase what it can see; otherwise head for where the player was last seen.
            Vector3 chasePoint = _canSee || !IsAware ? _target.transform.position : _lastSeen;
            Vector3 toChase = chasePoint - transform.position;
            toChase.y = 0f;
            Vector3 moveDir = _canSee || toChase.sqrMagnitude < 0.0001f ? dir : toChase.normalized;
            bool searching = IsAware && !_canSee && toChase.magnitude < _config.SearchStopDistance;

            // Through doorways when the chase point is in another room.
            bool sameRoom = true;
            if (_navigator != null)
            {
                Vector3 way = _navigator.Steer(transform.position, chasePoint, out sameRoom);
                Vector3 toWay = way - transform.position;
                toWay.y = 0f;
                if (!sameRoom && toWay.sqrMagnitude > 0.01f) moveDir = toWay.normalized;
            }

            Vector3 velocity = Vector3.zero;
            switch (CurrentState)
            {
                case State.Idle:
                    if (IsAware) Enter(State.Approach);
                    break;

                case State.ReturnHome:
                    if (IsAware)
                    {
                        Enter(State.Approach);
                        break;
                    }
                    velocity = HomeVelocity(dt);
                    break;

                case State.Approach:
                    Face(moveDir, dt);
                    velocity = searching ? Vector3.zero : moveDir * _config.MoveSpeed;
                    if (_canSee && sameRoom && distance <= _config.PreferredDistance + 0.3f) Enter(State.Circle);
                    break;

                case State.Circle:
                    Face(dir, dt);
                    velocity = CircleVelocity(dir, distance, dt);
                    if (!_canSee || !sameRoom || distance > _config.EngageRadius) Enter(State.Approach);
                    else if (_attackCooldown <= 0f && Registry != null
                             && Registry.Tracker.TryTakeAttackToken(this, _config.MaxSimultaneousAttackers))
                        Enter(State.CloseIn);
                    break;

                case State.CloseIn:
                    Face(dir, dt);
                    velocity = dir * _config.MoveSpeed;
                    if (distance <= _config.AttackRange * 0.9f) Enter(State.WindUp);
                    else if (!_canSee || !sameRoom || _stateTime >= _config.CloseInTimeout) EndAttack();
                    break;

                case State.WindUp:
                    Face(dir, dt);
                    SetTint(_config.AttackWindup > 0f ? Mathf.Clamp01(_stateTime / _config.AttackWindup) : 1f);
                    PoseArm(Mathf.Clamp01(_stateTime / Mathf.Max(0.01f, _config.AttackWindup)) * -110f);
                    if (_stateTime >= _config.AttackWindup)
                    {
                        _struckThisAttack = false;
                        Enter(State.Strike);
                    }
                    break;

                case State.Strike:
                    PoseArm(Mathf.Lerp(-110f, 60f, Mathf.Clamp01(_stateTime / _config.AttackActive)));
                    if (!_struckThisAttack) TryStrike(toTarget, distance);
                    if (_stateTime >= _config.AttackActive)
                    {
                        SetTint(0f);
                        Enter(State.Recover);
                    }
                    break;

                case State.Recover:
                    PoseArm(Mathf.Lerp(60f, 0f, Mathf.Clamp01(_stateTime / Mathf.Max(0.01f, _config.AttackRecovery))));
                    if (_stateTime >= _config.AttackRecovery) EndAttack();
                    break;

                case State.Stagger:
                    if (_stateTime >= _config.StaggerDuration) Enter(State.Circle);
                    break;
            }

            Move(velocity, dt);
        }

        private void UpdateEngagement(float distance)
        {
            var registry = Registry;
            if (registry == null) return;
            if (IsAware && _canSee && distance <= _config.EngageRadius) registry.Tracker.Engage(this);
            else registry.Tracker.Disengage(this);
        }

        private void UpdateSight(float dt, float distance)
        {
            if (_target.IsHidden)
            {
                _canSee = false;
                return;
            }
            if (!_config.RequireLineOfSight)
            {
                _canSee = true;
                _lastSeen = _target.transform.position;
                return;
            }
            _sightTimer -= dt;
            if (_sightTimer > 0f) return;
            _sightTimer = _config.SightCheckInterval;
            // Far beyond any range that matters for an unaware bandit: skip the raycast.
            if (!IsAware && distance > Mathf.Max(_config.DetectionRadius, _config.EngageRadius) + 2f)
            {
                _canSee = false;
                return;
            }
            Vector3 eye = transform.position + Vector3.up * _config.EyeHeight;
            Vector3 targetEye = _target.Eyes != null ? _target.Eyes.position : _target.transform.position + Vector3.up * 1.5f;
            _canSee = ClearLine(eye, targetEye, _target.transform);
            if (_canSee) _lastSeen = _target.transform.position;
        }

        // True when nothing but bandits, this bandit and 'other' lies between the two points.
        private bool ClearLine(Vector3 from, Vector3 to, Transform other)
        {
            Vector3 delta = to - from;
            float length = delta.magnitude;
            if (length < 0.01f) return true;
            int hits = Physics.RaycastNonAlloc(from, delta / length, SightHits, length, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits; i++)
            {
                Collider c = SightHits[i].collider;
                if (c == null) continue;
                Transform t = c.transform;
                if (t.IsChildOf(transform) || (other != null && t.IsChildOf(other))) continue;
                if (c.GetComponentInParent<BanditAI>() != null) continue;
                return false;
            }
            return true;
        }

        private Vector3 HomeVelocity(float dt)
        {
            Vector3 toHome = _home - transform.position;
            toHome.y = 0f;
            if (toHome.magnitude < 0.5f)
            {
                Face(_homeForward, dt);
                if (Vector3.Angle(transform.forward, _homeForward) < 5f) Enter(State.Idle);
                return Vector3.zero;
            }
            Vector3 way = _home;
            if (_navigator != null) way = _navigator.Steer(transform.position, _home, out _);
            Vector3 to = way - transform.position;
            to.y = 0f;
            Vector3 d = to.sqrMagnitude > 0.0001f ? to.normalized : Vector3.zero;
            Face(d, dt);
            return d * (_config.MoveSpeed * _config.ReturnSpeedFactor);
        }

        private Vector3 CircleVelocity(Vector3 dir, float distance, float dt)
        {
            _circleFlipTimer -= dt;
            if (_circleFlipTimer <= 0f)
            {
                _circleSign = -_circleSign;
                _circleFlipTimer = Random.Range(_config.CircleFlipInterval.x, _config.CircleFlipInterval.y);
            }

            Vector3 tangent = Vector3.Cross(Vector3.up, dir) * _circleSign;
            float radial = Mathf.Clamp(distance - _config.PreferredDistance, -1f, 1f);
            return (tangent + dir * radial).normalized * _config.CircleSpeed;
        }

        private void TryStrike(Vector3 toTarget, float distance)
        {
            if (distance > _config.AttackRange + 0.3f) return;
            if (toTarget.sqrMagnitude > 0.0001f && Vector3.Angle(transform.forward, toTarget) > _config.AttackArcHalfAngle) return;
            _struckThisAttack = true;
            _target.ReceiveHit(new Hit(_config.AttackDamage, transform.position, gameObject));
        }

        private void EndAttack()
        {
            Registry?.Tracker.ReleaseAttackToken(this);
            _attackCooldown = Random.Range(_config.AttackCooldown.x, _config.AttackCooldown.y);
            SetTint(0f);
            PoseArm(0f);
            Enter(State.Circle);
        }

        private void Enter(State state)
        {
            CurrentState = state;
            _stateTime = 0f;
        }

        private void Face(Vector3 dir, float dt)
        {
            if (dir.sqrMagnitude < 0.0001f) return;
            Quaternion target = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, _config.TurnSpeed * dt);
        }

        private void Move(Vector3 planar, float dt)
        {
            if (_controller == null || !_controller.enabled) return;
            if (_controller.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            _verticalVelocity += _config.Gravity * dt;
            Vector3 knock = _knockback;
            _knockback = Vector3.MoveTowards(_knockback, Vector3.zero, 8f * dt);
            _controller.Move((planar + knock + Vector3.up * _verticalVelocity) * dt);
        }

        /// <inheritdoc />
        public DamageResult ReceiveHit(in Hit hit)
        {
            if (!_initialized || IsDead) return new DamageResult(HitOutcome.Dodged, 0f, 0f, false);

            // Bandits do not block in step 1: every hit lands and staggers.
            DamageResult result = DamageResolver.Resolve(hit.Damage,
                new DefenseState(false, false, true, 0f), new BlockTuning(0f, 0f, 1f));
            IsAware = true;
            _unseenTime = 0f;
            _lastSeen = hit.SourcePosition;
            Health.TakeDamage(result.HealthDamage);
            if (IsDead) return result;

            Vector3 away = transform.position - hit.SourcePosition;
            away.y = 0f;
            if (away.sqrMagnitude > 0.0001f && _config.StaggerDuration > 0f)
                _knockback = away.normalized * (_config.HitKnockback / Mathf.Max(0.05f, _config.StaggerDuration * 0.5f));

            Registry?.Tracker.ReleaseAttackToken(this);
            SetTint(0f);
            PoseArm(0f);
            Enter(State.Stagger);
            return result;
        }

        private void HandleDied()
        {
            Registry?.Tracker.Disengage(this);
            Enter(State.Dead);
            SetTint(0f);
            if (_controller != null) _controller.enabled = false;
            StartCoroutine(FallOver());
            OnDied?.Invoke(this);
        }

        private System.Collections.IEnumerator FallOver()
        {
            Quaternion from = transform.rotation;
            Quaternion to = from * Quaternion.Euler(-90f, 0f, 0f);
            Vector3 start = transform.position;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / _config.DeathFallTime;
                transform.rotation = Quaternion.Slerp(from, to, t);
                transform.position = start + Vector3.up * (0.35f * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI * 0.5f));
                yield return null;
            }
        }

        private void PoseArm(float pitch)
        {
            if (_weaponArm != null) _weaponArm.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void SetTint(float telegraph)
        {
            if (_tintRenderers == null || _block == null) return;
            Color c = Color.Lerp(_baseColor, _telegraphColor, telegraph);
            foreach (var r in _tintRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_block);
                _block.SetColor(BaseColorId, c);
                _block.SetColor(ColorId, c);
                r.SetPropertyBlock(_block);
            }
        }
    }
}
