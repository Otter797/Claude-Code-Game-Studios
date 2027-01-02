using Gravelight.Combat;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Game;
using UnityEngine;
using HDAdditionalLightData = UnityEngine.Rendering.HighDefinition.HDAdditionalLightData;
using LightLayers = UnityEngine.Rendering.HighDefinition.RenderingLayerMask;

namespace Gravelight.Player
{
    /// <summary>
    /// What the player sees of their own fight: where the weapon rests and how it is raised to guard, how it hangs behind when the head
    /// turns and swings with each step, what the other hand holds, and both arms. The weapon's own blows come from
    /// <see cref="LongswordAttack"/>, which asks this for the place they begin and end at. Nothing here decides what is hit.
    /// <see cref="Skills.SkillCaster"/> adds it to the player. Main thread only.
    /// <example><code>
    /// view.Show(classConfig, fighter, viewModel, heldModel);
    /// </code></example>
    /// </summary>
    [DefaultExecutionOrder(-10)]   // before the weapons, which begin from where this says that they rest
    public sealed partial class WeaponView : MonoBehaviour
    {
        // Light that is meant for the hands alone finds them by this layer.
        private const LightLayers HandsLayer = LightLayers.RenderingLayer4;
        private const float UsualPlay = 75f;
        // How far behind the middle of a shield its handle is, metres.
        private const float ShieldGrip = 0.071f;

        // A weapon is put away so much faster than it is taken out.
        private const float PutsAway = 2.2f;

        private static HandsConfig _usual;

        private HandsConfig _config;
        private FighterController _owner;
        private LongswordAttack _melee;
        private RangedAttack _ranged;
        private CharacterController _body;
        private Transform _camera, _view, _leftView, _shield;
        private ArmRig _right, _left;
        private HandHold _hold;
        private GameObject _arms, _light;
        private HeldPose _rest, _guard, _base, _leftRest, _leftGuard, _leftBase;
        private bool _twin;
        private float _heavy = 1f, _raised, _stride, _walks, _time;
        private Vector2 _lag;
        private Jolt _jolt, _head;
        private bool _headTurned, _outOfSight;

        /// <summary>Where the weapon goes when nothing is done with it, or while it is held up to guard; in the camera's frame.</summary>
        public HeldPose Home => Cleaves ? Cleave() : Moved(_base, 1f);

        /// <summary>The left hand holds a second weapon, and strikes with it in turn.</summary>
        public bool Twin => _twin;

        /// <summary>True while the hands have something else to do: the weapon is put away, and is taken out again when that is over.</summary>
        public bool Away { get; set; }

        /// <summary>The arms, or null when the class has none.</summary>
        public Transform Arms => _arms != null ? _arms.transform : null;

        /// <summary>A push that springs back.</summary>
        private struct Jolt
        {
            private const float Stiff = 260f, Damped = 24f;
            public Vector3 Now;
            private Vector3 _speed;

            public void Push(Vector3 by) => _speed += by * 26f;   // so that it comes about as far as it is pushed

            public void Tick(float dt)
            {
                for (float left = Mathf.Min(dt, 0.1f); left > 0f; left -= 0.008f)
                {
                    float step = Mathf.Min(left, 0.008f);
                    _speed += (-Stiff * Now - Damped * _speed) * step;
                    Now += _speed * step;
                }
            }
        }

