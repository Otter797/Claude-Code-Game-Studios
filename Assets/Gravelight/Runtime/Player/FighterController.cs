using System;
using Gravelight.Combat;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using UnityEngine;

namespace Gravelight.Player
{
    /// <summary>
    /// First-person fighter: mouse look, WASD, sprint, crouch, dodge (i-frames),
    /// block, stamina and health. Attacks are delegated to <see cref="LongswordAttack"/>.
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
        private float _dodgeTimer;
        private float _dodgeCooldownTimer;
        private Vector3 _dodgeDirection;

        /// <summary>Raised after every hit taken, with what it did.</summary>
        public event Action<DamageResult> OnHitReceived;

        /// <summary>Raised once when health reaches zero.</summary>
        public event Action OnDied;

        /// <summary>Stamina pool.</summary>
        public StaminaModel Stamina { get; private set; }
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
        /// <summary>True when the Overwhelmed rule has stopped stamina regeneration.</summary>
        public bool IsStaminaRegenBlocked => IsOverwhelmed && Overwhelmed.RegenMultiplierWhenOverwhelmed <= 0f;
        /// <summary>Dead (health at zero).</summary>
        public bool IsDead => Health != null && Health.IsDead;
        /// <summary>Block is up this frame.</summary>
        public bool IsBlocking { get; private set; }
        /// <summary>Sprinting this frame.</summary>
        public bool IsSprinting { get; private set; }
        /// <summary>Crouch held this frame.</summary>
        public bool IsCrouching { get; private set; }
        /// <summary>Mid-dodge.</summary>
        public bool IsDodging { get; private set; }
        /// <summary>Inside the dodge's invulnerability window.</summary>
        public bool IsInvulnerable => IsDodging && _dodgeTimer < _config.DodgeInvulnerableTime;
        /// <summary>Flinched or guard-broken: cannot act.</summary>
        public bool IsStunned => _stunTimer > 0f;
        /// <summary>True when a swing may start.</summary>
        public bool CanAttack => _initialized && !IsDead && !IsStunned && !IsDodging && !IsBlocking;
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
            Stamina = new StaminaModel(_config.MaxStamina, _config.StaminaRegenPerSecond, _config.StaminaRegenDelay);
            Health = new HealthModel(_config.MaxHealth);
            Health.OnDied += HandleDied;
            Overwhelmed = _overwhelmedConfig.CreateRule();
            _input ??= new KeyboardMouseInput(_config);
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
                IsBlocking = IsSprinting = IsDodging = false;
                MoveCharacter(Vector3.zero, dt);
                return;
            }

            _stunTimer -= dt;
            _dodgeCooldownTimer -= dt;
            bool canAct = !IsStunned;

            _yaw += input.LookDegrees.x;
            _pitch = Mathf.Clamp(_pitch - input.LookDegrees.y, -_config.MaxPitch, _config.MaxPitch);
            ApplyView();

            IsCrouching = input.CrouchHeld && !IsDodging;
            UpdateHeight(dt);

            if (input.DodgePressed && canAct && !IsDodging && _dodgeCooldownTimer <= 0f
                && (_sword == null || _sword.CanBeInterruptedByDodge)
                && Stamina.TrySpend(_config.DodgeStaminaCost))
            {
                StartDodge(input.Move);
            }

            IsBlocking = input.BlockHeld && canAct && !IsDodging
                         && (_sword == null || _sword.IsIdle) && Stamina.CanStartAction;

            if (input.AttackPressed && _sword != null) _sword.RequestAttack();

            Vector3 planar;
            if (IsDodging)
            {
                IsSprinting = false;
                _dodgeTimer += dt;
                planar = _dodgeDirection * (_config.DodgeDistance / _config.DodgeDuration);
                if (_dodgeTimer >= _config.DodgeDuration)
                {
                    IsDodging = false;
                    _dodgeCooldownTimer = _config.DodgeCooldown;
                    _planarVelocity = Vector3.zero;
                }
            }
            else
            {
                planar = ComputeWalkVelocity(input, canAct, dt);
            }

            MoveCharacter(planar, dt);

            float regen = Overwhelmed.RegenMultiplier(EngagedCount);
            if (IsBlocking) regen *= _config.BlockRegenMultiplier;
            Stamina.Tick(dt, regen);
        }

        private Vector3 ComputeWalkVelocity(FighterInputFrame input, bool canAct, float dt)
        {
            bool swinging = _sword != null && !_sword.IsIdle;
            float speed = _config.WalkSpeed;
            IsSprinting = false;

            if (IsCrouching)
            {
                speed = _config.CrouchSpeed;
            }
            else if (input.SprintHeld && input.Move.y > 0.1f && canAct && !IsBlocking && !swinging && Stamina.CanStartAction)
            {
                speed = _config.SprintSpeed;
                IsSprinting = true;
                Stamina.Drain(_config.SprintStaminaPerSecond * dt);
            }

            if (IsBlocking) speed *= _config.BlockMoveSpeedMultiplier;
            if (swinging) speed *= 0.6f;
            if (!canAct) speed *= 0.3f;

            Vector3 wish = transform.TransformDirection(new Vector3(input.Move.x, 0f, input.Move.y)) * speed;
            _planarVelocity = Vector3.MoveTowards(_planarVelocity, wish, _config.Acceleration * dt);
            return _planarVelocity;
        }

        private void StartDodge(Vector2 move)
        {
            IsDodging = true;
            IsBlocking = false;
            _dodgeTimer = 0f;
            _dodgeDirection = move.sqrMagnitude > 0.01f
                ? transform.TransformDirection(new Vector3(move.x, 0f, move.y)).normalized
                : -transform.forward;
            if (_sword != null) _sword.Cancel();
        }

        private void MoveCharacter(Vector3 planar, float dt)
        {
            if (_controller.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            _verticalVelocity += _config.Gravity * dt;
            _controller.Move((planar + Vector3.up * _verticalVelocity) * dt);
        }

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
            _controller.height = _height;
            _controller.center = new Vector3(0f, _height * 0.5f, 0f);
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
            if (!_initialized || IsDead) return new DamageResult(HitOutcome.Dodged, 0f, 0f, false);

            Vector3 toAttacker = hit.SourcePosition - transform.position;
            toAttacker.y = 0f;
            bool fromFront = toAttacker.sqrMagnitude < 0.0001f
                             || Vector3.Angle(transform.forward, toAttacker) <= _config.BlockArcHalfAngle;

            var tuning = new BlockTuning(_config.BlockStaminaPerDamage, _config.BlockChipDamageFraction,
                Overwhelmed.GuardCostMultiplier(EngagedCount));
            var defense = new DefenseState(IsBlocking, IsInvulnerable, fromFront, Stamina.Current);
            DamageResult result = DamageResolver.Resolve(hit.Damage, defense, tuning);

            Stamina.Drain(result.StaminaDamage);
            Health.TakeDamage(result.HealthDamage);

            if (result.Outcome == HitOutcome.GuardBroken)
            {
                _stunTimer = _config.GuardBreakStunDuration;
                IsBlocking = false;
                if (_sword != null) _sword.Cancel();
            }
            else if (result.Outcome == HitOutcome.Hit)
            {
                _stunTimer = Mathf.Max(_stunTimer, _config.HitFlinchDuration);
                if (_sword != null) _sword.Cancel();
            }

            OnHitReceived?.Invoke(result);
            return result;
        }

        private void HandleDied()
        {
            if (_sword != null) _sword.Cancel();
            OnDied?.Invoke();
        }
    }
}
