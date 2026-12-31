using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Game;
using UnityEngine;

namespace Gravelight.Loot
{
    /// <summary>
    /// A hidden mechanism as one sees and feels it: the front that the hand goes along, how it gives where it is pressed, and how it comes
    /// ajar and opens by itself once its catch springs. It knows no rules: <see cref="LatchGame"/> tells it what happens to it. Put on when
    /// someone begins to search it, see <see cref="Fit"/>.
    /// </summary>
    public sealed class LatchRig : MonoBehaviour
    {
        /// <summary>Seconds from when the catch springs until it begins to open. Until then it is ajar.</summary>
        internal const float OpensAfter = 0.5f;
        // How long it takes to come ajar, how far that is (a share of its way), and how long to open: a picture, a heavy bookcase, a heap of stones; seconds.
        private const float AjarTakes = 0.09f, Ajar = 0.055f, BoardTakes = 1f, CaseTakes = 1.7f, HeapTakes = 1.3f;
        // Pressed close to its middle it gives as if it were pressed so far from it, metres.
        private const float LeastArm = 0.15f;
        // Let go of, it springs back: how long that takes, seconds, when it is held fast and when it is loose, and how often it rattles, times a second.
        private const float ComesBack = 0.045f, Rattles = 0.16f, RattleBeat = 11f;
        // Dust falls from it as its catch springs: how many puffs, how wide each gets, metres, how long it stays, seconds, and how much it hides.
        private const int DustPuffs = 7;
        private const float DustWide = 0.34f, DustStays = 1.5f, DustCover = 0.3f;
        // What is measured of it goes so far beyond its edges, and beyond where the fingertips go, metres; and between its pieces the hand goes so much deeper.
        private const float Beyond = 0.03f, AroundHand = 0.24f, Between = 0.02f;
        // So far a fingertip stays from the rim of it, metres.
        private const float FromRim = 0.014f;
        // Where a thing is that shows nothing.
        private static readonly Bounds Nothing = new Bounds(new Vector3(0f, 1.6f, -0.075f), new Vector3(0.6f, 0.8f, 0.15f));

        private readonly List<MeshFilter> _shapes = new List<MeshFilter>();
        private bool[] _mayHide;
        private Transform _part, _plug, _pressed;
        private Pose _shut, _open, _plugAt, _still;
        private Vector2 _at;
        private float _depth, _loose, _since, _takes;
        private bool _springsBack;

        /// <summary>How it is felt.</summary>
        public LatchPlace Place { get; private set; }
        /// <summary>Its front, as the hand feels it.</summary>
        public TouchField Front { get; private set; }
        /// <summary>Where the hand goes, in the frame of its front.</summary>
        public Rect Area { get; private set; }
        /// <summary>So far from its catch it does not give at all, metres.</summary>
        public float Far => new Vector2(Area.width, Area.height).magnitude * 0.75f;
        /// <summary>The candle that stands before it, or null.</summary>
        public Transform Candle { get; private set; }
        /// <summary>Someone is searching it.</summary>
        public bool Worked { get; internal set; }
        /// <summary>Its catch has sprung: it opens.</summary>
        public bool Sprung { get; private set; }
        /// <summary>It is open.</summary>
        public bool Open { get; private set; }
        /// <summary>It is dragged aside and does not swing.</summary>
        internal bool Slides { get; private set; }

        /// <summary>Takes hold of a hidden mechanism.</summary>
        /// <param name="visual">What its model is under. What that is under in its turn faces who stands before it with its z.</param>
        public static LatchRig Fit(Transform visual, LootConfig config, Transform candle)
        {
            if (visual.TryGetComponent(out LatchRig before)) return before;
            var rig = visual.gameObject.AddComponent<LatchRig>();
            rig.Candle = candle;
            rig.TakeHold(visual, config);
            return rig;
        }

