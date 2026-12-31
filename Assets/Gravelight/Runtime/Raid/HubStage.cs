using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Enemies;
using Gravelight.Game;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using LightLayers = UnityEngine.Rendering.HighDefinition.RenderingLayerMask;

namespace Gravelight.Raid
{
    /// <summary>
    /// What is seen behind the menus between raids: a corner of the map itself (<see cref="MapEntry.FigureAt"/>) and in it a figure of
    /// the chosen class (<see cref="ClassConfig.Figure"/>) with the weapon they bring. It has a camera of its own right before them, whose
    /// picture is pushed aside as the page needs it, and the player's rests meanwhile. When the raid starts all of it goes, and the
    /// player's is switched on again. The world stands still behind the menus and the enemies in it are out of sight; the figure breathes
    /// and the fires burn by the clock on the wall.
    /// </summary>
    public sealed class HubStage : MonoBehaviour
    {
        // How the camera looks at the figure: its angle over the height of a page, how far off and how high it is (metres), and how far it looks down.
        private const float Angle = 36f, Off = 4.3f, High = 1.15f, Down = 0.035f;
        private const float SlideSeconds = 0.3f, LongestStep = 0.05f;
        private const float Sensor = 24f;           // millimetres high; only its shape matters
        // It is never quite still, metres and turns a second.
        private const float SwaysAside = 0.012f, SwaysUp = 0.007f, SwaySpeed = 0.045f;
        private const float FigureSways = 5f;       // seconds there and back, as one breathes
        // The way the figure is turned from straight at the camera, degrees: their clips stand with the left shoulder ahead.
        private const float FigureTurn = -35f;
        // Two lights for the figure alone, whom the fires behind them leave dark in front: a strong one high on the left as seen, and a weaker one
        // low on the right. Where they are from the figure (ahead, to the left, up) and how broad, metres: from a small one armour shows only sparks.
        private static readonly Vector3 KeyFrom = new Vector3(2.3f, 1.5f, 2.3f), FillFrom = new Vector3(2.8f, -1.7f, 1.3f);
        private const float KeyLumens = 1700f, FillLumens = 700f, LightRange = 6f, LightBreadth = 0.7f, LightSeenFrom = 30f;
        private static readonly Color LightColour = new Color(1f, 0.76f, 0.5f);
        private const LightLayers FigureLayer = LightLayers.RenderingLayer5;
        // How far the joints of the four fingers are bent, from the first finger to the little one, in a hand that has nothing to hold, and in one with something hovering over it, degrees.
        private static readonly float[] Loose = { 16f, 26f, 14f, 22f, 32f, 18f, 26f, 36f, 20f, 28f, 38f, 22f }, Cupped = { 24f, 30f, 16f, 20f, 27f, 15f, 20f, 27f, 15f, 25f, 30f, 18f };
        private const float UsualThickness = 0.016f;    // half a handle's, metres

        // One hand of the figure.
        private sealed class Fist
        {
            public Transform Bone, Own;             // the hand, and the weapon in it that this one of the game's people has
            public BodyHands.Hand Hand;             // how it closes; null when nothing is known of its fingers
            public GameObject Held;                 // what it has in place of its own
            public Quaternion[] Fingers, Arm;       // how the joints are turned then, and the forearm and the wrist; null = as the clip has them

            /// <summary>Where a handle lies in it (see <see cref="BodyHands.Hand.Bar"/>); in a hand of which nothing is known, where its own weapon is.</summary>
            public Pose Bar(float thick)
            {
                if (Hand != null) return Hand.Bar(thick);
                Vector3 along = Own.forward, ahead = Vector3.ProjectOnPlane(Bone.position - Bone.parent.position, along);
                return new Pose(Own.position, Quaternion.LookRotation(ahead.sqrMagnitude > 1e-6f ? ahead : Own.up, along));
            }

            public void LayDown()
            {
                if (Held != null) Destroy(Held);
                Held = null;
                Fingers = Arm = null;
            }

            public void Put()
            {
                if (Arm != null) (Bone.parent.localRotation, Bone.localRotation) = (Arm[0], Arm[1]);
                if (Fingers != null) Hand.Put(Fingers);
            }
        }

        private sealed class Figure
        {
            public Transform Holder;
            public Animation Body;
            public AnimationState Idle;
            public readonly Fist Right = new Fist(), Left = new Fist();
            public GameObject Shield;
            public string HeldId;
            public bool Mirrored;
            public Vector2 Stands;                  // the part of the idle that they sway in, seconds; none = all of it
            public float Stood;                     // for how long
        }

