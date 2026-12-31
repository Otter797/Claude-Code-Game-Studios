using System;
using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Enemies;
using UnityEngine;

namespace Gravelight.Loot
{
    /// <summary>
    /// The purse of someone who sleeps on their feet, as one sees it: a bag that hangs by its cord from a ring in a strap over their belt. It is
    /// there all through the raid: it goes where the body goes, swings a little when that moves, and lies against it, never in it. In the minigame
    /// it swings as far as it is told, and in the end it is cut off: the strap, the ring and two short ends of the cord stay behind. It knows no
    /// rules: <see cref="PickpocketGame"/> has them. Put on when a raid begins, see <see cref="Fit"/>. All places are told in its
    /// <see cref="Frame"/>: from where the ring hangs, X to the right of who stands behind the sleeper, Y up, Z away from them into the body, metres.
    /// </summary>
    [DefaultExecutionOrder(40)]   // after the body is posed, before the hands are
    public sealed class PurseRig : MonoBehaviour
    {
        /// <summary>What the parts of its model are called.</summary>
        public const string Strap = "Strap", Rivets = "Rivets", Ring = "Ring", Stub = "Stub", Cords = "Cords", Ends = "Ends", Wound = "Wound", Bag = "Bag";
        /// <summary>How high the strap goes over the belt; and below the ring's place, where the cord is cut, where the bag's neck is, and where it ends, metres.</summary>
        public const float StrapHigh = 0.135f, CutAt = 0.043f, NeckAt = 0.1165f, Long = 0.242f;
        /// <summary>Half as wide as the bag is where it is widest, and how far it reaches to the front there, metres.</summary>
        public const float Wide = 0.0485f, Thick = 0.034f;
        /// <summary>To the back it reaches less, by this share.</summary>
        public const float BackShare = 0.78f;
        /// <summary>From its neck down to its lowest point: how far out it reaches to the side, and how far below the neck, metres. Its maker keeps to it.</summary>
        public static readonly Vector2[] Outline =
        {
            new Vector2(0.0102f, 0.0005f), new Vector2(0.013f, 0.006f), new Vector2(0.0205f, 0.016f), new Vector2(0.0315f, 0.031f), new Vector2(0.0415f, 0.05f), new Vector2(0.0472f, 0.07f),
            new Vector2(Wide, 0.088f), new Vector2(0.0452f, 0.104f), new Vector2(0.0358f, 0.1165f), new Vector2(0.0205f, 0.1235f), new Vector2(0f, Long - NeckAt),
        };
        /// <summary>The middle of the bag, hanging still.</summary>
        public static readonly Vector3 Middle = new Vector3(0f, -0.196f, -0.002f);

        // Below its neck it is round, and so much lower as flat as it gets, metres.
        private const float FlatFrom = 0.045f;
        // The belt is felt with places of the skin that are no farther than this from the middle of the body, and from the line that is felt along: metres, degrees, metres.
        private const float BodyReach = 0.31f, FeelsAside = 9f, FeelsHigh = 0.02f;
        // The hips are the root of the bones; what is no farther from that than so many others is of the trunk or a leg.
        private const int TrunkDeep = 2;
        // The strap is felt for from so far below the ring's place to so far above it, metres; it leans no more than this, degrees; and it lies so far off the skin, metres.
        private const float FeelsBelow = 0.03f, Step = 0.012f, LeansMost = 14f, LiesOff = 0.0035f;
        // The cord that it hangs by, and the frill over its neck: from how far below the ring's place, and how wide, metres.
        // So far off the skin the bag stays, metres; for each so many degrees of its swing it is measured how far out it hangs then, up to this many each way, and no farther out than that.
        private const float CordFrom = 0.022f, CordWide = 0.004f, FrillAt = 0.102f, FrillWide = 0.017f;
        private const float StaysOff = 0.002f, SwingStep = 4f, OutMost = 40f;
        private const int SwingSteps = 13;
        // As they nod, the body comes nearer to it and goes away again: all through their first nod it is felt for anew, for so many of those steps each frame, so far round the ring, metres.
        private const int StepsAtOnce = 2;
        private const float FeelsRound = Long + 0.07f, FeelsDeep = 0.13f;
        // How it swings by itself: how soon that dies down, for each second, how far it goes at most, degrees, and how finely it is worked out, seconds.
        private const float Gravity = 9.81f, DiesDown = 1.5f, SwingsMost = 48f, Moment = 0.008f;

