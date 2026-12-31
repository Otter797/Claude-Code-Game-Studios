using Gravelight.Player;
using UnityEngine;

namespace Gravelight.Loot
{
    /// <summary>
    /// The player's bare right hand as it feels its way along a thing. Each fingertip lies on what is under it, however deep that is, and the
    /// palm stays clear of it. Main thread only.
    /// </summary>
    internal sealed class FeelingHand
    {
        // How far the hand is tilted off the thing, degrees: as little as it can be without its palm touching that; and how fast that changes, for each second.
        private const float LeastTilt = 16f, MostTilt = 64f, TiltStep = 6f, Tilts = 12f;
        // How each joint of a finger is bent when it is stretched and when it is curled, degrees.
        private static readonly float[] Stretched = { -10f, 2f, 1f }, Curled = { 46f, 48f, 28f };
        // How far the fingers are curled at ease, 0 to 1, how much less so when they press, and at most, where there is nothing for them to lie on.
        private const float AtEase = 0.38f, Pressed = 0.2f, Most = 0.72f;
        // How they are spread, from the first finger to the little one, degrees; and how far the thumb can be lifted out of the palm, so as not to go into the thing.
        private static readonly float[] Fan = { 0f, -5f, -1f, 4f, 9f };
        private const float MostLift = 50f;
        private const int Lifts = 10;
        // A finger goes down into a hollow at this pace, its whole way a second, and the hand at this one, for each second. Neither ever goes into the thing.
        private const float FingerSinks = 4f, HandSinks = 14f;
        private const int Tries = 24, Middle = 2;
        // What of the hand must not touch the thing: the palm, and the cuff at the wrist. Where in the hand, and half its thickness, metres.
        private static readonly (Vector3 at, float thick)[] Palm =
        {
            (new Vector3(-0.024f, -0.004f, 0.088f), 0.017f), (new Vector3(0.024f, -0.004f, 0.084f), 0.017f), (new Vector3(0f, -0.004f, 0.03f), 0.017f), (new Vector3(0f, -0.002f, -0.035f), 0.032f),
        };

        private readonly ArmRig _arm;
        private readonly TouchField _front;
        private readonly float[] _shut = new float[ArmRig.Fingers], _bends = new float[ArmRig.Fingers * ArmRig.FingerJoints], _fan = (float[])Fan.Clone();
        private float _tilt, _off;
        private bool _laid;

        internal FeelingHand(ArmRig arm, TouchField front) => (_arm, _front) = (arm, front);

        /// <summary>Lays the hand on the thing, the tip of its middle finger at <paramref name="at"/>.</summary>
        /// <param name="moved">How far the thing itself has moved there from where it was measured, in its frame.</param>
        /// <param name="firm">How firmly it presses, 0 to 1.</param>
        /// <param name="aside">How far the fingers point to the hand's own side of straight up, degrees.</param>
        /// <param name="carried">Where the arm is taken from there, in the world: a place goes by its turn first and then by its way. Not at all once the eyes have arrived.</param>
        /// <param name="elbow">How far the elbow hangs from the wrist, in the world.</param>
        internal void Lay(Vector2 at, Vector3 moved, float firm, float aside, Pose carried, Vector3 shoulder, Vector3 elbow, float dt)
        {
            float ease = AtEase - Pressed * firm, tilt = LeastTilt;
            Vector3 up = new Vector3(Mathf.Sin(aside * Mathf.Deg2Rad), Mathf.Cos(aside * Mathf.Deg2Rad));
            while (tilt < MostTilt && !IsClear(Place(at, up, tilt, ease), ease)) tilt += TiltStep;
            _tilt = _laid ? Mathf.Lerp(_tilt, tilt, 1f - Mathf.Exp(-Tilts * dt)) : tilt;
            Pose wrist = Place(at, up, _tilt, ease);
            _off = _laid ? Mathf.Max(wrist.position.z, Mathf.Lerp(_off, wrist.position.z, 1f - Mathf.Exp(-HandSinks * dt))) : wrist.position.z;
            wrist.position.z = _off;
            for (int f = 1; f < ArmRig.Fingers; f++)
            {
                float shut = Closes(f, wrist);
                _shut[f] = !_laid || shut < _shut[f] ? shut : Mathf.MoveTowards(_shut[f], shut, FingerSinks * dt);
                for (int j = 0; j < ArmRig.FingerJoints; j++) _bends[f * ArmRig.FingerJoints + j] = Mathf.Lerp(Stretched[j], Curled[j], _shut[f]);
            }
            float lift = Lifted(wrist);
            _fan[0] = !_laid || lift > _fan[0] ? lift : Mathf.MoveTowards(_fan[0], lift, MostLift * FingerSinks * dt);
            _laid = true;
            Vector3 there = carried.position + carried.rotation * _front.World(wrist.position + moved);
            _arm.Rest(there, carried.rotation * _front.Frame.rotation * wrist.rotation, shoulder, there + elbow, _bends, _fan);
        }