        private readonly Dictionary<BanditConfig, Figure> _figures = new Dictionary<BanditConfig, Figure>();
        private readonly List<Renderer> _hidden = new List<Renderer>();
        private Camera _players, _camera;
        private AudioListener _ears;
        private Vector3 _at, _ahead, _side;
        private Figure _shown;
        private float _aside, _goal, _speed;        // how far right of the page's middle the figure stands, and shall
        private bool _withFigure = true;

        /// <summary>The camera behind the menus.</summary>
        public Camera Camera => _camera;

        /// <summary>True when the chosen class has a figure to show.</summary>
        public bool HasFigure => _shown != null;

        /// <summary>True once the camera has been sent somewhere: from then on it glides there.</summary>
        public bool Framed { get; private set; }

        /// <summary>What the figure holds in place of their own weapon, or null (for tests).</summary>
        public GameObject Held => _shown != null ? _shown.Right.Held : null;

        /// <summary>The second of a pair, in the figure's other hand, or null (for tests).</summary>
        public GameObject HeldBeside => _shown != null ? _shown.Left.Held : null;

        /// <summary>
        /// Sets the stage at the map's place for it and lets the player's camera rest. Null when the map has no such place.
        /// </summary>
        /// <param name="players">The player's camera, whose settings the stage's takes over.</param>
        public static HubStage Create(Transform parent, Camera players, MapEntry map)
        {
            Vector3 faces = map.FigureFaces;
            faces.y = 0f;
            if (players == null || faces.sqrMagnitude < 0.01f) return null;
            var stage = new GameObject("HubStage").AddComponent<HubStage>();
            stage.transform.SetParent(parent, false);
            stage.transform.SetPositionAndRotation(map.FigureAt, Quaternion.identity);
            stage._at = map.FigureAt;
            stage._ahead = faces.normalized;
            stage._side = Vector3.Cross(Vector3.up, stage._ahead);
            stage.SetUp(players);
            return stage;
        }

        private void SetUp(Camera players)
        {
            _players = players;
            var eye = new GameObject("StageCamera") { tag = "MainCamera" };
            eye.transform.SetParent(transform, false);
            _camera = eye.AddComponent<Camera>();
            _camera.CopyFrom(players);
            var mine = eye.AddComponent<HDAdditionalCameraData>();
            if (players.TryGetComponent(out HDAdditionalCameraData theirs)) theirs.CopyTo(mine);
            (_camera.usePhysicalProperties, _camera.gateFit) = (true, Camera.GateFitMode.None);     // the one kind whose picture can be pushed aside
            if (players.TryGetComponent(out _ears) && _ears.enabled) eye.AddComponent<AudioListener>();
            RestPlayers(true);

            Shine("FigureLight", KeyFrom, KeyLumens).shadows = LightShadows.Soft;
            Shine("FigureLightLow", FillFrom, FillLumens);
            FlameTime.RunsOn = true;
            foreach (BanditAI enemy in BanditAI.Living)
                foreach (Renderer part in enemy.GetComponentsInChildren<Renderer>())
                    if (!part.forceRenderingOff)
                    {
                        part.forceRenderingOff = true;
                        _hidden.Add(part);
                    }
            Look();
        }

        private Light Shine(string called, Vector3 from, float lumens)
        {
            Vector3 at = _ahead * from.x + _side * from.y + Vector3.up * from.z;
            Light light = FireHolder.Shine(called, transform, at, lumens, LightRange, LightColour, FigureLayer, LightSeenFrom);
            light.GetComponent<HDAdditionalLightData>().shapeRadius = LightBreadth;
            return light;
        }

        /// <summary>Shows the class's figure with its weapon, or nobody when it has none (or its files are not in this copy of the game).</summary>
        public void Show(ClassConfig chosen)
        {
            BanditConfig who = chosen != null ? chosen.Figure : null;
            Figure figure = null;
            if (who != null && who.Model != null && !_figures.TryGetValue(who, out figure)) _figures[who] = figure = Make(who, chosen.FigureMirrored);
            if (_shown != null && _shown != figure) _shown.Holder.gameObject.SetActive(false);
            _shown = figure;
            if (figure == null) return;
            figure.Stands = chosen.FigureStands;
            Arm(figure, chosen);
            figure.Holder.gameObject.SetActive(_withFigure);
        }

        /// <summary>
        /// Pushes the picture aside until the figure stands <paramref name="x"/> from the left of a page (<see cref="MenuKit.Width"/>
        /// wide), or sends them off (<paramref name="withFigure"/> false).
        /// </summary>
        public void Frame(float x, bool withFigure, bool atOnce)
        {
            Framed = true;
            _goal = x - MenuKit.Width * 0.5f;
            _withFigure = withFigure;
            if (_shown != null) _shown.Holder.gameObject.SetActive(withFigure);
            if (!atOnce) return;
            (_aside, _speed) = (_goal, 0f);
            Look();
        }

