using Gravelight.Config;
using Gravelight.Game;
using Gravelight.Player;
using Gravelight.Skills;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.Rendering;
using HDAdditionalLightData = UnityEngine.Rendering.HighDefinition.HDAdditionalLightData;
using LightLayers = UnityEngine.Rendering.HighDefinition.RenderingLayerMask;

namespace Gravelight.Loot
{
    /// <summary>
    /// Takes the player up close to a thing that they work on with their hands, and back again. The eyes lean in to it, the weapon is put
    /// away, the left hand takes up the candle that stands before it, and the right one holds a tool whose point goes where
    /// <see cref="Reach"/> says, or feels along the thing with nothing in it, where <see cref="Touch"/> says. Either hand can also be told each
    /// frame what it holds, or how it lies on a thing (<see cref="Grip"/>, <see cref="Lay"/>). It is all before the player's own eyes: they
    /// stand where they stood, and are hit there. One for each player, see <see cref="Of"/>. Main thread only.
    /// <example><code>
    /// CloseUp eyes = CloseUp.Of(player);
    /// eyes.Begin(before, at, config.CloseUp, config.ShearsModel, candle);
    /// eyes.Reach(point);          // each frame
    /// eyes.End(thrown: false);
    /// </code></example>
    /// </summary>
    [DefaultExecutionOrder(50)]   // after the weapons and the bow's aim, which move the same camera
    public sealed class CloseUp : MonoBehaviour
    {
        // The hands have lights of their own: the candle is so near to them that it would burn them white. Their shadow falls on the thing.
        private const LightLayers HandsLayer = LightLayers.RenderingLayer4;
        private const float SeenFrom = 20f, HandsRange = 3f;
        // How much and how fast the candle flickers.
        private const float FlickerAmount = 0.09f, FlickerSpeed = 7f;
        // Where the fist is on a candlestick, metres over its foot, and half its thickness there; the same thickness of a tool.
        private const float CandleGrip = 0.115f, CandleThick = 0.018f, ToolThick = 0.0125f;
        // In the frame of the eyes, metres: where the tool points from, the shoulders, and how far each elbow hangs from its fist.
        private static readonly Vector3 PointsFrom = new Vector3(0.34f, -0.46f, 0.25f),
            RightShoulder = new Vector3(0.27f, -0.55f, 0.2f), RightElbow = new Vector3(0.15f, -0.22f, 0.03f),
            LeftShoulder = new Vector3(-0.22f, -0.6f, 0.15f), LeftElbow = new Vector3(-0.1f, -0.22f, -0.1f);
        // The same for a bare hand that is laid on a thing.
        private static readonly Vector3 TouchElbow = new Vector3(0.13f, -0.2f, -0.12f);
        // The right hand comes up from so far below as the eyes lean in, metres; a bare one from further, so that it is gone before the weapon is there again.
        private const float ComesUp = 0.45f, TouchComesUp = 1.1f;
        // The candle in a draught: how far its flame leans, degrees, how much of that it shivers, how fast, and how much darker it gets.
        private const float FlameLeans = 34f, FlameShivers = 0.45f, ShiverBeat = 9f, FlameDims = 0.35f;
        // What is wide is laid out for a screen of this shape, see `wide`. On a narrow one so much of what is seen more is above it.
        private const float WideShape = 16f / 9f, MoreAbove = 0.42f;
        // How long the left hand takes from the candle to where it is told, and back, seconds.
        private const float LeavesCandle = 0.24f;
        private static readonly float[] Straight = new float[ArmRig.Fingers * ArmRig.FingerJoints];
        // Nobody holds quite still: how far the eyes sway, metres, and how fast, radians a second.
        private const float Sway = 0.0018f, SwayBeat = 1.4f;
        // How each joint of a hand is bent that points, degrees: the thumb, and from the first finger to the little one; and how far the thumb is lifted.
        private static readonly float[] Points = { 12f, 18f, 14f, 6f, 14f, 10f, 58f, 78f, 44f, 64f, 82f, 46f, 66f, 80f, 46f }, PointsThumb = { 0f, 0f, 0f, 0f, 0f };
        // Being thrown back shakes the view: how far, degrees, how fast, and for how long, seconds.
        private const float Shaken = 5f, ShakeBeat = 22f, ShakenFor = 0.6f;

