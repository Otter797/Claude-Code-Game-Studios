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
        public enum State { Idle, Approach, Circle, CloseIn, WindUp, Strike, Recover, Stagger, Dead, ReturnHome, Flee, Lunge, Grab }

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
        private float _staggerDuration;
        private readonly PoisonModel _poison = new PoisonModel();
        private float _poisonShown, _poisonClock;
        private bool _tintedPoisoned;
        private float _frozenUntil = -1f;
        private float _markedUntil = -1f;
        private float _markDamage = 1f;
        private float _rootedUntil = -1f;
        [SerializeField] private bool _asleep;
        private Vector3 _lungeDir;
        private bool _lostToVanish;
        private float _blockFlash;
        private bool _tintedFrozen;
        private float _lastTelegraph;
        private float _fleeDuration;
        private Vector3 _fleeFrom;
        // The attack under way: from the moveset, or made from the single-attack fields.
        private EnemyAttack _attack;
        private int _hitsLanded;
        private float _traced;
        private float _aimPitch;
        private HitBody _targetBody;
        private MoveOption[] _moveOptions;
        // Its way round the furniture.
        private readonly WalkWay _way = new WalkWay();

        /// <summary>Raised when the bandit dies.</summary>
        public event Action<BanditAI> OnDied;

        /// <summary>Health pool.</summary>
        public HealthModel Health { get; private set; }
        /// <summary>Current AI state.</summary>
        public State CurrentState { get; private set; }
        /// <summary>Has noticed the player.</summary>
        public bool IsAware { get; private set; }
        private static readonly System.Collections.Generic.List<BanditAI> LivingList = new System.Collections.Generic.List<BanditAI>();

        /// <summary>Bandits alive in the scene (main thread only).</summary>
        public static System.Collections.Generic.IReadOnlyList<BanditAI> Living => LivingList;

        private void OnEnable()
        {
            if (!LivingList.Contains(this)) LivingList.Add(this);
        }

        /// <summary>This enemy's type config.</summary>
        public BanditConfig Config => _config;
        /// <summary>Body height for exact hit tests, metres.</summary>
        public float HitHeight => (_config != null ? _config.BodyHeight : 1.8f) * transform.lossyScale.y;
        /// <summary>Body radius for exact hit tests, metres.</summary>
        public float HitRadius => 0.35f * transform.lossyScale.x;
        /// <summary>Hits this enemy has blocked with its shield (for tests and the demo).</summary>
        public int Blocks { get; private set; }

        private EnemyDefense Defense => new EnemyDefense
        {
            BlockChance = _config.BlockChance,
            BlockArcHalfAngle = _config.BlockArcHalfAngle,
            ArmorDamageTaken = _config.ArmorDamageTaken,
            FireDamageTaken = _config.FireDamageTaken,
            MinDamageToStagger = _config.MinDamageToStagger,
        };

        /// <summary>True while asleep: notices nothing until woken (a hit, an alert, a noise, a clumsy pickpocket).</summary>
        public bool IsAsleep => _asleep && !IsDead;

        /// <summary>Puts the bandit to sleep (placed asleep by the level builder).</summary>
        public void Sleep()
        {
            _asleep = true;
            IsAware = false;
            SetTint(0f);
        }

        /// <summary>Wakes the bandit.</summary>
        public void Wake()
        {
            if (!_asleep) return;
            _asleep = false;
            SetTint(0f);
        }

        /// <summary>A noise at <paramref name="at"/> heard within <paramref name="radius"/>: the bandit wakes and goes to look.</summary>
        public void HearNoise(Vector3 at, float radius)
        {
            if (!_initialized || IsDead) return;
            if ((at - transform.position).sqrMagnitude > radius * radius) return;
            Wake();
            IsAware = true;
            _unseenTime = 0f;
            _lastSeen = at;
        }

        /// <summary>True while marked by Hunter's Mark (takes more damage, shows through walls).</summary>
        public bool IsMarked => Time.time < _markedUntil && !IsDead;
        /// <summary>True while rooted (Snare Trap): cannot move, can still fight.</summary>
        public bool IsRooted => Time.time < _rootedUntil && !IsDead;

        /// <summary>Hunter's Mark: takes <paramref name="damageTaken"/> times damage for <paramref name="seconds"/>.</summary>
        public void Mark(float seconds, float damageTaken)
        {
            if (!_initialized || IsDead) return;
            _markedUntil = Time.time + seconds;
            _markDamage = Mathf.Max(1f, damageTaken);
        }

        /// <summary>Snare Trap: cannot move for <paramref name="seconds"/>.</summary>
        public void Root(float seconds)
        {
            if (!_initialized || IsDead) return;
            _rootedUntil = Time.time + seconds;
            IsAware = true;
            if (_target != null) _lastSeen = _target.transform.position;
        }

        /// <summary>
        /// Damage without a stagger (arrow rain, wolf bites): it hurts and makes the bandit aware,
        /// but does not interrupt it.
        /// </summary>
        public void Wound(float damage, Vector3 from)
        {
            if (!_initialized || IsDead || damage <= 0f) return;
            _asleep = false;
            IsAware = true;
            _unseenTime = 0f;
            if (_target != null && !_target.IsHidden) _lastSeen = _target.transform.position;
            float taken = EnemyDamage.Resolve(damage, DamageKind.Physical, 180f, 1f, Defense, IsMarked ? _markDamage : 1f, false).Damage;
            Health.TakeDamage(taken);
            if (taken > 0f) Hurt?.Invoke(this, taken, DamageKind.Physical);
        }

        /// <summary>
        /// Raised when an enemy loses health without a weapon hit: arrow rain, wolf bites, and poison
        /// (poison once every half second, summed). For damage numbers and blood. Main thread only.
        /// </summary>
        public static event System.Action<BanditAI, float, DamageKind> Hurt;

        /// <summary>Raised once when any enemy dies. Main thread only.</summary>
        public static event System.Action<BanditAI> Fell;

        /// <summary>True while winding up, striking or lunging: a started attack that ordinary hits do not stop.</summary>
        public bool IsAttacking => CurrentState == State.WindUp || CurrentState == State.Strike || CurrentState == State.Lunge;

        /// <summary>Whether an ordinary hit would stagger it now (not mid-attack, or it is the ranged enemy).</summary>
        public bool StaggersToHits => AttackCommit.Interrupts(IsAttacking, _config != null && _config.Ranged, false);

        /// <summary>The colour of what flies off it when hurt (alpha 0 = nothing).</summary>
        public Color BloodColor => _config != null ? _config.BloodColor : Color.clear;

        /// <summary>Whether that is dry crumbs and not drops.</summary>
        public bool BleedsDust => _config != null && _config.BleedsDust;

        /// <summary>True while frozen (Frost Nova): cannot move or attack.</summary>
        public bool IsFrozen => Time.time < _frozenUntil && !IsDead;

        /// <summary>Freezes the bandit in place for <paramref name="seconds"/>.</summary>
        public void Freeze(float seconds)
        {
            if (!_initialized || IsDead || seconds <= 0f) return;
            _frozenUntil = Time.time + seconds;
            Stagger(seconds, transform.position, 0f);
            _knockback = Vector3.zero;
            SetTint(0f);
        }

        /// <summary>True while poisoned.</summary>
        public bool IsPoisoned => _poison.IsActive;

        /// <summary>Poisons the bandit (Poisoned Blades): damage over time, no stagger.</summary>
        public void ApplyPoison(float damagePerSecond, float seconds)
        {
            if (!_initialized || IsDead) return;
            _poison.Apply(damagePerSecond, seconds);
        }

        /// <summary>Current health / max health.</summary>
        public float HealthFraction => Health != null ? Health.Normalized : 1f;

        /// <summary>Staggers for <paramref name="seconds"/> (Shield Bash, Charge), pushed away from <paramref name="from"/>.</summary>
        public void Stagger(float seconds, Vector3 from, float knockback)
        {
            if (!_initialized || IsDead) return;
            _target?.ReleaseGrab(this);
            Registry?.Tracker.ReleaseAttackToken(this);
            SetTint(0f);
            PoseArm(0f);
            Vector3 away = transform.position - from;
            away.y = 0f;
            if (away.sqrMagnitude > 0.0001f && seconds > 0f)
                _knockback = away.normalized * (knockback / Mathf.Max(0.05f, Mathf.Min(seconds, 0.6f) * 0.5f));
            IsAware = true;
            _staggerDuration = seconds;
            Enter(State.Stagger);
        }

        /// <summary>Runs away from <paramref name="from"/> for <paramref name="seconds"/> (Battle Cry).</summary>
        public void Flee(float seconds, Vector3 from)
        {
            if (!_initialized || IsDead) return;
            Registry?.Tracker.ReleaseAttackToken(this);
            Registry?.Tracker.Disengage(this);
            SetTint(0f);
            PoseArm(0f);
            _fleeFrom = from;
            _fleeDuration = seconds;
            IsAware = true;
            Enter(State.Flee);
        }

        /// <summary>Had a clear line of sight to the player at the last check.</summary>
        public bool CanSeeTarget => _canSee;
        /// <summary>Where the bandit stood when placed; it walks back here after losing the player.</summary>
        public Vector3 Home => _home;
        /// <summary>Counted as engaged by the player's registry.</summary>
        public bool IsEngaged => _target != null && _target.Engagement != null && _target.Engagement.Tracker.IsEngaged(this);
        /// <summary>Telegraphing an attack (the player's cue to block or step away).</summary>
        public bool IsWindingUp => CurrentState == State.WindUp;
        /// <summary>Where this enemy will look for the player when it cannot see them.</summary>
        public Vector3 SearchPoint => _lastSeen;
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

        /// <summary>Moves this enemy (and its post) before a raid starts: the randomized layout.</summary>
        public void Relocate(Vector3 position)
        {
            var cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            transform.position = position;
            if (cc != null) cc.enabled = true;
            _home = position;
            _lastSeen = position;
        }

        /// <summary>Makes the bandit aware immediately (spawned mid-fight, or alerted by an ally).</summary>
        public void Alert()
        {
            _asleep = false;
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
            Game.Footing.Stand(_controller, _controller.height);
            Game.ArenaBuilder.RebuildCapsule(_controller);
            _block = new MaterialPropertyBlock();
            Health = new HealthModel(_config.MaxHealth);
            Health.OnDied += HandleDied;
            // Head, torso, arm and leg zones for blades and arrows.
            if (!TryGetComponent(out HitBody body)) body = gameObject.AddComponent<HitBody>();
            body.Configure(_config.Quadruped ? HitBody.Shape.Quadruped : HitBody.Shape.Humanoid, _config.BodyHeight, _config.BodyLength);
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

        private void OnDisable()
        {
            LivingList.Remove(this);
            Registry?.Tracker.Disengage(this);
        }

        private EngagementRegistry Registry => _target != null ? _target.Engagement : null;

        private void Update()
        {
            if (!_initialized || CurrentState == State.Dead) return;
            float dt = Time.deltaTime;

            float poison = _poison.Tick(dt);
            if (poison > 0f)
            {
                Health.TakeDamage(poison);
                _poisonShown += poison;
                _poisonClock += dt;
                if (_poisonClock >= 0.5f || IsDead)
                {
                    Hurt?.Invoke(this, _poisonShown, DamageKind.Poison);
                    _poisonShown = 0f;
                    _poisonClock = 0f;
                }
                if (IsDead) return;
            }
            if (_blockFlash > 0f)
            {
                _blockFlash -= dt;
                SetTint(_lastTelegraph);
            }
            if (_tintedPoisoned != _poison.IsActive || _tintedFrozen != IsFrozen) SetTint(_lastTelegraph);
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
            // Light Step: the player is noticed from closer. Heavy armour: from farther.
            float detection = _config.DetectionRadius * _target.Modifiers.DetectionRadius * _target.Outfit.Heard;
            if (!IsAware && distance <= detection && _canSee)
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

            // Through doorways when the chase point is in another room, and round what stands in this one.
            bool sameRoom = true, open = true;
            bool walks = CurrentState == State.Idle || CurrentState == State.Approach || CurrentState == State.Circle || CurrentState == State.CloseIn;
            if (_navigator != null && IsAware && walks)
            {
                Vector3 toWay = _navigator.Walk(_way, transform.position, chasePoint, dt, out sameRoom, out open) - transform.position;
                toWay.y = 0f;
                if (!sameRoom || !open || toWay.sqrMagnitude < 0.0001f) moveDir = toWay.normalized;
            }
            // Bolts and hexes fly over a table; a blade has to go round it.
            bool inReach = sameRoom && (open || _config.Ranged);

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
                    Face(moveDir.sqrMagnitude > 0.5f ? moveDir : dir, dt);
                    velocity = searching ? Vector3.zero : moveDir * _config.MoveSpeed;
                    if (_canSee && inReach && distance <= KeepDistance + 0.3f) Enter(State.Circle);
                    break;

                case State.Circle:
                    Face(dir, dt);
                    velocity = CircleVelocity(dir, distance, dt);
                    if (!_canSee || !inReach || distance > Mathf.Max(_config.EngageRadius, KeepDistance + 2f)) Enter(State.Approach);
                    else if (_attackCooldown <= 0f && Registry != null
                             && Registry.Tracker.TryTakeAttackToken(this, _config.MaxSimultaneousAttackers))
                    {
                        ChooseAttack(distance);
                        if (_attack.Special == EnemyAttackSpecial.Bolt || _attack.Special == EnemyAttackSpecial.Hex) BeginWindUp();
                        else if (_attack.Special == EnemyAttackSpecial.Pounce && distance >= 2f && distance <= _config.LungeRange)
                        {
                            _lungeDir = dir;
                            Enter(State.Lunge);
                        }
                        else Enter(State.CloseIn);
                    }
                    break;

                case State.Lunge:
                    // The ghoul's leap: on contact it grabs, unless the player has stepped out of reach.
                    velocity = _lungeDir * _config.LungeSpeed;
                    Face(_lungeDir, dt);
                    if (distance <= _config.AttackRange * 0.8f)
                    {
                        if (_target.TryGrab(this, _config.GrabSeconds, _config.GrabDamagePerSecond, _config.GrabPressesToBreak))
                            Enter(State.Grab);
                        else EndAttack();
                    }
                    else if (_stateTime >= _config.LungeRange / _config.LungeSpeed + 0.15f) EndAttack();
                    break;

                case State.Grab:
                    Face(dir, dt);
                    if (!_target.IsGrabbedBy(this)) EndAttack();
                    break;

                case State.CloseIn:
                    if (open) moveDir = dir;
                    Face(moveDir, dt);
                    velocity = moveDir * _config.MoveSpeed;
                    if (distance <= Mathf.Max(0.8f, _attack.Range.y * transform.lossyScale.x) * 0.9f) BeginWindUp();
                    else if (!_canSee || !sameRoom || _stateTime >= _config.CloseInTimeout) EndAttack();
                    break;

                case State.WindUp:
                {
                    bool ranged = _attack.Special == EnemyAttackSpecial.Bolt || _attack.Special == EnemyAttackSpecial.Hex;
                    if (!_canSee && !ranged)
                    {
                        EndAttack();
                        break;
                    }
                    Face(dir, dt);
                    float k = _attack.Windup > 0f ? Mathf.Clamp01(_stateTime / _attack.Windup) : 1f;
                    SetTint(k);
                    PoseBlade(0f, k);   // the weapon draws back to where its path starts
                    if (_attack.Special == EnemyAttackSpecial.StepIn && distance > 1.2f && _attack.Windup > 0f)
                        velocity = dir * (_attack.SpecialAmount / _attack.Windup);
                    if (_stateTime >= _attack.Windup)
                    {
                        _struckThisAttack = false;
                        _hitsLanded = 0;
                        _traced = 0f;
                        Enter(State.Strike);
                    }
                    break;
                }

                case State.Strike:
                {
                    float t = Mathf.Clamp01(_stateTime / _attack.Active);
                    PoseBlade(t, 1f);
                    switch (_attack.Special)
                    {
                        case EnemyAttackSpecial.Bolt:
                            if (!_struckThisAttack) Cast();
                            break;
                        case EnemyAttackSpecial.Hex:
                            if (!_struckThisAttack) Hex();
                            break;
                        default:
                            TraceAttack(t);
                            break;
                    }
                    if (_stateTime >= _attack.Active)
                    {
                        SetTint(0f);
                        Enter(State.Recover);
                    }
                    break;
                }

                case State.Recover:
                {
                    float k = Mathf.Clamp01(_stateTime / Mathf.Max(0.01f, _attack.Recovery));
                    if (_weaponArm != null) _weaponArm.localRotation = Quaternion.Slerp(_weaponArm.localRotation, Quaternion.identity, k);
                    if (_stateTime >= _attack.Recovery) EndAttack();
                    break;
                }

                case State.Stagger:
                    if (_stateTime >= _staggerDuration) Enter(State.Circle);
                    break;

                case State.Flee:
                {
                    Vector3 away = transform.position - _fleeFrom;
                    away.y = 0f;
                    Vector3 runDir = PastWhatStands(away.sqrMagnitude > 0.0001f ? away.normalized : -transform.forward);
                    Face(runDir, dt);
                    velocity = runDir * _config.MoveSpeed;
                    if (_stateTime >= _fleeDuration) Enter(State.Approach);
                    break;
                }
            }

            Move(velocity, dt);
        }

        private void UpdateEngagement(float distance)
        {
            var registry = Registry;
            if (registry == null) return;
            if (IsAware && _canSee && CurrentState != State.Flee && distance <= _config.EngageRadius) registry.Tracker.Engage(this);
            else registry.Tracker.Disengage(this);
        }

        private void UpdateSight(float dt, float distance)
        {
            bool sensed = _target.IsHidden && _config.SenseInvisibleRadius > 0f && distance <= _config.SenseInvisibleRadius;
            bool vanished = _target.IsHidden && !sensed;
            if (vanished && !_lostToVanish && IsAware) LoseToVanish();
            _lostToVanish = vanished;
            if (vanished || _asleep)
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
            _canSee = ClearLine(eye, targetEye, _target.transform) && !GroundZone.BlocksSight(eye, targetEye);
            if (_canSee) _lastSeen = _target.transform.position;
        }

        // The player vanished in front of this enemy: it guesses a spot a few metres off (in the
        // player's room when it can tell) and searches there for a shorter time before giving up.
        private void LoseToVanish()
        {
            Vector3 at = _target.transform.position;
            string room = _navigator != null ? _navigator.RoomName(at) : null;
            Vector3 guess = at;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                Vector2 dir = UnityEngine.Random.insideUnitCircle.normalized;
                float range = UnityEngine.Random.Range(_config.VanishGuessDistance.x, _config.VanishGuessDistance.y);
                Vector3 candidate = at + new Vector3(dir.x, 0f, dir.y) * range;
                if (room != null && _navigator.RoomName(candidate) != room) continue;
                guess = candidate;
                break;
            }
            _lastSeen = guess;
            if (_config.LoseInterestTime > 0f)
                _unseenTime = Mathf.Max(_unseenTime, _config.LoseInterestTime - _config.VanishSearchSeconds);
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
            if (_navigator != null) way = _navigator.Walk(_way, transform.position, _home, dt, out _, out _);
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
            float radial = Mathf.Clamp(distance - KeepDistance, -1f, 1f);
            Vector3 step = (tangent + dir * radial).normalized;
            Vector3 off = _navigator != null ? _navigator.Off(transform.position) : Vector3.zero;
            if (off != Vector3.zero) step = off;   // away from what it was pushed against first
            else if (_navigator != null && _navigator.Stops(transform.position, step))
            {
                // Something stands there: the other way round the player, or not at all.
                _circleSign = -_circleSign;
                step = (dir * radial - tangent).normalized;
                if (_navigator.Stops(transform.position, step)) return Vector3.zero;
            }
            return step * _config.CircleSpeed;
        }

        // The direction nearest to the one it wants to run in that does not lead straight into something.
        private Vector3 PastWhatStands(Vector3 along)
        {
            if (_navigator == null || !_navigator.Stops(transform.position, along)) return along;
            for (float turn = 30f; turn <= 120f; turn += 30f)
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 other = Quaternion.Euler(0f, turn * side, 0f) * along;
                    if (!_navigator.Stops(transform.position, other)) return other;
                }
            return along;
        }

        // Ranged enemies stand off; the rest close to their preferred distance.
        private float KeepDistance => _config.Ranged ? _config.RangedPreferredDistance : _config.PreferredDistance;

        // The cultist's bolt, aimed where the player is now.
        private void Cast()
        {
            _struckThisAttack = true;
            if (!_canSee) return;
            Vector3 from = transform.position + Vector3.up * (1.5f * transform.lossyScale.y) + transform.forward * 0.6f;
            Vector3 aim = _target.Eyes != null ? _target.Eyes.position - Vector3.up * 0.4f : _target.transform.position + Vector3.up;
            EnemyBolt.Launch(gameObject, _target, from, aim, _config.BoltSpeed, _config.BoltDamage, _config.BoltColor);
        }

        /// <summary>The attack under way (or the last one).</summary>
        public EnemyAttack CurrentAttack => _attack;

        /// <summary>
        /// The single attack described by the config's plain Attack fields, for enemies without a
        /// moveset: an overhead blow (or the cultist's bolt, or the ghoul's pounce).
        /// </summary>
        public static EnemyAttack SingleAttack(BanditConfig c, bool pounce)
        {
            EnemyAttackSpecial special = c.Ranged ? EnemyAttackSpecial.Bolt : pounce ? EnemyAttackSpecial.Pounce : EnemyAttackSpecial.None;
            return new EnemyAttack
            {
                Name = special == EnemyAttackSpecial.Bolt ? "Bolt" : "Strike",
                Path = c.Quadruped ? SwingPath.Thrust : SwingPath.Overhead,
                Damage = c.AttackDamage,
                Windup = c.AttackWindup,
                Active = c.AttackActive,
                Recovery = c.AttackRecovery,
                Reach = c.AttackRange + 0.45f,
                Range = new Vector2(0f, c.Ranged ? c.RangedRange : c.AttackRange),
                Weight = 1f,
                Hits = 1,
                PivotHeight = c.Quadruped ? 0.75f : 0.78f,
                Special = special,
            };
        }

        // Picks the next attack from the moveset by distance, health and whether the player blocks.
        private void ChooseAttack(float distance)
        {
            EnemyAttack[] moves = _config.Attacks;
            if (moves == null || moves.Length == 0)
            {
                _attack = SingleAttack(_config, _config.Lunges && distance >= 2f && distance <= _config.LungeRange);
                return;
            }
            if (_moveOptions == null || _moveOptions.Length != moves.Length)
            {
                _moveOptions = new MoveOption[moves.Length];
                for (int i = 0; i < moves.Length; i++)
                    _moveOptions[i] = new MoveOption(moves[i].Range.x, moves[i].Range.y, moves[i].Weight, moves[i].BelowHealth,
                        moves[i].Special == EnemyAttackSpecial.ShieldBash);
            }
            float scale = Mathf.Max(0.01f, transform.lossyScale.x);
            int pick = MovePicker.Pick(_moveOptions, distance / scale, HealthFraction, _target.IsBlocking, Random.value);
            _attack = pick >= 0 ? moves[pick] : SingleAttack(_config, false);
            if (_attack.Hits < 1) _attack.Hits = 1;
            if (_attack.PivotHeight <= 0f) _attack.PivotHeight = 0.78f;
        }

        // The tell starts: the aim is fixed now, so crouching or stepping aside during it can make it miss.
        private void BeginWindUp()
        {
            Vector3 shoulder = Shoulder();
            Vector3 aimAt = _target.Eyes != null ? _target.Eyes.position - Vector3.up * 0.45f : _target.transform.position + Vector3.up;
            Vector3 to = aimAt - shoulder;
            float flat = new Vector2(to.x, to.z).magnitude;
            _aimPitch = Mathf.Clamp(Mathf.Atan2(to.y, Mathf.Max(0.3f, flat)) * Mathf.Rad2Deg, -25f, 25f);
            Enter(State.WindUp);
        }

        private Vector3 Shoulder()
        {
            float scale = transform.lossyScale.y;
            Vector3 side = _config.Quadruped ? Vector3.zero : transform.right * (0.15f * scale);
            return transform.position + Vector3.up * (_attack.PivotHeight * _config.BodyHeight * scale) + side;
        }

        private Quaternion Aim() => transform.rotation * Quaternion.Euler(-_aimPitch, 0f, 0f);

        // Traces the weapon along its path up to `t`, landing on the player's zones it touches.
        private void TraceAttack(float t)
        {
            if (_targetBody == null) _targetBody = _target.GetComponent<HitBody>();
            Vector3 shoulder = Shoulder();
            Quaternion aim = Aim();
            float scale = transform.lossyScale.x;
            float reach = _attack.Reach * scale;
            int hits = Mathf.Max(1, _attack.Hits);
            int steps = BladePath.Steps(_attack.Path, _traced, t, reach);
            for (int i = 1; i <= steps && _hitsLanded < hits; i++)
            {
                float at = Mathf.Lerp(_traced, t, i / (float)steps);
                if (_hitsLanded > 0 && at < _hitsLanded / (float)hits) continue;   // the next blow of a flurry
                BladePath.At(_attack.Path, at, reach, 0.3f * scale, out Vec3 h, out Vec3 p);
                Vector3 hand = shoulder + aim * HitBody.ToVector(h), tip = shoulder + aim * HitBody.ToVector(p);
                HitZone zone = HitZone.Torso;
                Vector3 point = tip;
                bool touched = _targetBody != null
                    ? _targetBody.Touch(hand, tip, _config.WeaponRadius, out zone, out point)
                    : (tip - (_target.transform.position + Vector3.up)).magnitude < 0.5f;
                if (!touched) continue;
                _hitsLanded++;
                _struckThisAttack = true;
                if (_attack.Special == EnemyAttackSpecial.ShieldBash) _target.Stun(_attack.SpecialAmount);
                _target.ReceiveHit(new Hit(_attack.Damage, transform.position, gameObject, DamageKind.Physical, zone, point, 1f, _config.Ranged));
                if (_target.IsDead) break;
            }
            _traced = t;
        }

        // The cultist's hex: a slow on the player, if it can still see them.
        private void Hex()
        {
            _struckThisAttack = true;
            if (_canSee) _target.Slow(0.7f, _attack.SpecialAmount);
        }

        // Turns the weapon arm along the blade at `t` of its path, blended in by `blend`.
        private void PoseBlade(float t, float blend)
        {
            if (_weaponArm == null) return;
            BladePath.At(_attack.Path, t, Mathf.Max(0.5f, _attack.Reach), 0.3f, out Vec3 h, out Vec3 p);
            Vector3 dir = Quaternion.Euler(-_aimPitch, 0f, 0f) * (HitBody.ToVector(p) - HitBody.ToVector(h));
            if (dir.sqrMagnitude < 1e-6f) return;
            Quaternion target = Quaternion.LookRotation(dir.normalized, Vector3.up);
            _weaponArm.localRotation = Quaternion.Slerp(_weaponArm.localRotation, target, Mathf.Clamp01(blend));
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
            Vector3 knock = _knockback;
            _knockback = Vector3.MoveTowards(_knockback, Vector3.zero, 8f * dt);
            planar *= GroundZone.SpeedFactorAt(transform.position);   // Caltrops
            if (IsRooted) planar = Vector3.zero;                       // Snare Trap
            Footing.Move(_controller, planar + knock, ref _verticalVelocity, _config.Gravity, dt);
        }

        /// <inheritdoc />
        /// <summary>Raised when any enemy takes damage, with the hit and what it did (damage numbers). Main thread only.</summary>
        public static event System.Action<BanditAI, Hit, DamageResult> Struck;

        public DamageResult ReceiveHit(in Hit hit)
        {
            if (!_initialized || IsDead) return DamageResult.None;

            Vector3 toAttacker = hit.SourcePosition - transform.position;
            toAttacker.y = 0f;
            float angle = toAttacker.sqrMagnitude > 0.0001f ? Vector3.Angle(transform.forward, toAttacker) : 0f;
            bool busy = CurrentState == State.WindUp || CurrentState == State.Strike || CurrentState == State.Stagger
                        || CurrentState == State.Lunge || CurrentState == State.Grab || IsFrozen || _asleep;
            EnemyHitResult defended = EnemyDamage.Resolve(hit.Damage, hit.Kind, angle, Random.value, Defense,
                IsMarked ? _markDamage : 1f, !busy, _config.ZoneDamage.Of(hit.Zone), hit.ArmorCounts);
            LastHitZone = hit.Zone;
            _asleep = false;
            IsAware = true;
            _unseenTime = 0f;
            _lastSeen = hit.SourcePosition;
            if (defended.Blocked)
            {
                // The shield takes it: no damage, no stagger.
                Blocks++;
                _blockFlash = 0.15f;
                PoseArm(-40f);
                return new DamageResult(HitOutcome.Blocked, 0f, false);
            }
            // A started attack carries on through ordinary hits; only an interrupting blow stops it
            // (and the ranged enemy's casts break to any hit).
            bool staggers = defended.Staggers && AttackCommit.Interrupts(IsAttacking, _config.Ranged, hit.Interrupts);
            var result = new DamageResult(HitOutcome.Hit, defended.Damage, staggers);
            Health.TakeDamage(defended.Damage);
            Struck?.Invoke(this, hit, result);
            if (IsDead) return result;
            if (!staggers) return result;   // too heavy to stagger from that, or mid-attack
            _target.ReleaseGrab(this);

            Vector3 away = transform.position - hit.SourcePosition;
            away.y = 0f;
            if (away.sqrMagnitude > 0.0001f && _config.StaggerDuration > 0f)
                _knockback = away.normalized * (_config.HitKnockback / Mathf.Max(0.05f, _config.StaggerDuration * 0.5f));

            Registry?.Tracker.ReleaseAttackToken(this);
            SetTint(0f);
            PoseArm(0f);
            _staggerDuration = _config.StaggerDuration;
            Enter(State.Stagger);
            return result;
        }

        /// <summary>The body zone the last hit landed on.</summary>
        public HitZone LastHitZone { get; private set; }

        private void HandleDied()
        {
            LivingList.Remove(this);
            _target?.ReleaseGrab(this);
            Registry?.Tracker.Disengage(this);
            Enter(State.Dead);
            SetTint(0f);
            if (_controller != null) _controller.enabled = false;
            // A model with a death clip falls by itself; tipping it over as well would fold it twice.
            if (_config.Model == null || string.IsNullOrEmpty(_config.DeathClip)) StartCoroutine(FallOver());
            OnDied?.Invoke(this);
            Fell?.Invoke(this);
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

        private static readonly Color PoisonColor = new Color(0.35f, 0.6f, 0.2f);
        private static readonly Color FrozenColor = new Color(0.65f, 0.85f, 1f);

        private void SetTint(float telegraph)
        {
            _lastTelegraph = telegraph;
            _tintedPoisoned = _poison.IsActive;
            _tintedFrozen = IsFrozen;
            if (_tintRenderers == null || _block == null) return;
            Color baseColor = _tintedPoisoned ? Color.Lerp(_baseColor, PoisonColor, 0.55f) : _baseColor;
            if (_tintedFrozen) baseColor = Color.Lerp(baseColor, FrozenColor, 0.7f);
            if (_asleep) baseColor *= 0.55f;
            if (_blockFlash > 0f) baseColor = Color.Lerp(baseColor, Color.white, 0.7f);
            Color tell = _attack.Tell.a > 0f ? _attack.Tell : _telegraphColor;
            Color c = Color.Lerp(baseColor, tell, telegraph);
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
