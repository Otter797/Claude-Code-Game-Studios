using System;
using System.Collections.Generic;
using Gravelight.Combat;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Game;
using UnityEngine;

namespace Gravelight.Player
{
    /// <summary>
    /// The player's melee weapon (any class): a buffered LMB combo of attacks, each with windup,
    /// active and recovery phases. The weapon you see is the hitbox: during the active phase the
    /// held weapon is swung along its path (<see cref="BladePath"/>), fist at arm's length from the
    /// shoulder and aimed where the player looks, and its own blade (measured from the model, hilt
    /// to tip) is traced every frame in small steps. The first body zone the blade touches is hit
    /// (head, torso, arm, leg); a wall it meets first stops the swing with a recoil. A short knife
    /// reaches a short way, a greatsword far.
    /// </summary>
    public sealed class LongswordAttack : MonoBehaviour
    {
        private enum Phase { Idle, Windup, Active, Recovery }

        private struct Pose
        {
            public Vector3 Position;
            public Quaternion Rotation;
            public Pose(Vector3 p, Vector3 euler) { Position = p; Rotation = Quaternion.Euler(euler); }
            public Pose(Vector3 p, Quaternion r) { Position = p; Rotation = r; }
        }

        private static readonly Pose IdlePose = new Pose(new Vector3(0.32f, -0.38f, 0.55f), new Vector3(35f, 0f, -15f));
        private static readonly Pose BlockPose = new Pose(new Vector3(0.05f, -0.12f, 0.55f), new Vector3(10f, 0f, 82f));
        /// <summary>Where swings turn about, in the eyes' frame: the right shoulder.</summary>
        public static readonly Vector3 ShoulderOffset = new Vector3(0.18f, -0.25f, 0f);
        /// <summary>Shoulder to fist in a swing, metres: the fist travels at this distance round the shoulder.</summary>
        public const float ArmLength = 0.62f;
        /// <summary>Where the striking part starts above the fist, metres (the hilt and guard do not cut).</summary>
        public const float HiltClearance = 0.06f;
        private static readonly RaycastHit[] WallHits = new RaycastHit[8];
        private float _bladeTo = 1.1f;
        private float _restRaise;

        [SerializeField] private LongswordConfig _config;
        [SerializeField] private FighterController _owner;
        [SerializeField] private Transform _viewModel;

        private readonly Dictionary<IDamageable, int> _hitCounts = new Dictionary<IDamageable, int>();
        private ComboModel _combo;
        private Phase _phase;
        private float _phaseTime;
        private float _bufferTimer;
        private int _step;
        private bool _bash;
        private float _traced;
        private bool _initialized;

        /// <summary>Raised when a swing starts, with its combo step (0-based; -1 for a shield bash).</summary>
        public event Action<int> OnSwingStarted;

        /// <summary>Raised for each target a swing hits.</summary>
        public event Action<IDamageable, DamageResult> OnHitLanded;

        /// <summary>Raised when a swing hits a wall and bounces off, with where.</summary>
        public event Action<Vector3> OnBounced;

        /// <summary>No swing in progress.</summary>
        public bool IsIdle => _phase == Phase.Idle;
        /// <summary>The blade is in its damaging window.</summary>
        public bool IsActive => _phase == Phase.Active;
        /// <summary>Combo step of the current or last swing (0-based).</summary>
        public int CurrentStep => _step;
        /// <summary>The zone the last hit landed on.</summary>
        public HitZone LastZone { get; private set; }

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

        /// <summary>Fist to the held weapon's tip, metres, as drawn.</summary>
        public float BladeLength => _bladeTo;

        /// <summary>Shoulder to the weapon's tip at full stretch: how far it can hit.</summary>
        public float Reach => ArmLength + _bladeTo;

        /// <summary>Where a held weapon rests in the view, in the eyes' frame, <paramref name="raise"/> metres higher than a longsword.</summary>
        public static Vector3 RestPosition(float raise = 0f) => IdlePose.Position + Vector3.up * Mathf.Max(0f, raise);