        private FighterController _owner;
        private Camera _camera;
        private WeaponView _weapon;
        private CombatHud _hud;
        private CloseUpLook _look;
        private Vector3 _at, _tip, _ownPlace, _candleAt;
        private Quaternion _turn, _candleTurn;
        private GameObject _kit;   // what is before the eyes meanwhile: the arms, the tool and the lights
        private ArmRig _right, _left;
        private Transform _tool, _candle;
        private Light _lamp, _candleLight;
        private Flipbook _flame;
        private FeelingHand _feels;
        private Vector2 _touches;
        private Vector3 _moved;
        private float _firm, _aside;
        private float _near, _seconds = 1f, _ownAngle, _toolLong, _shake;
        private bool _in, _wide;
        private Held _rightHolds, _leftHolds;
        private readonly Quaternion[] _fingers = new Quaternion[ArmRig.Fingers * ArmRig.FingerJoints];
        private float _free;   // how far the left hand has gone from the candle, 0 to 1
        private Pose _leaving = Pose.identity;   // where the eyes were when they left

        // What a hand was told to do.
        private struct Held
        {
            internal bool Grips, Lies;
            internal HandGrip Grip;
            internal Transform Carried;
            internal Pose Wrist;
            internal float[] Bends, Fan;
            internal Vector3 Elbow, Shoulder;
        }

        /// <summary>How close the eyes are: 0 = where they belong, 1 = before the thing.</summary>
        public float Near => _near;
        /// <summary>True from when the eyes have come up to the thing until they leave it.</summary>
        public bool Arrived => _in && _near >= 1f;
        /// <summary>The eyes, once it has begun.</summary>
        public Camera Eye => _camera;
        /// <summary>The tool in the right hand, or null.</summary>
        public Transform Tool => _tool;
        /// <summary>A draught at the candle, from -1 (its flame leans to the left as far as it goes) to 1 (to the right). 0 = the air is still.</summary>
        public float Draught { get; set; }
        /// <summary>True for a flat tool: its broad side, which is +Z, is turned to the eyes as far as that goes. Otherwise it faces up.</summary>
        public bool ShowsFace { get; set; }
        /// <summary>Where the candle's light comes from, in the world. Null = from where it is held beside the eyes.</summary>
        public Vector3? ShinesFrom { get; set; }
        /// <summary>Where the candle is held, in the world, when the eyes go nearer and it does not come along. Null = before them, wherever they are.</summary>
        public Vector3? CandleStays { get; set; }
        /// <summary>Where the shoulder of the arm with the candle is, and how far its elbow hangs from the hand, in the frame of the eyes, metres. Null: the arm hangs down, as over nothing.</summary>
        public (Vector3 Shoulder, Vector3 Elbow)? CandleArm { get; set; }
        /// <summary>The candle has been put down where it <see cref="CandleStays"/>: the left hand is free, and goes from it to what it is told. When the eyes leave, it takes it up again.</summary>
        public bool CandleStands { get; set; }
        /// <summary>One of the arms that are before the eyes, or null.</summary>
        public ArmRig Arm(bool left) => left ? _left : _right;
        /// <summary>How much brighter than at the beginning that light is, and its colour (null = a candle's own).</summary>
        public float Shine { get; set; } = 1f;
        public Color? ShineColor { get; set; }

        /// <summary>The one of <paramref name="player"/>.</summary>
        public static CloseUp Of(FighterController player) => player.TryGetComponent(out CloseUp own) ? own : player.gameObject.AddComponent<CloseUp>();