        private void TakeHold(Transform visual, LootConfig config)
        {
            Place = config.LatchPlaces.FirstOrDefault(p => p.Part.Length > 0 && visual.Find(p.Part) != null) ?? new LatchPlace();
            // Which part of it moves when it opens, and where to, is found by opening it.
            Transform heap = visual.Find(LootInteractable.HeapName), door = visual.Find(LootInteractable.CaseDoorName);
            _part = heap != null ? heap : door != null ? door : visual;
            (Slides, _takes) = (heap != null, heap != null ? HeapTakes : door != null ? CaseTakes : BoardTakes);
            _shut = Now(_part);
            LootInteractable.OpenHidden(visual);
            _open = Now(_part);
            Put(_part, _shut);
            _plug = visual.Find(LootInteractable.PlugName);
            if (_plug != null) _plugAt = Now(_plug);

            foreach (MeshRenderer shown in _part.GetComponentsInChildren<MeshRenderer>())
                if (shown.enabled && shown.transform != _plug && shown.TryGetComponent(out MeshFilter shape) && shape.sharedMesh != null) _shapes.Add(shape);
            _mayHide = _shapes.Select(s => Place.On.Length == 0 || s.name.Contains(Place.On)).ToArray();
            if (!_mayHide.Contains(true)) _mayHide = _shapes.Select(_ => true).ToArray();   // one that is not made of such pieces

            Transform stands = visual.parent != null ? visual.parent : visual;
            var frame = new Pose(stands.position, stands.rotation * Quaternion.Euler(-Place.Slope, 0f, 0f));
            Bounds all = Nothing, felt = Nothing;
            if (_shapes.Count > 0)
            {
                all = Reach(frame, _shapes);
                felt = Reach(frame, _shapes.Where((_, i) => _mayHide[i]));
            }
            float low = felt.min.y + Place.Inside.y, high = felt.max.y - Place.Inside.y;
            if (Place.Slope <= 0f) (low, high) = (Mathf.Max(low, Place.Heights.x), Mathf.Min(high, Place.Heights.y));
            Area = Rect.MinMaxRect(felt.min.x + Place.Inside.x, low, felt.max.x - Place.Inside.x, Mathf.Max(low, high));
            Front = TouchField.Measure(frame, _shapes, Rect.MinMaxRect(
                Mathf.Max(all.min.x - Beyond, Area.xMin - AroundHand), Mathf.Max(all.min.y - Beyond, Area.yMin - AroundHand),
                Mathf.Min(all.max.x + Beyond, Area.xMax + AroundHand), Mathf.Min(all.max.y + Beyond, Area.yMax + AroundHand)));
            // The hand does not go in behind what hides the catch: not to the back of a bookcase, over its books.
            float back = felt.min.z;
            Front.Keep((whose, reaches) => _mayHide[whose] || reaches >= back, Between, FromRim);
        }

