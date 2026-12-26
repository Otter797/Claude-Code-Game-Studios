using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// A hand that carries a weapon stays closed on it through every clip. The clips' own finger keys leave a
    /// hand half open, so the model builder closes each weapon hand itself: the thief's second dagger lay on
    /// an open left palm until the builder closed that hand too (audit of 2026-12-25). Its thumb lies on the
    /// fist as well: the thief's stood straight out of both fists until the builder wrapped them over the fingers.
    /// </summary>
    public sealed class EnemyGripTests
    {
        private const string RosterPath = "Assets/Gravelight/Config/EnemyRoster.asset";
        // A closed finger's middle bone has swung at least this far round from where the model's own open hand
        // has it, degrees. A relaxed hand bends about 40, the builder's fist about 170.
        private const float ClosedTurn = 120f;
        // The shares of each clip's length at which the hand is looked at.
        private static readonly float[] Moments = { 0f, 0.25f, 0.5f, 0.75f, 1f };
        private static readonly string[] WeaponHolders = { "Weapon", "Sword" };
        // A thumb that lies on its hand ends within this share of the hand's length (wrist to knuckles) of the
        // bones of the palm or of a finger. Measured 2026-12-25: 0.27 to 0.40 on the hands that look right,
        // 0.61 on the bandit's (out to one side of the grip), 0.67 to 1.02 on the thief's (straight out).
        private const float ThumbOnFist = 0.5f;
        // A finger's last segment as a share of the one before it: the rigs' tip bones are not all there.
        private const float TipFromLastJoint = 0.9f;

        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject made in _made)
                if (made != null) Object.DestroyImmediate(made);
            _made.Clear();
        }

        /// <summary>The middle bones of a hand's four fingers (not the thumb), as (from, to) joints.</summary>
        private static IEnumerable<(Transform from, Transform to)> MiddleBones(Transform hand)
        {
            foreach (Transform first in hand)
            {
                if (WeaponHolders.Contains(first.name) || first.name.ToLowerInvariant().Contains("thumb")) continue;
                if (first.childCount == 0 || first.GetChild(0).childCount == 0) continue;
                yield return (first.GetChild(0), first.GetChild(0).GetChild(0));
            }
        }

        /// <summary>The way a finger's middle bone points, seen from its hand.</summary>
        private static Vector3 Pointing(Transform hand, (Transform from, Transform to) bone)
            => hand.InverseTransformDirection(bone.to.position - bone.from.position);

        /// <summary>A finger's joints from the hand out, ending in its tip. Null with fewer than three joints.</summary>
        private static Vector3[] Joints(Transform first)
        {
            if (first.childCount == 0 || first.GetChild(0).childCount == 0) return null;
            Vector3 a = first.position, b = first.GetChild(0).position, c = first.GetChild(0).GetChild(0).position;
            return new[] { a, b, c, c + (c - b) * TipFromLastJoint };
        }

        private static float ToSegment(Vector3 point, Vector3 a, Vector3 b)
        {
            Vector3 along = b - a;
            float share = along.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(point - a, along) / along.sqrMagnitude) : 0f;
            return Vector3.Distance(point, a + along * share);
        }

        /// <summary>
        /// How far a hand's thumb ends from the nearest bone of its palm (wrist to each knuckle) or of its other
        /// fingers, in hand lengths (wrist to knuckles). Null for a hand without a thumb or without fingers.
        /// </summary>
        private static float? ThumbOffFist(Transform hand)
        {
            Vector3[] thumb = null;
            var fingers = new List<Vector3[]>();
            foreach (Transform first in hand)
            {
                // What the hand carries is not part of it.
                if (first.GetComponentInChildren<Renderer>(true) != null) continue;
                Vector3[] joints = Joints(first);
                if (joints == null) continue;
                if (first.name.ToLowerInvariant().Contains("thumb")) thumb = joints;
                else fingers.Add(joints);
            }
            if (thumb == null || fingers.Count == 0) return null;
            Vector3 tip = thumb[thumb.Length - 1];
            float nearest = float.MaxValue;
            foreach (Vector3[] finger in fingers)
            {
                nearest = Mathf.Min(nearest, ToSegment(tip, hand.position, finger[0]));
                for (int joint = 0; joint + 1 < finger.Length; joint++)
                    nearest = Mathf.Min(nearest, ToSegment(tip, finger[joint], finger[joint + 1]));
            }
            return nearest / fingers.Average(finger => Vector3.Distance(hand.position, finger[0]));
        }

        [Test]
        public void AThumbOnAWeaponHand_LiesOnItsFist_InEveryClip()
        {
            var roster = AssetDatabase.LoadAssetAtPath<EnemyRoster>(RosterPath);
            Assume.That(roster != null, "the enemy roster is not in this copy of the project");
            var out_ = new List<string>();
            int looked = 0;
            foreach (BanditConfig config in roster.Configs)
            {
                if (config == null || config.Model == null || EnemyModel.MissingMesh(config.Model)) continue;
                GameObject model = Object.Instantiate(config.Model);
                _made.Add(model);
                var animation = model.GetComponentInChildren<Animation>();
                if (animation == null) continue;
                Transform[] hands = model.GetComponentsInChildren<Transform>().Where(t => WeaponHolders.Contains(t.name))
                    .Select(t => t.parent).Distinct().ToArray();
                foreach (AnimationState state in animation)
                {
                    var most = new Dictionary<Transform, float>();
                    foreach (float moment in Moments)
                    {
                        state.clip.SampleAnimation(animation.gameObject, state.clip.length * moment);
                        foreach (Transform hand in hands)
                        {
                            if (!(ThumbOffFist(hand) is float off)) continue;
                            looked++;
                            most[hand] = most.TryGetValue(hand, out float soFar) ? Mathf.Max(soFar, off) : off;
                        }
                    }
                    foreach (KeyValuePair<Transform, float> hand in most)
                        if (hand.Value > ThumbOnFist)
                            out_.Add($"{config.name} {state.clip.name}: the thumb of {hand.Key.name} ends {hand.Value:0.00} hand lengths off the hand");
                }
            }
            Assume.That(looked > 0, "no enemy model with thumb bones and a weapon is in this copy of the project");
            Assert.IsEmpty(out_, $"{out_.Count} clip(s) leave a thumb standing out of a weapon hand ({looked} looks at thumbs):\n" + string.Join("\n", out_));
        }

        [Test]
        public void AHandThatHoldsAWeapon_StaysClosedOnIt_InEveryClip()
        {
            var roster = AssetDatabase.LoadAssetAtPath<EnemyRoster>(RosterPath);
            Assume.That(roster != null, "the enemy roster is not in this copy of the project");
            var open = new List<string>();
            int looked = 0;
            foreach (BanditConfig config in roster.Configs)
            {
                if (config == null || config.Model == null || EnemyModel.MissingMesh(config.Model)) continue;
                GameObject model = Object.Instantiate(config.Model);
                _made.Add(model);
                var animation = model.GetComponentInChildren<Animation>();
                if (animation == null) continue;
                // Each weapon hand's fingers as the model has them, open, before any clip moves them.
                var hands = new List<(Transform hand, (Transform from, Transform to) bone, Vector3 open)>();
                foreach (Transform holder in model.GetComponentsInChildren<Transform>().Where(t => WeaponHolders.Contains(t.name)))
                    foreach ((Transform from, Transform to) bone in MiddleBones(holder.parent))
                        hands.Add((holder.parent, bone, Pointing(holder.parent, bone)));
                foreach (AnimationState state in animation)
                {
                    var least = new Dictionary<Transform, float>();
                    foreach (float moment in Moments)
                    {
                        state.clip.SampleAnimation(animation.gameObject, state.clip.length * moment);
                        foreach ((Transform hand, (Transform from, Transform to) bone, Vector3 opened) in hands)
                        {
                            looked++;
                            float turn = Vector3.Angle(opened, Pointing(hand, bone));
                            least[hand] = least.TryGetValue(hand, out float soFar) ? Mathf.Min(soFar, turn) : turn;
                        }
                    }
                    foreach (KeyValuePair<Transform, float> hand in least)
                        if (hand.Value < ClosedTurn)
                            open.Add($"{config.name} {state.clip.name}: a finger of {hand.Key.name} closes only {hand.Value:0} degrees");
                }
            }
            Assume.That(looked > 0, "no enemy model with finger bones and a weapon is in this copy of the project");
            Assert.IsEmpty(open, $"{open.Count} clip(s) leave a weapon hand open ({looked} looks at fingers):\n" + string.Join("\n", open));
        }
    }
}