        private readonly float[] _needs = new float[SwingSteps * 2 + 1], _out = new float[SwingSteps * 2 + 1];
        private readonly List<Vector3> _skin = new List<Vector3>();   // where the body is round it now
        private BanditAI _victim;
        private EnemyModel _body;
        private LootConfig _config;
        private Transform _strap, _hangs, _taken, _ends, _cords;
        private Transform[] _holds;   // the bones that hold the belt there, and by how much
        private float[] _shares;
        private Pose[] _sits;
        private BodySkin _places;
        private Transform[] _bones;
        private Matrix4x4[] _now;
        private int[] _near;   // the places of the skin that it can come to
        private float _feels;   // so long it is still felt for, seconds
        private int _step;
        private Quaternion _leans = Quaternion.identity;
        private Vector3 _bob, _bobWas, _ringWas;
        private Vector2? _told;
        private Pose? _put;
        private int _waited;
        private bool _lies;

        /// <summary>It is in its place: so from a moment after the raid has begun.</summary>
        public bool Placed { get; private set; }
        /// <summary>Its place on the belt, see the class. It stays upright.</summary>
        public Transform Frame { get; private set; }
        /// <summary>The same as it hangs from there: it swings with the bag. A bag that was cut off goes its own way.</summary>
        public Transform Hangs => _taken != null ? _taken : _hangs;
        /// <summary>How far it has swung to the right of who stands behind the sleeper, degrees.</summary>
        public float Swing { get; private set; }
        /// <summary>It has been cut off.</summary>
        public bool IsCut => _taken != null;
        /// <summary>The bag is still there to be seen.</summary>
        public bool HasBag => !IsCut || _taken.gameObject.activeSelf;

        /// <summary>Hangs a purse on <paramref name="victim"/> for a raid; the one that is there already, if they have one. Null when there is no model of it.</summary>
        public static PurseRig Fit(BanditAI victim, LootConfig config)
        {
            if (victim == null || config == null || config.PurseModel == null) return null;
            if (victim.TryGetComponent(out PurseRig own)) return own;
            own = victim.gameObject.AddComponent<PurseRig>();
            own.Hang(victim, config);
            return own;
        }

        private void Hang(BanditAI victim, LootConfig config)
        {
            (_victim, _config) = (victim, config);
            Frame = Under(victim.transform, "Purse");
            (_strap, _hangs) = (Under(Frame, "Belt"), Under(Frame, "Hangs"));
            Transform model = Instantiate(config.PurseModel, Frame).transform;
            uint lit = 0;
            foreach (Renderer r in victim.GetComponentsInChildren<Renderer>())
                if (r.enabled && !r.transform.IsChildOf(Frame)) { lit = r.renderingLayerMask; break; }
            foreach (Renderer part in model.GetComponentsInChildren<Renderer>(true))
            {
                if (lit != 0) part.renderingLayerMask = lit;
                part.transform.SetParent(part.name == Strap || part.name == Rivets ? _strap : _hangs, false);
                part.transform.localRotation = Quaternion.AngleAxis(180f, Vector3.up) * part.transform.localRotation;   // its front is made to face +Z
            }
            Destroy(model.gameObject);
            (_ends, _cords) = (_hangs.Find(Ends), _hangs.Find(Cords));
            if (_ends != null) _ends.gameObject.SetActive(false);
            Frame.gameObject.SetActive(false);   // until it is known where the body is
        }

        private static Transform Under(Transform parent, string name)
        {
            var made = new GameObject(name).transform;
            made.SetParent(parent, false);
            return made;
        }