        /// <summary>Takes a class's weapon in hand.</summary>
        /// <param name="held">What was put under <paramref name="viewModel"/> for it, or null for what is always there.</param>
        /// <param name="arms">The arms to hold it with; null = the class's own.</param>
        public void Show(ClassConfig config, FighterController owner, Transform viewModel, Transform held, GameObject arms = null)
        {
            OutOfSight(false);
            Drop();
            if (config == null || owner == null || viewModel == null || viewModel.parent == null) return;
            if (_usual == null) _usual = ScriptableObject.CreateInstance<HandsConfig>();
            _config = config.Hands != null ? config.Hands : _usual;
            _owner = owner;
            _view = viewModel;
            _camera = viewModel.parent;
            _body = owner.GetComponent<CharacterController>();
            _hold = config.Held.Hands;
            _heavy = _hold.Heavy > 0f ? _hold.Heavy : 1f;
            _raised = 0f;

            _twin = config.Visual.Twin && !config.Held.Aimed;
            Transform second = _twin && held != null ? held.Find("Twin") : null;
            if (second != null)
            {
                _leftView = new GameObject("LeftViewModel").transform;
                _leftView.SetParent(_camera, false);
                second.SetParent(_leftView, false);
                second.localPosition = held.localPosition;
                second.localRotation = Quaternion.identity;
            }
            _shield = held != null && held.TryGetComponent(out WeaponStandIn.Companion companion) && companion.Other != null ? companion.Other.transform : null;

            Vector3 rest = _hold.Rest != Vector3.zero ? _hold.Rest : LongswordAttack.RestPosition(config.Held.Raise);
            Vector3 points = _hold.RestPoints != Vector3.zero ? _hold.RestPoints : LongswordAttack.RestRotation * Vector3.up;
            _rest = Pose(rest, points, _hold.RestFaces, new Vector3(-0.2f, -0.45f, 0.85f));
            _guard = _hold.Guard != Vector3.zero ? Pose(_hold.Guard, _hold.GuardPoints, _hold.GuardFaces, new Vector3(0.15f, 0.55f, 0.8f)) : _rest;
            _base = _rest;
            _leftRest = _shield != null ? new HeldPose(_shield.localPosition, _shield.localRotation) : _rest.Mirrored;
            _leftGuard = _shield != null ? new HeldPose(new Vector3(-0.1f, -0.13f, 0.5f), Quaternion.Euler(-4f, 6f, 0f)) : _guard.Mirrored;
            _leftBase = _leftRest;

            Reach(arms != null ? arms : config.Arms);
            Load(config.Bow);
            Lit(config.HeldLength);

            _melee = owner.Sword;
            _ranged = owner.GetComponent<RangedAttack>();
            if (_melee != null)
            {
                _melee.View = this;
                _melee.OnHitLanded += Landed;
                _melee.OnBounced += Bounced;
            }
            if (_ranged != null)
            {
                _ranged.View = config.Bow != null ? this : null;
                _ranged.OnLoosed += Loosed;
            }
            _caster = owner.GetComponent<Skills.SkillCaster>();
            if (_caster != null) _caster.OnSkillCast += Cast;
            owner.OnHitReceived += Struck;
        }

        /// <summary>Shows other arms on the same weapon: gloves were put on or taken off.</summary>
        public void ChangeArms(GameObject arms)
        {
            if (_owner == null) return;
            if (_arms != null)
            {
                _arms.SetActive(false);
                Destroy(_arms);
            }
            (_arms, _left, _right) = (null, null, null);
            Reach(arms);
        }

        private void Reach(GameObject arms)
        {
            if (arms == null) return;
            _arms = Instantiate(arms, _camera);
            _arms.name = "Arms";
            foreach (ArmRig arm in _arms.GetComponentsInChildren<ArmRig>())
            {
                if (arm.Left) _left = arm;
                else _right = arm;
            }
            if (_left != null) _left.gameObject.SetActive(_hold.Left.Holds || _leftView != null || _shield != null);
            foreach (Renderer r in _arms.GetComponentsInChildren<Renderer>(true)) r.renderingLayerMask |= (uint)HandsLayer;
            if (_outOfSight) _arms.SetActive(false);
        }

        // What cuts is turned by its edge, and what has a string by its front.
        private HeldPose Pose(Vector3 at, Vector3 points, Vector3 faces, Vector3 usually) =>
            Strung ? Level(at, points, faces == Vector3.zero ? Vector3.forward : faces) : HeldPose.Of(at, points, faces == Vector3.zero ? usually : faces);

        private static HeldPose Level(Vector3 at, Vector3 points, Vector3 faces) => new HeldPose(at, Quaternion.LookRotation(faces, points));

        private void Drop()
        {
            if (_melee != null)
            {
                _melee.OnHitLanded -= Landed;
                _melee.OnBounced -= Bounced;
                _melee.View = null;
            }
            if (_ranged != null)
            {
                _ranged.OnLoosed -= Loosed;
                _ranged.View = null;
            }
            if (_caster != null) _caster.OnSkillCast -= Cast;
            _caster = null;
            (_sinceGesture, _sinceCleave) = (99f, 99f);
            if (_owner != null) _owner.OnHitReceived -= Struck;
            foreach (GameObject it in new[] { _arms, _light, _leftView != null ? _leftView.gameObject : null, _shot != null ? _shot.gameObject : null })
            {
                if (it == null) continue;
                it.SetActive(false);
                Destroy(it);
            }
            (_arms, _light, _leftView, _shield, _shot, _left, _right, _melee, _ranged, _owner) = (null, null, null, null, null, null, null, null, null, null);
        }

        private void OnDestroy() => Drop();

        private void OutOfSight(bool gone)
        {
            if (_outOfSight == gone) return;
            _outOfSight = gone;
            foreach (Transform it in new[] { _view, _leftView, _shield, _arms != null ? _arms.transform : null, _light != null ? _light.transform : null })
                if (it != null) it.gameObject.SetActive(!gone);
        }

