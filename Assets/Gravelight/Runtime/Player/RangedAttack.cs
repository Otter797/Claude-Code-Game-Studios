using System;
using Gravelight.Config;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Player
{
    /// <summary>
    /// The bow: hold attack (LMB) to draw, release to loose an arrow; hold aim (RMB) to narrow the
    /// view. Arrows come from <see cref="AmmoSource"/> (the raid's carried arrows); with no source
    /// (tests, the arena without a raid) arrows are unlimited. Enabled only for a bow class.
    /// <example><code>
    /// ranged.Configure(bowConfig, fighter, camera, viewModel);
    /// ranged.AmmoSource = () => carry.Gear.TryRemove("arrows");
    /// </code></example>
    /// </summary>
    public sealed class RangedAttack : MonoBehaviour
    {
        [SerializeField] private BowConfig _config;
        [SerializeField] private FighterController _owner;
        [SerializeField] private Camera _camera;
        [SerializeField] private Transform _viewModel;

        private float _held;
        private bool _drawing;
        private float _recovery;
        private float _baseFov = -1f;
        private Vector3 _viewHome;
        private bool _viewHomeSet;

        /// <summary>Uses up one arrow; false when out. Null = unlimited.</summary>
        public Func<bool> AmmoSource { get; set; }
        /// <summary>Arrows left, for the HUD. Null = unlimited.</summary>
        public Func<int> AmmoCount { get; set; }
        /// <summary>Draw fraction 0-1 (0 when not drawing).</summary>
        public float Draw => _drawing && _config != null ? BowMath.Draw(_held, _config.DrawTime * DrawTimeMultiplier) : 0f;
        /// <summary>True while the bow is drawn.</summary>
        public bool IsDrawing => _drawing;
        /// <summary>True while aiming (RMB).</summary>
        public bool IsAiming { get; private set; }
        /// <summary>The bow tuning.</summary>
        public BowConfig Config => _config;
        /// <summary>Raised when an arrow is loosed.</summary>
        public event Action<ArrowProjectile> OnLoosed;
        /// <summary>Raised when a shot is tried with no arrows.</summary>
        public event Action OnOutOfArrows;

        private float DrawTimeMultiplier => _owner != null ? _owner.Modifiers.DrawTime : 1f;

        /// <summary>Wires dependencies.</summary>
        public void Configure(BowConfig config, FighterController owner, Camera camera, Transform viewModel)
        {
            _config = config;
            _owner = owner;
            _camera = camera;
            _viewModel = viewModel;
        }

        /// <summary>Looses an arrow now at <paramref name="draw"/>, if one is left (Disengage).</summary>
        public bool LooseNow(float draw)
        {
            if (_config == null || _owner == null || _owner.IsDead) return false;
            if (AmmoSource != null && !AmmoSource())
            {
                OnOutOfArrows?.Invoke();
                return false;
            }
            BowSettings s = _config.ToSettings();
            draw = Mathf.Max(draw, s.MinDraw);
            Transform eyes = _owner.Eyes;
            Vector3 velocity = eyes.forward * (BowMath.Speed(s, draw) * _owner.Modifiers.ArrowSpeed);
            ArrowProjectile arrow = ArrowProjectile.Loose(_owner, eyes.position + eyes.forward * 0.5f, velocity,
                BowMath.Damage(s, draw), _config.Gravity, _config.Lifetime, _config.StuckLifetime, _config.ArrowColor);
            _recovery = _config.Recovery;
            OnLoosed?.Invoke(arrow);
            return true;
        }

        private void OnDisable()
        {
            _drawing = false;
            _held = 0f;
            IsAiming = false;
            if (_camera != null && _baseFov > 0f) _camera.fieldOfView = _baseFov;
            if (_viewModel != null && _viewHomeSet) _viewModel.localPosition = _viewHome;
        }

        /// <summary>The field of view to return to after aiming (the player's setting).</summary>
        public void SetBaseFieldOfView(float degrees) => _baseFov = degrees;

        private void Update()
        {
            if (_config == null || _owner == null || _owner.Health == null) return;
            if (_camera != null && _baseFov < 0f) _baseFov = _camera.fieldOfView;
            if (_viewModel != null && !_viewHomeSet)
            {
                _viewHome = _viewModel.localPosition;
                _viewHomeSet = true;
            }

            float dt = Time.deltaTime;
            _recovery -= dt;
            FighterInputFrame input = _owner.LastInput;
            bool canShoot = !_owner.IsDead && !_owner.IsStunned && !_owner.IsDodging && !_owner.IsForcedMoving;

            IsAiming = input.BlockHeld && canShoot;
            if (_camera != null && _baseFov > 0f)
            {
                float target = IsAiming ? _config.AimFieldOfView : _baseFov;
                _camera.fieldOfView = Mathf.MoveTowards(_camera.fieldOfView, target, 120f * dt);
            }

            if (!canShoot)
            {
                _drawing = false;
                _held = 0f;
            }
            else if (!_drawing && input.AttackHeld && _recovery <= 0f && _owner.Stamina.CanStartAction)
            {
                _drawing = true;
                _held = 0f;
            }
            else if (_drawing && input.AttackHeld)
            {
                _held += dt;
                if (Draw >= 1f) _owner.Stamina.Drain(_config.HoldStaminaPerSecond * dt);
            }
            else if (_drawing && !input.AttackHeld)
            {
                float draw = Draw;
                _drawing = false;
                _held = 0f;
                if (BowMath.CanLoose(_config.ToSettings(), draw)) LooseNow(draw);
            }

            if (_viewModel != null && _viewHomeSet) _viewModel.localPosition = _viewHome + new Vector3(0f, 0f, -0.18f * Draw);
        }
    }
}