        // ------------------------------------------------------------------ where it hangs

        // The body has to stand as it does when it sleeps.
        private bool Posed()
        {
            if (_body == null) _body = _victim.GetComponent<EnemyModel>();
            if (_body == null || !_body.TrySkin(out _, out _)) return ++_waited > 2;
            return _body.Playing != null && ++_waited > 2;
        }

        private void Place()
        {
            Transform own = _victim.transform;
            Vector3 way = Quaternion.AngleAxis(180f - _config.PurseAt.x, Vector3.up) * Vector3.forward;   // out of the body there, in its own frame
            float high = _config.PurseAt.y;
            List<(Vector3 at, int place)> skin = null;
            Vector3 middle = Vector3.zero;
            BodySkin places = null;
            Transform[] bones = null;
            if (_body != null && _body.TrySkin(out places, out bones))
            {
                Transform root = Root(bones);
                middle = Vector3.ProjectOnPlane(own.InverseTransformPoint(root.position), Vector3.up);
                // Only the trunk: an arm may be behind the back just then.
                bool[] trunk = Array.ConvertAll(bones, b => Under(root, b) <= TrunkDeep);
                Matrix4x4[] now = Array.ConvertAll(bones, b => b.localToWorldMatrix);
                skin = new List<(Vector3, int)>();
                for (int i = 0; i < places.Places.Length; i++)
                    if (trunk[places.Pulls[places.Places[i].Pull].Bone]) skin.Add((own.InverseTransformPoint(places.Where(i, now)), i));
            }
            // The strap lies on the farthest of what is behind it, leaning as that does.
            float Far(float y)
            {
                if (skin == null) return _victim.HitRadius;
                float far = 0f;
                foreach ((Vector3 p, _) in skin)
                {
                    if (Mathf.Abs(p.y - y) > FeelsHigh) continue;
                    var flat = new Vector3(p.x - middle.x, 0f, p.z - middle.z);
                    if (flat.sqrMagnitude < BodyReach * BodyReach && Vector3.Angle(flat, way) < FeelsAside) far = Mathf.Max(far, flat.magnitude);
                }
                return far;
            }
            float best = float.MaxValue, lean = 0f, off = 0f;
            var felt = new Vector2[Mathf.RoundToInt((StrapHigh + FeelsBelow) / Step)];
            for (int i = 0; i < felt.Length; i++) felt[i] = new Vector2(i * Step - FeelsBelow, Far(high + i * Step - FeelsBelow));
            for (float tried = -LeansMost; tried <= LeansMost; tried += 1f)
            {
                float slope = Mathf.Tan(tried * Mathf.Deg2Rad), needs = 0f, gaps = 0f;
                foreach (Vector2 f in felt) needs = Mathf.Max(needs, f.y + f.x * slope);
                foreach (Vector2 f in felt) gaps += needs - f.x * slope - f.y;
                if (gaps < best) (best, lean, off) = (gaps, tried, needs);
            }
            Vector3 at = middle + way * (off + LiesOff) + Vector3.up * high;
            Frame.SetPositionAndRotation(own.TransformPoint(at), own.rotation * Quaternion.LookRotation(-way));
            _leans = Quaternion.AngleAxis(lean, Vector3.right);
            _strap.localRotation = _leans;
            HoldOn(places, bones, skin, at);
            if (skin != null)
            {
                var near = new List<int>();
                foreach ((Vector3 p, int i) in skin)
                {
                    Vector3 place = Frame.InverseTransformPoint(own.TransformPoint(p));
                    if (place.sqrMagnitude < FeelsRound * FeelsRound && place.z < FeelsDeep) near.Add(i);
                }
                (_places, _bones, _now, _near, _feels) = (places, bones, new Matrix4x4[bones.Length], near.ToArray(), _victim.Config != null ? _victim.Config.SleepNod : 0f);
                Feel(_needs.Length);
            }
            Frame.gameObject.SetActive(true);
            (_bob, _bobWas, _ringWas, Placed) = (Bob(0f, Outward(0f)), Bob(0f, Outward(0f)), Frame.position, true);
        }

