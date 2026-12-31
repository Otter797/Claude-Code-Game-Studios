using System;
using Gravelight.Player;
using UnityEngine;

namespace Gravelight.Enemies
{
    /// <summary>
    /// The hands of one of the game's people, measured on their model when that is built: where a handle lies in each of them, and how
    /// the fingers and the thumb close on it, whatever its thickness. A pose is told as the joints' own rotations and does not depend on
    /// how the fingers lie at the time, so it is worked out once: the model builder writes it into the clips, and the figure in the menus
    /// puts it on after each frame's clip. Main thread only.
    /// <example><code>
    /// BodyHands.Hand right = body.GetComponent&lt;BodyHands&gt;().Right;
    /// Pose bar = right.Bar(0.014f);               // where a handle 28 mm thick lies in the fist
    /// Quaternion[] closed = right.Closed(0.014f);
    /// right.Put(closed);
    /// </code></example>
    /// </summary>
    public sealed class BodyHands : MonoBehaviour
    {
        /// <summary>A hand has the thumb and four fingers, of three joints each.</summary>
        public const int Digits = 5, DigitJoints = 3;

        // A handle lies aslant in a fist: on the thumb's side farther from the wrist than the line of the knuckles, degrees.
        private const float Slant = 6f;
        // Flesh and gloves give way a little.
        private const float Gives = 0.9f;
        // The most that the thumb's two end joints bend round what is held, degrees each.
        private const float ThumbBends = 75f;
        // The thumb comes round a handle on the side that is away from the palm, and lies on the first two fingers when they reach within so many degrees of there.
        private static readonly Vector3 AwayFromPalm = new Vector3(0f, -0.97f, 0.25f);
        private const float FingersReach = 50f;
        private const int Looks = 5;
        // The middle of the palm, as a share of the way from the wrist to the knuckles.
        private const float MiddleOfPalm = 0.72f;

        /// <summary>One joint of a finger. Places and lengths are in the measure of the hand's bone.</summary>
        [Serializable]
        public struct Joint
        {
            public Transform Bone;
            [Tooltip("How it is turned under its parent in the model.")]
            public Quaternion Local;
            [Tooltip("The same in the space of the hand, and where it begins and which way it points there.")]
            public Quaternion Turn;
            public Vector3 At;
            public Vector3 Way;
            [Tooltip("How long it is (the last one to the end of the fingertip), and half its thickness.")]
            public float Length;
            public float Thick;
        }

        /// <summary>One hand. In its own space z runs from the wrist to the knuckles, x along the knuckles and y out of its back.</summary>
        [Serializable]
        public sealed class Hand
        {
            public Transform Bone;
            public bool Left;
            [Tooltip("How the hand's own space is turned in its bone.")]
            public Quaternion Frame = Quaternion.identity;
            [Tooltip("How far the skin of the palm is beneath the knuckles.")]
            public float Palm;
            [Tooltip("The thumb's three joints, then those of the four fingers from the first to the little one.")]
            public Joint[] Joints = new Joint[0];

            /// <summary>False for a hand without all its finger bones: nothing can be asked of it.</summary>
            public bool Whole => Bone != null && Joints.Length == Digits * DigitJoints;

            // How many metres one of the bone's own is.
            private float Size => Mathf.Abs(Bone.lossyScale.y);
            // Where the thumb is, along x.
            private float Side => Left ? 1f : -1f;

            private Vector3 Along => new Vector3(Side * Mathf.Cos(Slant * Mathf.Deg2Rad), 0f, Mathf.Sin(Slant * Mathf.Deg2Rad));
            private Vector3 Ahead => new Vector3(-Side * Mathf.Sin(Slant * Mathf.Deg2Rad), 0f, Mathf.Cos(Slant * Mathf.Deg2Rad));

            // Under the middle and the ring finger, right against the palm.
            private Vector3 BarAt(float radius)
            {
                Vector3 knuckles = (Of(2, 0).At + Of(3, 0).At) * 0.5f;
                return new Vector3(knuckles.x, -(Palm + radius), knuckles.z);
            }

            /// <summary>The way out of the back of the hand, in the world.</summary>
            public Vector3 Back => Bone.rotation * Frame * Vector3.up;

            /// <summary>The way from the wrist to the knuckles, in the world.</summary>
            public Vector3 Fingers => Bone.rotation * Frame * Vector3.forward;

            /// <summary>The middle of the palm, on its skin, in the world.</summary>
            public Vector3 PalmAt => Bone.TransformPoint(Frame * new Vector3(0f, -Palm, Of(2, 0).At.z * MiddleOfPalm));

            /// <summary>
            /// Where a handle lies in the closed hand, in the world: its middle line runs up the pose, out of the fist on the side of the
            /// thumb, and the knuckles face the way that is ahead in it. Not for a body that is mirrored.
            /// </summary>
            /// <param name="radius">Half the handle's thickness, metres.</param>
            public Pose Bar(float radius) => new Pose(Bone.TransformPoint(Frame * BarAt(radius / Size)), Bone.rotation * Frame * Quaternion.LookRotation(Ahead, Along));