        // How far the shapes reach, told in the frame.
        private static Bounds Reach(Pose frame, IEnumerable<MeshFilter> shapes)
        {
            Matrix4x4 to = Matrix4x4.TRS(frame.position, frame.rotation, Vector3.one).inverse;
            Bounds? all = null;
            foreach (MeshFilter shape in shapes)
            {
                Bounds own = shape.sharedMesh.bounds;
                Matrix4x4 there = to * shape.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = there.MultiplyPoint3x4(own.center + Vector3.Scale(own.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
                    if (all is Bounds b)
                    {
                        b.Encapsulate(corner);
                        all = b;
                    }
                    else all = new Bounds(corner, Vector3.zero);
                }
            }
            return all ?? Nothing;
        }

        /// <summary>A place for its catch, as chance has it.</summary>
        public Vector2 Hide()
        {
            for (int tries = 0; tries < 500; tries++)
            {
                var at = new Vector2(Random.Range(Area.xMin, Area.xMax), Random.Range(Area.yMin, Area.yMax));
                int whose = Front.Whose(at);
                if (whose >= 0 && _mayHide[whose]) return at;
            }
            return Area.center;
        }

        /// <summary>A place on its front, in the world, where it is when nobody presses it.</summary>
        public Vector3 At(Vector2 place) => Front.World(new Vector3(place.x, place.y, Front.Out(place)));

        /// <summary>How far it has moved at a place from where it is when nobody presses it, in the frame of its front.</summary>
        public Vector3 Moved(Vector2 place)
        {
            Transform part = Gives(place);
            if (part == null) return Vector3.zero;
            Pose shut = part == _part ? _shut : part == _pressed ? _still : Now(part);
            Matrix4x4 above = part.parent != null ? part.parent.localToWorldMatrix : Matrix4x4.identity, was = above * Matrix4x4.TRS(shut.position, shut.rotation, part.localScale);
            Vector3 at = At(place);
            return Front.Here(part.localToWorldMatrix.MultiplyPoint3x4(was.inverse.MultiplyPoint3x4(at))) - Front.Here(at);
        }

        // What gives when it is pressed there: all of it, or one stone.
        private Transform Gives(Vector2 place)
        {
            if (!Place.EachGives || Sprung) return _part;
            int whose = Front.Whose(place);
            return whose >= 0 ? _shapes[whose].transform : null;
        }

        /// <summary>It is pressed in there by so much, metres.</summary>
        public void Press(Vector2 place, float depth)
        {
            if (Sprung) return;
            Transform part = Gives(place);
            if (part != _pressed)
            {
                Rest();
                if (part != null) (_pressed, _still) = (part, Now(part));
            }
            if (part == null) return;
            (_at, _depth, _springsBack) = (place, depth, false);
            Rock(depth);
        }

        /// <summary>The hand lets go of it.</summary>
        /// <param name="loose">How loose it is there, 0 to 1: it rattles.</param>
        public void LetGo(float loose) => (_springsBack, _since, _loose) = (true, 0f, loose);

        // It lies as it lay before anyone pressed it.
        private void Rest()
        {
            if (_pressed != null) Put(_pressed, _still);
            (_pressed, _springsBack) = (null, false);
        }

        // Half of what it gives it goes in as a whole; for the rest it tips about its middle.
        private void Rock(float depth)
        {
            Put(_pressed, _still);
            if (Mathf.Abs(depth) < 1e-6f) return;
            Vector3 at = At(_at), middle = _pressed == _part ? Front.World(new Vector3(Area.center.x, Area.center.y, Front.Here(at).z)) : _pressed.GetComponent<Renderer>().bounds.center;
            Vector3 into = Front.Frame.rotation * Vector3.back * (depth * 0.5f), arm = Vector3.ProjectOnPlane(at - middle, into.normalized);
            float far = Mathf.Max(arm.magnitude, LeastArm);
            Vector3 about = Vector3.Cross(arm, into);
            Quaternion tips = about.sqrMagnitude > 1e-12f ? Quaternion.AngleAxis(into.magnitude * arm.magnitude / (far * far) * Mathf.Rad2Deg, about) : Quaternion.identity;
            _pressed.SetPositionAndRotation(middle + into + tips * (_pressed.position - middle), tips * _pressed.rotation);
        }

        /// <summary>Its catch springs: it comes ajar, and then opens by itself.</summary>
        public void Spring()
        {
            if (Sprung) return;
            Rest();
            (Sprung, _since) = (true, 0f);
            for (int i = 0; i < DustPuffs; i++)
            {
                var at = new Vector2(Mathf.Lerp(Area.xMin, Area.xMax, (i + Random.value) / DustPuffs), Area.yMax - Random.value * 0.1f);
                Vector3 outward = Front.Frame.rotation * Vector3.forward;
                SmokePuff.Blow(At(at) + outward * 0.02f, Vector3.down * Random.Range(0.1f, 0.3f) + outward * Random.Range(0.1f, 0.3f), DustWide * Random.Range(0.6f, 1.2f), DustStays * Random.Range(0.6f, 1f), DustCover * Random.Range(0.5f, 1f));
            }
        }

        /// <summary>It is open, and has been for a while.</summary>
        public void Settle()
        {
            Rest();
            Sprung = true;
            Swing(1f);
        }

        /// <summary>Nobody searches it any more.</summary>
        public void Leave()
        {
            if (!Sprung) Rest();
        }

        private void Update()
        {
            _since += Time.deltaTime;
            if (Sprung)
            {
                if (Open) return;
                float ajar = Ajar * (1f - Mathf.Pow(1f - Mathf.Clamp01(_since / AjarTakes), 2f));
                Swing(Mathf.Lerp(ajar, 1f, Mathf.SmoothStep(0f, 1f, (_since - OpensAfter) / _takes)));
                return;
            }
            if (!_springsBack) return;
            float takes = Mathf.Lerp(ComesBack, Rattles, _loose), share = _since / takes;
            if (share > 5f) Rest();
            else Rock(_depth * Mathf.Exp(-share) * Mathf.Cos(2f * Mathf.PI * RattleBeat * _since * _loose));
        }

        private void Swing(float share)
        {
            Open = share >= 1f;
            Put(_part, Open ? _open : new Pose(Vector3.Lerp(_shut.position, _open.position, share), Quaternion.Slerp(_shut.rotation, _open.rotation, share)));
            // The stones that stop up the hole behind a heap go with it, along the inside of the wall.
            if (_plug != null && Slides) _plug.localPosition = _plugAt.position + Now(_part).position - _shut.position;
        }

        private static Pose Now(Transform part) => new Pose(part.localPosition, part.localRotation);

        private static void Put(Transform part, Pose at) => part.SetLocalPositionAndRotation(at.position, at.rotation);
    }
}