        /// <summary>Clears the stage: the player sees with their own eyes again.</summary>
        public void End()
        {
            RestPlayers(false);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void OnDisable()
        {
            FlameTime.RunsOn = false;
            RestPlayers(false);
            foreach (Renderer part in _hidden)
                if (part != null) part.forceRenderingOff = false;
            _hidden.Clear();
        }

        private void RestPlayers(bool rest)
        {
            if (_players != null) _players.enabled = !rest;
            if (_ears != null) _ears.enabled = !rest;
        }

        private void LateUpdate()
        {
            float step = Mathf.Min(Time.unscaledDeltaTime, LongestStep);
            if (step > 0f) _aside = Mathf.SmoothDamp(_aside, _goal, ref _speed, SlideSeconds, Mathf.Infinity, step);
            Look();
            if (_shown == null || _shown.Idle == null || !_withFigure) return;
            _shown.Stood += step;                                           // the world's clock stands still
            Stand(_shown);
        }

        // As their clip has them now, but for the hands, which hold what they were given.
        private static void Stand(Figure figure)
        {
            if (figure.Idle != null)
            {
                AnimationState idle = figure.Idle;
                if (!idle.enabled) (idle.enabled, idle.weight) = (true, 1f);    // being out of sight had stopped it
                (float from, float to) = (figure.Stands.x, figure.Stands.y);
                idle.time = to > from ? Mathf.Lerp(from, to, 0.5f - 0.5f * Mathf.Cos(figure.Stood / FigureSways * 2f * Mathf.PI)) : figure.Stood;
                figure.Body.Sample();
            }
            figure.Right.Put();
            figure.Left.Put();
        }

        // The page is 1080 high whatever the shape of the screen, so that much of the view is always as high in the room; where more is seen, the angle is wider.
        private void Look()
        {
            float page = Mathf.Max(MenuKit.Height, MenuKit.Width / Mathf.Max(0.1f, _camera.aspect));
            _camera.sensorSize = new Vector2(Sensor * _camera.aspect, Sensor);
            _camera.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(Angle * 0.5f * Mathf.Deg2Rad) * page / MenuKit.Height) * Mathf.Rad2Deg;
            _camera.lensShift = new Vector2(-_aside / (page * _camera.aspect), 0f);
            float turn = Time.unscaledTime * SwaySpeed * 2f * Mathf.PI;
            Vector3 from = _at + _ahead * Off + _side * (SwaysAside * Mathf.Sin(turn)) + Vector3.up * (High + SwaysUp * Mathf.Sin(turn * 1.37f));
            _camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(-_ahead + Vector3.down * Down));
        }

        // ---------- the figure ----------

        private Figure Make(BanditConfig who, bool mirrored)
        {
            Transform holder = new GameObject("Figure").transform;
            holder.SetParent(transform, false);
            GameObject model = EnemyModel.Place(who, holder);
            if (EnemyModel.MissingMesh(model))
            {
                Destroy(holder.gameObject);
                return null;
            }
            holder.rotation = Quaternion.LookRotation(Quaternion.Euler(0f, mirrored ? -FigureTurn : FigureTurn, 0f) * _ahead);
            var figure = new Figure { Holder = holder, Mirrored = mirrored, Body = model.GetComponentInChildren<Animation>() };
            foreach (Transform part in model.GetComponentsInChildren<Transform>(true))
            {
                if (part.name == "Shield") figure.Shield = part.gameObject;
                if (part.name != "Sword" && part.name != "Weapon") continue;
                if (part.parent.name.Contains("LeftHand")) figure.Left.Own = part;
                else if (figure.Right.Own == null) figure.Right.Own = part;     // a part of it may have its name again
            }
            BodyHands hands = model.GetComponentInChildren<BodyHands>();
            foreach (Fist fist in new[] { figure.Right, figure.Left })
            {
                BodyHands.Hand hand = hands == null ? null : fist == figure.Left ? hands.Left : hands.Right;
                if (hand != null && hand.Whole) (fist.Hand, fist.Bone) = (hand, hand.Bone);
                else if (fist.Own != null) fist.Bone = fist.Own.parent;
            }
            if (figure.Body != null)
            {
                figure.Body.cullingType = AnimationCullingType.AlwaysAnimate;
                figure.Body.playAutomatically = false;
                foreach (AnimationState state in figure.Body)
                    if (figure.Idle == null && !string.IsNullOrEmpty(who.IdleClip) && state.name.EndsWith(who.IdleClip)) figure.Idle = state;
                if (figure.Idle != null)
                {
                    figure.Idle.wrapMode = WrapMode.Loop;
                    figure.Body.Play(figure.Idle.name);
                    figure.Idle.speed = 0f;                 // moved on by hand
                    figure.Body.Sample();
                }
            }
            Light(holder);
            return figure;
        }