        // Lights for the hands and what they hold, which reach nothing else: one over the shoulder, and one ahead for the steel to mirror.
        private void Lit(float weaponLength)
        {
            foreach (Transform under in new[] { _view, _leftView, _shield })
                if (under != null)
                    foreach (Renderer r in under.GetComponentsInChildren<Renderer>(true)) r.renderingLayerMask |= (uint)HandsLayer;
            _light = new GameObject("HandsLights");
            _light.transform.SetParent(_camera, false);
            if (_config.Lumens > 0f) FireHolder.Shine("HandsLight", _light.transform, _config.LightAt, _config.Lumens, _config.LightRange, _config.LightColor, HandsLayer, 20f);
            if (_config.SheenLumens <= 0f) return;
            bool blade = !Strung && _hold.Right.Hovers <= 0f;
            Sheen(blade ? Mirrored(_rest, weaponLength) : _config.SheenAt);
            if (_leftView != null) Sheen(Mirrored(_leftRest, weaponLength));
        }

        private void Sheen(Vector3 at) =>
            FireHolder.Shine("HandsSheen", _light.transform, at, _config.SheenLumens, _config.LightRange, _config.LightColor, HandsLayer, 20f).GetComponent<HDAdditionalLightData>().shapeRadius = _config.SheenWidth;

        // Where a light must be for the flat of a blade to mirror it into the eyes.
        private Vector3 Mirrored(HeldPose at, float weaponLength)
        {
            Vector3 middle = at.Fist + at.Turn * Vector3.up * (weaponLength * 0.4f);
            return middle + Vector3.Reflect(middle.normalized, at.Turn * Vector3.forward) * _config.SheenAway;
        }

        private void Landed(IDamageable target, DamageResult result) => Turn(_melee.CurrentPath, _config.HitJolt);

        private void Bounced(Vector3 at)
        {
            Turn(_melee.CurrentPath, -_config.BounceJolt);
            _jolt.Push(new Vector3(0f, 0f, -0.03f));
        }

        private void Struck(DamageResult result)
        {
            bool blocked = result.Outcome == HitOutcome.Blocked;
            Vector3 from = _owner.transform.InverseTransformPoint(_owner.LastHitSource);
            float side = Mathf.Clamp(from.x, -1f, 1f);
            _head.Push(blocked ? new Vector3(-_config.BlockedJolt * 0.5f, 0f, side * _config.BlockedJolt) : new Vector3(_config.HurtJolt * 0.5f, 0f, side * _config.HurtJolt));
            _jolt.Push(blocked ? new Vector3(-side * 0.02f, 0.01f, -0.07f) : new Vector3(-side * 0.02f, -0.04f, -0.03f));
        }

        // The view goes a little along with a blow.
        private void Turn(SwingPath path, float degrees)
        {
            Vec3 a = BladePath.Way(path, 10f), b = BladePath.Way(path, -10f);
            float way = Mathf.Sign(BladePath.Angle(path, 1f) - BladePath.Angle(path, 0f));
            _head.Push(path == SwingPath.Thrust ? new Vector3(degrees * 0.4f, 0f, 0f) : new Vector3(-(a.Y - b.Y), a.X - b.X, -(a.X - b.X) * 0.6f) * (way * degrees * 2.9f));
        }

        private void Update()
        {
            if (_view == null || _owner == null || _owner.Health == null) return;
            float dt = Time.deltaTime;
            _time += dt;
            _sinceGesture += dt;
            _sinceCleave += dt;
            bool dead = _owner.IsDead;
            _raised = Mathf.MoveTowards(_raised, dead || Away ? 0f : 1f, dt / (_config.RaiseSeconds * _heavy) * (Away ? PutsAway : 1f));
            OutOfSight(Away && _raised <= 0f);

            FighterInputFrame input = _owner.LastInput;
            if (!dead) _lag += input.LookDegrees * _config.LookLag;
            _lag = Vector2.ClampMagnitude(_lag, _config.MostLag) * Mathf.Exp(-_config.CatchUp / Mathf.Sqrt(_heavy) * dt);

            Vector3 speed = _body != null ? _body.velocity : Vector3.zero;
            speed.y = 0f;
            _walks = Mathf.Lerp(_walks, Mathf.Clamp(speed.magnitude / _config.StepSpeed, 0f, 1.4f), 1f - Mathf.Exp(-8f * dt));
            _stride += speed.magnitude * dt / _config.StepLength * Mathf.PI;

            bool up = _owner.IsBlocking;
            float k = 1f - Mathf.Exp(-(up ? 20f : 12f) / Mathf.Sqrt(_heavy) * dt);
            _base = _base.To(up && _shield == null ? _guard : _rest, k);
            _leftBase = _leftBase.To(up ? _leftGuard : _leftRest, k);

            _jolt.Tick(dt);
            _head.Tick(dt);
            bool turned = _head.Now.sqrMagnitude > 1e-6f;
            if (turned || _headTurned) _camera.localRotation = turned ? Quaternion.Euler(_head.Now) : Quaternion.identity;
            _headTurned = turned;

            if (Shoots) ShowRanged(dt);
        }

