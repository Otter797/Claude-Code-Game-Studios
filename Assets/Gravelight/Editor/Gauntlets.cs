using System;
using System.Collections.Generic;
using System.Linq;
using Gravelight.Core;
using Gravelight.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static Gravelight.EditorTools.ArmourPen;
using Object = UnityEngine.Object;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The player's own arms with armour on the hands, for each weight of it: the arms in leather gloves (see <see cref="ArmsModel"/>), and
    /// over them what is built on here. It is laid on by feeling the glove from inside. Mail bends as the sleeve under it does. Plates are
    /// stiff: each goes with one joint, and a ball under them at each knuckle closes the gap that opens when a finger is bent.
    /// </summary>
    internal static class Gauntlets
    {
        // Raised whenever the shapes below change, so that the arms are made again.
        private const string Stamp = "gauntlets-v6";

        private static readonly Color Tan = new Color(0.325f, 0.222f, 0.148f), DarkTan = new Color(0.215f, 0.145f, 0.1f), Wool = new Color(0.14f, 0.12f, 0.1f), Padding = new Color(0.18f, 0.155f, 0.125f);

        /// <summary>The arms in gloves or gauntlets of this weight; made first if need be. Null without the gloves that they are built on.</summary>
        internal static GameObject Of(ArmourWeight weight, bool force = false)
        {
            string name = weight == ArmourWeight.Leather ? "leather_gloves" : weight == ArmourWeight.Mail ? "mail_gauntlets" : "steel_gauntlets", path = $"{ArmsModel.Folder}/{name}.prefab";
            GameObject gloves = ArmsModel.InGloves();
            if (gloves == null) return null;
            string stamp = $"{Stamp} {AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(gloves)).userData}";
            Material[] made = MadeOf(LeatherOf(weight));
            if (!force && ModelMaterials.IsMade(path, stamp)) return AssetDatabase.LoadAssetAtPath<GameObject>(path);

            GameObject arms = Object.Instantiate(gloves);
            try
            {
                arms.name = name;
                arms.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                foreach (ArmRig rig in arms.GetComponentsInChildren<ArmRig>())
                {
                    var skin = rig.GetComponentInChildren<SkinnedMeshRenderer>();
                    var worn = new Worn(rig, skin);
                    if (weight == ArmourWeight.Leather) Gloves(worn);
                    else if (weight == ArmourWeight.Mail) OfMail(worn);
                    else OfPlate(worn);
                    skin.sharedMesh = worn.Save($"{ArmsModel.Folder}/{name}_{(rig.Left ? "left" : "right")}.asset", out int[] used);
                    skin.sharedMaterials = Array.ConvertAll(used, m => made[m]);
                    Debug.Log($"[Gravelight] {skin.sharedMesh.name}: {skin.sharedMesh.vertexCount} points, {skin.sharedMesh.triangles.Length / 3} faces");
                }
                PrefabUtility.SaveAsPrefabAsset(arms, path);
            }
            finally
            {
                Object.DestroyImmediate(arms);
            }
            AssetImporter importer = AssetImporter.GetAtPath(path);
            importer.userData = stamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        /// <summary>The leather that goes with armour of this weight, and the cloth under it.</summary>
        internal static Material LeatherOf(ArmourWeight weight) =>
            ArmourCloth.Dyed("Armour_Hide_" + weight, weight == ArmourWeight.Leather ? Tan : DarkTan, weight == ArmourWeight.Leather ? Wool : Padding);

        // ---------- the three kinds ----------

        private static void Gloves(Worn on) => Belt(on, on.Forearm - 0.03f, 0.013f, 0.0012f, 34f);

        private static void OfMail(Worn on)
        {
            float wrist = on.UpperArm + on.Forearm;
            // A sleeve down to the wrist, which hangs a little under the arm, and a flap of it over the back of the hand.
            ArmourNet sleeve = on.Felt(64, true, 72, (turn, s) => on.Along(Mathf.Lerp(0.065f, wrist + 0.004f, s)), turn => Mathf.Lerp(-180f, 180f, turn), i => i <= 2, 0.1f);
            sleeve.Widen(1);
            sleeve.Smooth(3);
            sleeve.Raise((turn, s) => 0.0026f + Mathf.Max(0f, -Mathf.Cos(turn)) * 0.0035f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(s * 1.02f)) + Folds(on, turn, s) * 0.0032f * Mathf.Clamp01((1f - s) * 9f));
            on.Sheet(sleeve, Mail, 0.0012f, lined: false);
            ArmourNet flap = Back(on, 105f, 78f, -0.016f, -0.001f, 30);
            flap.Widen(1);
            flap.Smooth(2);
            flap.Raise((turn, s) => 0.0024f);
            on.Sheet(flap, Mail, 0.0012f);
            on.Tuck(sleeve, 0.001f);
            on.Tuck(flap, 0.0008f);
            Belt(on, on.Forearm - 0.014f, 0.013f, 0.0042f, 34f);
        }

        private static void OfPlate(Worn on)
        {
            // Mail on the upper arm, as far as into the plate of the forearm.
            ArmourNet sleeve = on.Felt(64, true, 52, (turn, s) => on.Along(Mathf.Lerp(0.065f, on.UpperArm + 0.055f, s)), turn => Mathf.Lerp(-180f, 180f, turn), i => i <= 2, 0.1f);
            sleeve.Widen(1);
            sleeve.Smooth(3);
            sleeve.Raise((turn, s) => 0.0022f + Folds(on, turn, s) * 0.003f);
            on.Sheet(sleeve, Mail, 0.0012f, lined: false);
            on.Tuck(sleeve, 0.001f);

            // The forearm: a tube with a keel along its back, and a strap round it.
            ArmourNet bracer = on.Felt(56, true, 26, (turn, s) => on.On(1, Mathf.Lerp(0.028f, on.Forearm - 0.07f, s)), turn => Mathf.Lerp(-180f, 180f, turn), i => i <= 1, 0.1f);
            bracer.Widen(2);
            bracer.Smooth(14);
            bracer.Raise((turn, s) => 0.0042f + 0.0026f * Keel(turn, 0.2f) + 0.005f * Mathf.Pow(1f - s, 6f));
            bracer.HeldBy(1);
            on.Sheet(bracer, Steel, 0.0016f, lined: false);
            on.Tuck(bracer, 0.0022f);
            on.Bead(bracer, 0, 0.0021f, Steel);
            ArmourNet strap = bracer.Part(6, 10);
            strap.Raise((turn, s) => 0.0016f);
            on.Sheet(strap, Strap, 0.0016f);
            on.Buckle(strap, 40f, 0.017f);

            // Three bands over the wrist, each a little more with the hand. They run together at the sides, where a rivet holds them.
            const float side = 104f;
            ArmourNet first = null;
            for (int band = 0; band < 3; band++)
            {
                float pivot = on.UpperArm + on.Forearm - 0.003f, from = -0.014f + 0.0085f * band;
                ArmourNet lame = on.Felt(40, false, 5, (turn, s) => on.Along(pivot + (from + 0.0155f * s) * (1f - 0.66f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(50f, side, Mathf.Abs(turn) * Mathf.Rad2Deg)))), turn => Mathf.Lerp(-side, side, turn), i => i <= 2, 0.07f);
                lame.Widen(2);
                lame.Tame(1.16f);
                lame.Smooth(8);
                lame.Raise((turn, s) => 0.0031f - 0.0005f * band + 0.0009f * s);
                lame.HeldBy(1, 2, 0.22f + 0.28f * band);
                if (band == 0) first = lame;
                on.Sheet(lame, Steel, 0.0012f);
                on.Tuck(lame, 0.0018f);
                if (band == 0)
                    foreach (float end in new[] { -side + 6f, side - 6f }) on.Rivet(lame, end, 3, 0.0026f, Brass);
            }

            // The cuff: narrow at the wrist, and wide where the hand must be able to bend back.
            ArmourNet cuff = on.Felt(64, true, 22, (turn, s) => on.On(1, Mathf.Lerp(on.Forearm - 0.118f, on.Forearm - 0.012f, s)), turn => Mathf.Lerp(-180f, 180f, turn), i => i <= 2, 0.1f);
            cuff.Widen(1);
            cuff.Smooth(10);
            cuff.LevelTo(cuff.On - 1);
            cuff.Raise((turn, s) => 0.0044f + 0.019f * Mathf.Pow(1f - s, 1.7f) * (1f + 0.18f * Mathf.Cos(turn)) + 0.0018f * Keel(turn, 0.16f));
            cuff.Over(bracer, 0.0034f);
            cuff.Smooth(2);
            cuff.Over(first, 0.0016f);
            cuff.Smooth(1);
            cuff.HeldBy(1);
            on.Sheet(cuff, Steel, 0.0015f);
            on.Tuck(cuff, 0.0022f);
            on.Bead(cuff, 0, 0.0024f, Steel);
            on.Bead(cuff, 3, 0.0012f, Brass);
            on.Bead(cuff, cuff.On - 1, 0.0015f, Brass);
            for (int k = 0; k < 9; k++) on.Rivet(cuff, -160f + 40f * k, cuff.On - 4, 0.0021f, Brass);

            // The back of the hand, with a flute towards each knuckle.
            ArmourNet back = Back(on, 92f, 74f, -0.002f, 0.0045f, 26);
            back.Widen(1);
            back.Smooth(6);
            back.Raise((turn, s) => 0.0026f * Lying(turn, turn < 0f ? 92f : 74f));
            on.Flute(back, 0.0017f);
            back.HeldBy(2);
            on.Sheet(back, Steel, 0.0014f);
            on.Tuck(back, 0.002f);
            on.Bead(back, back.On - 1, 0.0013f, Brass);

            for (int f = 0; f < ArmRig.Fingers; f++)
                for (int j = 0; j < ArmRig.FingerJoints; j++)
                {
                    int joint = Worn.Finger(f, j);
                    float length = on.Length(joint);
                    if (f > 0 || j > 0) on.Ball(joint, f > 0 && j == 0 ? 2 : joint - 1, f > 0 && j == 0 ? 0.0021f : 0.0009f, Steel);
                    // The first joint of a finger has two scales, one under the other.
                    (float from, float to, float off)[] scales = f > 0 && j == 0 ? new[] { (0.2f, 0.62f, 0.0023f), (0.52f, 0.93f, 0.0017f) }
                        : f == 0 && j == 0 ? new[] { (0.3f, 0.92f, 0.0022f) } : new[] { (0.13f, j == 2 ? 0.86f : 0.92f, 0.0018f) };
                    foreach ((float from, float to, float off) in scales)
                    {
                        float wide = f == 0 ? 78f : 68f;
                        bool root = f == 0 && j == 0;
                        ArmourNet scale = on.Felt(16, false, 9, (turn, s) => on.In(joint, length * Mathf.Lerp(from, to, s)), turn => Mathf.Lerp(-wide, wide, turn), i => i == joint || i == joint - 1 && j > 0 || i == joint + 1 && j < 2 || root && i == 2, root ? 0.03f : 0.022f);
                        scale.Widen(1);
                        scale.Tame(1.2f);
                        scale.Smooth(5);
                        scale.Rounder(0.5f);
                        scale.Raise((turn, s) => off - 0.0012f + 0.0012f * Lying(turn, wide) + 0.0009f * Keel(turn, 0.25f) - 0.0005f * s);
                        if (root) scale.HeldAlike();
                        else scale.HeldBy(joint);
                        on.Sheet(scale, Steel, 0.0011f);
                        on.Tuck(scale, 0.0014f);
                    }
                }
        }

        // A net over the back of the hand: as far round on the side of the little finger and of the thumb as that, degrees, and from a place on the wrist to the knuckles.
        private static ArmourNet Back(Worn on, float little, float thumb, float from, float before, int along) =>
            on.Felt(40, false, along, (turn, s) => on.On(2, Mathf.Lerp(from, on.Knuckles(turn) - before, s), 0.009f), turn => Mathf.Lerp(-little, thumb, turn), i => i == 2 || i > 5 && (i - 3) % ArmRig.FingerJoints == 0, 0.07f);

        // A plate's edges at its sides lie on what is under them: 1 in its middle, less towards so many degrees.
        private static float Lying(float turn, float wide) => 1f - 0.8f * Mathf.Pow(Mathf.Clamp01(Mathf.Abs(turn) * Mathf.Rad2Deg / wide), 4f);

        private static float Keel(float turn, float wide) => Mathf.Exp(-turn * turn / (wide * wide));

        // How cloth hangs in folds round an arm, more or less: about 0 to 1.
        private static float Folds(Worn on, float turn, float s) =>
            RingNoise.Layered(on.Rig.Left ? 3.1f : 8.3f, s * 9f + 0.5f * Mathf.Sin(turn), (turn / (2f * Mathf.PI) + 0.5f) * 4f, 997, 4) - 0.25f;

        // A leather strap with a brass buckle round the wrist.
        private static void Belt(Worn on, float at, float wide, float off, float buckle)
        {
            ArmourNet belt = on.Felt(56, true, 5, (turn, s) => on.On(1, at + wide * (s - 0.5f)), turn => Mathf.Lerp(-180f, 180f, turn), i => i <= 2, 0.07f);
            belt.Widen(2);
            belt.Smooth(4);
            belt.Raise((turn, s) => off + 0.0017f);
            on.Sheet(belt, Strap, 0.0018f);
            on.Buckle(belt, buckle, wide + 0.004f);
        }

        // ---------- feeling the skin ----------

        // ---------- what is worn ----------

        // An arm in its glove, and all that is built on it.
        private sealed class Worn : ArmourPen
        {
            internal readonly ArmRig Rig;
            internal float UpperArm => Rig.Fore.localPosition.z;
            internal float Forearm => Rig.Hand.localPosition.z;

            private readonly Transform[] _joints;
            private readonly Mesh _glove;
            private readonly Vector3[] _skin;
            private readonly float[][] _skinHeld;
            private readonly int[] _skinCorners, _most;
            private readonly float _thumb;
            private readonly Dictionary<int, (Vector2, Vector2, float, float)> _middles = new Dictionary<int, (Vector2, Vector2, float, float)>();


            internal static int Finger(int f, int j) => 3 + f * ArmRig.FingerJoints + j;

            internal Worn(ArmRig rig, SkinnedMeshRenderer skin)
            {
                Rig = rig;
                _joints = skin.bones;
                _thumb = rig.Left ? 1f : -1f;
                _glove = skin.sharedMesh;
                _skin = _glove.vertices;
                _skinCorners = _glove.triangles;
                _skinHeld = Array.ConvertAll(_glove.boneWeights, w =>
                {
                    var held = new float[_joints.Length];
                    held[w.boneIndex0] += w.weight0;
                    held[w.boneIndex1] += w.weight1;
                    held[w.boneIndex2] += w.weight2;
                    held[w.boneIndex3] += w.weight3;
                    return held;
                });
                _most = Array.ConvertAll(_skinHeld, h => Array.IndexOf(h, h.Max()));
            }

            internal float Length(int joint) => (joint - 3) % ArmRig.FingerJoints == ArmRig.FingerJoints - 1 ? Rig.Tips[(joint - 3) / ArmRig.FingerJoints] : _joints[joint + 1].localPosition.z;

            /// <summary>So far along a joint, and so far under it, metres.</summary>
            internal ArmourFrame On(int joint, float along, float under = 0f) => new ArmourFrame(_joints[joint].position + _joints[joint].forward * along - _joints[joint].up * under, _joints[joint].rotation, _thumb);

            /// <summary>So far along a joint of a finger, in the finger's middle: the joints of some run close under the skin.</summary>
            internal ArmourFrame In(int joint, float along)
            {
                if (!_middles.TryGetValue(joint, out (Vector2 near, Vector2 far, float from, float to) m))
                {
                    int j = (joint - 3) % ArmRig.FingerJoints;
                    float length = Length(joint);
                    (m.from, m.to) = (length * (j == 0 ? 0.5f : 0.15f), length * (j == 2 ? 0.55f : 0.88f));
                    (m.near, m.far) = (Middle(joint, m.from), Middle(joint, m.to));
                    _middles[joint] = m;
                }
                Vector2 off = Vector2.Lerp(m.near, m.far, Mathf.InverseLerp(m.from, m.to, along));
                Transform t = _joints[joint];
                return new ArmourFrame(t.position + t.forward * along + t.right * off.x + t.up * off.y, t.rotation, _thumb);
            }

            // Where the middle of a finger lies beside its joint's line, so far along it.
            private Vector2 Middle(int joint, float along)
            {
                int finger = (joint - 3) / ArmRig.FingerJoints;
                Vector2 least = Vector2.one * float.MaxValue, most = -least;
                for (int p = 0; p < _skin.Length; p++)
                {
                    if (_most[p] < 3 || (_most[p] - 3) / ArmRig.FingerJoints != finger) continue;
                    Vector3 at = _joints[joint].InverseTransformPoint(_skin[p]);
                    if (Mathf.Abs(at.z - along) > 0.006f || ((Vector2)at).magnitude > 0.022f) continue;
                    (least, most) = (Vector2.Min(least, at), Vector2.Max(most, at));
                }
                return most.x < least.x ? Vector2.zero : (least + most) * 0.5f;
            }

            /// <summary>So far along the whole arm from the shoulder, metres. It bends softly at the elbow and at the wrist.</summary>
            internal ArmourFrame Along(float s)
            {
                const float soft = 0.03f;
                float wrist = UpperArm + Forearm;
                Vector3 at = s < UpperArm ? Vector3.Lerp(Rig.Upper.position, Rig.Fore.position, s / UpperArm) : s < wrist ? Vector3.Lerp(Rig.Fore.position, Rig.Hand.position, (s - UpperArm) / Forearm) : Rig.Hand.position + Rig.Hand.forward * (s - wrist);
                Quaternion turned = s < UpperArm + Forearm * 0.5f ? Quaternion.Slerp(Rig.Upper.rotation, Rig.Fore.rotation, Mathf.InverseLerp(UpperArm - soft, UpperArm + soft, s)) : Quaternion.Slerp(Rig.Fore.rotation, Rig.Hand.rotation, Mathf.InverseLerp(wrist - soft, wrist + soft, s));
                return new ArmourFrame(at, turned, _thumb);
            }

            // How far along the hand its knuckles are, where it is felt so far round from its middle.
            internal float Knuckles(float turn)
            {
                // From the thumb's side to the other.
                Vector3[] at = Enumerable.Range(1, 4).Select(f => _joints[Finger(f, 0)].localPosition).ToArray();
                float across = Mathf.Sin(turn) * 0.045f;
                for (int f = 0; f + 1 < at.Length; f++)
                {
                    float a = at[f].x * _thumb, b = at[f + 1].x * _thumb;
                    if (across >= b) return Mathf.Lerp(at[f + 1].z, at[f].z, Mathf.InverseLerp(b, a, across));
                }
                return at[at.Length - 1].z;
            }

            /// <summary>Lays a net of so many knots round and along, and feels the glove from inside at each of them.</summary>
            /// <param name="from">Where a knot is felt from: for how far round it is, radians, and a share of the way along.</param>
            /// <param name="turn">How far round a share of the knots is, degrees.</param>
            /// <param name="joints">Which joints' skin counts.</param>
            internal ArmourNet Felt(int round, bool closed, int along, Func<float, float, ArmourFrame> from, Func<float, float> turn, Func<int, bool> joints, float far)
            {
                var net = new ArmourNet(round, closed, along);
                var faces = new List<int>();
                for (int t = 0; t < _skinCorners.Length; t += 3)
                    if (joints(_most[_skinCorners[t]]) && joints(_most[_skinCorners[t + 1]]) && joints(_most[_skinCorners[t + 2]])) faces.Add(t);
                var missed = new List<(int, int)>();
                for (int i = 0; i < round; i++)
                {
                    net.Turn[i] = turn(closed ? i / (float)round : i / (round - 1f)) * Mathf.Deg2Rad;
                    for (int k = 0; k < along; k++)
                    {
                        net.From[i, k] = from(net.Turn[i], k / (along - 1f));
                        if (!Feel(net.From[i, k].At, net.From[i, k].Way(net.Turn[i]), far, faces, out net.Off[i, k], out net.Held[i, k])) missed.Add((i, k));
                    }
                }
                // Where there is no skin it goes on as it does beside that.
                for (int round_ = 0; missed.Count > 0 && round_ < 200; round_++)
                {
                    var found = new List<(int i, int k, float off, float[] held)>();
                    foreach ((int i, int k) in missed)
                    {
                        float sum = 0f;
                        int n = 0;
                        float[] held = null;
                        foreach ((int a, int b) in new[] { (net.Beside(i - 1), k), (net.Beside(i + 1), k), (i, Mathf.Max(k - 1, 0)), (i, Mathf.Min(k + 1, along - 1)) })
                            if (net.Held[a, b] != null) (sum, n, held) = (sum + net.Off[a, b], n + 1, net.Held[a, b]);
                        if (n > 0) found.Add((i, k, sum / n, held));
                    }
                    if (found.Count == 0) throw new InvalidOperationException("there is no skin to lay armour on");
                    foreach ((int i, int k, float off, float[] held) in found) (net.Off[i, k], net.Held[i, k]) = (off, held);
                    missed.RemoveAll(m => net.Held[m.Item1, m.Item2] != null);
                }
                return net;
            }

            // The farthest skin that way, and which joints hold it there.
            private bool Feel(Vector3 from, Vector3 way, float far, List<int> faces, out float off, out float[] held)
            {
                off = 0f;
                held = null;
                int hit = -1;
                float atB = 0f, atC = 0f;
                foreach (int t in faces)
                {
                    Vector3 a = _skin[_skinCorners[t]], ab = _skin[_skinCorners[t + 1]] - a, ac = _skin[_skinCorners[t + 2]] - a, p = Vector3.Cross(way, ac);
                    float det = Vector3.Dot(ab, p);
                    if (Mathf.Abs(det) < 1e-12f) continue;
                    Vector3 s = from - a, q = Vector3.Cross(s, ab);
                    float u = Vector3.Dot(s, p) / det, v = Vector3.Dot(way, q) / det, d = Vector3.Dot(ac, q) / det;
                    if (u < 0f || v < 0f || u + v > 1f || d <= off || d > far) continue;
                    (off, hit, atB, atC) = (d, t, u, v);
                }
                if (hit < 0) return false;
                held = new float[_joints.Length];
                for (int i = 0; i < held.Length; i++)
                    held[i] = _skinHeld[_skinCorners[hit]][i] * (1f - atB - atC) + _skinHeld[_skinCorners[hit + 1]][i] * atB + _skinHeld[_skinCorners[hit + 2]][i] * atC;
                return true;
            }

            /// <summary>Pushes what of the glove would come through a net under it.</summary>
            internal void Tuck(ArmourNet net, float under)
            {
                const float near = 0.012f;
                for (int p = 0; p < _skin.Length; p++)
                {
                    float best = near * near;
                    (int i, int k) at = (-1, -1);
                    for (int i = 0; i < net.Round; i++)
                        for (int k = 0; k < net.On; k++)
                        {
                            float off = (net.At(i, k) - _skin[p]).sqrMagnitude;
                            if (off < best) (best, at) = (off, (i, k));
                        }
                    if (at.i < 0) continue;
                    Vector3 facing = net.Facing(at.i, at.k), off_ = _skin[p] - net.At(at.i, at.k);
                    // At the net's edges what lies under it is left alone unless it would come through.
                    int edge = Mathf.Min(at.k, net.On - 1 - at.k);
                    if (!net.Closed) edge = Mathf.Min(edge, Mathf.Min(at.i, net.Round - 1 - at.i));
                    float over = Vector3.Dot(off_, facing) + Mathf.Lerp(0.0003f, under, edge * 0.5f);
                    // What lies beyond its edges stays as it is.
                    float apart = Mathf.Max((net.At(net.Beside(at.i + 1), at.k) - net.At(net.Beside(at.i - 1), at.k)).magnitude, (net.At(at.i, Mathf.Min(at.k + 1, net.On - 1)) - net.At(at.i, Mathf.Max(at.k - 1, 0))).magnitude) * 0.5f;
                    if (over > 0f && Vector3.ProjectOnPlane(off_, facing).magnitude < apart) _skin[p] -= facing * Mathf.Min(over, 0.007f);
                }
            }

            /// <summary>A part of a ball round a joint of a finger that goes with the joint before it: as the finger bends it comes out between its plates.</summary>
            internal void Ball(int joint, int with, float off, int material)
            {
                const int over = 14, across = 10;
                ArmourFrame middle = On(joint, 0f);
                // As far out as the glove is over the joint.
                ArmourNet felt = Felt(5, false, 3, (turn, s) => On(joint, 0.004f * (s - 0.5f)), turn => Mathf.Lerp(-25f, 25f, turn), i => i == joint || i == joint - 1 || i == 2 && (joint - 3) % ArmRig.FingerJoints == 0, 0.024f);
                float round = 0f;
                foreach (float o in felt.Off) round = Mathf.Max(round, o);
                round += off;
                var held = new float[_joints.Length];
                held[with] = 1f;
                var made = new int[over + 1, across + 1];
                for (int a = 0; a <= over; a++)
                    for (int c = 0; c <= across; c++)
                    {
                        float up = Mathf.Lerp(-48f, 118f, a / (float)over) * Mathf.Deg2Rad, side = Mathf.Lerp(-62f, 62f, c / (float)across) * Mathf.Deg2Rad;
                        Vector3 way = (middle.Up * Mathf.Cos(up) + middle.Ahead * Mathf.Sin(up)) * Mathf.Cos(side) + middle.Across * Mathf.Sin(side);
                        // Its sides go down into the leather.
                        made[a, c] = Add(middle.At + way * (round * (1f - 0.16f * Mathf.Pow(Mathf.Abs(2f * c / across - 1f), 4f))), way, new Vector2(up, side) * round, held);
                    }
                for (int a = 0; a < over; a++)
                    for (int c = 0; c < across; c++) Quad(material, made[a, c], made[a + 1, c], made[a + 1, c + 1], made[a, c + 1]);
            }

            /// <summary>Raises a net over the back of the hand in a flute towards each knuckle.</summary>
            internal void Flute(ArmourNet net, float high)
            {
                for (int i = 0; i < net.Round; i++)
                    for (int k = 0; k < net.On; k++)
                    {
                        Vector3 at = Rig.Hand.InverseTransformPoint(net.At(i, k));
                        float most = 0f;
                        for (int f = 1; f < ArmRig.Fingers; f++)
                        {
                            Vector3 knuckle = _joints[Finger(f, 0)].localPosition;
                            float along = Mathf.Clamp01(at.z / knuckle.z), off = at.x - Mathf.Lerp(knuckle.x * 0.45f, knuckle.x, along);
                            most = Mathf.Max(most, Mathf.Exp(-off * off / (0.0034f * 0.0034f)) * Mathf.SmoothStep(0f, 1f, along * 1.6f));
                        }
                        net.Off[i, k] += high * most;
                    }
            }

            /// <summary>Saves the glove and all that was built on it as one mesh, and tells what each part of that is made of.</summary>
            internal Mesh Save(string path, out int[] materials)
            {
                int glove = _skin.Length;
                // One that is there already is filled anew: copied over it, a mesh would lose which joints hold its points.
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                bool first = mesh == null;
                if (first) mesh = new Mesh { name = System.IO.Path.GetFileNameWithoutExtension(path) };
                else mesh.Clear();
                mesh.indexFormat = glove + Points.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.SetVertices(_skin.Concat(Points).ToArray());
                mesh.SetNormals(_glove.normals.Concat(Facings).ToArray());
                mesh.SetUVs(0, _glove.uv.Concat(Pictures).ToArray());
                materials = new[] { Hide }.Concat(Corners.Keys).ToArray();
                mesh.subMeshCount = materials.Length;
                mesh.SetTriangles(_skinCorners, 0);
                for (int m = 1; m < materials.Length; m++) mesh.SetTriangles(Corners[materials[m]].Select(c => glove + c).ToArray(), m);
                mesh.RecalculateTangents();
                // The glove's own tangents were made with its picture, and stay.
                Vector4[] tangents = mesh.tangents, own = _glove.tangents;
                Array.Copy(own, tangents, own.Length);
                mesh.tangents = tangents;
                mesh.boneWeights = _glove.boneWeights.Concat(Helds.Select(ArmsModel.Strongest)).ToArray();
                mesh.bindposes = _glove.bindposes;
                mesh.RecalculateBounds();
                if (first) AssetDatabase.CreateAsset(mesh, path);
                EditorUtility.SetDirty(mesh);
                AssetDatabase.SaveAssetIfDirty(mesh);
                return mesh;
            }
        }
    }
}
