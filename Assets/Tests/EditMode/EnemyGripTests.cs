using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Enemies;
using Gravelight.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// What an enemy holds is in its fist, in every clip: the handle runs through the ring of the four fingers, none of them goes into
    /// it or hangs off it, and the thumb lies round it from the other side. The clips' own finger keys leave a hand half open, so the
    /// model builder closes each hand itself. Until 2026-12-31 it did so by the same bends for every model: the thief's fingertips came
    /// out of the back of his own hand, the cultist's dagger went through the edge of his, and two shields hung beside an open one.
    /// </summary>
    public sealed class EnemyGripTests
    {
        private const string RosterPath = "Assets/Gravelight/Config/EnemyRoster.asset";
        // The shares of each clip's length at which the hands are looked at.
        private static readonly float[] Moments = { 0f, 0.25f, 0.5f, 0.75f, 1f };
        private static readonly string[] Weapons = { "Weapon", "Sword" };
        private const string ShieldGrip = "ShieldStrap_grip";
        // From the surface of a handle to the bones of a finger that lies on it, metres: never inside it, and no further off than so.
        private const float OnTheHandle = 0.03f;
        // The thumb lies on the handle or over the ends of the fingers: no further off than both are thick, and a little more.
        private const float ThumbSpare = 1.15f;
        // A finger that is closed on a handle goes round it from its knuckle to its end by so much at least, degrees.
        private const float GoesRound = 110f;
        // So far to either side of the middle of the fist the handle is cut, to see which way it runs, metres.
        private const float Beside = 0.015f;

        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject made in _made)
                if (made != null) Object.DestroyImmediate(made);
            _made.Clear();
        }

        // The middle line of what a hand holds, in the space of the hand's bone, and half its thickness in metres.
        private sealed class Held
        {
            public string Name;
            public BodyHands.Hand Hand;
            public Vector3 At, Along;
            public float Thick;
        }

        [Test]
        public void WhatAnEnemyHolds_IsInItsFist_InEveryClip()
        {
            var roster = AssetDatabase.LoadAssetAtPath<EnemyRoster>(RosterPath);
            Assume.That(roster != null, "the enemy roster is not in this copy of the project");
            var wrong = new List<string>();
            int things = 0;
            foreach (BanditConfig config in roster.Configs)
            {
                if (config == null || config.Model == null || EnemyModel.MissingMesh(config.Model)) continue;
                var stand = new GameObject("Stand");
                _made.Add(stand);
                GameObject model = EnemyModel.Place(config, stand.transform);
                Held[] all = Things(model, config.name, wrong).ToArray();
                things += all.Length;
                var animation = model.GetComponentInChildren<Animation>();
                foreach (Held held in all)
                    foreach (AnimationState state in animation)
                    {
                        string fault = null;
                        foreach (float moment in Moments)
                        {
                            state.clip.SampleAnimation(animation.gameObject, state.clip.length * moment);
                            fault = fault ?? Fault(held);
                        }
                        if (fault != null) wrong.Add($"{state.clip.name}, {held.Name}: {fault}");
                    }
            }
            Assume.That(things > 0, "no enemy model that holds something is in this copy of the project");
            Assert.IsEmpty(wrong, $"{things} things in enemies' hands, {wrong.Count} faults:\n" + string.Join("\n", wrong));
        }

        // Every weapon in a hand, and the strap by which a shield is held.
        private static IEnumerable<Held> Things(GameObject model, string who, List<string> wrong)
        {
            BodyHands hands = model.GetComponentInChildren<BodyHands>();
            foreach (Transform thing in model.GetComponentsInChildren<Transform>().Where(t => Weapons.Contains(t.name) || t.name == ShieldGrip))
            {
                if (thing.parent.GetComponentsInParent<Transform>().Any(t => Weapons.Contains(t.name))) continue;   // a part of a weapon may have such a name again
                Transform bone = thing;
                while (bone != null && (hands == null || bone != hands.Right.Bone && bone != hands.Left.Bone)) bone = bone.parent;
                if (bone == null) { wrong.Add($"{who}: its {thing.name} is in no hand that has been measured"); continue; }
                BodyHands.Hand hand = bone == hands.Left.Bone ? hands.Left : hands.Right;
                Vector3 at, along;
                float thick;
                if (thing.name == ShieldGrip) (at, along, thick) = Bar(thing);
                else
                {
                    // Where the fist is, there is a handle: cut on both sides of the middle, it tells which way it runs.
                    Renderer[] shown = thing.GetComponentsInChildren<Renderer>();
                    HandleCut[] cuts = new[] { -Beside, Beside }.Select(by => HandleCut.Of(model.transform.parent, shown, thing.position + thing.forward * by, thing.forward)).ToArray();
                    if (cuts.Any(c => c.Sides < HandleCut.Sectors * 2 / 3)) { wrong.Add($"{who}: where the hand is on its {thing.name} there is no handle"); continue; }
                    Vector3 one = thing.position - thing.forward * Beside + cuts[0].Middle, other = thing.position + thing.forward * Beside + cuts[1].Middle;
                    (at, along, thick) = ((one + other) * 0.5f, (other - one).normalized, (cuts[0].Thick + cuts[1].Thick) * 0.5f);
                }
                yield return new Held { Name = $"{thing.name} in {bone.name}", Hand = hand, At = bone.InverseTransformPoint(at), Along = bone.InverseTransformDirection(along), Thick = thick };
            }
        }

        // The middle line of a straight bar, from the middle of its one end to that of the other, and half its thickness.
        private static (Vector3 at, Vector3 along, float thick) Bar(Transform bar)
        {
            Vector3[] points = bar.GetComponent<MeshFilter>().sharedMesh.vertices.Select(p => bar.TransformPoint(p)).ToArray();
            Vector3 one = points.OrderByDescending(p => (p - points[0]).sqrMagnitude).First(), along = points.OrderByDescending(p => (p - one).sqrMagnitude).First() - one;
            float least = points.Min(p => Vector3.Dot(p, along)), most = points.Max(p => Vector3.Dot(p, along));
            Vector3 Middle(float from, float to) => points.Where(p => Mathf.InverseLerp(least, most, Vector3.Dot(p, along)) is float on && on >= from && on <= to).Aggregate(Vector3.zero, (sum, p) => sum + p)
                                                    / points.Count(p => Mathf.InverseLerp(least, most, Vector3.Dot(p, along)) is float on && on >= from && on <= to);
            Vector3 low = Middle(0f, 0.3f), high = Middle(0.7f, 1f);
            along = (high - low).normalized;
            return ((low + high) * 0.5f, along, points.Max(p => Grasp.FromLine(p, low, along)));
        }

        // What is wrong with how a hand holds something now; null = nothing.
        private static string Fault(Held held)
        {
            BodyHands.Hand hand = held.Hand;
            Vector3 at = hand.Bone.TransformPoint(held.At), along = hand.Bone.TransformDirection(held.Along);
            float Off(Vector3 p) => Grasp.FromLine(p, at, along) - held.Thick;
            for (int f = 0; f < BodyHands.Digits; f++)
            {
                string finger = f == 0 ? "the thumb" : $"finger {f}";
                Vector3[] joints = Enumerable.Range(0, BodyHands.DigitJoints).Select(j => hand.Joints[f * BodyHands.DigitJoints + j].Bone.position).Append(End(hand, f)).ToArray();
                float round = 0f;
                for (int j = 1; j < joints.Length; j++)
                {
                    float off = Off(joints[j]);
                    if (off <= 0f) return $"{finger} goes {-off * 1000f:0} mm into it at its joint {j}";
                    if (f > 0 && off > OnTheHandle) return $"{finger} is {off * 1000f:0} mm off it at its joint {j}";
                    round += Vector3.SignedAngle(Vector3.ProjectOnPlane(joints[j - 1] - at, along), Vector3.ProjectOnPlane(joints[j] - at, along), along);
                }
                if (f > 0 && Mathf.Abs(round) < GoesRound) return $"{finger} goes only {Mathf.Abs(round):0} degrees round it";
                float near = (2f * hand.Joints[BodyHands.DigitJoints + 1].Thick + hand.Joints[BodyHands.DigitJoints - 1].Thick) * Mathf.Abs(hand.Bone.lossyScale.y) * ThumbSpare;
                if (f == 0 && Off(joints[joints.Length - 1]) > near) return $"the thumb ends {Off(joints[joints.Length - 1]) * 1000f:0} mm off it, and the fingers are not so thick";
            }
            return null;
        }

        // The end of a fingertip.
        private static Vector3 End(BodyHands.Hand hand, int finger)
        {
            BodyHands.Joint last = hand.Joints[finger * BodyHands.DigitJoints + BodyHands.DigitJoints - 1];
            return last.Bone.position + last.Bone.rotation * (Quaternion.Inverse(last.Turn) * last.Way) * (last.Length * Mathf.Abs(hand.Bone.lossyScale.y));
        }
    }
}