        // It goes with the skin under it: with the bones that hold that, by as much as they do.
        private void HoldOn(BodySkin places, Transform[] bones, List<(Vector3 at, int place)> skin, Vector3 at)
        {
            if (skin == null)
            {
                (_holds, _shares) = (new[] { _victim.transform }, new[] { 1f });
            }
            else
            {
                (Vector3 at, int place) nearest = skin[0];
                foreach ((Vector3 at, int place) other in skin)
                    if ((other.at - at).sqrMagnitude < (nearest.at - at).sqrMagnitude) nearest = other;
                BodySkin.Place place = places.Places[nearest.place];
                _holds = new Transform[place.Pulls];
                _shares = new float[place.Pulls];
                for (int i = 0; i < _holds.Length; i++) (_holds[i], _shares[i]) = (bones[places.Pulls[place.Pull + i].Bone], places.Pulls[place.Pull + i].Share);
            }
            _sits = Array.ConvertAll(_holds, b => new Pose(b.InverseTransformPoint(Frame.position), Quaternion.Inverse(b.rotation) * Frame.rotation));
        }

        // The one that most of the others hang from.
        private static Transform Root(Transform[] bones)
        {
            Transform root = bones[0];
            int most = -1;
            foreach (Transform bone in bones)
            {
                int under = 0;
                foreach (Transform other in bones) if (other.IsChildOf(bone)) under++;
                if (under > most) (most, root) = (under, bone);
            }
            return root;
        }

        // How many bones there are from the root of them all to this one.
        private static int Under(Transform root, Transform bone)
        {
            int deep = 0;
            for (; bone != null && bone != root; bone = bone.parent) deep++;
            return bone == null ? int.MaxValue : deep;
        }

        // Feels where the body is now, and how far out it has to hang for that at the next so many steps of its swing: never less than it had to before.
        private void Feel(int steps)
        {
            for (int i = 0; i < _bones.Length; i++) _now[i] = _bones[i].localToWorldMatrix;
            _skin.Clear();
            foreach (int i in _near) _skin.Add(Frame.InverseTransformPoint(_places.Where(i, _now)));
            for (; steps > 0; steps--, _step = (_step + 1) % _needs.Length) _needs[_step] = Mathf.Max(_needs[_step], Outward((_step - SwingSteps) * SwingStep, _skin));
            for (int i = 0; i < _out.Length; i++)
                _out[i] = i == 0 || i == _out.Length - 1 ? _needs[i] : Mathf.Max(_needs[i], 0.5f * (_needs[i - 1] + _needs[i + 1]));   // no hollows for it to fall into
        }

        // How far out it has to hang not to be in the body, when it swings so far, degrees.
        private static float Outward(float swing, List<Vector3> skin)
        {
            float out_ = 0f;
            Quaternion back = Quaternion.Inverse(Turned(swing, out_));
            foreach (Vector3 place in skin)
                while (out_ < OutMost && Meets(back * place)) back = Quaternion.Inverse(Turned(swing, out_ += 0.5f));
            return out_;
        }

        private static bool Meets(Vector3 place)
        {
            const float More = StaysOff + 0.001f;
            // Most places are not even in the box round the bag: that is soon seen.
            bool near = place.y > -Long - More && place.y < More - NeckAt && Mathf.Abs(place.x) < Wide + More && Mathf.Abs(place.z) < Thick + More;
            return near && Off(place) < StaysOff || OffCord(place) < StaysOff;
        }

        // The same as Off for the cord that it hangs by, and the frill above its neck.
        private static float OffCord(Vector3 place)
        {
            float cord = (place - new Vector3(0f, Mathf.Clamp(place.y, -NeckAt, -CordFrom), 0f)).magnitude - CordWide;
            return Mathf.Min(cord, (place - new Vector3(0f, -FrillAt, 0f)).magnitude - FrillWide);
        }