        // Puts the weapon that the player brings in the figure's hands in place of their own, and closes them on it.
        private void Arm(Figure figure, ClassConfig chosen)
        {
            if (figure.HeldId == chosen.WeaponItemId || figure.Right.Own == null) return;
            figure.HeldId = chosen.WeaponItemId;
            figure.Right.LayDown();
            figure.Left.LayDown();
            bool shield = figure.Shield != null && chosen.Visual.Shield;
            if (figure.Shield != null) figure.Shield.SetActive(shield);
            // Who has the very weapon that the player brings keeps it: the thief his two daggers.
            bool theirs = chosen.HeldModel == null || chosen.WeaponItemId == chosen.FigureWeapon;
            figure.Right.Own.gameObject.SetActive(theirs);
            if (figure.Left.Own != null) figure.Left.Own.gameObject.SetActive(theirs);
            figure.Holder.localScale = Vector3.one;         // all is worked out unmirrored
            Stand(figure);
            if (!theirs)
            {
                Give(figure, figure.Right, chosen);
                if (chosen.Visual.Twin && figure.Left.Bone != null) Give(figure, figure.Left, chosen);
                else if (!shield && figure.Left.Hand != null) figure.Left.Fingers = figure.Left.Hand.Bent(Loose);
            }
            figure.Holder.localScale = new Vector3(figure.Mirrored ? -1f : 1f, 1f, 1f);
        }

        private void Give(Figure figure, Fist fist, ClassConfig chosen)
        {
            HandAt at = chosen.Held.Hands.Bearing;
            Transform held = new GameObject("Brought").transform, view = new GameObject("View").transform;
            view.SetParent(held, false);
            // As it is before the player's eyes, but without what their other hand would hold there.
            ClassConfig alone = Instantiate(chosen);
            alone.Visual.Shield = alone.Visual.Twin = false;
            HeldModel.Show(alone, view);
            Destroy(alone);
            if (at.Hovers > 0f && fist.Hand != null) Offer(figure, fist, held, at);
            else
            {
                float thick = at.Thick > 0f ? at.Thick : UsualThickness;
                Pose bar = fist.Bar(thick);
                held.rotation = bar.rotation * Quaternion.Inverse(at.Turn);
                held.position = bar.position - held.rotation * at.At;
                if (fist.Hand != null) fist.Fingers = fist.Hand.Closed(thick);
            }
            foreach (Renderer part in held.GetComponentsInChildren<Renderer>(true)) part.shadowCastingMode = ShadowCastingMode.On;
            Light(held);
            held.SetParent(fist.Bone, true);
            fist.Held = held.gameObject;
        }

        // An open hand with its palm up and the thing hovering over it: the forearm turns half of the way, the wrist the rest.
        private static void Offer(Figure figure, Fist fist, Transform held, HandAt at)
        {
            Transform wrist = fist.Bone, forearm = wrist.parent;
            Vector3 along = (wrist.position - forearm.position).normalized;
            float turned = Vector3.SignedAngle(Vector3.ProjectOnPlane(fist.Hand.Back, along), Vector3.ProjectOnPlane(Vector3.down, along), along);
            forearm.rotation = Quaternion.AngleAxis(turned * 0.5f, along) * forearm.rotation;
            Vector3 ahead = Vector3.ProjectOnPlane(along, Vector3.up);
            if (ahead.sqrMagnitude < 0.01f) ahead = figure.Holder.forward;
            wrist.rotation = Quaternion.LookRotation(ahead, Vector3.down) * Quaternion.Inverse(Quaternion.LookRotation(fist.Hand.Fingers, fist.Hand.Back)) * wrist.rotation;
            fist.Arm = new[] { forearm.localRotation, wrist.localRotation };
            fist.Fingers = fist.Hand.Bent(Cupped);
            held.rotation = Quaternion.LookRotation(figure.Holder.forward);
            held.position = fist.Hand.PalmAt + Vector3.up * at.Hovers - held.rotation * at.At;
        }

        private static void Light(Transform who)
        {
            foreach (Renderer part in who.GetComponentsInChildren<Renderer>(true)) part.renderingLayerMask |= (uint)FigureLayer;
        }
    }
}
