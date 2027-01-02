using System;
using Gravelight.Combat;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using UnityEngine;

namespace Gravelight.Player
{
    /// <summary>
    /// First-person fighter: mouse look, WASD, crouch, block and health. There is no stamina,
    /// sprint or dodge: survival is spacing, blocking and footwork. Space only struggles out of a grab.
    /// Attacks are delegated to <see cref="LongswordAttack"/>.
    /// All numbers come from <see cref="FighterConfig"/> and <see cref="OverwhelmedConfig"/>.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class FighterController : MonoBehaviour, IDamageable
    {
        [SerializeField] private FighterConfig _config;
        [SerializeField] private OverwhelmedConfig _overwhelmedConfig;
        [SerializeField] private Transform _eyes;
        [SerializeField] private LongswordAttack _sword;
        [SerializeField] private EngagementRegistry _engagement;

        private CharacterController _controller;
        private IFighterInput _input;
        private bool _initialized;
        private float _yaw;
        private float _pitch;
        private float _height;
        private float _verticalVelocity;
        private Vector3 _planarVelocity;
        private float _stunTimer;
        // Step 3 skills and perks.
        private float _ironStanceTimer;
        private float _ironStanceReflect;
        private float _ironStanceMove = 1f;
        private Vector3 _forcedVelocity;
        private float _forcedTimer;
        private float _lockTimer;
        private float _ambushUntil = -1f;
        private readonly SecondWindModel _secondWind = new SecondWindModel();
        private RangedAttack _ranged;
        private GrabModel _grab;
        private MonoBehaviour _grabber;

        /// <summary>Arcane Ward: damage absorbed before health (wizard).</summary>
        public WardModel Ward { get; } = new WardModel();

        /// <summary>Raised after every hit taken, with what it did.</summary>
        public event Action<DamageResult> OnHitReceived;

        /// <summary>Where the most recent hit came from (set before <see cref="OnHitReceived"/> fires).</summary>
        public Vector3 LastHitSource { get; private set; }
        /// <summary>
        /// What the armour is made of that the most recent hit landed on (set before <see cref="OnHitReceived"/> fires). Null when none is
        /// worn there, or when armour does nothing against such a hit.
        /// </summary>
        public ArmourWeight? StruckArmour { get; private set; }
        /// <summary>Who or what took health last: an enemy, or something with a trap or a curse on it. Null when that is not known.</summary>
        public GameObject LastHurtBy { get; private set; }

        /// <summary>Raised once when health reaches zero.</summary>
        public event Action OnDied;

        /// <summary>Health pool.</summary>
        public HealthModel Health { get; private set; }
        /// <summary>The Overwhelmed rule in effect.</summary>
        public OverwhelmedRule Overwhelmed { get; private set; }
        /// <summary>Tuning in use.</summary>
        public FighterConfig Config => _config;
        /// <summary>Camera pivot.</summary>
        public Transform Eyes => _eyes;
        /// <summary>Engaged-enemy registry on this player.</summary>
        public EngagementRegistry Engagement => _engagement;
        /// <summary>The weapon component.</summary>
        public LongswordAttack Sword => _sword;

        /// <summary>Enemies engaging the player right now.</summary>
        public int EngagedCount => _engagement != null ? _engagement.EngagedCount : 0;
        /// <summary>True when the Overwhelmed rule is active.</summary>
        public bool IsOverwhelmed => Overwhelmed != null && Overwhelmed.IsOverwhelmed(EngagedCount);
        /// <summary>Dead (health at zero).</summary>
        public bool IsDead => Health != null && Health.IsDead;
        /// <summary>Block is up this frame.</summary>
        public bool IsBlocking { get; private set; }
        /// <summary>Crouch held this frame.</summary>
        public bool IsCrouching { get; private set; }
        /// <summary>Flinched or staggered: cannot act.</summary>
        public bool IsStunned => _stunTimer > 0f;
        /// <summary>True when a swing may start.</summary>
        public bool CanAttack => _initialized && !IsDead && !IsStunned && !IsBlocking
                                 && !IsIronStance && !IsForcedMoving && _lockTimer <= 0f && !IsGrabbed;

        /// <summary>The two equipped perks' effects (identity without perks).</summary>
        public PerkModifiers Modifiers { get; set; } = PerkModifiers.Identity;
        /// <summary>The armour worn: it stops a part of what strikes the body, and its weight is felt and heard.</summary>
        public Outfit Outfit { get; } = new Outfit();
        /// <summary>True during Iron Stance: every hit is blocked and part of it reflected.</summary>
        public bool IsIronStance => _ironStanceTimer > 0f;
        /// <summary>Seconds of Iron Stance left.</summary>
        public float IronStanceRemaining => Mathf.Max(0f, _ironStanceTimer);
        /// <summary>True while a skill moves the player (Charge).</summary>
        public bool IsForcedMoving => _forcedTimer > 0f;
        /// <summary>True when Second Wind has fired this raid.</summary>
        public bool SecondWindUsed => _secondWind.Used;
        /// <summary>Raised when Second Wind heals, with the amount.</summary>
        public event Action<float> OnSecondWind;

        /// <summary>Iron Stance: block everything for <paramref name="seconds"/>, reflecting <paramref name="reflect"/> of each hit.</summary>
        public void StartIronStance(float seconds, float reflect, float moveMultiplier)
        {
            _ironStanceTimer = seconds;
            _ironStanceReflect = Mathf.Clamp01(reflect);
            _ironStanceMove = Mathf.Clamp01(moveMultiplier);
            if (_sword != null) _sword.Cancel();
        }

        /// <summary>Moves the player at <paramref name="velocity"/> for <paramref name="seconds"/> (Charge).</summary>
        public void ForceMove(Vector3 velocity, float seconds)
        {
            velocity.y = 0f;
            _forcedVelocity = velocity;
            _forcedTimer = seconds;
            if (_sword != null) _sword.Cancel();
        }

        /// <summary>Ends a forced move early.</summary>
        public void StopForcedMove()
        {
            _forcedTimer = 0f;
            _planarVelocity = Vector3.zero;
        }

        /// <summary>No attacking, blocking or walking for <paramref name="seconds"/> (Whirlwind's spin).</summary>
        public void LockActions(float seconds)
        {
            _lockTimer = Mathf.Max(_lockTimer, seconds);
            if (_sword != null) _sword.Cancel();
        }

        /// <summary>Ambusher: the first hit within <paramref name="window"/> seconds gets the ambush bonus.</summary>
        public void ArmAmbush(float window) => _ambushUntil = Time.time + window;

        /// <summary>Takes the armed ambush bonus, if any (once).</summary>
        public bool ConsumeAmbush()
        {
            if (Time.time > _ambushUntil) return false;
            _ambushUntil = -1f;
            return true;
        }
        /// <summary>Last input frame read.</summary>
        public FighterInputFrame LastInput { get; private set; }

        /// <summary>Wires dependencies (used by ArenaBuilder in edit and play mode).</summary>
        public void Configure(FighterConfig config, OverwhelmedConfig overwhelmed, Transform eyes,
            LongswordAttack sword, EngagementRegistry engagement)
        {
            _config = config;
            _overwhelmedConfig = overwhelmed;
            _eyes = eyes;
            _sword = sword;
            _engagement = engagement;
            if (Application.isPlaying) Initialize();
        }

        /// <summary>Replaces the input source (demo fight, tests, minigames that take the controls).</summary>
        public void SetInput(IFighterInput input) => _input = input;

        /// <summary>The input source in use (so a minigame can restore it afterwards).</summary>
        public IFighterInput CurrentInput => _input;

        /// <summary>The player's look-speed setting (1 = the tuned default).</summary>
        public float LookSensitivityScale { get; set; } = 1f;

        /// <summary>The camera's own angle from top to bottom, degrees, which all that zooms comes back to. 0 = not set yet.</summary>
        public float OwnViewAngle { get; private set; }

        /// <summary>Sets the camera's field of view (the bow's aim zoom returns to it).</summary>
        public void SetFieldOfView(float degrees)
        {
            _horizontalFov = degrees;
            var cam = GetComponentInChildren<Camera>();
            if (cam == null) return;
            _fovAspect = cam.aspect;
            float vertical = ViewAngle.Vertical(degrees, cam.aspect);
            cam.fieldOfView = vertical;
            OwnViewAngle = vertical;
            var bow = GetComponent<RangedAttack>();
            if (bow != null) bow.SetBaseFieldOfView(vertical);
        }

        private float _horizontalFov = -1f, _fovAspect;

        // Re-fits the view when the window changes shape (fullscreen toggle, resolution change).
        private void LateUpdate()
        {
            if (_horizontalFov <= 0f) return;
            var cam = GetComponentInChildren<Camera>();
            if (cam != null && Mathf.Abs(cam.aspect - _fovAspect) > 0.001f) SetFieldOfView(_horizontalFov);
        }

        /// <summary>False for bow classes: RMB aims instead of blocking.</summary>
        public bool BlockAllowed { get; set; } = true;

        /// <summary>True while held by a grab (ghoul).</summary>
        public bool IsGrabbed => _grab != null && _grab.Holding;
        /// <summary>The grab in progress, or null.</summary>
        public GrabModel Grab => IsGrabbed ? _grab : null;

        /// <summary>
        /// A grab (ghoul): the player is held and loses health until it runs out or they break free by
        /// pressing struggle (Space) <paramref name="pressesToBreak"/> times.
        /// </summary>
        public bool TryGrab(MonoBehaviour grabber, float seconds, float damagePerSecond, int pressesToBreak)
        {
            if (!_initialized || IsDead || IsGrabbed || IsIronStance) return false;
            _grab = new GrabModel(seconds, damagePerSecond, pressesToBreak);
            _grabber = grabber;
            IsBlocking = false;
            _forcedTimer = 0f;
            if (_sword != null) _sword.Cancel();
            return true;
        }

        /// <summary>True when <paramref name="grabber"/> is holding the player.</summary>
        public bool IsGrabbedBy(MonoBehaviour grabber) => IsGrabbed && _grabber == grabber;

        /// <summary>Lets go (the grabber was hit hard, stunned or killed).</summary>
        public void ReleaseGrab(MonoBehaviour grabber)
        {
            if (_grabber != grabber) return;
            _grab = null;
            _grabber = null;
        }

        /// <summary>True while invisible (Vanish): enemies cannot see the player.</summary>
        public bool IsHidden { get; set; }

        /// <summary>Raised when the player takes loot (reveals a vanished rogue).</summary>
        public event Action OnLooted;

        /// <summary>Tells the player they took loot.</summary>
        public void NotifyLooted() => OnLooted?.Invoke();

        /// <summary>Sets the view direction directly, in degrees.</summary>
        public void SetViewAngles(float yaw, float pitch)
        {
            _yaw = yaw;
            _pitch = _config != null ? Mathf.Clamp(pitch, -_config.MaxPitch, _config.MaxPitch) : pitch;
            ApplyView();
        }

        /// <summary>Current yaw in degrees.</summary>
        public float Yaw => _yaw;

        private void Awake()
        {
            if (_config != null) Initialize();
        }

        private void Initialize()
        {
            if (_initialized || _config == null || _overwhelmedConfig == null || _eyes == null) return;
            _controller = GetComponent<CharacterController>();
            // Head, torso, arm and leg zones; they follow the capsule, so crouching lowers the head.
            if (!TryGetComponent(out HitBody _)) gameObject.AddComponent<HitBody>().Configure(HitBody.Shape.Humanoid, _config.StandingHeight);
            Health = new HealthModel(_config.MaxHealth);
            Health.OnDied += HandleDied;
            Overwhelmed = _overwhelmedConfig.CreateRule();
            _input ??= new KeyboardMouseInput(_config);
            _ranged = GetComponent<RangedAttack>();
            _yaw = transform.eulerAngles.y;
            _height = _config.StandingHeight;
            ApplyHeight();
            _initialized = true;
        }

        private void Update()
        {
            if (!_initialized) return;
            float dt = Time.deltaTime;
            FighterInputFrame input = _input.Read(dt);
            LastInput = input;

            if (IsDead)
            {
                IsBlocking = false;
                MoveCharacter(Vector3.zero, dt);
                return;
            }

            _stunTimer -= dt;
            _ironStanceTimer -= dt;
            _forcedTimer -= dt;
            _lockTimer -= dt;
            Ward.Tick(dt);
            if (IsGrabbed)
            {
                // Held: struggle (Space); the grab drains health.
                if (input.StrugglePressed) _grab.Struggle();
                float drain = _grab.Tick(dt) * Modifiers.DamageTaken;
                if (drain > 0f) Suffer(drain, _grabber != null ? _grabber.gameObject : null);
                if (!_grab.Holding)
                {
                    _grab = null;
                    _grabber = null;
                }
                if (IsDead) return;
            }
            bool canAct = !IsStunned && _lockTimer <= 0f && !IsGrabbed;

            _yaw += input.LookDegrees.x * LookSensitivityScale;
            _pitch = Mathf.Clamp(_pitch - input.LookDegrees.y * LookSensitivityScale, -_config.MaxPitch, _config.MaxPitch);
            ApplyView();

            IsCrouching = input.CrouchHeld;
            UpdateHeight(dt);

            IsBlocking = (input.BlockHeld && BlockAllowed && canAct && !IsForcedMoving
                          && (_sword == null || _sword.IsIdle)) || IsIronStance;

            if (input.AttackPressed && _sword != null && _sword.enabled) _sword.RequestAttack();

            Vector3 planar;
            if (IsForcedMoving)
            {
                planar = _forcedVelocity;
                _planarVelocity = Vector3.zero;
            }
            else
            {
                planar = ComputeWalkVelocity(input, canAct, dt);
            }

            MoveCharacter(planar, dt);
        }

        private Vector3 ComputeWalkVelocity(FighterInputFrame input, bool canAct, float dt)
        {
            bool swinging = _sword != null && !_sword.IsIdle;
            float speed = IsCrouching ? _config.CrouchSpeed : _config.WalkSpeed;

            speed *= Modifiers.MoveSpeed * Outfit.MoveSpeed;
            if (IsBlocking || swinging) speed *= Modifiers.CombatMoveSpeed;   // Escape Artist footwork
            if (IsSlowed) speed *= _slowFactor;
            if (IsBlocking && _sword != null && _sword.Weapon != null) speed *= _sword.Weapon.BlockMoveSpeed;
            if (IsIronStance) speed *= _ironStanceMove;
            else if (IsBlocking) speed *= _config.BlockMoveSpeedMultiplier;
            LongswordConfig weapon = _sword != null && _sword.enabled ? _sword.Weapon : null;
            if (weapon != null) speed *= weapon.HeldMoveSpeed;   // heavier weapons, slower feet
            if (swinging) speed *= _config.SwingMoveSpeedMultiplier * (weapon != null ? weapon.SwingMoveSpeed : 1f);
            if (_ranged != null && _ranged.enabled && _ranged.IsDrawing) speed *= _ranged.Config.DrawMoveMultiplier;
            if (_lockTimer > 0f || IsGrabbed) speed = 0f;
            else if (!canAct) speed *= _config.StunnedMoveSpeedMultiplier;

            Vector3 wish = transform.TransformDirection(new Vector3(input.Move.x, 0f, input.Move.y)) * speed;
            _planarVelocity = Vector3.MoveTowards(_planarVelocity, wish, _config.Acceleration * dt);
            return _planarVelocity;
        }

        private void MoveCharacter(Vector3 planar, float dt) =>
            Game.Footing.Move(_controller, planar, ref _verticalVelocity, _config.Gravity, dt);

        private void UpdateHeight(float dt)
        {
            float target = IsCrouching ? _config.CrouchHeight : _config.StandingHeight;
            float rate = Mathf.Abs(_config.StandingHeight - _config.CrouchHeight) / _config.CrouchBlendTime;
            _height = Mathf.MoveTowards(_height, target, rate * dt);
            ApplyHeight();
        }

        private void ApplyHeight()
        {
            if (_controller == null) _controller = GetComponent<CharacterController>();
            Game.Footing.Stand(_controller, _height);
            if (_eyes != null) _eyes.localPosition = new Vector3(0f, _height - _config.EyeOffsetFromTop, 0f);
        }

        private void ApplyView()
        {
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (_eyes != null) _eyes.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        /// <inheritdoc />
        public DamageResult ReceiveHit(in Hit hit)
        {
            if (!_initialized || IsDead) return DamageResult.None;
            (LastHitSource, LastHurtBy) = (hit.SourcePosition, hit.Source);

            if (IsIronStance)
            {
                // Iron Stance: every hit is blocked, from any side, with no chip; part of it goes back.
                var blocked = new DamageResult(HitOutcome.Blocked, 0f, false);
                IDamageable attacker = hit.Source != null ? hit.Source.GetComponentInParent<IDamageable>() : null;
                if (attacker != null && !ReferenceEquals(attacker, this) && !attacker.IsDead && _ironStanceReflect > 0f)
                    attacker.ReceiveHit(new Hit(hit.Damage * _ironStanceReflect, transform.position, gameObject));
                OnHitReceived?.Invoke(blocked);
                return blocked;
            }

            Vector3 toAttacker = hit.SourcePosition - transform.position;
            toAttacker.y = 0f;
            bool fromFront = toAttacker.sqrMagnitude < 0.0001f
                             || Vector3.Angle(transform.forward, toAttacker) <= _config.BlockArcHalfAngle;

            // Chip multipliers: the weapon's guard, Bulwark, and the Overwhelmed rule (which also makes blocks stagger).
            float chipMultiplier = (_sword != null && _sword.Weapon != null ? _sword.Weapon.BlockChip : 1f)
                                   * Modifiers.BlockChip * Overwhelmed.ChipMultiplier(EngagedCount);
            var tuning = new BlockTuning(_config.BlockChipDamageFraction, chipMultiplier, Overwhelmed.BlockStaggers(EngagedCount));
            var defense = new DefenseState(IsBlocking, fromFront);
            float incoming = hit.Damage * Modifiers.DamageTaken * _config.ZoneDamage.Of(hit.Zone);
            LastHitZone = hit.Zone;
            StruckArmour = hit.Kind == DamageKind.Physical ? Outfit.WeightAt(Outfit.Covering(hit.Zone)) : null;
            if (Ward.IsActive)
            {
                // Arcane Ward soaks the hit first; a fully absorbed hit counts as blocked.
                incoming = Ward.Absorb(incoming);
                if (incoming <= 0f)
                {
                    var absorbed = new DamageResult(HitOutcome.Blocked, 0f, false);
                    OnHitReceived?.Invoke(absorbed);
                    return absorbed;
                }
            }
            incoming = Outfit.Through(incoming, hit.Zone, hit.Kind, hit.ArmorCounts);     // what the ward has let through
            DamageResult result = DamageResolver.Resolve(incoming, defense, tuning);

            Health.TakeDamage(result.HealthDamage);
            float heal = _secondWind.Check(Modifiers, Health.Current, Health.Max);
            if (heal > 0f)
            {
                Health.Heal(heal);
                OnSecondWind?.Invoke(heal);
            }

            if (result.Outcome == HitOutcome.Blocked && result.Staggers)
            {
                // Overwhelmed: the guard holds, but each blocked hit knocks the player off balance.
                _stunTimer = Mathf.Max(_stunTimer, _overwhelmedConfig.BlockStaggerDuration);
                IsBlocking = false;
                if (_sword != null) _sword.Cancel();
            }
            else if (result.Outcome == HitOutcome.Hit)
            {
                // A swing already started carries on through ordinary hits (no flinch); the ranged
                // enemy's blows, a shield bash and a grab still stop it.
                bool swinging = _sword != null && !_sword.IsIdle;
                if (AttackCommit.Interrupts(swinging, false, hit.Interrupts))
                {
                    _stunTimer = Mathf.Max(_stunTimer, _config.HitFlinchDuration);
                    if (_sword != null) _sword.Cancel();
                }
            }

            OnHitReceived?.Invoke(result);
            return result;
        }

        /// <summary>Takes health without a blow: a trap, a curse, poison, a grip. <paramref name="by"/> is to blame.</summary>
        public void Suffer(float damage, GameObject by)
        {
            if (Health == null || IsDead || damage <= 0f) return;
            LastHurtBy = by;
            Health.TakeDamage(damage);
        }

        /// <summary>The body zone the last hit taken landed on.</summary>
        public HitZone LastHitZone { get; private set; }

        /// <summary>The swing hit a wall: the arms jar and nothing can be done for <see cref="FighterConfig.WallBounceStun"/>.</summary>
        public void Recoil() => _stunTimer = Mathf.Max(_stunTimer, _config.WallBounceStun);

        /// <summary>Knocked off balance (a shield bash): no actions for <paramref name="seconds"/>, the guard drops.</summary>
        public void Stun(float seconds)
        {
            if (IsDead || seconds <= 0f) return;
            _stunTimer = Mathf.Max(_stunTimer, seconds);
            IsBlocking = false;
            if (_sword != null) _sword.Cancel();
        }

        /// <summary>Slowed (a cultist's hex): moves at <paramref name="factor"/> of normal speed for <paramref name="seconds"/>.</summary>
        public void Slow(float factor, float seconds)
        {
            if (IsDead || seconds <= 0f) return;
            _slowFactor = Mathf.Clamp01(factor);
            _slowUntil = Time.time + seconds;
        }

        /// <summary>True while hexed.</summary>
        public bool IsSlowed => Time.time < _slowUntil;

        private float _slowFactor = 1f;
        private float _slowUntil = -1f;

        private void HandleDied()
        {
            if (_sword != null) _sword.Cancel();
            OnDied?.Invoke();
        }
    }
}