        // Where something at rest is, with all that moves it: the head's turning, the feet, the breath, a jolt, a skill, and being taken out.
        private HeldPose Moved(HeldPose at, float side)
        {
            float low = 1f - Mathf.SmoothStep(0f, 1f, _raised);
            var by = new Vector3(
                Mathf.Sin(_stride) * _config.Step.x * _walks - _lag.x * 0.003f,
                -Mathf.Abs(Mathf.Cos(_stride)) * _config.Step.y * _walks + Mathf.Sin(_time * _config.BreathRate * 2f * Mathf.PI) * _config.Breath + _lag.y * 0.002f - low * 0.5f,
                0f);
            float gesture = Flick(_sinceGesture, GestureTakes);
            by += new Vector3(_gesture.x * side, _gesture.y, _gesture.z) * gesture;
            Quaternion turn = Quaternion.Euler(_lag.y + low * 50f + _tips * gesture, -_lag.x, _lag.x * 0.5f * side + Mathf.Sin(_stride) * 0.9f * _walks);
            return new HeldPose(at.Fist + by + _jolt.Now, turn * at.Turn);
        }

        private bool Shoots => _melee == null || !_melee.enabled;

        private void LateUpdate()
        {
            if (_view == null || _owner == null || _outOfSight) return;
            if (_leftView != null)
            {
                HeldPose left = _melee != null && _melee.StrikesLeft ? _melee.Drawn : Moved(_leftBase, -1f);
                _leftView.SetLocalPositionAndRotation(left.Fist, left.Turn);
            }
            if (_shield != null)
            {
                HeldPose left = Moved(_leftBase, -1f);
                float bash = _melee != null ? _melee.Bash : 0f;
                _shield.SetLocalPositionAndRotation(left.Fist + new Vector3(0.06f, 0.03f, 0.3f) * bash, left.Turn);
            }
            if (Shoots)
            {
                LateRanged();
                return;
            }
            if (_right != null) Hold(_right, _view, _hold.Right);
            if (_left == null || !_left.gameObject.activeSelf) return;
            if (_hold.Left.Holds) Hold(_left, _view, _hold.Left);
            else if (_leftView != null) Hold(_left, _leftView, _hold.Right);   // the second of a pair is the same model, not its mirror image
            else if (_shield != null) Hold(_left, _shield, new HandAt { At = Vector3.back * ShieldGrip, Along = Vector3.up, Knuckles = Vector3.forward, Thick = 0.0125f, Play = 40f });
        }

        // Where a hand is, in the camera's frame, that holds a weapon.
        private Placed On(Transform weapon, HandAt hand) =>
            new Placed(_camera.InverseTransformPoint(weapon.TransformPoint(hand.At)), Quaternion.Inverse(_camera.rotation) * weapon.rotation * hand.Turn, 0f, hand.Play > 0f ? hand.Play : UsualPlay);

        private void Hold(ArmRig arm, Transform weapon, HandAt hand, float open = 0f)
        {
            Placed at = On(weapon, hand).Opened(open);
            Vector3 elbow = SwingMotion.Elbow(at.At, arm.Left);
            if (hand.Hovers > 0f) Bear(arm, at.At, hand.Hovers, elbow);
            else Hold(arm, at, hand, elbow);
        }

        private void Hold(ArmRig arm, Placed at, HandAt hand, Vector3 elbow, bool moves = false) => arm.Hold(new HandGrip
        {
            At = _camera.TransformPoint(at.At),
            Along = _camera.TransformDirection(at.Turn * Vector3.up),
            Edge = _camera.TransformDirection(at.Turn * Vector3.forward),
            Radius = hand.Thick > 0f ? hand.Thick : 0.016f,
            Play = at.Play,
            Open = at.Open,
            Moves = moves,
        }, _camera.TransformPoint(SwingMotion.ArmFrom(arm.Left)), _camera.TransformPoint(elbow));

        // The fingers of a hand with something over its palm: a little bent, the thumb first.
        private static readonly float[] Cupped = { 8f, 4f, 12f, 24f, 30f, 16f, 20f, 27f, 15f, 20f, 27f, 15f, 25f, 30f, 18f };

        // An open hand under what hovers over it.
        private void Bear(ArmRig arm, Vector3 at, float over, Vector3 elbow)
        {
            Vector3 fingers = new Vector3(arm.Left ? 0.4f : -0.4f, 0.12f, 0.9f).normalized;
            Vector3 wrist = at + Vector3.down * (over + arm.Palm) - fingers * 0.068f;
            arm.Rest(_camera.TransformPoint(wrist), _camera.rotation * Quaternion.LookRotation(fingers, Vector3.down), _camera.TransformPoint(SwingMotion.ArmFrom(arm.Left)), _camera.TransformPoint(elbow), Cupped);
        }
    }
}
