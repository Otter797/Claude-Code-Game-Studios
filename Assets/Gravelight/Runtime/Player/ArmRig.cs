using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gravelight.Player
{
    /// <summary>What a hand holds, in the world: a round bar.</summary>
    public struct HandGrip
    {
        /// <summary>The middle of the bar, where the middle of the fist goes.</summary>
        public Vector3 At;
        /// <summary>Which way the bar runs on the side of the thumb (up a blade).</summary>
        public Vector3 Along;
        /// <summary>Which way the knuckles face: on a blade, the way it cuts.</summary>
        public Vector3 Edge;
        /// <summary>Half the bar's thickness, metres.</summary>
        public float Radius;
        /// <summary>How far the hand may turn round the bar to keep the wrist straight, degrees either way.</summary>
        public float Play;
        /// <summary>How far the fingers are opened from the bar, 0 to 1 (a hand that lets go).</summary>
        public float Open;
        /// <summary>The hand goes from one hold to another: it turns round the bar bit by bit, and never flips over.</summary>
        public bool Moves;
    }

    /// <summary>
    /// One of the player's arms, seen from inside: puts its hand on what it holds, closes the fingers round that, and lets the wrist,
    /// the elbow and the shoulder follow. Its joints all lie the same way (made by ArmsModel in the editor): z runs on to the
    /// next joint and y out of the back of the hand. Main thread only.
    /// <example><code>
    /// arm.Hold(new HandGrip { At = fist, Along = blade.up, Edge = -blade.right, Radius = 0.015f, Play = 45f }, shoulder, elbow);
    /// </code></example>
    /// </summary>
    public sealed class ArmRig : MonoBehaviour
    {
        /// <summary>Joints of a finger, and fingers of a hand: the thumb first, then from the first finger to the little one.</summary>
        public const int FingerJoints = 3, Fingers = 5;

        [Tooltip("A left arm: its thumb is on the other side.")]
        public bool Left;
        public Transform Upper, Fore, Hand;
        [Tooltip("Three joints for each finger from its root on: the thumb, then from the first finger to the little one.")]
        public Transform[] Joints = new Transform[0];
        [Tooltip("How long the last joint of each finger is, metres.")]
        public float[] Tips = new float[0];
        [Tooltip("Half the thickness of each finger, metres.")]
        public float[] Thick = new float[0];
        [Tooltip("How far the skin of the palm lies under the line from the wrist to the knuckles, metres.")]
        public float Palm = 0.016f;

        // Bars lie across the palm a little aslant, more so when the blade points ahead, degrees.
        private const float LeastSlant = 4f, MostSlant = 42f, SlantAtEase = 14f, SlantShare = 0.45f;
        // The bar lies so far in front of the knuckle of the middle finger, and so far towards the ring finger, metres.
        private const float BeforeKnuckle = 0.001f, TowardsRing = 0.006f;
        private const int Slants = 9;
        // Where the middle of the palm is, as a share of the way from the wrist to the knuckles.
        private const float MiddleOfPalm = 0.56f;
        // The ball of the thumb gives way more than the rest: no more than this is left of its thickness, metres.
        private const float SoftBall = 0.004f;
        // Where on the palm it is felt how near that is to a thing: across it, metres, and as such a share.
        private static readonly Vector2[] OnPalm = { new Vector2(-0.028f, 0.3f), new Vector2(0.028f, 0.3f), new Vector2(0f, MiddleOfPalm), new Vector2(-0.03f, 0.86f), new Vector2(0f, 0.9f), new Vector2(0.03f, 0.86f) };
        // An elbow keeps the wrist straight for so much, and for the rest hangs where it is at ease.
        private const float WristShare = 0.6f;
        // From so far off, degrees, a hand on the move turns less towards where its wrist is straight, for the other way round is as near; and it turns the less, the more the
        // forearm runs along what is held: the sines of the angles between them at which no hand turns at all and at which one on the move does in full.
        private const float EitherWay = 125f, AlongTheBar = 0.1f, AcrossTheBar = 0.3f;
        private const float Stretched = 0.985f;

        private Quaternion[] _thumb;
        private float[][] _holds;   // for each slant, how far each joint is bent
        private float[] _thumbAside;
        private int _holdsFor = -1;
        private readonly Dictionary<int, (float[][] holds, float[] thumbAside)> _known = new Dictionary<int, (float[][], float[])>();   // by thickness, tenths of a millimetre

        /// <summary>How far the wrist is bent now, degrees.</summary>
        public float WristBend => Vector3.Angle(Fore.forward, Hand.forward);
        /// <summary>From the shoulder to the wrist when the arm is stretched, metres.</summary>
        public float Length => Fore.localPosition.z + Hand.localPosition.z;

        private float Side => Left ? 1f : -1f;   // where the thumb is, along x

        /// <summary>
        /// Holds <paramref name="grip"/>. When it is out of reach, the shoulder comes along, as it does when one leans into a blow.
        /// </summary>
        /// <param name="shoulder">Where the shoulder is, in the world.</param>
        /// <param name="elbow">Where the elbow is when the arm is at ease.</param>
        public void Hold(in HandGrip grip, Vector3 shoulder, Vector3 elbow)
        {
            Vector3 along = grip.Along.normalized, edge = Vector3.ProjectOnPlane(grip.Edge, along).normalized;
            Vector3 forearm = (grip.At - elbow).normalized;
            float slant = Mathf.Clamp(SlantAtEase + SlantShare * (90f - Vector3.Angle(forearm, along) - SlantAtEase), LeastSlant, MostSlant);

            // The hand turns round the bar, as far as it may, until the wrist is straight. One on the move does not turn where it could as
            // well turn the one way as the other: so it never flips over from one side to the other.
            Vector3 straight = Vector3.ProjectOnPlane(forearm, along);
            if (straight.magnitude > AlongTheBar)
            {
                float off = Vector3.SignedAngle(edge, straight, along), turns = Mathf.Clamp(off, -grip.Play, grip.Play);
                if (grip.Moves) turns *= Mathf.InverseLerp(180f, EitherWay, Mathf.Abs(off)) * Mathf.InverseLerp(AlongTheBar, AcrossTheBar, straight.magnitude);
                edge = Quaternion.AngleAxis(turns, along) * edge;
            }

            Vector3 barAlong = Along(slant);
            Quaternion turn = Quaternion.LookRotation(edge, along) * Quaternion.Inverse(Quaternion.LookRotation(new Vector3(-Side * barAlong.z, 0f, Side * barAlong.x), barAlong));
            Vector3 wrist = grip.At - turn * Bar(grip.Radius);

            Bend(shoulder, elbow, wrist, turn);
            Curl(grip.Radius, slant, grip.Open);
        }

        /// <summary>Puts the hand somewhere by itself, its fingers bent by <paramref name="bends"/> (three for each finger, degrees; the thumb's from where it is at ease).</summary>
        /// <param name="fan">How far each finger is turned aside at its root, away from the thumb, and how far the thumb is lifted out of the palm to lie beside it, degrees. Null = not at all.</param>
        public void Rest(Vector3 wrist, Quaternion hand, Vector3 shoulder, Vector3 elbow, float[] bends, float[] fan = null)
        {
            Bend(shoulder, elbow, wrist, hand);
            RememberThumb();
            for (int f = 0; f < Fingers; f++)
                for (int j = 0; j < FingerJoints; j++)
                {
                    float aside = fan != null && j == 0 ? fan[f] : 0f;
                    Quaternion bent = Quaternion.Euler(bends[f * FingerJoints + j], f == 0 ? 0f : -Side * aside, 0f);
                    Joint(f, j).localRotation = f == 0 ? Lifted(j, aside) * bent : bent;
                }
        }

        /// <summary>The middle of the ball of a fingertip, in the frame of the hand, when the joints are bent like that, degrees. Not for the thumb.</summary>
        public Vector3 TipAt(int finger, float[] bends)
        {
            Vector3 at = Knuckle(finger);
            float bent = 0f;
            for (int j = 0; j < FingerJoints; j++)
            {
                bent += bends[finger * FingerJoints + j];
                at += Quaternion.Euler(bent, 0f, 0f) * Vector3.forward * (j + 1 < FingerJoints ? Joint(finger, j + 1).localPosition.z : Tips[finger] - Thick[finger]);
            }
            return at;
        }

        /// <summary>Where a joint of the thumb ends when that is lifted out of the palm by so much, degrees: in the frame of the hand, and for the last of them in the middle of its tip.</summary>
        public Vector3 ThumbAt(float lift, int joints)
        {
            RememberThumb();
            Vector3 at = Joint(0, 0).localPosition;
            Quaternion turned = Quaternion.identity;
            for (int j = 0; j < joints; j++)
            {
                turned *= Lifted(j, lift);
                at += turned * Vector3.forward * (j + 1 < FingerJoints ? Joint(0, j + 1).localPosition.z : Tips[0] - Thick[0]);
            }
            return at;
        }

        /// <summary>The middle of the palm, on its skin: in the frame of the hand.</summary>
        public Vector3 PalmAt => new Vector3(0f, -Palm, Knuckle(2).z * MiddleOfPalm);

        /// <summary>How far the palm, the ball of the thumb and the open fingers are from a thing of any shape, metres, less than 0 when they are in it. For <paramref name="off"/> see <see cref="Cup"/>.</summary>
        public float Clears(Func<Vector3, float> off)
        {
            float near = float.MaxValue;
            foreach (Vector2 on in OnPalm) near = Mathf.Min(near, off(new Vector3(on.x, -Palm, Knuckle(2).z * on.y)));
            near = Mathf.Min(near, off(ThumbAt(0f, 1)) - SoftBall);
            for (int f = 1; f < Fingers; f++)
            {
                Vector3 at = Knuckle(f);
                for (int j = 0; j < FingerJoints; j++)
                {
                    at += Vector3.forward * (j + 1 < FingerJoints ? Joint(f, j + 1).localPosition.z : Tips[f] - Thick[f]);
                    near = Mathf.Min(near, off(at) - Thick[f]);
                }
            }
            return near;
        }

        /// <summary>
        /// How the fingers lie on a thing of any shape that the palm is on: those close until they touch it, and the thumb goes to a place on its
        /// near side. It is found by trying, so ask for it once and not each frame.
        /// </summary>
        /// <param name="off">How far a place is from the skin of the thing, metres, less than 0 inside it: in the frame of the hand.</param>
        /// <param name="thumb">Where the tip of the thumb goes, half its thickness off that skin: likewise.</param>
        /// <param name="bends">Filled for <see cref="Rest"/>, as is <paramref name="fan"/>.</param>
        public void Cup(Func<Vector3, float> off, Vector3 thumb, float[] bends, float[] fan)
        {
            RememberThumb();
            float[] lengths = new float[FingerJoints], own = new float[FingerJoints];
            for (int f = 1; f < Fingers; f++)
            {
                for (int j = 0; j < FingerJoints; j++) lengths[j] = j + 1 < FingerJoints ? Joint(f, j + 1).localPosition.z : Tips[f];
                bool lies = Grasp.Close(Knuckle(f), lengths, Thick[f], off, own) > 0 || f == 1;
                Array.Copy(lies ? own : bends, lies ? 0 : (f - 1) * FingerJoints, bends, f * FingerJoints, FingerJoints);   // one that goes past it lies beside the last one
                fan[f] = 0f;
            }
            Vector4 thumbs = Thumb(p => Lifted(0, p.y) * Quaternion.Euler(p.x, 0f, 0f), thumb, off, Vector4.zero);
            (bends[0], fan[0], bends[1], bends[2]) = (thumbs.x, thumbs.y, thumbs.z, thumbs.w);
        }

        // The thumb hangs before the palm at ease. It is lifted at its root.
        private Quaternion Lifted(int joint, float lift) =>
            joint > 0 || lift == 0f ? _thumb[joint] : Quaternion.AngleAxis(lift, Vector3.Cross(_thumb[0] * Vector3.forward, Vector3.up).normalized) * _thumb[0];

        // Where a bar lies in the hand, and which way it runs on the side of the thumb.
        private Vector3 Bar(float radius) => new Vector3(-Side * TowardsRing, -(Palm + radius), Knuckle(2).z + BeforeKnuckle);

        private Vector3 Along(float slant) => new Vector3(Side * Mathf.Cos(slant * Mathf.Deg2Rad), 0f, Mathf.Sin(slant * Mathf.Deg2Rad));

        // The shoulder, the elbow and the wrist.
        private void Bend(Vector3 shoulder, Vector3 elbow, Vector3 wrist, Quaternion hand)
        {
            float upper = Fore.localPosition.z, fore = Hand.localPosition.z;
            Vector3 way = wrist - shoulder;
            float far = way.magnitude, most = (upper + fore) * Stretched, least = Mathf.Abs(upper - fore) + 0.02f;
            way = far > 1e-4f ? way / far : Vector3.forward;
            if (far > most || far < least)
            {
                shoulder = wrist - way * Mathf.Clamp(far, least, most);
                far = Mathf.Clamp(far, least, most);
            }
            float on = (upper * upper - fore * fore + far * far) / (2f * far);
            Vector3 middle = shoulder + way * on;
            Vector3 AwayFrom(Vector3 point) => Vector3.ProjectOnPlane(point - middle, way).normalized;
            Vector3 out_ = AwayFrom(wrist - hand * Vector3.forward * fore) * WristShare + AwayFrom(elbow) * (1f - WristShare);
            out_ = Vector3.ProjectOnPlane(out_, way);
            if (out_.sqrMagnitude < 1e-4f) out_ = AwayFrom(elbow);
            Vector3 at = middle + out_.normalized * Mathf.Sqrt(Mathf.Max(0f, upper * upper - on * on));

            Vector3 back = hand * Vector3.up;
            Upper.SetPositionAndRotation(shoulder, Quaternion.LookRotation(at - shoulder, back));
            Fore.SetPositionAndRotation(at, Quaternion.LookRotation(wrist - at, back));   // turned as the hand is, so that the sleeve does not wring at the wrist
            Hand.SetPositionAndRotation(wrist, hand);
        }

        // How the fingers lie on a bar of this thickness, for each slant that it can have: worked out once, for it takes a while.
        private void Learn(float radius)
        {
            _holds = new float[Slants][];
            _thumbAside = new float[Slants];
            _known[_holdsFor] = (_holds, _thumbAside);
            RememberThumb();
            var lengths = new float[FingerJoints];
            var bends = new float[FingerJoints];
            Vector4 thumb = Vector4.zero;
            for (int i = 0; i < Slants; i++)
            {
                float slant = Mathf.Lerp(LeastSlant, MostSlant, i / (Slants - 1f));
                Vector3 bar = Bar(radius), along = Along(slant);
                var hold = new float[Fingers * FingerJoints];
                for (int f = 1; f < Fingers; f++)
                {
                    for (int j = 0; j < FingerJoints; j++) lengths[j] = j + 1 < FingerJoints ? Joint(f, j + 1).localPosition.z : Tips[f];
                    Grasp.Close(Knuckle(f), lengths, Thick[f], bar, along, radius, bends);
                    for (int j = 0; j < FingerJoints; j++) hold[f * FingerJoints + j] = bends[j];
                }
                // The thumb goes round the other way and lies on the bar beside the first finger.
                Vector3 beyond = Vector3.ProjectOnPlane(new Vector3(0f, -0.9f, -0.35f), along).normalized;
                float beside = Vector3.Dot(Knuckle(1) - bar, along) + Thick[1] + Thick[0] * 0.6f;
                thumb = Thumb(p => _thumb[0] * Quaternion.Euler(p.x, p.y, 0f), bar + along * beside + beyond * (radius + Thick[0]), p => Grasp.FromLine(p, bar, along) - radius, thumb);
                hold[0] = thumb.x;
                hold[1] = thumb.z;
                hold[2] = thumb.w;
                _thumbAside[i] = thumb.y;
                _holds[i] = hold;
            }
        }

        private void Curl(float radius, float slant, float open)
        {
            int thickness = Mathf.RoundToInt(radius * 10000f);
            if (thickness != _holdsFor)
            {
                _holdsFor = thickness;
                if (_known.TryGetValue(thickness, out (float[][] holds, float[] thumbAside) known)) (_holds, _thumbAside) = known;
                else Learn(radius);
            }
            float at = Mathf.InverseLerp(LeastSlant, MostSlant, slant) * (Slants - 1);
            int low = Mathf.Min((int)at, Slants - 2);
            float Bend(int i) => Mathf.Lerp(_holds[low][i], _holds[low + 1][i], at - low);
            float shut = 1f - 0.8f * open;
            for (int f = 1; f < Fingers; f++)
                for (int j = 0; j < FingerJoints; j++) Joint(f, j).localRotation = Quaternion.Euler(Bend(f * FingerJoints + j) * shut, 0f, 0f);
            Joint(0, 0).localRotation = _thumb[0] * Quaternion.Euler(Bend(0) * shut, Mathf.Lerp(_thumbAside[low], _thumbAside[low + 1], at - low) * shut, 0f);
            Joint(0, 1).localRotation = _thumb[1] * Quaternion.Euler(Bend(1) * shut, 0f, 0f);
            Joint(0, 2).localRotation = _thumb[2] * Quaternion.Euler(Bend(2) * shut, 0f, 0f);
        }

        // How the thumb lies with its tip at a place and none of it in what the hand holds. It is found by trying, beginning from `best`:
        // its root bent and turned aside, which is what `turned` makes of the first two, then its second and its third joint bent.
        private Vector4 Thumb(Func<Vector4, Quaternion> turned, Vector3 goal, Func<Vector3, float> from, Vector4 best)
        {
            Vector3 root = Knuckle(0);
            float second = Joint(0, 1).localPosition.z, third = Joint(0, 2).localPosition.z, thick = Thick[0];
            float Cost(Vector4 p)
            {
                Quaternion a = turned(p), b = a * _thumb[1] * Quaternion.Euler(p.z, 0f, 0f), d = b * _thumb[2] * Quaternion.Euler(p.w, 0f, 0f);
                Vector3 one = root + a * Vector3.forward * second, two = one + b * Vector3.forward * third, tip = two + d * Vector3.forward * Tips[0];
                float Off(Vector3 at)
                {
                    float off = from(at) - thick;
                    return off < 0f ? -4f * off : off;
                }
                return 1.5f * (tip - goal).magnitude + Off((one + two) * 0.5f) + Off(two) + Off((two + tip) * 0.5f)
                       + 0.00006f * (Mathf.Abs(p.x) + Mathf.Abs(p.y) + Mathf.Abs(p.z) + Mathf.Abs(p.w));
            }
            float cost = Cost(best);
            for (float step = 24f; step > 1f; step *= 0.5f)
                for (int round = 0; round < 8; round++)
                {
                    bool better = false;
                    for (int i = 0; i < 4; i++)
                        for (int sign = -1; sign <= 1; sign += 2)
                        {
                            Vector4 tried = best;
                            tried[i] = Mathf.Clamp(tried[i] + sign * step, i == 0 ? -50f : i == 1 ? -60f : -15f, i == 0 ? 60f : i == 1 ? 60f : i == 2 ? 65f : 80f);
                            float costs = Cost(tried);
                            if (costs >= cost) continue;
                            (best, cost, better) = (tried, costs, true);
                        }
                    if (!better) break;
                }
            return best;
        }

        // The thumb as it was made, which is how it is at ease.
        private void RememberThumb()
        {
            if (_thumb != null && _thumb.Length == FingerJoints) return;
            _thumb = Array.ConvertAll(new[] { 0, 1, 2 }, j => Joint(0, j).localRotation);
        }

        private Transform Joint(int finger, int joint) => Joints[finger * FingerJoints + joint];

        private Vector3 Knuckle(int finger) => Joint(finger, 0).localPosition;   // under the hand itself
    }
}
