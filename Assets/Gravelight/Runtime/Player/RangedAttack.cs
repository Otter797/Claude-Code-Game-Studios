using System;
using Gravelight.Config;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Player
{
    /// <summary>
    /// A ranged weapon, by its <see cref="BowConfig.Mode"/>:
    /// <list type="bullet">
    /// <item>Draw (longbow): hold attack (LMB) to draw, release to loose.</item>
    /// <item>Instant (crossbows): LMB fires at full power, then a reload (walk only for the crossbow).</item>
    /// <item>Thrown (throwing knives): LMB throws one of a few carried; walk over them to pick them up.</item>
    /// <item>Magic (wand, spell orb): LMB spends mana for a bolt or a bursting orb.</item>
    /// </list>
    /// Hold aim (RMB) to narrow the view. Ammunition comes from <see cref="AmmoSource"/> (the raid's
    /// carried arrows or bolts); with no source (tests, the arena without a raid) it is unlimited.
    /// Enabled only for a ranged weapon.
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
        private float _reload;
        private bool _wasHeld;
        private int _inHand;
        private float _baseFov = -1f;
        private Vector3 _viewHome;
        private bool _viewHomeSet;

        /// <summary>Uses up one arrow or bolt; false when out. Null = unlimited.</summary>
        public Func<bool> AmmoSource { get; set; }
        /// <summary>Arrows or bolts left, for the HUD. Null = unlimited.</summary>
        public Func<int> AmmoCount { get; set; }
        /// <summary>Spends mana for a magic shot; false when there is not enough. Null = free.</summary>
        public Func<float, bool> ManaSource { get; set; }
        /// <summary>Draw fraction 0-1 (0 when not drawing).</summary>
        public float Draw => _drawing && _config != null ? BowMath.Draw(_held, _config.DrawTime * DrawTimeMultiplier) : 0f;
        /// <summary>True while the bow is drawn.</summary>
        public bool IsDrawing => _drawing;
        /// <summary>True while aiming (RMB).</summary>
        public bool IsAiming { get; private set; }
        /// <summary>True while a crossbow reloads.</summary>
        public bool IsReloading => _reload > 0f;
        /// <summary>Reload progress 0-1 (1 when loaded).</summary>
        public float Reload => _config == null || _config.ReloadTime <= 0f ? 1f : 1f - Mathf.Clamp01(_reload / _config.ReloadTime);
        /// <summary>Thrown weapons in hand (thrown mode only).</summary>
        public int InHand => _inHand;
        /// <summary>What shows the weapon and the hands; null = the weapon is only slid back a little here.</summary>
        public WeaponView View { get; set; }
        /// <summary>The ranged tuning.</summary>
        public BowConfig Config => _config;
        /// <summary>Raised when an arrow, bolt, knife or spell is loosed.</summary>
        public event Action<ArrowProjectile> OnLoosed;
        /// <summary>Raised when a shot is tried with no arrows, bolts, knives or mana.</summary>
        public event Action OnOutOfArrows;

        private float DrawTimeMultiplier => _owner != null ? _owner.Modifiers.DrawTime : 1f;

        /// <summary>Wires dependencies.</summary>
        public void Configure(BowConfig config, FighterController owner, Camera camera, Transform viewModel)
        {
            _config = config;
            _owner = owner;
            _camera = camera;
            _viewModel = viewModel;
            _inHand = config != null ? config.Carried : 0;
            _reload = 0f;
            _recovery = 0f;
        }

        /// <summary>What it shoots or throws, in plain words ("arrows"); null when there is nothing to run out of, as with magic.</summary>
        public string AmmoName => _config == null || _config.Mode == RangedMode.Magic ? null
            : _config.Mode == RangedMode.Thrown ? "knives" : _config.ArrowItemId == "bolts" ? "bolts" : "arrows";

        /// <summary>How many of them are left. <paramref name="carried"/> = those in the bag; knives are at the belt.</summary>
        public int AmmoLeft(int carried) => _config != null && _config.Mode == RangedMode.Thrown ? _inHand : carried;

        /// <summary>How many there can be at most: knives come back from where they were thrown. 0 = no such number.</summary>
        public int AmmoMost => _config != null && _config.Mode == RangedMode.Thrown ? _config.Carried : 0;

        /// <summary>Picks up a thrown weapon (walked over); false when the belt is full.</summary>
        public bool PickUp()
        {
            if (_config == null || _config.Mode != RangedMode.Thrown || _inHand >= _config.Carried) return false;
            _inHand++;
            return true;
        }

        /// <summary>Looses an arrow now at <paramref name="draw"/>, if one is left (Disengage).</summary>
        public bool LooseNow(float draw)
        {
            if (_config == null || _owner == null || _owner.IsDead) return false;
            if (!TakeAmmo()) return false;
            BowSettings s = _config.ToSettings();
            draw = _config.Mode == RangedMode.Draw ? Mathf.Max(draw, s.MinDraw) : 1f;
            Transform eyes = _owner.Eyes;
            Vector3 velocity = eyes.forward * (BowMath.Speed(s, draw) * _owner.Modifiers.ArrowSpeed);
            // It flies from the eyes, where the crosshair points, and is seen to leave the weapon.
            Vector2 weapon = View != null ? View.ShotFrom : _viewModel != null ? (Vector2)eyes.InverseTransformPoint(_viewModel.position) : Vector2.zero;
            ArrowProjectile arrow = ArrowProjectile.Loose(_owner, eyes.position + eyes.forward * 0.5f, velocity, BowMath.Damage(s, draw), _config, weapon);
            if (_config.Mode == RangedMode.Magic) arrow.Kind = DamageKind.Lightning;
            if (_config.Mode == RangedMode.Thrown) arrow.PickUpBy = this;
            _recovery = Mathf.Max(_config.Recovery, _config.FireInterval);
            if (_config.ReloadTime > 0f)
            {
                _reload = _config.ReloadTime;
                if (_config.ReloadMoveMultiplier < 1f) _owner.Slow(_config.ReloadMoveMultiplier, _config.ReloadTime);
            }
            OnLoosed?.Invoke(arrow);
            return true;
        }

        // Arrows and bolts from the carried gear, knives from the belt, mana from the caster.
        private bool TakeAmmo()
        {
            bool ok;
            switch (_config.Mode)
            {
                case RangedMode.Thrown:
                    ok = _inHand > 0;
                    if (ok) _inHand--;
                    break;
                case RangedMode.Magic:
                    ok = ManaSource == null || ManaSource(_config.ManaCost);
                    break;
                default:
                    ok = string.IsNullOrEmpty(_config.ArrowItemId) || AmmoSource == null || AmmoSource();
                    break;
            }
            if (!ok) OnOutOfArrows?.Invoke();
            return ok;
        }

        private void OnDisable()
        {
            _drawing = false;
            _held = 0f;
            IsAiming = false;
            if (_camera != null && _baseFov > 0f) _camera.fieldOfView = _baseFov;
            if (_viewModel != null && _viewHomeSet && View == null) _viewModel.localPosition = _viewHome;
        }

        /// <summary>
        /// Sets where the held weapon rests, in the eyes' frame, and puts it there; drawing and reloading
        /// move it from this place. Without it, the place it had on the first frame is used.
        /// </summary>
        public void SetViewHome(Vector3 localPosition)
        {
            _viewHome = localPosition;
            _viewHomeSet = true;
            if (_viewModel != null) _viewModel.localPosition = localPosition;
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
            if (_reload > 0f) _reload -= dt;
            FighterInputFrame input = _owner.LastInput;
            bool canShoot = !_owner.IsDead && !_owner.IsStunned && !_owner.IsForcedMoving;

            IsAiming = input.BlockHeld && canShoot;
            if (_camera != null && _baseFov > 0f)
            {
                float target = IsAiming ? _config.AimFieldOfView : _baseFov;
                _camera.fieldOfView = Mathf.MoveTowards(_camera.fieldOfView, target, 120f * dt);
            }

            if (_config.Mode == RangedMode.Draw) UpdateDraw(input, canShoot, dt);
            else
            {
                // Fire on the press (holding fires again for wands and knives, after the interval).
                bool press = input.AttackHeld && (!_wasHeld || _config.Mode != RangedMode.Instant);
                if (canShoot && press && _recovery <= 0f && _reload <= 0f) LooseNow(1f);
            }
            _wasHeld = input.AttackHeld;

            if (_viewModel != null && _viewHomeSet && View == null)
            {
                float back = _config.Mode == RangedMode.Draw ? -0.18f * Draw : (IsReloading ? -0.12f * (1f - Reload) : 0f);
                _viewModel.localPosition = _viewHome + new Vector3(0f, IsReloading ? -0.08f * (1f - Reload) : 0f, back);
            }
        }

        private void UpdateDraw(FighterInputFrame input, bool canShoot, float dt)
        {
            if (!canShoot)
            {
                _drawing = false;
                _held = 0f;
            }
            else if (!_drawing && input.AttackHeld && _recovery <= 0f)
            {
                _drawing = true;
                _held = 0f;
            }
            else if (_drawing && input.AttackHeld)
            {
                _held += dt;   // a full draw can be held indefinitely
            }
            else if (_drawing && !input.AttackHeld)
            {
                float draw = Draw;
                _drawing = false;
                _held = 0f;
                if (BowMath.CanLoose(_config.ToSettings(), draw)) LooseNow(draw);
            }
        }
    }
}