        private float Outward(float swing)
        {
            float at = Mathf.Clamp(swing / SwingStep + SwingSteps, 0f, _out.Length - 1.001f);
            return Mathf.Lerp(_out[(int)at], _out[(int)at + 1], at - (int)at);
        }

        /// <summary>How it is turned in its <see cref="Frame"/> when it swings so far to the right, degrees, and hangs so far out from the body.</summary>
        private static Quaternion Turned(float swing, float out_) => Quaternion.AngleAxis(out_, Vector3.right) * Quaternion.AngleAxis(swing, Vector3.forward);

        /// <summary>How the bag hangs, in its <see cref="Frame"/>, when it has swung so far to the right of who stands behind the sleeper, degrees, and is drawn so much farther out from the body.</summary>
        public Quaternion Hanging(float swing, float drawn = 0f) => Turned(swing, Outward(swing) + drawn);

        /// <summary>About how far a place is from the leather of the bag, metres, less than 0 inside it: told in the frame that swings with it, see <see cref="Hangs"/>.</summary>
        public static float Off(Vector3 place)
        {
            Vector3 from = place - Middle;
            float far = from.magnitude;
            if (far < 1e-4f) return -Thick;
            Vector3 way = from / far;
            float low = 0f, high = Long;
            for (int i = 0; i < 12; i++)
            {
                float half = 0.5f * (low + high);
                if (Within(Middle + way * half)) low = half;
                else high = half;
            }
            return far - low;
        }

        private static bool Within(Vector3 place)
        {
            float below = -place.y - NeckAt;
            if (below < Outline[0].y || below > Outline[Outline.Length - 1].y) return false;
            int i = 1;
            while (Outline[i].y < below) i++;
            float wide = Mathf.Lerp(Outline[i - 1].x, Outline[i].x, Mathf.InverseLerp(Outline[i - 1].y, Outline[i].y, below)), deep = wide * Flat(below, place.z < 0f);
            return place.x * place.x / (wide * wide) + place.z * place.z / (deep * deep) < 1f;
        }

        /// <summary>How far it reaches to the front or to the back so far below its neck, as a share of what it does to the sides.</summary>
        public static float Flat(float below, bool front) => Mathf.Lerp(1f, Thick / Wide * (front ? 1f : BackShare), Mathf.SmoothStep(0f, 1f, below / FlatFrom));

        // ------------------------------------------------------------------ what happens to it

        /// <summary>It is to swing so far, degrees, in place of how it would by itself, and to be drawn so much farther out from the body. Asked for each frame for as long as that lasts.</summary>
        internal void Tell(float swing, float drawn = 0f) => _told = new Vector2(swing, drawn);

        /// <summary>It is knocked to one side, so fast, metres a second: more than 0 to the right.</summary>
        internal void Knock(float fast) => _bobWas -= Frame.right * (fast * Moment);

        /// <summary>Its cord is cut. From here on the bag is where it is <see cref="Put"/>.</summary>
        internal void Cut()
        {
            if (IsCut) return;
            Quaternion hung = _hangs.localRotation;
            _taken = Under(Frame, "Taken");
            _taken.SetLocalPositionAndRotation(Vector3.zero, hung);
            foreach (string part in new[] { Bag, Wound, Ends })
                if (_hangs.Find(part) is Transform found && found != null) found.SetParent(_taken, false);
            if (_ends != null) _ends.gameObject.SetActive(true);
            if (_cords != null) _cords.gameObject.SetActive(false);
            _told = null;
            (_bob, _bobWas) = (Bob(Swing, 0f), Bob(Swing, 0f));
        }

        /// <summary>The bag that was cut off is there now, in the world.</summary>
        internal void Put(Vector3 at, Quaternion turned)
        {
            if (IsCut) _put = new Pose(at, turned);
        }

        /// <summary>It was taken, and is gone; what it hung by stays.</summary>
        public void Settle()
        {
            if (!Placed) Frame.gameObject.SetActive(false);
            Cut();
            _taken.gameObject.SetActive(false);
        }