        /// <summary>Leans in.</summary>
        /// <param name="from">Where the eyes go, in the world.</param>
        /// <param name="to">What they look at there.</param>
        /// <param name="tool">A model for the right hand: the fist at 0, its point up +Y. Null = the right hand is not seen.</param>
        /// <param name="candle">A candle that stands about there, for the left hand. Null = that is not seen.</param>
        /// <param name="front">What the right hand feels along when it has no tool.</param>
        /// <param name="light">How bright the candle is there: less than 1 for a thing that is pale.</param>
        /// <param name="wide">True = as much is seen across on any screen. A narrow one shows more above it, and hardly more below.</param>
        public void Begin(Vector3 from, Vector3 to, CloseUpLook look, GameObject tool, Transform candle, TouchField front = null, float light = 1f, bool wide = false)
        {
            float near = _kit != null ? _near : 0f;   // still on the way back from the last one
            PutBack();
            _owner = GetComponent<FighterController>();
            _camera = GetComponentInChildren<Camera>();
            _weapon = GetComponent<WeaponView>();
            if (_hud == null) _hud = FindFirstObjectByType<CombatHud>();
            (_look, _wide) = (look, wide);
            Look(from, to);
            (_in, _near, _seconds) = (true, near, look.LeanIn);
            _ownPlace = _camera.transform.localPosition;
            _ownAngle = _camera.fieldOfView;
            _tip = to;
            TakeUp(tool, candle, front, light);
            if (_weapon != null) _weapon.Away = true;
            if (_hud != null) _hud.Quiet = true;
        }

        /// <summary>Moves the eyes while they are there: where they are and what they look at, in the world.</summary>
        public void Look(Vector3 from, Vector3 to) => (_at, _turn) = (from, Quaternion.LookRotation(to - from));

        /// <summary>Lays the fingertips of the bare hand there, see <see cref="FeelingHand.Lay"/>.</summary>
        /// <param name="place">Across and up, in the frame of what it feels along.</param>
        /// <param name="moved">How far that has moved there from where it was measured, in its frame.</param>
        /// <param name="firm">How firmly the hand presses, 0 to 1.</param>
        /// <param name="aside">How far the fingers point to the left of straight up, degrees.</param>
        public void Touch(Vector2 place, Vector3 moved, float firm, float aside) => (_touches, _moved, _firm, _aside) = (place, moved, firm, aside);

        /// <summary>Puts the tool's point there, in the world.</summary>
        public void Reach(Vector3 tip) => _tip = tip;

        /// <summary>
        /// Closes a hand round a bar in the world. It is asked for each frame for as long as it lasts; the hand comes into view with the first
        /// time, and stays as it was told last until <see cref="Drop"/>.
        /// </summary>
        /// <param name="carried">What goes with the hand: its own 0 is where the fist is, its +Y runs along the bar and its +Z the way of the knuckles. Null = the bar moves by itself.</param>
        /// <param name="elbow">How far the elbow hangs from the fist, in the frame of the eyes. 0 = as it does with a tool.</param>
        /// <param name="shoulder">Where the shoulder is, in the frame of the eyes. 0 = as it is with a tool. For a hand that is far off, see <see cref="Under"/>.</param>
        public void Grip(bool left, in HandGrip grip, Transform carried = null, Vector3 elbow = default, Vector3 shoulder = default) =>
            Tell(left, new Held { Grips = true, Grip = grip, Carried = carried, Elbow = elbow, Shoulder = shoulder });

        /// <summary>A shoulder for a hand that is far from the eyes: the arm leaves the picture by the shortest way, so that nobody sees where the sleeve ends. In the frame of the eyes.</summary>
        /// <param name="hand">Where the hand is, in the world.</param>
        /// <param name="aside">How far to the right of it the arm comes from, metres for each that it is long.</param>
        public Vector3 Under(Vector3 hand, float aside)
        {
            // Straight to the plane through the eyes and the lower edge of the picture.
            float half = Angle * 0.5f * Mathf.Deg2Rad;
            return Quaternion.Inverse(Sight) * (hand - _at) + new Vector3(aside, -Mathf.Cos(half), -Mathf.Sin(half));
        }

        /// <summary>How the head is turned when the eyes are there: in its frame, z is ahead.</summary>
        public Quaternion Sight => _turn * Quaternion.Euler((_look.ViewAngle - Angle) * MoreAbove, 0f, 0f);

