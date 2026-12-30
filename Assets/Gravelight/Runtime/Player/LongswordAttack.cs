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

        // For a weapon that does not say where it rests.
        private static readonly HeldPose Resting = HeldPose.Of(new Vector3(0.25f, -0.27f, 0.48f), new Vector3(-0.1f, 0.82f, 0.56f), new Vector3(-0.2f, -0.45f, 0.85f));
        /// <summary>Where swings turn about, in the eyes' frame: the right shoulder.</summary>
        public static Vector3 ShoulderOffset => SwingMotion.Shoulder;
        /// <summary>Shoulder to fist in a swing, metres: the fist travels at this distance round the shoulder.</summary>
        public const float ArmLength = SwingMotion.ArmLength;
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
        private bool _bash, _bounced;
        private float _traced;
        private HeldPose _from;              // where the weapon was when the blow began
        private float _paused, _owed;        // how much longer it hangs in what it hit, and how much sooner it recovers for that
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
        /// <summary>The path of the current or last swing.</summary>
        public SwingPath CurrentPath => Current.Path;
        /// <summary>What says where the weapon rests; null = it rests where a plain sword does.</summary>
        public WeaponView View { get; set; }
        /// <summary>The blow in progress is the left hand's (the second of a pair).</summary>
        public bool StrikesLeft => _phase != Phase.Idle && LeftStrikes(Current.Path);
        /// <summary>Where the striking weapon is drawn now, in the camera's frame.</summary>
        public HeldPose Drawn { get; private set; }
        /// <summary>How far the shield is pushed out in a bash, 0 to 1.</summary>
        public float Bash => !_bash ? 0f : _phase switch
        {
            Phase.Windup => -0.25f * Mathf.Sin(Mathf.Clamp01(_phaseTime / Mathf.Max(0.01f, Current.Windup)) * Mathf.PI * 0.5f),
            Phase.Active => Mathf.Lerp(-0.25f, 1f, Mathf.Clamp01(_phaseTime / Current.Active)),
            Phase.Recovery => 1f - Mathf.SmoothStep(0f, 1f, _phaseTime / Mathf.Max(0.01f, Current.Recovery)),
            _ => 0f,
        };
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
        public static Vector3 RestPosition(float raise = 0f) => Resting.Fist + Vector3.up * Mathf.Max(0f, raise);

        /// <summary>How a held weapon is turned at rest, in the eyes' frame.</summary>
        public static Quaternion RestRotation => Resting.Turn;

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

        private SwingStep Current => _bash ? _config.ShieldBash : _config.Steps[Mathf.Clamp(_step, 0, _config.Steps.Length - 1)];

        // Of a pair, the left one cuts from the left.
        private bool LeftStrikes(SwingPath path) =>
            !_bash && View != null && View.Twin && (path == SwingPath.SlashLeftToRight || path == SwingPath.DiagonalLeftToRight);

        private void Update()
        {
            if (!_initialized || _owner.Health == null) return;
            float dt = Time.deltaTime;
            _bufferTimer -= dt;
            float hangs = _phase == Phase.Active ? Mathf.Min(_paused, dt) * (1f - HangingSpeed) : 0f;
            _paused = Mathf.Max(0f, _paused - dt);
            _owed += hangs;
            _phaseTime += dt - hangs;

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
                    float recovery = RecoveryOf(s);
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

        // How fast a blade still goes while it hangs in what it hit, for its own speed.
        private const float HangingSpeed = 0.12f;

        private float RecoveryOf(SwingStep s) => Mathf.Max(0.05f, s.Recovery * _owner.Modifiers.SwingRecovery - _owed);   // Relentless

        private void Begin()
        {
            _bufferTimer = 0f;
            _hitCounts.Clear();
            _bounced = false;
            _paused = _owed = 0f;
            Transform hand = _viewModel;
            _from = hand == null ? Resting : new HeldPose(hand.localPosition, hand.localRotation);
            if (LeftStrikes(Current.Path)) _from = _from.Mirrored;
            Enter(Phase.Windup);
        }

        private void TryStartSwing()
        {
            // With a shield raised, LMB bashes instead of swinging.
            if (_config.Shield && _owner.IsBlocking && !_owner.IsDead && !_owner.IsStunned)
            {
                _bash = true;
                Begin();
                OnSwingStarted?.Invoke(-1);
                return;
            }
            if (!_owner.CanAttack) return;
            int step = _combo.PeekStep(Time.time);
            _combo.BeginAttack(Time.time);
            _step = step;
            _bash = false;
            Begin();
            OnSwingStarted?.Invoke(step);
        }

        private void Enter(Phase phase)
        {
            _phase = phase;
            _phaseTime = 0f;
        }

        /// <summary>
        /// Where hits are traced at <paramref name="t"/> through an attack, in the world: the fist (<paramref name="grip"/>) at the end of
        /// a straight arm, and a rotation whose +Y runs up the blade and whose +X edge leads (see <see cref="SwingMotion.Traced"/>).
        /// </summary>
        public static void WeaponPose(Transform eyes, SwingPath path, float t, float bladeLength, out Vector3 grip, out Quaternion rotation, bool left = false)
        {
            HeldPose p = SwingMotion.Traced(path, Mathf.Clamp01(t), bladeLength, left);
            grip = eyes.position + eyes.rotation * p.Fist;
            rotation = eyes.rotation * p.Turn;
        }

        // The striking part of the blade at `t`: from just above the fist to the tip.
        private void BladeAt(SwingStep s, float t, out Vector3 fist, out Vector3 hand, out Vector3 tip)
        {
            WeaponPose(_owner.Eyes, s.Path, t, _bladeTo, out fist, out Quaternion r, LeftStrikes(s.Path));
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
            _paused = Mathf.Max(_paused, _config.HitPause);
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
            _bounced = true;
            _combo.Reset();
            _bufferTimer = 0f;
            _owner.Recoil();
            OnBounced?.Invoke(at);
        }

        // ---------------------------------------------------------------- the held weapon

        private void UpdatePose(float dt)
        {
            if (_viewModel == null) return;
            HeldPose home = View != null ? View.Home : new HeldPose(RestPosition(_restRaise), RestRotation), now = home;
            SwingStep s = Current;
            bool left = StrikesLeft;
            if (!_bash)
            {
                HeldPose own = left ? home.Mirrored : home;
                switch (_phase)
                {
                    case Phase.Windup:
                        now = SwingMotion.Raise(_from, s.Path, _phaseTime, s.Windup, s.Active, _bladeTo, left);
                        break;
                    case Phase.Active:
                        // Its tip is where the blade was traced this frame: what you see is what hits.
                        now = SwingMotion.Strike(s.Path, Mathf.Min(_traced, Mathf.Clamp01(_phaseTime / s.Active)), _bladeTo, left);
                        break;
                    case Phase.Recovery:
                        now = SwingMotion.Recover(s.Path, _bounced ? _traced : 1f, own, _phaseTime, RecoveryOf(s), s.Active, _bladeTo, left, _bounced);
                        break;
                }
            }
            Drawn = InView(now);
            HeldPose shown = left ? home : Drawn;
            _viewModel.SetLocalPositionAndRotation(shown.Fist, shown.Turn);
        }

        // From the eyes' frame to that of what the weapon hangs on: the camera may be shaken for a moment.
        private HeldPose InView(HeldPose p)
        {
            Transform parent = _viewModel.parent, eyes = _owner.Eyes;
            if (_phase != Phase.Active || parent == null || eyes == null) return p;
            return new HeldPose(parent.InverseTransformPoint(eyes.position + eyes.rotation * p.Fist), Quaternion.Inverse(parent.rotation) * (eyes.rotation * p.Turn));
        }
    }
}
