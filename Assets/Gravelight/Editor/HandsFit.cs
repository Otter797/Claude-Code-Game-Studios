using System.Collections.Generic;
using System.Linq;
using System.Text;
using Gravelight.Enemies;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Measures the hands of a body on its model (<see cref="BodyHands"/>): where its fingers begin, how long and how thick they are
    /// and how deep its palm is, all from the skin that moves with each bone. The body must stand as its model was made.
    /// </summary>
    internal static class HandsFit
    {
        // Raised when how they are measured, or how a hand closes on what it is given, changes: bodies made by an older one are made again.
        private const int Recipe = 3;
        // The thumb and the four fingers, as Mixamo calls them.
        private static readonly string[] Digits = { "Thumb", "Index", "Middle", "Ring", "Pinky" };
        // A joint is as thick as its skin is far from its middle line along this stretch of it.
        private const float From = 0.25f, To = 0.85f;
        // Skin belongs to the bone that moves it by more than this.
        private const float Own = 0.5f;
        // The palm's skin is looked at along this stretch of the way from the wrist to the knuckles, and across this share of its breadth; so much of it is less deep than what counts.
        private const float PalmFrom = 0.65f, PalmBreadth = 0.45f, PalmDeep = 0.9f;
        // A fingertip's own bone counts when it is this far on, as a share of the joint before.
        private const float TipBone = 0.3f;

        /// <summary>True for a body whose hands were measured by the recipe of today.</summary>
        internal static bool IsNew(GameObject prefab) => prefab != null && prefab.TryGetComponent(out BodyHands hands) && hands.Recipe == Recipe;

        /// <summary>Measures the hands of a body that is already built, unless that was done.</summary>
        internal static void Fill(GameObject prefab)
        {
            if (prefab == null || IsNew(prefab)) return;
            string path = AssetDatabase.GetAssetPath(prefab);
            GameObject body = PrefabUtility.LoadPrefabContents(path);
            var report = new StringBuilder($"[Gravelight] {body.name}: hands measured\n");
            Fit(body, report);
            PrefabUtility.SaveAsPrefabAsset(body, path);
            PrefabUtility.UnloadPrefabContents(body);
            Debug.Log(report.ToString());
        }

        /// <summary>Measures the hands of <paramref name="body"/> as it stands. A hand without all its finger bones is left empty.</summary>
        internal static BodyHands Fit(GameObject body, StringBuilder report)
        {
            if (!body.TryGetComponent(out BodyHands hands)) hands = body.AddComponent<BodyHands>();
            hands.Recipe = Recipe;
            var bones = new Dictionary<string, Transform>();
            foreach (Transform t in body.GetComponentsInChildren<Transform>(true))
            {
                string key = MonsterModel.PlainMixamoKey(t.name) ?? MonsterModel.BumstrumHandsKey(t.name);
                if (key != null && !bones.ContainsKey(key)) bones[key] = t;
            }
            hands.Right = Measure(body, bones, false, report);
            hands.Left = Measure(body, bones, true, report);
            return hands;
        }

        private static BodyHands.Hand Measure(GameObject body, Dictionary<string, Transform> bones, bool left, StringBuilder report)
        {
            var hand = new BodyHands.Hand { Left = left };
            string side = (left ? "Left" : "Right") + "Hand";
            var joints = new Transform[BodyHands.Digits * BodyHands.DigitJoints];
            for (int i = 0; i < joints.Length; i++)
                if (!bones.TryGetValue(side + Digits[i / BodyHands.DigitJoints] + (i % BodyHands.DigitJoints + 1), out joints[i])) return hand;
            if (!bones.TryGetValue(side, out hand.Bone)) return hand;

            Transform bone = hand.Bone;
            Vector3 In(Transform t) => bone.InverseTransformPoint(t.position);
            Vector3 Knuckle(int finger) => In(joints[finger * BodyHands.DigitJoints]);
            Vector3 middle = (Knuckle(1) + Knuckle(2) + Knuckle(3) + Knuckle(4)) / 4f, across = (Knuckle(1) - Knuckle(4)).normalized;
            Vector3 ahead = Vector3.ProjectOnPlane(middle, across).normalized;
            // Fingers curl to the palm: the other way round in a left hand.
            Vector3 palm = left ? Vector3.Cross(across, ahead) : Vector3.Cross(ahead, across);
            hand.Frame = Quaternion.LookRotation(ahead, -palm);
            Quaternion into = Quaternion.Inverse(hand.Frame);

            hand.Joints = new BodyHands.Joint[joints.Length];
            for (int i = 0; i < joints.Length; i++)
                hand.Joints[i] = new BodyHands.Joint
                {
                    Bone = joints[i], Local = joints[i].localRotation, At = into * In(joints[i]),
                    Turn = into * Quaternion.Inverse(bone.rotation) * joints[i].rotation,
                };

            // The skin, in the hand's space, by the joint that moves it; -1 for the hand itself.
            var skin = Enumerable.Range(0, joints.Length + 1).Select(_ => new List<Vector3>()).ToArray();
            foreach ((Vector3 at, int joint) in Skin(body, bone, joints)) skin[joint + 1].Add(into * at);

            for (int i = 0; i < joints.Length; i++)
            {
                BodyHands.Joint j = hand.Joints[i];
                List<Vector3> own = skin[i + 1];
                if (i % BodyHands.DigitJoints + 1 < BodyHands.DigitJoints)
                {
                    Vector3 to = hand.Joints[i + 1].At - j.At;
                    (j.Way, j.Length) = (to.normalized, to.magnitude);
                }
                else
                {
                    float before = hand.Joints[i - 1].Length;
                    Vector3 to = joints[i].childCount > 0 ? into * In(joints[i].GetChild(0)) - j.At : Vector3.zero;
                    if (to.magnitude < before * TipBone && own.Count > 0)
                    {
                        // No bone at the tip: it ends at the farthest skin.
                        float far = own.Max(p => (p - j.At).magnitude);
                        Vector3[] end = own.Where(p => (p - j.At).magnitude > far * 0.93f).ToArray();
                        to = end.Aggregate(Vector3.zero, (sum, p) => sum + p) / end.Length - j.At;
                    }
                    if (to.sqrMagnitude < 1e-12f) to = hand.Joints[i - 1].Way * before;
                    j.Way = to.normalized;
                    j.Length = own.Count > 0 ? Mathf.Max(own.Max(p => Vector3.Dot(p - j.At, j.Way)), before * 0.5f) : to.magnitude;
                }
                float[] off = own.Where(p => { float on = Vector3.Dot(p - j.At, j.Way) / j.Length; return on > From && on < To; })
                    .Select(p => Vector3.ProjectOnPlane(p - j.At, j.Way).magnitude).ToArray();
                j.Thick = off.Length > 0 ? off.Average() : j.Length * 0.3f;
                hand.Joints[i] = j;
            }

            float knuckles = (into * middle).z, breadth = (Knuckle(1) - Knuckle(4)).magnitude, centre = (into * middle).x;
            float[] deep = skin[0].Where(p => p.y < 0f && p.z > knuckles * PalmFrom && p.z < knuckles && Mathf.Abs(p.x - centre) < breadth * PalmBreadth * 0.5f).Select(p => -p.y).OrderBy(d => d).ToArray();
            hand.Palm = deep.Length > 0 ? deep[Mathf.Min(deep.Length - 1, (int)(deep.Length * PalmDeep))] : hand.Joints[2 * BodyHands.DigitJoints].Thick;

            float cm = Mathf.Abs(bone.lossyScale.y) * 100f;
            report.AppendLine($"   {side}: {knuckles * cm:0.0} to the knuckles, {breadth * cm:0.0} across them, palm {hand.Palm * cm:0.00} deep ({deep.Length} points); fingers "
                + string.Join(", ", Enumerable.Range(0, BodyHands.Digits).Select(f => string.Join("+", Enumerable.Range(0, BodyHands.DigitJoints).Select(k => (hand.Joints[f * BodyHands.DigitJoints + k].Length * cm).ToString("0.0")))
                    + " x " + (hand.Joints[f * BodyHands.DigitJoints + 1].Thick * cm).ToString("0.00"))) + " (the model's own measure x 100)");
            return hand;
        }

        // Where the skin that a hand moves is, in the space of its bone, and which of its joints moves it most (-1 = the hand itself).
        private static IEnumerable<(Vector3 at, int joint)> Skin(GameObject body, Transform hand, Transform[] joints)
        {
            foreach (SkinnedMeshRenderer smr in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null) continue;
                Transform[] bones = smr.bones;
                // The joint each bone of the skin goes with: its own, or the one it hangs from (a tip); -2 = another part of the body.
                int[] goes = bones.Select(b =>
                {
                    for (Transform t = b; t != null; t = t.parent)
                    {
                        int at = System.Array.IndexOf(joints, t);
                        if (at >= 0) return at;
                        if (t == hand) return b == hand ? -1 : -2;
                    }
                    return -2;
                }).ToArray();
                if (goes.All(g => g == -2)) continue;
                BoneWeight[] weights = smr.sharedMesh.boneWeights;
                var baked = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                smr.BakeMesh(baked, true);
                Vector3[] v = baked.vertices;
                Object.DestroyImmediate(baked);
                Matrix4x4 to = hand.worldToLocalMatrix * smr.transform.localToWorldMatrix;
                for (int i = 0; i < v.Length && i < weights.Length; i++)
                    if (weights[i].weight0 > Own && goes[weights[i].boneIndex0] > -2) yield return (to.MultiplyPoint3x4(v[i]), goes[weights[i].boneIndex0]);
            }
        }
    }
}