        // How much is seen from top to bottom there, degrees.
        private float Angle => !_wide || _camera.aspect >= WideShape ? _look.ViewAngle
            : 2f * Mathf.Rad2Deg * Mathf.Atan(Mathf.Tan(_look.ViewAngle * 0.5f * Mathf.Deg2Rad) * WideShape / _camera.aspect);

        /// <summary>Lays a hand on something in the world, each frame like <see cref="Grip"/>. See <see cref="ArmRig.Rest"/> for its fingers.</summary>
        public void Lay(bool left, Pose wrist, float[] bends, float[] fan = null, Vector3 elbow = default, Vector3 shoulder = default) =>
            Tell(left, new Held { Lies = true, Wrist = wrist, Bends = bends, Fan = fan, Elbow = elbow, Shoulder = shoulder });

        /// <summary>Points with the first finger of a hand, the others closed, so that its tip touches a thing there. Each frame like <see cref="Grip"/>.</summary>
        /// <param name="place">Where it touches, in the world.</param>
        /// <param name="faces">Which way the thing faces there.</param>
        /// <param name="along">Which way the hand points.</param>
        /// <param name="back">Which way the back of the hand faces.</param>
        public void Point(bool left, Vector3 place, Vector3 faces, Vector3 along, Vector3 back, Vector3 elbow = default, Vector3 shoulder = default)
        {
            ArmRig arm = left ? _left : _right;
            if (arm == null) return;
            Quaternion turn = Quaternion.LookRotation(along, back);
            Lay(left, new Pose(place + faces * arm.Thick[1] - turn * arm.TipAt(1, Points), turn), Points, PointsThumb, elbow, shoulder);
        }

        /// <summary>That hand is not seen any more.</summary>
        public void Drop(bool left)
        {
            Tell(left, default);
            if ((left ? _left : _right) is ArmRig arm && arm != null) arm.gameObject.SetActive(false);
        }

        /// <summary>Takes something up for a hand to carry (see <see cref="Grip"/>). It is gone when the eyes are back, unless it was left somewhere.</summary>
        public Transform Take(GameObject model)
        {
            Transform thing = Instantiate(model, _kit.transform).transform;
            foreach (Renderer r in thing.GetComponentsInChildren<Renderer>(true)) r.renderingLayerMask = (uint)HandsLayer;
            return thing;
        }

        /// <summary>Leaves what was taken up where it is now: it belongs to <paramref name="place"/> from here on, and is lit like what is there.</summary>
        public void Leave(Transform thing, Transform place)
        {
            thing.SetParent(place, true);
            uint lit = place.GetComponentInChildren<Renderer>() is Renderer other && other != null ? other.renderingLayerMask : (uint)LightLayers.RenderingLayer1;
            foreach (Renderer r in thing.GetComponentsInChildren<Renderer>(true)) r.renderingLayerMask = lit;
            if (_rightHolds.Carried == thing) _rightHolds.Carried = null;
            if (_leftHolds.Carried == thing) _leftHolds.Carried = null;
        }

        /// <summary>Shakes the view as when the player is thrown back, by a share of that.</summary>
        public void Shake(float share) => _shake = Mathf.Max(_shake, share);

        private void Tell(bool left, in Held held)
        {
            if (left) _leftHolds = held;
            else _rightHolds = held;
            if ((held.Grips || held.Lies) && (left ? _left : _right) is ArmRig arm && arm != null && !arm.gameObject.activeSelf) arm.gameObject.SetActive(true);
        }

        /// <summary>Which way the tool points when its point is at <paramref name="tip"/>, both in the world.</summary>
        public Vector3 Pointing(Vector3 tip) => (tip - (_at + _turn * PointsFrom)).normalized;

        /// <summary>Leans back, or is <paramref name="thrown"/> back. The weapon is taken out again.</summary>
        public void End(bool thrown)
        {
            if (!_in) return;
            (_in, CandleStands) = (false, false);
            _leaving = new Pose(_camera.transform.position, _camera.transform.rotation);
            _seconds = thrown ? _look.ThrownBack : _look.LeanBack;
            if (thrown) _shake = 1f;
            if (_weapon != null) _weapon.Away = false;
            if (_hud != null) _hud.Quiet = false;
        }