        // The wrist, in the thing's frame, when the middle finger is there and the fingers lie on whatever stands out most under them.
        private Pose Place(Vector2 at, Vector3 up, float tilt, float ease)
        {
            float a = tilt * Mathf.Deg2Rad;
            Quaternion turn = Quaternion.LookRotation(up * Mathf.Cos(a) - Vector3.forward * Mathf.Sin(a), up * Mathf.Sin(a) + Vector3.forward * Mathf.Cos(a));
            Vector2 wrist = at - (Vector2)(turn * Tip(Middle, ease));
            float off = float.NegativeInfinity;
            for (int f = 1; f < ArmRig.Fingers; f++)
            {
                Vector3 tip = turn * Tip(f, ease);
                off = Mathf.Max(off, _front.Rests(wrist + (Vector2)tip, _arm.Thick[f]) - tip.z);
            }
            return new Pose(new Vector3(wrist.x, wrist.y, off), turn);
        }

        private bool IsClear(Pose wrist, float ease)
        {
            bool Clears(Vector3 at, float thick)
            {
                Vector3 there = wrist.position + wrist.rotation * at;
                return there.z >= _front.Rests(there, thick);
            }
            foreach ((Vector3 at, float thick) in Palm)
                if (!Clears(at, thick)) return false;
            if (!Clears(_arm.ThumbAt(MostLift * 0.5f, 1), _arm.Thick[0])) return false;
            for (int f = 1; f < ArmRig.Fingers; f++)
                if (!Clears(Along(f, ease, 1), _arm.Thick[f])) return false;
            return true;
        }

        // How far a finger closes until its tip lies on the thing.
        private float Closes(int finger, Pose wrist)
        {
            float Over(float shut)
            {
                Vector3 tip = wrist.position + wrist.rotation * Tip(finger, shut);
                return tip.z - _front.Rests(tip, _arm.Thick[finger]);
            }
            float open = 0f, step = Most / Tries;
            for (int i = 1; i <= Tries; i++)
            {
                float shut = i * step;
                if (Over(shut) > 0f)
                {
                    open = shut;
                    continue;
                }
                for (int half = 0; half < 5; half++)
                {
                    float between = (open + shut) * 0.5f;
                    if (Over(between) > 0f) open = between;
                    else shut = between;
                }
                return open;
            }
            return Most;
        }

        // How far the thumb has to be lifted.
        private float Lifted(Pose wrist)
        {
            bool Clears(float lift)
            {
                for (int joints = ArmRig.FingerJoints; joints > 0; joints--)
                {
                    Vector3 there = wrist.position + wrist.rotation * _arm.ThumbAt(lift, joints);
                    if (there.z < _front.Rests(there, _arm.Thick[0])) return false;
                }
                return true;
            }
            if (Clears(0f)) return 0f;
            float low = 0f, high = MostLift;
            for (int i = 1; i <= Lifts; i++)
            {
                high = MostLift * i / Lifts;
                if (Clears(high)) break;
                low = high;
            }
            for (int half = 0; half < 5 && low < high; half++)
            {
                float between = (low + high) * 0.5f;
                if (Clears(between)) high = between;
                else low = between;
            }
            return high;
        }

        // The middle of the ball of a fingertip, in the hand's frame, when the finger is curled so far.
        private Vector3 Tip(int finger, float shut) => Along(finger, shut, ArmRig.FingerJoints);

        // The end of one of its joints; that of the last is in the middle of its tip.
        private Vector3 Along(int finger, float shut, int joints)
        {
            Vector3 at = Vector3.zero;
            float bent = 0f;
            for (int j = 0; j < joints; j++)
            {
                bent += Mathf.Lerp(Stretched[j], Curled[j], shut);
                float length = j + 1 < ArmRig.FingerJoints ? Joint(finger, j + 1).localPosition.z : _arm.Tips[finger] - _arm.Thick[finger];
                at += Grasp.Bent(bent) * length;
            }
            return Joint(finger, 0).localPosition + Quaternion.Euler(0f, Fan[finger], 0f) * at;
        }

        private Transform Joint(int finger, int joint) => _arm.Joints[finger * ArmRig.FingerJoints + joint];
    }
}