        /// <summary>How a held weapon is turned at rest, in the eyes' frame.</summary>
        public static Quaternion RestRotation => IdlePose.Rotation;

        /// <summary>
        /// Lifts where the weapon rests on screen (a short one would show only its tip). Swings, blocks and
        /// reach do not change: they are traced from the shoulder, not from where the weapon rests.
        /// </summary>
        public void SetRestRaise(float metres) => _restRaise = Mathf.Max(0f, metres);

        /// <summary>Sets the weapon's length (fist to tip, metres) by hand; <see cref="FitBladeToModel"/> measures it.</summary>
        public void SetBladeLength(float metres) => _bladeTo = Mathf.Max(HiltClearance + 0.1f, metres);

        /// <summary>
        /// Measures the held weapon: the farthest point of anything drawn under the view model along
        /// its blade axis (local +Y from the fist). Call after the model or stand-in changes. With
        /// nothing drawn the length stays as it was.
        /// </summary>
        public void FitBladeToModel()
        {
            if (_viewModel == null) return;
            Matrix4x4 toView = _viewModel.worldToLocalMatrix;
            float top = 0f;
            bool drawn = false;
            foreach (Renderer r in _viewModel.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (r.TryGetComponent(out Flipbook _)) continue;   // a glow round the weapon is no part of it
                drawn = true;
                Bounds b = r.localBounds;
                Matrix4x4 m = toView * r.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    top = Mathf.Max(top, m.MultiplyPoint3x4(corner).y);
                }
            }
            if (drawn) SetBladeLength(top);
        }

        /// <summary>Changes the melee weapon (class or loadout change).</summary>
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

        /// <summary>Interrupts the swing and breaks the combo (hit, stagger, death).</summary>
        public void Cancel()
        {
            _phase = Phase.Idle;
            _phaseTime = 0f;
            _bufferTimer = 0f;
            _bash = false;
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
            FitBladeToModel();
        }

        private SwingStep Current => _bash ? _config.ShieldBash : _config.Steps[_step];