        // Where the middle of what hangs from the ring is, in the world.
        private Vector3 Bob(float swing, float out_) => Frame.TransformPoint(Turned(swing, out_) * Vector3.down * Hung);

        private float Hung => IsCut ? CutAt : -Middle.y;

        private void LateUpdate()
        {
            if (_lies || _victim == null) return;
            if (!Placed)
            {
                if (!Posed()) return;
                Place();
            }
            Follow();
            if (_feels > 0f && !IsCut)
            {
                _feels -= Time.deltaTime;
                Feel(StepsAtOnce);
            }
            if (IsCut && _put is Pose put) _taken.SetPositionAndRotation(put.position, put.rotation);   // it is on the belt no more, whatever that does
            if (_victim.IsDead)
            {
                Lie();
                return;
            }
            Dangle(Time.deltaTime);
        }

        // The ring goes where the belt goes; the bag under it hangs down whichever way the body leans.
        private void Follow()
        {
            Vector3 at = Vector3.zero;
            Quaternion turned = Quaternion.identity;
            float all = 0f;
            for (int i = 0; i < _holds.Length; i++)
            {
                at += _holds[i].TransformPoint(_sits[i].position) * _shares[i];
                all += _shares[i];
                Quaternion own = _holds[i].rotation * _sits[i].rotation;
                turned = i == 0 ? own : Quaternion.Slerp(turned, own, _shares[i] / all);
            }
            Vector3 out_ = Vector3.ProjectOnPlane(turned * Vector3.forward, Vector3.up);
            Frame.SetPositionAndRotation(at / Mathf.Max(all, 1e-4f), out_.sqrMagnitude > 0.01f ? Quaternion.LookRotation(out_) : Frame.rotation);
            _strap.rotation = turned * _leans;
        }

        // Once the body has fallen it stays as it is on that.
        private void Lie()
        {
            _lies = true;
            Transform bone = _holds[0];
            Vector3 large = bone.lossyScale;
            Frame.SetParent(bone, true);
            if (large.sqrMagnitude < 1e-8f) Frame.gameObject.SetActive(false);
        }

        private void Dangle(float dt)
        {
            float swing, out_;
            if (_told is Vector2 told)
            {
                (swing, out_) = (told.x, Outward(told.x) + told.y);
                (_bobWas, _bob) = (dt > 0f ? Vector3.Lerp(_bob, Bob(swing, out_), 1f - Moment / Mathf.Max(dt, Moment)) : _bob, Bob(swing, out_));
                _told = null;
            }
            else
            {
                Vector3 to = Frame.position;
                int steps = Mathf.Clamp(Mathf.CeilToInt(dt / Moment), 0, 12);
                for (int i = 1; i <= steps; i++)
                {
                    Vector3 ring = Vector3.Lerp(_ringWas, to, i / (float)steps), next = _bob + (_bob - _bobWas) * Mathf.Exp(-DiesDown * Moment) + Vector3.down * (Gravity * Moment * Moment);
                    _bobWas = _bob;
                    _bob = ring + (next - ring).normalized * Hung;
                }
                Vector3 way = Frame.InverseTransformDirection(_bob - to).normalized;
                swing = Mathf.Clamp(Mathf.Atan2(way.x, -way.y) * Mathf.Rad2Deg, -SwingsMost, SwingsMost);
                float least = IsCut ? 0f : Outward(swing);
                out_ = Mathf.Clamp(Mathf.Atan2(-way.z, new Vector2(way.x, way.y).magnitude) * Mathf.Rad2Deg, least, Mathf.Max(least, OutMost));
                Vector3 moved = Bob(swing, out_) - _bob;   // the body holds it off
                (_bob, _bobWas) = (_bob + moved, _bobWas + moved);
            }
            _ringWas = Frame.position;
            Swing = swing;
            _hangs.localRotation = Turned(swing, out_);
        }
    }
}
