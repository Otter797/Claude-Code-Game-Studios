using System;
using System.Collections.Generic;
using System.Linq;
using Gravelight.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The player's own arms, as one sees them with a weapon in hand. They are cut from two characters that are here already: the
    /// thief's, with bracers and bare fingers, and the cultist's, in leather gloves. Both are made one size and put on joints
    /// that all lie the same way, so that one piece of code bends either (see <see cref="ArmRig"/>).
    /// </summary>
    internal static class ArmsModel
    {
        internal const string Folder = "Assets/Gravelight/Models/Arms";

        // Raised whenever the arms are cut in another way, so that they are made again.
        private const string Stamp = "arms-v4";

        // From the wrist to the knuckle of the middle finger, from the elbow to the wrist, from the shoulder to the elbow, and how much of
        // that is kept, metres. The hand sets the size: both characters have short arms for their hands, and these are drawn out.
        private const float HandLong = 0.104f, Forearm = 0.25f, UpperArm = 0.29f, KeptAbove = 0.24f;

        private readonly struct Source
        {
            internal readonly string Name, Model, Left, Right;
            internal readonly string[] Parts, Fingers;   // the upper arm, the forearm and the hand; the thumb and the fingers, without their numbers
            internal readonly int Finer;

            internal Source(string name, string model, string left, string right, string[] parts, string[] fingers, int finer)
            {
                Name = name;
                Model = model;
                Left = left;
                Right = right;
                Parts = parts;
                Fingers = fingers;
                Finer = finer;
            }
        }

        private static readonly Source Bracers = new Source("bracers", "Assets/Gravelight/Models/Enemies/Thief/Thief.fbx", "Left", "Right",
            new[] { "Arm", "ForeArm", "Hand" }, new[] { "HandThumb", "HandIndex", "HandMiddle", "HandRing", "HandPinky" }, 0);

        private static readonly Source Gloves = new Source("gloves", "Assets/Gravelight/Models/Enemies/Cultist/Cultist.glb", "L_", "R_",
            new[] { "arm", "elbow", "wrist" }, new[] { "thumb", "point", "middle", "ring", "pink" }, 1);

        /// <summary>The arms in leather bracers, with bare fingers; made first if need be.</summary>
        internal static GameObject InBracers(bool force = false) => Made(Bracers, force);

        /// <summary>The arms in leather gloves.</summary>
        internal static GameObject InGloves(bool force = false) => Made(Gloves, force);

        private static GameObject Made(Source from, bool force)
        {
            string path = $"{Folder}/{from.Name}.prefab";
            if (!force && ModelMaterials.IsMade(path, Stamp)) return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(from.Model);
            if (model == null) return null;
            GameObject whole = Object.Instantiate(model), arms = new GameObject(from.Name);
            try
            {
                whole.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                foreach (bool left in new[] { false, true }) Cut(whole, from, left, arms.transform);
                ModelMaterials.Folder(Folder);
                PrefabUtility.SaveAsPrefabAsset(arms, path);
            }
            finally
            {
                Object.DestroyImmediate(whole);
                Object.DestroyImmediate(arms);
            }
            AssetImporter importer = AssetImporter.GetAtPath(path);
            importer.userData = Stamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private struct Point
        {
            internal Vector3 At, Normal;
            internal Vector4 Tangent;
            internal Vector2 Picture;
            internal float[] Weights;   // one for each joint of the arm
        }

        private static void Cut(GameObject whole, Source from, bool left, Transform arms)
        {
            Transform[] all = whole.GetComponentsInChildren<Transform>();
            string side = left ? from.Left : from.Right;
            Transform Find(string name) => all.FirstOrDefault(b => b.name == side + name || b.name.StartsWith(side + name + "_", StringComparison.Ordinal));
            var old = new List<Transform>(from.Parts.Select(Find));
            foreach (string finger in from.Fingers)
                for (int j = 1; j <= ArmRig.FingerJoints; j++) old.Add(Find(finger + j));
            if (old.Any(b => b == null)) throw new InvalidOperationException($"{from.Name}: a joint of the arm is missing");

            // How each point is held, joint by joint. What moves with the end of a finger moves with its last joint.
            SkinnedMeshRenderer body = whole.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.bones.Contains(old[2])).OrderByDescending(r => r.sharedMesh.vertexCount).First();
            Mesh mesh = body.sharedMesh;
            int[] joint = body.bones.Select(b =>
            {
                for (Transform up = b; up != null; up = up.parent)
                {
                    int i = old.IndexOf(up);
                    if (i >= 0) return i;
                }
                return -1;
            }).ToArray();
            Matrix4x4[] bind = mesh.bindposes, place = body.bones.Select((b, i) => b.localToWorldMatrix * bind[i]).ToArray();
            float scale = HandLong / (old[2 + 1 + 2 * ArmRig.FingerJoints].position - old[2].position).magnitude;
            Vector3 wrist = old[2].position * scale, sleeve = wrist - old[1].position * scale;
            float drawn = Forearm / sleeve.magnitude;
            Vector3 further = (old[0].position - old[1].position) * scale, bend = wrist - sleeve * drawn;
            // Draws the arm out: the wrist stays, and what lies above the elbow moves away with it and is drawn out in its turn.
            Vector3 Out(Vector3 p)
            {
                float on = Vector3.Dot(p - wrist, sleeve) / sleeve.sqrMagnitude;
                if (on < 0f) p += sleeve * (Mathf.Max(on, -1f) * (drawn - 1f));
                float above = Vector3.Dot(p - bend, further) / further.sqrMagnitude;
                return above > 0f ? p + further * (Mathf.Min(above, 1f) * (UpperArm / further.magnitude - 1f)) : p;
            }
            Vector3 Of(int i) => i < 2 ? Out(old[i].position * scale) : old[i].position * scale;
            Vector3 shoulder = Of(0), elbow = Of(1), up = (elbow - shoulder).normalized;

            Vector3[] at = mesh.vertices, normals = mesh.normals;
            Vector4[] tangents = mesh.tangents;
            Vector2[] picture = mesh.uv;
            BoneWeight[] weights = mesh.boneWeights;
            var points = new Point[at.Length];
            var mine = new bool[at.Length];
            for (int i = 0; i < at.Length; i++)
            {
                BoneWeight w = weights[i];
                var p = new Point { Weights = new float[old.Count], Picture = i < picture.Length ? picture[i] : Vector2.zero };
                float held = 0f;
                Vector3 tangent = Vector3.zero;
                foreach ((int bone, float weight) in new[] { (w.boneIndex0, w.weight0), (w.boneIndex1, w.weight1), (w.boneIndex2, w.weight2), (w.boneIndex3, w.weight3) })
                {
                    if (weight <= 0f) continue;
                    p.At += place[bone].MultiplyPoint3x4(at[i]) * (weight * scale);
                    p.Normal += place[bone].MultiplyVector(normals[i]) * weight;
                    if (tangents.Length > 0) tangent += place[bone].MultiplyVector(tangents[i]) * weight;
                    int to = joint[bone];
                    if (to < 0) continue;
                    p.Weights[to] += weight;
                    held += weight;
                }
                p.At = Out(p.At);
                p.Normal.Normalize();
                tangent.Normalize();
                p.Tangent = new Vector4(tangent.x, tangent.y, tangent.z, tangents.Length > 0 ? tangents[i].w : 1f);
                points[i] = p;
                mine[i] = held > 0.5f && (p.Weights[0] < 0.5f || Vector3.Dot(p.At - elbow, up) > -KeptAbove);
                for (int k = 0; k < p.Weights.Length; k++) p.Weights[k] /= Mathf.Max(held, 1e-4f);
            }

            var used = new Dictionary<int, int>();
            var kept = new List<Point>();
            var corners = new List<int>();
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                int[] t = mesh.GetTriangles(s);
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    if (!mine[t[i]] || !mine[t[i + 1]] || !mine[t[i + 2]]) continue;
                    for (int k = 0; k < 3; k++)
                    {
                        if (!used.TryGetValue(t[i + k], out int now))
                        {
                            used[t[i + k]] = now = kept.Count;
                            kept.Add(points[t[i + k]]);
                        }
                        corners.Add(now);
                    }
                }
            }
            for (int i = 0; i < from.Finer; i++) Finer(kept, corners);

            // The new joints: each looks along to the next, with the back of the hand up.
            int Finger(int f, int j) => 3 + f * ArmRig.FingerJoints + j;
            Vector3 ahead = (Of(Finger(2, 0)) - wrist).normalized, thumbward = Of(Finger(1, 0)) - Of(Finger(4, 0));
            Vector3 back = Vector3.Cross(thumbward, ahead).normalized * (left ? -1f : 1f);
            Quaternion hand = Quaternion.LookRotation(ahead, back);
            Vector3 across = hand * Vector3.right, palm = (Of(Finger(2, 0)) + Of(Finger(3, 0))) * 0.5f - back * 0.03f;

            Transform root = new GameObject(left ? "Left" : "Right").transform;
            root.SetParent(arms, false);
            var rig = root.gameObject.AddComponent<ArmRig>();
            rig.Left = left;
            var joints = new Transform[old.Count];
            Transform Make(int i, Transform parent, Vector3 to, Vector3 upward)
            {
                var j = new GameObject(old[i].name.Split('_').First(n => n.Length > 1)).transform;
                j.SetParent(parent, false);
                j.SetPositionAndRotation(Of(i), Quaternion.LookRotation(to, upward));
                return joints[i] = j;
            }
            rig.Upper = Make(0, root, elbow - shoulder, back);
            rig.Fore = Make(1, rig.Upper, wrist - elbow, back);
            rig.Hand = Make(2, rig.Fore, ahead, back);
            rig.Tips = new float[ArmRig.Fingers];
            rig.Thick = new float[ArmRig.Fingers];
            for (int f = 0; f < ArmRig.Fingers; f++)
            {
                Transform parent = rig.Hand;
                for (int j = 0; j < ArmRig.FingerJoints; j++)
                {
                    int i = Finger(f, j);
                    Vector3 to;
                    if (j + 1 < ArmRig.FingerJoints) to = Of(i + 1) - Of(i);
                    else
                    {
                        // The end of the finger: the farthest of what moves with its last joint.
                        Point[] last = kept.Where(p => p.Weights[i] > 0.5f).ToArray();
                        float far = last.Max(p => (p.At - Of(i)).magnitude);
                        Point[] end = last.Where(p => (p.At - Of(i)).magnitude > far - 0.003f).ToArray();
                        to = end.Aggregate(Vector3.zero, (sum, p) => sum + p.At) / end.Length - Of(i);
                        rig.Tips[f] = to.magnitude;
                    }
                    Vector3 upward = f == 0 ? Of(i) + to * 0.5f - palm : Vector3.Cross(to, across);
                    parent = Make(i, parent, to, Vector3.ProjectOnPlane(upward, to));
                }
                int middle = Finger(f, 1);
                Vector3 a = Of(middle), along = (Of(middle + 1) - a).normalized;
                rig.Thick[f] = kept.Where(p => p.Weights[middle] > 0.55f).Select(p => Vector3.ProjectOnPlane(p.At - a, along).magnitude).DefaultIfEmpty(0.008f).Average();
            }
            rig.Joints = Enumerable.Range(3, ArmRig.Fingers * ArmRig.FingerJoints).Select(i => joints[i]).ToArray();
            // The palm: how far it lies under the line from the wrist to the knuckles, near those.
            float reach = (Of(Finger(2, 0)) - wrist).magnitude;
            rig.Palm = kept.Where(p => p.Weights[2] > 0.6f).Select(p => Quaternion.Inverse(hand) * (p.At - wrist)).Where(p => p.z > reach * 0.65f && p.z < reach && Mathf.Abs(p.x) < 0.015f).Select(p => -p.y).DefaultIfEmpty(0.016f).Max();

            // Written straight into the file that is there: one mesh copied over another loses its points when it has weights.
            string named = $"{from.Name}_{(left ? "left" : "right")}", path = $"{Folder}/{named}.asset";
            var made = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool first = made == null;
            if (first) made = new Mesh { name = named };
            else made.Clear();
            made.indexFormat = kept.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            made.SetVertices(kept.Select(p => p.At).ToList());
            made.SetNormals(kept.Select(p => p.Normal).ToList());
            made.SetTangents(kept.Select(p => p.Tangent).ToList());
            made.SetUVs(0, kept.Select(p => p.Picture).ToList());
            made.SetTriangles(corners, 0);
            made.boneWeights = kept.Select(p => Strongest(p.Weights)).ToArray();
            made.bindposes = joints.Select(j => j.worldToLocalMatrix).ToArray();
            made.RecalculateBounds();
            ModelMaterials.Folder(Folder);
            if (first) AssetDatabase.CreateAsset(made, path);
            EditorUtility.SetDirty(made);
            AssetDatabase.SaveAssetIfDirty(made);

            var skin = new GameObject("Skin").AddComponent<SkinnedMeshRenderer>();
            skin.transform.SetParent(root, false);
            skin.sharedMesh = made;
            skin.bones = joints;
            skin.rootBone = rig.Hand;
            skin.localBounds = new Bounds(Vector3.zero, Vector3.one * 1.6f);   // it is always before the eye
            skin.sharedMaterial = body.sharedMaterial;
            skin.shadowCastingMode = ShadowCastingMode.Off;
            Debug.Log($"[Gravelight] {made.name}: {kept.Count} points, {corners.Count / 3} faces, palm {rig.Palm * 1000f:0.0} mm, "
                      + $"fingers {string.Join(" ", rig.Thick.Select(t => (t * 1000f).ToString("0.0")))} mm, hand {reach * 1000f:0} mm to the knuckle, upper arm {rig.Fore.localPosition.z * 1000f:0} mm");
        }

        // Cuts every face in four, and rounds it as the ways its corners face ask for.
        private static void Finer(List<Point> points, List<int> corners)
        {
            var round = new Dictionary<Vector3Int, Vector3>();
            Vector3Int Key(Vector3 p) => Vector3Int.RoundToInt(p * 20000f);
            foreach (Point p in points) round[Key(p.At)] = round.TryGetValue(Key(p.At), out Vector3 sum) ? sum + p.Normal : p.Normal;
            Vector3[] facing = points.Select(p => round[Key(p.At)].normalized).ToArray();
            var halves = new Dictionary<(int, int), int>();
            int Half(int a, int b)
            {
                (int, int) key = a < b ? (a, b) : (b, a);
                if (halves.TryGetValue(key, out int made)) return made;
                Point p = points[a], q = points[b];
                Vector3 flat = (p.At + q.At) * 0.5f, over = (flat - facing[a] * Vector3.Dot(flat - p.At, facing[a]) + flat - facing[b] * Vector3.Dot(flat - q.At, facing[b])) * 0.5f;
                Vector4 tangent = (p.Tangent + q.Tangent) * 0.5f;
                points.Add(new Point
                {
                    At = Vector3.Lerp(flat, over, 0.75f), Normal = (p.Normal + q.Normal).normalized, Picture = (p.Picture + q.Picture) * 0.5f,
                    Tangent = new Vector4(tangent.x, tangent.y, tangent.z, p.Tangent.w), Weights = p.Weights.Zip(q.Weights, (x, y) => (x + y) * 0.5f).ToArray(),
                });
                return halves[key] = points.Count - 1;
            }
            int[] old = corners.ToArray();
            corners.Clear();
            for (int i = 0; i + 2 < old.Length; i += 3)
            {
                int a = old[i], b = old[i + 1], c = old[i + 2], ab = Half(a, b), bc = Half(b, c), ca = Half(c, a);
                corners.AddRange(new[] { a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca });
            }
        }

        /// <summary>The four joints that hold a point most, out of a share for each joint.</summary>
        internal static BoneWeight Strongest(float[] weights)
        {
            int[] best = Enumerable.Range(0, weights.Length).OrderByDescending(i => weights[i]).Take(4).ToArray();
            float all = Mathf.Max(1e-5f, best.Sum(i => weights[i]));
            return new BoneWeight
            {
                boneIndex0 = best[0], weight0 = weights[best[0]] / all, boneIndex1 = best[1], weight1 = weights[best[1]] / all,
                boneIndex2 = best[2], weight2 = weights[best[2]] / all, boneIndex3 = best[3], weight3 = weights[best[3]] / all,
            };
        }
    }
}