            /// <summary>How the joints are turned when the hand is closed on such a handle: the fingers round it, and the thumb the other way round, over their ends.</summary>
            /// <param name="radius">Half the handle's thickness, metres.</param>
            /// <returns>What <see cref="Put"/> takes.</returns>
            public Quaternion[] Closed(float radius)
            {
                radius /= Size;
                Vector3 at = BarAt(radius), along = Along, away = Vector3.ProjectOnPlane(AwayFromPalm, along).normalized;
                float out_ = radius, reach = FingersReach;
                var turns = new Quaternion[Joints.Length];
                float[] lengths = new float[DigitJoints], bends = new float[DigitJoints];
                for (int f = 1; f < Digits; f++)
                {
                    for (int j = 0; j < DigitJoints; j++) lengths[j] = Of(f, j).Length;
                    Grasp.Close(Of(f, 0).At, lengths, Of(f, 1).Thick, at, along, radius, bends);
                    Bend(turns, f, bends);
                    if (f > 2) continue;
                    // How far out this finger is where the thumb shall lie.
                    Vector3 joint = Of(f, 0).At + Grasp.Bent(bends[0]) * lengths[0];
                    for (int j = 1; j < DigitJoints; j++)
                    {
                        Vector3 way = Grasp.Bent(bends[0] + bends[1] + (j > 1 ? bends[2] : 0f)) * lengths[j];
                        for (int i = 0; i < Looks; i++)
                        {
                            Vector3 off = Vector3.ProjectOnPlane(joint + way * (i / (Looks - 1f)) - at, along);
                            if (Vector3.Angle(off, away) >= reach) continue;
                            (reach, out_) = (Vector3.Angle(off, away), off.magnitude + Of(f, j).Thick);
                        }
                        joint += way;
                    }
                }
                Vector3 between = at + along * Vector3.Dot((Of(1, 0).At + Of(2, 0).At) * 0.5f - at, along);
                Fold(turns, between + away * (out_ + Of(0, 2).Thick * Gives), between);
                return Locals(turns);
            }

            /// <summary>How the joints are turned when each finger is bent by so much and the thumb is as the model has it.</summary>
            /// <param name="bends">For each of the four fingers how far its three joints are bent, degrees from the one before.</param>
            /// <returns>What <see cref="Put"/> takes.</returns>
            public Quaternion[] Bent(float[] bends)
            {
                var turns = new Quaternion[Joints.Length];
                var own = new float[DigitJoints];
                for (int j = 0; j < DigitJoints; j++) turns[j] = Of(0, j).Turn;
                for (int f = 1; f < Digits; f++)
                {
                    Array.Copy(bends, (f - 1) * DigitJoints, own, 0, DigitJoints);
                    Bend(turns, f, own);
                }
                return Locals(turns);
            }

            /// <summary>Turns the joints as told.</summary>
            public void Put(Quaternion[] pose)
            {
                for (int i = 0; i < Joints.Length; i++) Joints[i].Bone.localRotation = pose[i];
            }

            private Joint Of(int digit, int joint) => Joints[digit * DigitJoints + joint];

            private void Bend(Quaternion[] turns, int finger, float[] bends)
            {
                float bent = 0f;
                for (int j = 0; j < DigitJoints; j++)
                {
                    bent += bends[j];
                    Joint joint = Of(finger, j);
                    turns[finger * DigitJoints + j] = Quaternion.Euler(bent, 0f, 0f) * Quaternion.FromToRotation(joint.Way, Vector3.forward) * joint.Turn;
                }
            }

            // The thumb bows out, away from the bar, until the ball of its tip lies at its goal, or as near as it goes.
            private void Fold(Quaternion[] turns, Vector3 goal, Vector3 bar)
            {
                Joint root = Of(0, 0), last = Of(0, 2);
                Vector3 way = goal - root.At;
                float far = way.magnitude;
                way /= Mathf.Max(far, 1e-6f);
                Vector3 inward = Vector3.ProjectOnPlane(bar - root.At, way).normalized;
                float[] lengths = { root.Length, Of(0, 1).Length, last.Length - last.Thick };
                // Bent by nothing it is as long as it gets, and the more it bends the shorter.
                Vector2 End(float bend)
                {
                    Vector2 end = Vector2.zero;
                    for (int j = 0; j < DigitJoints; j++) end += new Vector2(Mathf.Cos(j * bend * Mathf.Deg2Rad), Mathf.Sin(j * bend * Mathf.Deg2Rad)) * lengths[j];
                    return end;
                }
                float low = 0f, high = ThumbBends;
                for (int i = 0; i < 20; i++)
                {
                    float half = (low + high) * 0.5f;
                    if (End(half).magnitude > far) low = half;
                    else high = half;
                }
                Vector2 ends = End(low);
                float swung = Mathf.Atan2(ends.y, ends.x) * Mathf.Rad2Deg;
                for (int j = 0; j < DigitJoints; j++)
                {
                    float angle = (j * low - swung) * Mathf.Deg2Rad;
                    Joint joint = Of(0, j);
                    turns[j] = Quaternion.FromToRotation(joint.Way, way * Mathf.Cos(angle) + inward * Mathf.Sin(angle)) * joint.Turn;
                }
            }

            // From how the joints are turned in the hand's space to how each is under its parent.
            private Quaternion[] Locals(Quaternion[] turns)
            {
                var locals = new Quaternion[turns.Length];
                for (int i = 0; i < turns.Length; i++)
                {
                    Quaternion parent = Joints[i].Turn * Quaternion.Inverse(Joints[i].Local);
                    if (i % DigitJoints > 0) parent = turns[i - 1] * Quaternion.Inverse(Joints[i - 1].Turn) * parent;   // which has moved with the joint before
                    locals[i] = Quaternion.Inverse(parent) * turns[i];
                }
                return locals;
            }
        }

        [Tooltip("The recipe these were measured by; other ones are measured again.")]
        public int Recipe;
        public Hand Right = new Hand();
        public Hand Left = new Hand { Left = true };
    }
}