        private void Update()
        {
            if (!_initialized || _owner.Health == null) return;
            float dt = Time.deltaTime;
            _bufferTimer -= dt;
            _phaseTime += dt;

            if (_owner.IsDead)
            {
                _phase = Phase.Idle;
                UpdatePose(dt);
                return;
            }

            SwingStep s = Current;
            switch (_phase)
            {
                case Phase.Windup:
                    if (_phaseTime >= s.Windup)
                    {
                        Enter(Phase.Active);
                        _traced = 0f;
                        Trace(s, 0f);
                    }
                    break;
                case Phase.Active:
                    float t = Mathf.Clamp01(_phaseTime / s.Active);
                    Trace(s, t);
                    if (_phase == Phase.Active && _phaseTime >= s.Active) Enter(Phase.Recovery);
                    break;
                case Phase.Recovery:
                    float recovery = s.Recovery * _owner.Modifiers.SwingRecovery;   // Relentless
                    if (_phaseTime >= recovery)
                    {
                        if (!_bash) _combo.EndAttack(Time.time);
                        _bash = false;
                        Enter(Phase.Idle);
                    }
                    else if (_bufferTimer > 0f && !_bash && _phaseTime >= recovery * _config.RecoveryCancelPoint)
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
            // With a shield raised, LMB bashes instead of swinging.
            if (_config.Shield && _owner.IsBlocking && !_owner.IsDead && !_owner.IsStunned)
            {
                _bash = true;
                _bufferTimer = 0f;
                _hitCounts.Clear();
                Enter(Phase.Windup);
                OnSwingStarted?.Invoke(-1);
                return;
            }
            if (!_owner.CanAttack) return;
            int step = _combo.PeekStep(Time.time);
            _combo.BeginAttack(Time.time);
            _step = step;
            _bash = false;
            _bufferTimer = 0f;
            _hitCounts.Clear();
            Enter(Phase.Windup);
            OnSwingStarted?.Invoke(step);
        }

        private void Enter(Phase phase)
        {
            _phase = phase;
            _phaseTime = 0f;
        }

        /// <summary>
        /// The swing frame in the world: the shoulder, turned so the path's centre line meets the
        /// crosshair at <see cref="AimAt"/> of the attack's reach (an overhead lands where you look).
        /// </summary>
        public static void SwingFrame(Transform eyes, float reach, out Vector3 shoulder, out Quaternion aim)
        {
            shoulder = eyes.position + eyes.rotation * ShoulderOffset;
            Vector3 target = eyes.position + eyes.forward * Mathf.Max(0.5f, reach * AimAt);
            aim = Quaternion.LookRotation(target - shoulder, eyes.up);
        }

        /// <summary>Share of the reach at which a swing's centre line crosses the crosshair.</summary>
        public const float AimAt = 0.75f;

        /// <summary>
        /// The held weapon at <paramref name="t"/> through an attack, in the world: the fist
        /// (<paramref name="grip"/>) and a rotation whose +Y runs up the blade and whose -X edge leads.
        /// Arcs carry the fist round the shoulder at arm's length; a thrust drives it straight out.
        /// </summary>
        public static void WeaponPose(Transform eyes, SwingPath path, float t, float bladeLength, out Vector3 grip, out Quaternion rotation)
        {
            SwingFrame(eyes, ArmLength + bladeLength, out Vector3 shoulder, out Quaternion aim);
            Vector3 dir = aim * Direction(path, t);
            float handOut = path == SwingPath.Thrust ? Mathf.Lerp(0.2f, ArmLength + 0.1f, Mathf.Clamp01(t)) : ArmLength;
            grip = shoulder + dir * handOut;
            Vector3 motion = path == SwingPath.Thrust ? Vector3.zero : aim * Direction(path, Mathf.Min(1f, t + 0.05f)) - dir;
            if (motion.sqrMagnitude < 1e-6f) motion = eyes.right;
            Vector3 forward = Vector3.Cross(motion.normalized, dir);
            if (forward.sqrMagnitude < 1e-6f) forward = eyes.forward;
            rotation = Quaternion.LookRotation(forward.normalized, dir);
        }

        // The unit direction of the blade at `t` along a path, in the swing frame.
        private static Vector3 Direction(SwingPath path, float t)
        {
            BladePath.At(path, t, 1f, 0f, out Vec3 h, out Vec3 p);
            return (HitBody.ToVector(p) - HitBody.ToVector(h)).normalized;
        }

        // The striking part of the blade at `t`: from just above the fist to the tip.
        private void BladeAt(SwingStep s, float t, out Vector3 fist, out Vector3 hand, out Vector3 tip)
        {
            WeaponPose(_owner.Eyes, s.Path, t, _bladeTo, out fist, out Quaternion r);
            Vector3 up = r * Vector3.up;
            hand = fist + up * HiltClearance;
            tip = fist + up * _bladeTo;
        }

        // Moves the blade from where it was last traced to `t`, in steps fine enough not to skip a body.
        private void Trace(SwingStep s, float t)
        {
            int steps = BladePath.Steps(s.Path, _traced, t, Reach);
            for (int i = 1; i <= steps; i++)
            {
                float at = Mathf.Lerp(_traced, t, i / (float)steps);
                BladeAt(s, at, out Vector3 fist, out Vector3 hand, out Vector3 tip);
                if (TestBlade(s, fist, hand, tip, at)) return;   // bounced
            }
            _traced = t;
        }

        // One blade position: walls first, then bodies. Returns true if the swing bounced off a wall.
        private bool TestBlade(SwingStep s, Vector3 fist, Vector3 hand, Vector3 tip, float at)
        {
            int maxHits = Mathf.Max(1, s.Hits);
            float wall = WallAlong(fist, tip, out Vector3 wallPoint);
            wall = wall < float.MaxValue ? wall - (hand - fist).magnitude : wall;   // measured from the blade's start
            _skip.Clear();
            foreach (KeyValuePair<IDamageable, int> pair in _hitCounts)
                if (pair.Value >= maxHits || (pair.Value >= 1 && at < 0.5f)) _skip.Add(pair.Key);

            // A body nearer the hand than the wall is cut first; one beyond it is shielded by the wall.
            while (_hitCounts.Count < _config.Cleave || _skip.Count < _hitCounts.Count)
            {
                HitBody body = HitBody.FirstTouched(hand, tip, _config.BladeRadius, _owner, _skip, out HitZone zone, out Vector3 point);
                if (body == null) break;
                if ((point - hand).magnitude > wall) break;
                if (!_hitCounts.ContainsKey(body.Owner) && _hitCounts.Count >= _config.Cleave) break;
                if (zone == HitZone.Arm) zone = ThroughTheArm(s, body, at, zone, ref point);
                Land(s, body.Owner, zone, point, fist);
                _skip.Add(body.Owner);
            }

            // A thrust goes straight in and comes straight out: the wall stops the point but never
            // turns the swing back.
            if (wall < float.MaxValue && s.Path != SwingPath.Thrust)
            {
                Bounce(wallPoint);
                return true;
            }
            return false;
        }

        private readonly List<IDamageable> _skip = new List<IDamageable>();

        /// <summary>Degrees (or, for a thrust, tenths of reach) a cut carries on through an arm into what is behind it.</summary>
        public const float CutThroughDegrees = 14f;

        // A cut that meets an arm first carries on into the body behind it: the next few degrees of
        // the path decide. Only a blow that stays on the arm counts as an arm hit.
        private HitZone ThroughTheArm(SwingStep s, HitBody body, float at, HitZone zone, ref Vector3 point)
        {
            float sweep = BladePath.SweepDegrees(s.Path);
            float ahead = sweep > 0f ? CutThroughDegrees / sweep : 0.3f;
            for (int k = 1; k <= 3; k++)
            {
                float t = Mathf.Min(1f, at + ahead * k / 3f);
                BladeAt(s, t, out _, out Vector3 hand, out Vector3 tip);
                if (!body.Touch(hand, tip, _config.BladeRadius, out HitZone z, out Vector3 at3)) continue;
                if (z != HitZone.Arm)   // carried on into the head, chest or (a low cut past the hand) a leg
                {
                    point = at3;
                    return z;
                }
            }
            return zone;
        }

        /// <summary>Where on the blade the last hit landed: 0 at the hilt, 1 at the tip.</summary>
        public float LastAlongBlade { get; private set; }

        /// <summary>The sweet-spot multiplier of the last hit (1 = full damage).</summary>
        public float LastSweetSpot { get; private set; } = 1f;

        private void Land(SwingStep s, IDamageable target, HitZone zone, Vector3 point, Vector3 fist)
        {
            _hitCounts.TryGetValue(target, out int count);
            _hitCounts[target] = count + 1;
            LastZone = zone;
            LastAlongBlade = Mathf.Clamp01(((point - fist).magnitude - HiltClearance) / Mathf.Max(0.01f, _bladeTo - HiltClearance));
            LastSweetSpot = _bash ? 1f : SweetSpot.Multiplier(LastAlongBlade, _config.SweetSpotStart, _config.HiltDamage);
            float damage = s.Damage * LastSweetSpot * _owner.Modifiers.DamageDealt;
            if (target is Component body)
            {
                // Backstab: how far the attacker is round from where the target faces.
                Vector3 fromTarget = _owner.transform.position - body.transform.position;
                fromTarget.y = 0f;
                if (fromTarget.sqrMagnitude > 0.0001f) damage *= _owner.Modifiers.BackstabFor(Vector3.Angle(body.transform.forward, fromTarget));
            }
            if (_owner.Modifiers.AmbushDamage > 1f && _owner.ConsumeAmbush()) damage *= _owner.Modifiers.AmbushDamage;
            DamageResult result = target.ReceiveHit(new Hit(damage, _owner.transform.position, _owner.gameObject, DamageKind.Physical, zone, point, _config.ArmorCounts));
            if (target is Enemies.BanditAI bandit && !bandit.IsDead)
            {
                if (_bash) bandit.Stagger(_config.BashStagger, _owner.transform.position, 1.2f);
                else if (_config.StaggerBonus > 0f && result.HealthDamage > 0f && bandit.StaggersToHits) bandit.Stagger(_config.StaggerBonus, _owner.transform.position, 0.4f);
            }
            if (_config.ManaPerHit > 0f && result.HealthDamage > 0f && _owner.TryGetComponent(out Skills.SkillCaster caster))
                caster.Mana?.Restore(_config.ManaPerHit);
            OnHitLanded?.Invoke(target, result);
        }

        /// <summary>
        /// How far along the blade (metres from the hand) it meets a wall, pillar, door or prop;
        /// float.MaxValue when clear. Floors and ceilings don't count, nor do bodies.
        /// </summary>
        private float WallAlong(Vector3 hand, Vector3 tip, out Vector3 point)
        {
            point = tip;
            Vector3 dir = tip - hand;
            float length = dir.magnitude;
            if (length < 0.001f) return float.MaxValue;
            int count = Physics.RaycastNonAlloc(hand, dir / length, WallHits, length, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                RaycastHit h = WallHits[i];
                if (Mathf.Abs(h.normal.y) > 0.6f) continue;
                if (h.collider.GetComponentInParent<IDamageable>() != null) continue;
                if (h.collider.GetComponentInParent<HitBody>() != null) continue;
                if (h.distance < best)
                {
                    best = h.distance;
                    point = h.point;
                }
            }
            return best;
        }

        private void Bounce(Vector3 at)
        {
            Enter(Phase.Recovery);
            _combo.Reset();
            _bufferTimer = 0f;
            _owner.Recoil();
            OnBounced?.Invoke(at);
        }

        // ---------------------------------------------------------------- the held weapon

        private void UpdatePose(float dt)
        {
            if (_viewModel == null) return;
            SwingStep s = Current;
            switch (_phase)
            {
                case Phase.Windup:
                    Blend(HeldPose(s, 0f), s.Windup > 0f ? Mathf.Clamp01(_phaseTime / s.Windup) : 1f);
                    break;
                case Phase.Active:
                    // Exactly where the blade was traced this frame: what you see is what hits.
                    Pose p = HeldPose(s, Mathf.Min(_traced, Mathf.Clamp01(_phaseTime / s.Active)));
                    _viewModel.localPosition = p.Position;
                    _viewModel.localRotation = p.Rotation;
                    break;
                default:
                    Pose rest = _owner.IsBlocking ? BlockPose : IdlePose;
                    Vector3 at = _owner.IsBlocking ? rest.Position : RestPosition(_restRaise);
                    float k = 1f - Mathf.Exp(-14f * dt);
                    _viewModel.localPosition = Vector3.Lerp(_viewModel.localPosition, at, k);
                    _viewModel.localRotation = Quaternion.Slerp(_viewModel.localRotation, rest.Rotation, k);
                    break;
            }
        }

        // The held weapon at `t` along the attack, in its parent's frame: the same pose the hits are traced with.
        private Pose HeldPose(SwingStep s, float t)
        {
            WeaponPose(_owner.Eyes, s.Path, t, _bladeTo, out Vector3 grip, out Quaternion rotation);
            Transform parent = _viewModel.parent;
            if (parent == null) return new Pose(grip, rotation);
            return new Pose(parent.InverseTransformPoint(grip), Quaternion.Inverse(parent.rotation) * rotation);
        }

        private void Blend(Pose target, float t)
        {
            _viewModel.localPosition = Vector3.Lerp(_viewModel.localPosition, target.Position, t);
            _viewModel.localRotation = Quaternion.Slerp(_viewModel.localRotation, target.Rotation, t);
        }
    }
}