        private void TakeUp(GameObject tool, Transform candle, TouchField front, float light)
        {
            _kit = new GameObject("CloseUp");
            _kit.transform.SetParent(_camera.transform, false);
            ClassConfig worn = TryGetComponent(out SkillCaster caster) ? caster.CurrentClass : null;
            if (worn != null && worn.Arms != null)
                foreach (ArmRig arm in Instantiate(worn.Arms, _kit.transform).GetComponentsInChildren<ArmRig>())
                {
                    if (arm.Left) _left = arm;
                    else _right = arm;
                }
            if (tool != null)
            {
                _tool = Instantiate(tool, _kit.transform).transform;
                _toolLong = ModelFit.LocalBounds(_tool, _tool.gameObject).max.y;
            }
            if (_right != null)
            {
                if (_tool == null && front != null) _feels = new FeelingHand(_right, front);
                _right.gameObject.SetActive(_tool != null || _feels != null);
            }
            if (_left != null)
            {
                _left.gameObject.SetActive(candle != null);
                // Right under the flame, it would throw half the thing into the dark.
                foreach (Renderer r in _left.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            }
            foreach (Renderer r in _kit.GetComponentsInChildren<Renderer>(true)) r.renderingLayerMask = (uint)HandsLayer;

            LightLayers room = FireHolder.RoomLight(FireHolder.Kind.SmallFire);   // the candlestick has its own small glow
            _lamp = Lamp("Lamp", _look.LampAt, _look.LampCandela * light, _look.LampRange, room);
            _lamp.shadows = LightShadows.Soft;
            _lamp.GetComponent<HDAdditionalLightData>().SetLightLayer(room, LightLayers.RenderingLayer1 | HandsLayer);
            Lamp("HandsLamp", _look.HandsLampAt, _look.HandsLampCandela, HandsRange, HandsLayer);

            _candle = candle;
            if (_candle == null) return;
            (_candleAt, _candleTurn) = (_candle.position, _candle.rotation);
            Transform own = _candle.Find("Light");
            _candleLight = own != null ? own.GetComponent<Light>() : null;
            _flame = _candle.GetComponentInChildren<Flipbook>(true);
        }

        private Light Lamp(string called, Vector3 at, float candela, float range, LightLayers reaches)
        {
            Light light = FireHolder.Shine(called, _kit.transform, at, 0f, range, _look.LampColor, reaches, SeenFrom);
            light.intensity = candela;
            light.gameObject.AddComponent<TorchFlicker>().Configure(candela, FlickerAmount, FlickerSpeed, 3.7f, crackles: false);   // in step with each other
            return light;
        }

        // The angle that all who zoom come back to; it is another one after the window has changed its shape.
        private float OwnAngle => _owner.OwnViewAngle > 0f ? _owner.OwnViewAngle : _ownAngle;

        private void LateUpdate()
        {
            if (_kit == null || _camera == null) return;
            _near = Mathf.MoveTowards(_near, _in ? 1f : 0f, Time.deltaTime / _seconds);
            _shake = Mathf.MoveTowards(_shake, 0f, Time.deltaTime / ShakenFor);
            if (!_in && _near <= 0f && _shake <= 0f)
            {
                PutBack();
                return;
            }
            float t = Mathf.SmoothStep(0f, 1f, _near), beat = Time.time * SwayBeat;
            Transform own = _owner.Eyes, eye = _camera.transform;
            Vector3 there = _at + _turn * new Vector3(Mathf.Sin(beat * 0.7f), Mathf.Sin(beat), 0f) * Sway;
            eye.SetPositionAndRotation(Vector3.Lerp(own.TransformPoint(_ownPlace), there, t), Quaternion.Slerp(own.rotation, Sight, t) * Shaking());
            _camera.fieldOfView = Mathf.Lerp(OwnAngle, Angle, t);
            _lamp.intensity *= t * Shine;   // a flame's light is set anew each frame, before this
            _lamp.transform.position = ShinesFrom ?? eye.TransformPoint(_look.LampAt);
            _lamp.color = ShineColor ?? _look.LampColor;
            if (_candleLight != null) _candleLight.intensity *= 1f - t;
            bool seen = t > 0.02f;
            if (_kit.activeSelf != seen) _kit.SetActive(seen);
            if (_candle != null) HoldUp(eye, t);
            Blow(t);
            if (_tool != null) Work(eye, t);
            else if (_feels != null) Feel(eye, there, t);
            DoAsTold(_right, _rightHolds, eye, t, RightShoulder, RightElbow);
            if (_candle != null && _left != null) LeaveCandle(eye, t);
            else DoAsTold(_left, _leftHolds, eye, t, LeftShoulder, LeftElbow);
        }

        // The left hand is at the candle, or where it was told, or on its way from the one to the other.
        private void LeaveCandle(Transform eye, float t)
        {
            _free = Mathf.MoveTowards(_free, CandleStands ? 1f : 0f, Time.deltaTime / LeavesCandle);
            if (_free <= 0f || !_leftHolds.Grips && !_leftHolds.Lies) return;
            Vector3 at = _left.Hand.position;
            Quaternion turned = _left.Hand.rotation;
            for (int i = 0; i < _fingers.Length; i++) _fingers[i] = _left.Joints[i].localRotation;
            DoAsTold(_left, _leftHolds, eye, t, LeftShoulder, LeftElbow);
            if (_free >= 1f) return;
            float gone = Mathf.SmoothStep(0f, 1f, _free);
            (at, turned) = (Vector3.Lerp(at, _left.Hand.position, gone), Quaternion.Slerp(turned, _left.Hand.rotation, gone));
            for (int i = 0; i < _fingers.Length; i++) _fingers[i] = Quaternion.Slerp(_fingers[i], _left.Joints[i].localRotation, gone);
            Vector3 Told(Vector3 was, Vector3 own, Vector3 told) => Vector3.Lerp(was, told == Vector3.zero ? own : told, gone);
            Vector3 shoulder = Told(CandleArm?.Shoulder ?? LeftShoulder, LeftShoulder, _leftHolds.Shoulder), elbow = Told(CandleArm?.Elbow ?? LeftElbow, LeftElbow, _leftHolds.Elbow);
            _left.Rest(at, turned, eye.TransformPoint(shoulder), at + eye.TransformVector(elbow), Straight);
            for (int i = 0; i < _fingers.Length; i++) _left.Joints[i].localRotation = _fingers[i];
        }

        // A hand comes up from below as the eyes lean in, whatever it does. It belongs to who looks: when they lean back, it goes with them.
        private void DoAsTold(ArmRig arm, in Held held, Transform eye, float t, Vector3 shoulder, Vector3 elbow)
        {
            Vector3 low = eye.up * (ComesUp * (1f - t)), hangs = eye.TransformVector(held.Elbow == Vector3.zero ? elbow : held.Elbow);
            Vector3 from = eye.TransformPoint(held.Shoulder == Vector3.zero ? shoulder : held.Shoulder);
            Quaternion turned = _in ? Quaternion.identity : eye.rotation * Quaternion.Inverse(_leaving.rotation);
            Vector3 Goes(Vector3 place) => _in ? place : eye.position + turned * (place - _leaving.position);
            if (held.Grips)
            {
                HandGrip grip = held.Grip;
                (grip.At, grip.Along, grip.Edge) = (Goes(grip.At) - low, turned * grip.Along, turned * grip.Edge);
                if (held.Carried != null) held.Carried.SetPositionAndRotation(grip.At, Quaternion.LookRotation(Vector3.ProjectOnPlane(grip.Edge, grip.Along), grip.Along));
                if (arm != null) arm.Hold(grip, from, grip.At + hangs);
            }
            else if (held.Lies && arm != null) arm.Rest(Goes(held.Wrist.position) - low, turned * held.Wrist.rotation, from, Goes(held.Wrist.position) - low + hangs, held.Bends, held.Fan);
        }

        // The arm belongs to who looks: it comes and goes with the eyes, and only lies still on the thing once they are there.
        private void Feel(Transform eye, Vector3 there, float t)
        {
            Quaternion turned = eye.rotation * Quaternion.Inverse(_turn);
            var carried = new Pose(eye.position - turned * there - eye.up * (TouchComesUp * (1f - t)), turned);
            _feels.Lay(_touches, _moved, _firm, _aside, carried, eye.TransformPoint(RightShoulder), eye.TransformVector(TouchElbow), Time.deltaTime);
        }

        // The draught at the candle.
        private void Blow(float t)
        {
            float strong = Mathf.Abs(Draught) * t, shivers = (Mathf.PerlinNoise(Time.time * ShiverBeat, 0.7f) - 0.5f) * 2f;
            _lamp.intensity *= 1f - FlameDims * strong * (0.5f + 0.5f * shivers);
            if (_flame != null) _flame.Lean = -FlameLeans * (Draught * t + strong * FlameShivers * shivers);
        }

        private Quaternion Shaking()
        {
            if (_shake <= 0f) return Quaternion.identity;
            float beat = Time.time * ShakeBeat, far = Shaken * _shake * _shake;
            return Quaternion.Euler((Mathf.PerlinNoise(beat, 0.3f) - 0.5f) * far, (Mathf.PerlinNoise(0.7f, beat) - 0.5f) * far, (Mathf.PerlinNoise(beat, beat) - 0.5f) * far);
        }

        // The candle, from the floor to before the eyes: upright, however the head is bent.
        private void HoldUp(Transform eye, float t)
        {
            Vector3 up = Vector3.up * CandleGrip;
            _candle.SetPositionAndRotation(Vector3.Lerp(_candleAt, (CandleStays ?? eye.TransformPoint(_look.CandleAt)) - up, t), _candleTurn);
            if (_left != null) Hold(_left, _candle.position + up, Vector3.up, eye.forward, CandleThick, eye, CandleArm?.Shoulder ?? LeftShoulder, CandleArm?.Elbow ?? LeftElbow);
        }

        private void Work(Transform eye, float t)
        {
            Vector3 ahead = Pointing(_tip), up = Vector3.ProjectOnPlane(eye.up, ahead).normalized;
            Vector3 fist = _tip - ahead * _toolLong - eye.up * (ComesUp * (1f - t));
            _tool.SetPositionAndRotation(fist, Quaternion.LookRotation(ShowsFace ? Vector3.ProjectOnPlane(-eye.forward, ahead) : up, ahead));
            if (_right != null) Hold(_right, fist, ahead, up, ToolThick, eye, RightShoulder, RightElbow);
        }

        private static void Hold(ArmRig arm, Vector3 fist, Vector3 along, Vector3 knuckles, float thick, Transform eye, Vector3 shoulder, Vector3 elbow) =>
            arm.Hold(new HandGrip { At = fist, Along = along, Edge = knuckles, Radius = thick, Play = 75f }, eye.TransformPoint(shoulder), fist + eye.TransformVector(elbow));

        // Everything is where and as it was.
        private void PutBack()
        {
            if (_kit == null) return;
            if (_camera != null)
            {
                _camera.transform.localPosition = _ownPlace;
                _camera.transform.localRotation = Quaternion.identity;
                _camera.fieldOfView = OwnAngle;
            }
            if (_candle != null) _candle.SetPositionAndRotation(_candleAt, _candleTurn);
            if (_flame != null) _flame.Lean = 0f;
            _kit.SetActive(false);
            Destroy(_kit);
            (_kit, _right, _left, _tool, _candle, _lamp, _candleLight, _flame, _feels) = (null, null, null, null, null, null, null, null, null);
            (_rightHolds, _leftHolds) = (default, default);
            (Draught, ShowsFace, ShinesFrom, CandleStays, CandleArm, Shine, ShineColor) = (0f, false, null, null, null, 1f, null);
            (CandleStands, _free) = (false, 0f);
        }

        private void OnDisable()
        {
            End(false);
            PutBack();
        }
    }
}
