using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Gravelight.Config;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Builds the bandit's body from the "Medieval Civilian 3" model (see CREDITS.md). The model has
    /// a Mixamo skeleton but no animations, so six Mixamo clips (downloaded on Mixamo's X Bot) are
    /// retargeted onto its bones and saved as legacy clips; a longsword goes in the right hand.
    /// The result is one prefab the bandit config points at.
    /// </summary>
    internal static class BanditModel
    {
        private const string Folder = "Assets/Gravelight/Models/MedievalCivilian/";
        public const string ModelPath = Folder + "MedievalCivilian.glb";
        public const string PrefabPath = "Assets/Gravelight/Prefabs/Enemies/Bandit.prefab";
        private const string SwordPath = "Assets/Gravelight/Models/Longsword/Longsword.glb";
        private const string BodyPrefix = "Body_";
        private const float FrameRate = 30f;
        /// <summary>Bandit height in metres, and the sword's length and grip as fractions of the model's height.</summary>
        private const float Height = 1.8f, SwordLength = 0.58f, GripAlongSword = 0.1f, PalmFromWrist = 0.05f;
        // Where a closed fist holds the grip, as fractions of body height: past and under the knuckle bones.
        private const float GripPastKnuckles = 0.012f, GripUnderKnuckles = 0.014f;

        internal const string AnimationFolder = Folder + "Animations/";
        // Where the repaired materials go: beside the prefab, which like the model is not shared (see .gitignore).
        private const string MaterialFolder = "Assets/Gravelight/Prefabs/Enemies/Bandit/";
        // The model's skin, eyes, teeth and lashes are one material.
        private const string SkinMaterial = "Body";
        // Hair, beard and moustache once they cut out: dry hair, with next to no shine (the model gives its hair none).
        private const float HairRoughness = 0.9f;
        // The lashes are drawn where their cover is at least this: the model's own cut for its hair.
        private const float LashCut = 0.4f;

        internal static readonly (string file, string clip)[] Clips =
        {
            ("SwordAndShieldIdle", "Bandit_Idle"), ("SwordAndShieldWalk", "Bandit_Walk"), ("SwordAndShieldRun", "Bandit_Run"),
            ("SwordAndShieldSlash", "Bandit_Attack"), ("SwordAndShieldImpact", "Bandit_Hit"), ("SwordAndShieldDeath", "Bandit_Death"),
        };

        /// <summary>A skeleton's bones by Mixamo name, with each one's bind (T-pose) placement in model space.</summary>
        internal sealed class Rig
        {
            public readonly Dictionary<string, Transform> Bones = new Dictionary<string, Transform>();
            public readonly Dictionary<string, Matrix4x4> Rest = new Dictionary<string, Matrix4x4>();

            private readonly System.Func<string, string> _key;

            /// <summary>Reads <paramref name="root"/>'s skeleton; <paramref name="naming"/> turns a bone's name into its Mixamo name (null = not used).</summary>
            public Rig(GameObject root, System.Func<string, string> naming = null)
            {
                _key = naming ?? MixamoKey;
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    string key = _key(t.name);
                    if (key == null || Bones.ContainsKey(key)) continue;
                    Bones[key] = t;
                    Rest[key] = t.localToWorldMatrix;
                }
                // The bind pose is the true T-pose even when the file's nodes were saved posed.
                foreach (SkinnedMeshRenderer smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    Matrix4x4[] bind = smr.sharedMesh.bindposes;
                    for (int i = 0; i < smr.bones.Length && i < bind.Length; i++)
                    {
                        string key = smr.bones[i] != null ? _key(smr.bones[i].name) : null;
                        if (key != null) Rest[key] = smr.transform.localToWorldMatrix * bind[i].inverse;
                    }
                }
                FindLocals();
            }

            // Fixed now: a bone under an unnamed parent (the hips) must not read its own animated rotation later.
            private void FindLocals()
            {
                foreach (string key in Bones.Keys)
                {
                    Transform parent = Bones[key].parent;
                    string parentKey = parent != null ? _key(parent.name) : null;
                    Quaternion parentWorld = parentKey != null && Rest.ContainsKey(parentKey) ? World(parentKey) : parent != null ? parent.rotation : Quaternion.identity;
                    _local[key] = Quaternion.Inverse(parentWorld) * World(key);
                }
            }

            // Each limb bone and the bone its end touches.
            private static readonly (string bone, string end)[] Limbs =
            {
                ("LeftShoulder", "LeftArm"), ("LeftArm", "LeftForeArm"), ("LeftForeArm", "LeftHand"),
                ("RightShoulder", "RightArm"), ("RightArm", "RightForeArm"), ("RightForeArm", "RightHand"),
                ("LeftUpLeg", "LeftLeg"), ("LeftLeg", "LeftFoot"), ("RightUpLeg", "RightLeg"), ("RightLeg", "RightFoot"),
            };

            /// <summary>
            /// Turns this rig's rest pose (for retargeting only) so each limb points the way the same limb
            /// does in <paramref name="source"/>'s rest pose, turned by <paramref name="align"/>. An A-posed model
            /// otherwise adds the clip's arm swing on top of arms that already hang down: arms through the chest.
            /// Returns the largest correction, degrees.
            /// </summary>
            /// <param name="carryFingers">Turn the finger bones with their hand too. Rigs built before this (the bandit's, the thief's) leave them, and their fists were tuned that way.</param>
            public float MatchRestPose(Rig source, Quaternion align, bool carryFingers = false)
            {
                float most = 0f;
                foreach ((string bone, string end) in Limbs)
                {
                    if (!Rest.ContainsKey(bone) || !Rest.ContainsKey(end) || !source.Rest.ContainsKey(bone) || !source.Rest.ContainsKey(end)) continue;
                    Vector3 mine = Position(end) - Position(bone), theirs = align * (source.Position(end) - source.Position(bone));
                    if (mine.sqrMagnitude < 1e-12f || theirs.sqrMagnitude < 1e-12f) continue;
                    Quaternion turn = Quaternion.FromToRotation(mine, theirs);
                    most = Mathf.Max(most, Quaternion.Angle(Quaternion.identity, turn));
                    Vector3 at = Position(bone);
                    Rest[bone] = Matrix4x4.Translate(at) * Matrix4x4.Rotate(turn) * Matrix4x4.Translate(-at) * Rest[bone];
                    // Move everything further down the limb with it, so the next bone's direction is measured after this turn.
                    foreach ((string child, string _) in Limbs)
                        if (child != bone && Rest.ContainsKey(child) && Bones[child].IsChildOf(Bones[bone]))
                            Rest[child] = Matrix4x4.Translate(at) * Matrix4x4.Rotate(turn) * Matrix4x4.Translate(-at) * Rest[child];
                    foreach (string tip in new[] { "LeftHand", "RightHand", "LeftFoot", "RightFoot" })
                        if (Rest.ContainsKey(tip) && Bones[tip].IsChildOf(Bones[bone]))
                            Rest[tip] = Matrix4x4.Translate(at) * Matrix4x4.Rotate(turn) * Matrix4x4.Translate(-at) * Rest[tip];
                    if (!carryFingers) continue;
                    foreach (string finger in Bones.Keys)
                        if (IsFinger(finger) && Rest.ContainsKey(finger) && Bones[finger].IsChildOf(Bones[bone]))
                            Rest[finger] = Matrix4x4.Translate(at) * Matrix4x4.Rotate(turn) * Matrix4x4.Translate(-at) * Rest[finger];
                }
                FindLocals();
                return most;
            }

            /// <summary>True for a finger bone's Mixamo name ("RightHandIndex2").</summary>
            public static bool IsFinger(string key) => Regex.IsMatch(key, @"Hand(Thumb|Index|Middle|Ring|Pinky)\d$");

            public Vector3 Position(string key) => Rest[key].GetColumn(3);
            public Quaternion World(string key) => Rest[key].rotation;

            /// <summary>The bone's T-pose rotation under its parent.</summary>
            public Quaternion Local(string key) => _local[key];

            private readonly Dictionary<string, Quaternion> _local = new Dictionary<string, Quaternion>();

            /// <summary>The way the character faces, from its shoulders.</summary>
            public Vector3 Forward()
            {
                Vector3 across = Position("RightArm") - Position("LeftArm");
                across.y = 0f;
                return Vector3.Cross(across.normalized, Vector3.up).normalized;
            }

            /// <summary>"mixamorig:LeftArm_09" and "mixamorig:LeftArm" both give "LeftArm"; other names give null.</summary>
            public static string MixamoKey(string name)
            {
                if (name == null) return null;
                int at = name.IndexOf("mixamorig", System.StringComparison.OrdinalIgnoreCase);
                if (at < 0) return null;
                return Regex.Replace(name.Substring(at + 9).TrimStart(':', '_', ' '), @"_\d+$", "");
            }
        }

        /// <summary>Builds the clips and the prefab. Returns the prefab, or null when the model is missing.</summary>
        [MenuItem("Gravelight/Models/Build Bandit Model (Medieval Civilian)")]
        public static GameObject Build()
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (source == null) return null;

            GameObject body = Object.Instantiate(source);
            body.name = "Bandit";
            body.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (Animation a in body.GetComponentsInChildren<Animation>(true)) Object.DestroyImmediate(a);
            foreach (Animator a in body.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
            var rig = new Rig(body);
            if (!rig.Bones.ContainsKey("Hips") || !rig.Bones.ContainsKey("RightHand"))
            {
                Debug.LogError("[Gravelight] Bandit model: no Mixamo skeleton found in " + ModelPath);
                Object.DestroyImmediate(body);
                return null;
            }
            // Stand the bones in the bind pose, so the prefab is a clean T-pose to measure and attach to.
            foreach (string key in rig.Bones.Keys) rig.Bones[key].localRotation = rig.Local(key);
            foreach (SkinnedMeshRenderer smr in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                smr.name = BodyPrefix + smr.name;

            var animation = body.AddComponent<Animation>();
            animation.playAutomatically = false;
            Directory.CreateDirectory(Folder + "Clips");
            var report = new System.Text.StringBuilder("[Gravelight] Bandit model built:\n");
            foreach ((string file, string name) in Clips)
            {
                AnimationClip clip = Retarget(Folder + "Animations/" + file + ".fbx", name, body, rig, report);
                if (clip == null) continue;
                animation.AddClip(clip, clip.name);
                if (animation.clip == null) animation.clip = clip;
            }

            AttachSword(body, rig, report);
            RepairMaterials(body, report);

            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(body, PrefabPath);
            Object.DestroyImmediate(body);
            AssetDatabase.SaveAssets();
            Debug.Log(report.ToString());
            return prefab;
        }

        /// <summary>
        /// The model's hair, beard and moustache are cards cut out by their pictures, but the importer's shader for
        /// this kind of material has no cut-out, so each card drew as a solid plate: those get a material that cuts.
        /// So does the skin: its lashes are cards too (they drew as dark slabs round the eyes), and its eyes are
        /// stored as reflective as polished silver and drew as blank mirrors. The skin keeps how glossy each part
        /// of it is (wet eyes, dry cheeks) and is no metal anywhere. His vest gets a shirt under its armholes
        /// (<see cref="BanditShirt"/>).
        /// </summary>
        private static void RepairMaterials(GameObject body, System.Text.StringBuilder report)
        {
            foreach (SkinnedMeshRenderer smr in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Material[] materials = smr.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material from = materials[i];
                    if (from == null) continue;
                    string path = MaterialFolder + "Bandit_" + from.name + ".mat";
                    Material repaired = from;
                    if (ModelMaterials.CutIsLost(from)) repaired = ModelMaterials.Cutting(from, path, HairRoughness);
                    else if (from.name == SkinMaterial)
                        repaired = ModelMaterials.Cutting(from, path, 1f, ModelMaterials.RoughnessPicture(from, MaterialFolder + "bandit_skin_roughness.png"), LashCut);
                    else if (from.name == BanditShirt.MaterialName)
                    {
                        repaired = BanditShirt.Shirt(from, MaterialFolder + "Bandit_Vest.mat", MaterialFolder + "bandit_vest_colour.png");
                        if (repaired != from) report.AppendLine($"   material '{from.name}' on {smr.name}: his shirt goes on under his arms");
                        materials[i] = repaired;
                        continue;
                    }
                    if (repaired == from) continue;
                    materials[i] = repaired;
                    report.AppendLine($"   material '{from.name}' on {smr.name}: cut out by its picture{(from.name == SkinMaterial ? ", no metal, as rough as its gloss picture says" : "")}");
                }
                smr.sharedMaterials = materials;
            }
        }

        /// <summary>
        /// Copies one Mixamo clip onto the target skeleton. Each bone's turn away from its T-pose is
        /// carried over through model space, so the two skeletons may name, scale and orient their
        /// bones differently; the hips' travel is scaled by leg length.
        /// </summary>
        private static AnimationClip Retarget(string fbxPath, string name, GameObject target, Rig to, System.Text.StringBuilder report)
            => Retarget(fbxPath, name, target, to, Folder + "Clips/", report, foldThumbs: true);   // the sword clips left the thumb out to one side of the grip

        /// <summary>As above, saving the clip into <paramref name="clipFolder"/>.</summary>
        /// <param name="carryFingers">See <see cref="Rig.MatchRestPose"/>.</param>
        /// <param name="leftFist">Close the left hand too (it holds a shield's grip).</param>
        /// <param name="fistCurl">How far the fingers close, as a share of <see cref="FistCurl"/>.</param>
        /// <param name="foldThumbs">On a rig that does not carry its fingers, wrap the thumbs of the closed hands over their fingers (a rig that carries them always folds its thumbs).</param>
        internal static AnimationClip Retarget(string fbxPath, string name, GameObject target, Rig to, string clipFolder, System.Text.StringBuilder report,
            bool matchRestPose = false, bool carryFingers = false, bool leftFist = false, float fistCurl = 1f, bool foldThumbs = false)
        {
            if (AssetImporter.GetAtPath(fbxPath) is ModelImporter importer &&
                (importer.animationType != ModelImporterAnimationType.Legacy || importer.materialImportMode != ModelImporterMaterialImportMode.None))
            {
                importer.animationType = ModelImporterAnimationType.Legacy;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.SaveAndReimport();
            }
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            AnimationClip from = AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
            if (fbx == null || from == null)
            {
                report.AppendLine($"   {name}: MISSING ({fbxPath})");
                return null;
            }

            GameObject source = Object.Instantiate(fbx);
            source.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var rig = new Rig(source);
            Quaternion align = Quaternion.AngleAxis(Vector3.SignedAngle(rig.Forward(), to.Forward(), Vector3.up), Vector3.up);
            if (matchRestPose) report.AppendLine($"   rest pose matched to the clip's, largest limb turn {to.MatchRestPose(rig, align, carryFingers):0} degrees");
            float legs = to.Position("Hips").y / rig.Position("Hips").y;
            string[] keys = to.Bones.Keys.Where(k => rig.Bones.ContainsKey(k)).ToArray();

            int frames = Mathf.Max(2, Mathf.CeilToInt(from.length * FrameRate) + 1);
            var rotation = keys.ToDictionary(k => k, k => new[] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve(), new AnimationCurve() });
            var hips = new[] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve() };
            var last = new Dictionary<string, Quaternion>();
            Dictionary<string, Quaternion> fist = FistPose(to, "Right", fistCurl);   // the sword hand stays closed
            if (leftFist)
                foreach (KeyValuePair<string, Quaternion> closed in FistPose(to, "Left", fistCurl)) fist[closed.Key] = closed.Value;
            // Rigs whose fingers follow the rest pose fold the thumb as well: the sword clips left theirs sticking out.
            if (carryFingers || foldThumbs)
                foreach (string side in leftFist ? new[] { "Right", "Left" } : new[] { "Right" })
                    foreach (KeyValuePair<string, Quaternion> closed in carryFingers ? ThumbPose(to, side) : ThumbOverFist(to, side, fist, report)) fist[closed.Key] = closed.Value;
            Transform hipsParent = to.Bones["Hips"].parent;
            for (int f = 0; f < frames; f++)
            {
                float t = Mathf.Min(f / FrameRate, from.length);
                from.SampleAnimation(source, t);
                foreach (string k in keys)
                {
                    Quaternion turn = Quaternion.Inverse(rig.Local(k)) * rig.Bones[k].localRotation;             // in the source bone's axes
                    Quaternion inModel = align * (rig.World(k) * turn * Quaternion.Inverse(rig.World(k))) * Quaternion.Inverse(align);
                    Quaternion q = fist.TryGetValue(k, out Quaternion closed) ? closed
                        : to.Local(k) * (Quaternion.Inverse(to.World(k)) * inModel * to.World(k));
                    if (last.TryGetValue(k, out Quaternion before) && Quaternion.Dot(before, q) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                    last[k] = q;
                    for (int i = 0; i < 4; i++) rotation[k][i].AddKey(t, q[i]);
                }
                Vector3 p = hipsParent.InverseTransformPoint(align * (rig.Bones["Hips"].position * legs));
                for (int i = 0; i < 3; i++) hips[i].AddKey(t, p[i]);
            }
            Object.DestroyImmediate(source);

            var clip = new AnimationClip { name = name, legacy = true, frameRate = FrameRate };
            string[] xyzw = { "x", "y", "z", "w" };
            foreach (string k in keys)
            {
                string path = AnimationUtility.CalculateTransformPath(to.Bones[k], target.transform);
                for (int i = 0; i < 4; i++) clip.SetCurve(path, typeof(Transform), "localRotation." + xyzw[i], rotation[k][i]);
            }
            string hipsPath = AnimationUtility.CalculateTransformPath(to.Bones["Hips"], target.transform);
            for (int i = 0; i < 3; i++) clip.SetCurve(hipsPath, typeof(Transform), "localPosition." + xyzw[i], hips[i]);
            clip.EnsureQuaternionContinuity();

            Directory.CreateDirectory(clipFolder);
            string clipPath = clipFolder + name + ".anim";
            AssetDatabase.DeleteAsset(clipPath);
            AssetDatabase.CreateAsset(clip, clipPath);
            report.AppendLine($"   {name}: {from.length:0.00}s, {keys.Length} bones, leg scale {legs:0.00}, turned {align.eulerAngles.y:0}");
            return clip;
        }

        // A finger's thickness and a thumb's, halved and added, as a share of the finger's first segment:
        // how far off a closed finger's bones the bones of a thumb laid on it run.
        private const float ThumbOnFinger = 0.4f;
        // The most a thumb's two end joints bend to bring its tip in onto the fingers, degrees.
        private const int ThumbBendMost = 70;

        /// <summary>
        /// Local rotations that wrap a hand's thumb over the fingers <see cref="FistPose"/> closed, its tip in
        /// the groove between the first two, as a hand holds a hammer. Measured on the bones themselves with
        /// the fingers closed for a moment, not on the rest pose: for a rig whose fingers were left out of the
        /// rest-pose match (<see cref="Rig.MatchRestPose"/>), whose rest pose has the hand turned and its
        /// fingers not, so that <see cref="ThumbPose"/> swings the thumb the wrong way. Empty without three
        /// thumb bones or the first two fingers.
        /// </summary>
        /// <param name="fist">The closed fingers' local rotations, by Mixamo name.</param>
        private static Dictionary<string, Quaternion> ThumbOverFist(Rig rig, string side, Dictionary<string, Quaternion> fist, System.Text.StringBuilder report)
        {
            var pose = new Dictionary<string, Quaternion>();
            var thumb = new Transform[ThumbWrap.Length];
            for (int joint = 0; joint < thumb.Length; joint++)
                if (!rig.Bones.TryGetValue(side + "HandThumb" + (joint + 1), out thumb[joint])) return pose;

            var open = new Dictionary<Transform, Quaternion>();
            foreach (KeyValuePair<string, Quaternion> closed in fist)
                if (closed.Key.StartsWith(side + "Hand") && rig.Bones.TryGetValue(closed.Key, out Transform bone))
                {
                    open[bone] = bone.localRotation;
                    bone.localRotation = closed.Value;
                }
            bool both = ClosedFinger(rig, side, "Index", out Vector3[] index) & ClosedFinger(rig, side, "Middle", out Vector3[] middle);
            foreach (KeyValuePair<Transform, Quaternion> was in open) was.Key.localRotation = was.Value;
            if (!both) return pose;

            // The two fingers' middle segments are the outside of the fist; the thumb's tip goes on the groove between them.
            Vector3 centre = Vector3.zero;
            foreach (Vector3 p in index) centre += p / (index.Length + middle.Length);
            foreach (Vector3 p in middle) centre += p / (index.Length + middle.Length);
            Vector3 groove = (index[1] + index[2] + middle[1] + middle[2]) / 4f;
            Vector3 target = groove + (groove - centre).normalized * (Vector3.Distance(index[0], index[1]) * ThumbOnFinger);

            Vector3 from = thumb[0].position, tip = thumb[2].position + (thumb[2].position - thumb[1].position) * TipFromLastJoint;
            Vector3 want = target - from;
            Quaternion point = Quaternion.FromToRotation(tip - from, want);
            // Turning the end joints about this brings the tip in toward the fist, so the thumb bows out round it.
            Vector3 axis = Vector3.Cross(want.normalized, Vector3.ProjectOnPlane(centre - from, want).normalized);
            Vector3 second = point * (thumb[1].position - from), third = point * (thumb[2].position - from), end = point * (tip - from);
            int bend = 0;
            Vector3 reach = end;
            for (; bend < ThumbBendMost && reach.magnitude > want.magnitude; bend++)
            {
                Quaternion turn = Quaternion.AngleAxis(bend + 1, axis);
                reach = second + turn * (third - second) + turn * turn * (end - third);
            }
            Quaternion aim = Quaternion.FromToRotation(reach, want) * point;
            Quaternion curl = Quaternion.AngleAxis(bend, Quaternion.Inverse(point) * axis);
            for (int joint = 0; joint < thumb.Length; joint++)
            {
                Quaternion turn = joint == 0 ? aim : curl;
                pose[side + "HandThumb" + (joint + 1)] = thumb[joint].localRotation * (Quaternion.Inverse(thumb[joint].rotation) * turn * thumb[joint].rotation);
            }
            report?.AppendLine($"   {side} thumb: laid over the first two fingers, turned {Quaternion.Angle(Quaternion.identity, aim):0} degrees at its base, end joints bent {bend}"
                + $" (its place on the fist is {want.magnitude / Mathf.Max((tip - from).magnitude, 1e-6f):0.00} of the thumb's length from its base)");
            return pose;
        }

        /// <summary>A finger's three joints and its tip as the bones stand now. False when a joint is missing.</summary>
        private static bool ClosedFinger(Rig rig, string side, string finger, out Vector3[] points)
        {
            points = new Vector3[4];
            for (int joint = 0; joint < 3; joint++)
            {
                if (!rig.Bones.TryGetValue(side + "Hand" + finger + (joint + 1), out Transform bone)) return false;
                points[joint] = bone.position;
            }
            // The tip bones of these rigs carry no bind pose, so the tip is the last segment carried on.
            points[3] = points[2] + (points[2] - points[1]) * TipFromLastJoint;
            return true;
        }

        private static readonly string[] Fingers = { "Index", "Middle", "Ring", "Pinky" };
        // How far each finger joint bends to close the sword hand, degrees (base, middle, tip).
        private static readonly float[] FistCurl = { 75f, 95f, 60f };
        // A fingertip's last segment, as a fraction of the one before it.
        private const float TipFromLastJoint = 0.9f;

        /// <summary>Where a rig's bones are in its rest pose, by Mixamo name (null for a bone it lacks).</summary>
        internal static System.Func<string, Vector3?> AtRest(Rig rig) => k => rig.Rest.ContainsKey(k) ? rig.Position(k) : (Vector3?)null;

        /// <summary>Where a rig's bones are right now, as posed (null for a bone it lacks).</summary>
        internal static System.Func<string, Vector3?> AsPosed(Rig rig) => k => rig.Bones.TryGetValue(k, out Transform t) ? t.position : (Vector3?)null;

        /// <summary>
        /// A hand ("Right" or "Left") with its fingers straight: the knuckles' centre, the way the
        /// fingers point, the way across the knuckles from little finger to index, and the palm side.
        /// False without finger bones.
        /// </summary>
        internal static bool HandFrame(System.Func<string, Vector3?> at, string side, out Vector3 knuckles, out Vector3 fingers, out Vector3 across, out Vector3 palm)
        {
            knuckles = fingers = across = palm = Vector3.zero;
            Vector3? wrist = at(side + "Hand");
            if (wrist == null) return false;
            var first = new Vector3[Fingers.Length];
            for (int i = 0; i < Fingers.Length; i++)
            {
                Vector3? p = at(side + "Hand" + Fingers[i] + "1");
                if (p == null) { knuckles = Vector3.zero; return false; }
                first[i] = p.Value;
                knuckles += p.Value / Fingers.Length;
            }
            fingers = (first[1] - wrist.Value).normalized;
            across = Vector3.ProjectOnPlane(first[0] - first[3], fingers).normalized;
            // The side the fingers curl toward: mirrored for the left hand.
            palm = (side == "Left" ? Vector3.Cross(across, fingers) : Vector3.Cross(fingers, across)).normalized;
            return true;
        }

        /// <summary>The right hand in the T-pose (see <see cref="HandFrame"/>).</summary>
        private static bool RightHandFrame(Rig rig, out Vector3 knuckles, out Vector3 fingers, out Vector3 across, out Vector3 palm)
            => HandFrame(AtRest(rig), "Right", out knuckles, out fingers, out across, out palm);

        /// <summary>
        /// Local rotations that close a hand's four fingers into a fist around a grip (the thumb is
        /// left to the animation). Empty without finger bones. Used in place of the clips' finger
        /// keys, which keep the hand half open (playtest 2026-12-04: grip outside the fingers).
        /// </summary>
        private static Dictionary<string, Quaternion> FistPose(Rig rig, string side = "Right", float curl = 1f)
        {
            var pose = new Dictionary<string, Quaternion>();
            if (!HandFrame(AtRest(rig), side, out _, out Vector3 fingers, out _, out Vector3 palm)) return pose;
            Vector3 axis = Vector3.Cross(fingers, palm);   // turning about this swings the fingers toward the palm
            foreach (string finger in Fingers)
                for (int joint = 1; joint <= FistCurl.Length; joint++)
                {
                    string k = side + "Hand" + finger + joint;
                    if (!rig.Rest.ContainsKey(k)) continue;
                    Quaternion bend = Quaternion.AngleAxis(FistCurl[joint - 1] * curl, axis);
                    pose[k] = rig.Local(k) * (Quaternion.Inverse(rig.World(k)) * bend * rig.World(k));
                }
            return pose;
        }

        // How far each thumb joint swings in under the palm to lie over the closed fingers, degrees (base, middle, tip).
        private static readonly float[] ThumbWrap = { 45f, 20f, 15f };

        /// <summary>Local rotations that fold a hand's thumb round the grip, over the fingers <see cref="FistPose"/> closed. Empty without thumb bones.</summary>
        private static Dictionary<string, Quaternion> ThumbPose(Rig rig, string side)
        {
            var pose = new Dictionary<string, Quaternion>();
            if (!HandFrame(AtRest(rig), side, out _, out _, out Vector3 across, out Vector3 palm)) return pose;
            Vector3 axis = Vector3.Cross(across, palm);   // turning about this swings the thumb from the index side in under the palm
            for (int joint = 1; joint <= ThumbWrap.Length; joint++)
            {
                string k = side + "HandThumb" + joint;
                if (!rig.Rest.ContainsKey(k)) continue;
                Quaternion bend = Quaternion.AngleAxis(ThumbWrap[joint - 1], axis);
                pose[k] = rig.Local(k) * (Quaternion.Inverse(rig.World(k)) * bend * rig.World(k));
            }
            return pose;
        }

        /// <summary>
        /// The centre of the ring each finger makes when closed by <see cref="FistPose"/> (knuckle,
        /// middle joints and tip, averaged over the four fingers), in the space <paramref name="at"/>
        /// gives: where the grip goes. Null when a finger lacks a joint.
        /// </summary>
        internal static Vector3? FistHole(System.Func<string, Vector3?> at, string side, Vector3 fingers, Vector3 palm, out int joints, float curl = 1f)
        {
            joints = 0;
            Vector3 axis = Vector3.Cross(fingers, palm);
            Vector3 sum = Vector3.zero;
            foreach (string finger in Fingers)
            {
                Vector3? a = at(side + "Hand" + finger + 1), b = at(side + "Hand" + finger + 2), c = at(side + "Hand" + finger + 3);
                if (a == null || b == null || c == null) { joints = 0; return null; }
                // The tip bones of these rigs carry no bind pose, so the tip is the last segment carried on.
                Vector3[] rest = { a.Value, b.Value, c.Value, Vector3.zero };
                rest[3] = rest[2] + (rest[2] - rest[1]) * TipFromLastJoint;
                Vector3 point = rest[0];
                Quaternion bent = Quaternion.identity;
                sum += point;
                joints++;
                for (int j = 0; j < FistCurl.Length; j++)
                {
                    bent = bent * Quaternion.AngleAxis(FistCurl[j] * curl, axis);
                    point += bent * (rest[j + 1] - rest[j]);
                    sum += point;
                    joints++;
                }
            }
            return sum / joints;
        }

        private static Vector3? FistHole(Rig rig, Vector3 fingers, Vector3 palm, out int joints)
            => FistHole(AtRest(rig), "Right", fingers, palm, out joints);

        /// <summary>Puts the longsword in the right fist: grip in the palm, blade the way the character faces in the T-pose.</summary>
        private static void AttachSword(GameObject body, Rig rig, System.Text.StringBuilder report)
        {
            var sword = AssetDatabase.LoadAssetAtPath<GameObject>(SwordPath);
            BanditConfig config = Step1GreyboxMenu.LoadOrCreate<BanditConfig>("BanditConfig");
            if (sword == null) return;
            float height = ModelFit(body).size.y;
            Vector3 wrist = rig.Position("RightHand");
            Vector3 fingers = (wrist - rig.Position("RightForeArm")).normalized;
            Vector3 gripAt = wrist + fingers * height * PalmFromWrist;
            Quaternion gripTurn = Quaternion.LookRotation(rig.Forward(), Vector3.up);

            if (RightHandFrame(rig, out Vector3 knuckles, out Vector3 handFingers, out Vector3 across, out Vector3 palm))
            {
                // Playtest 2026-12-04: a fixed distance from the wrist left the grip outside the fingers.
                // The grip of a closed fist runs across the palm just under the knuckles, from the
                // little-finger side out past the index finger, so place it from the finger bones.
                gripAt = FistHole(rig, handFingers, palm, out int joints) is Vector3 hole ? hole
                    : knuckles + handFingers * height * GripPastKnuckles + palm * height * GripUnderKnuckles;
                gripTurn = Quaternion.LookRotation(across, -palm);
                Vector3 off = (gripAt - knuckles) / height;
                report.AppendLine($"   grip: {(joints > 0 ? $"inside the fist ({joints} finger joints)" : "fixed offset from the knuckles")}, " +
                    $"from the knuckles {Vector3.Dot(off, handFingers):0.000} along the fingers, {Vector3.Dot(off, palm):0.000} to the palm, {Vector3.Dot(off, across):0.000} across (body heights)");
                foreach (string f in Fingers)
                    report.AppendLine($"     {f}: " + string.Join(" ", Enumerable.Range(1, 4).Select(j => "RightHand" + f + j)
                        .Where(rig.Rest.ContainsKey).Select(k => ((rig.Position(k) - knuckles) / height).ToString("F3"))));
            }

            var holder = new GameObject("Sword").transform;
            holder.SetPositionAndRotation(gripAt, gripTurn);
            GameObject blade = Object.Instantiate(sword, holder);
            blade.name = "BladeModel";
            foreach (Animation a in blade.GetComponentsInChildren<Animation>(true)) Object.DestroyImmediate(a);
            blade.transform.localRotation = Quaternion.Euler(config.WeaponModelEuler);
            Bounds b = Gravelight.Game.ModelFit.LocalBounds(holder, blade);
            blade.transform.localScale *= height * SwordLength / Mathf.Max(b.size.z, 0.0001f);
            b = Gravelight.Game.ModelFit.LocalBounds(holder, blade);
            blade.transform.localPosition -= new Vector3(b.center.x, b.center.y, b.min.z + b.size.z * GripAlongSword);
            holder.SetParent(rig.Bones["RightHand"], true);
            report.AppendLine($"   sword: {b.size.z:0.00} long on a body {height:0.00} tall (model units)");
        }

        private static Bounds ModelFit(GameObject body) => Gravelight.Game.ModelFit.LocalBounds(body.transform, body, BodyPrefix);

        /// <summary>Points the bandit config at the prefab (building it first if needed). No model file = no change.</summary>
        public static void Fill(BanditConfig bandit)
        {
            if (bandit == null) return;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) prefab = Build();
            if (prefab == null) return;

            GameObject probe = Object.Instantiate(prefab);
            Bounds b = ModelFit(probe);
            var rig = new Rig(probe);
            bandit.Model = prefab;
            bandit.ModelMeasurePart = BodyPrefix;
            // The renderers' bounds are padded, so the body is measured from its own vertices: it is
            // made Height tall by those, and set down by the padding under its soles.
            float low = float.MaxValue, high = float.MinValue;
            var baked = new Mesh();
            foreach (SkinnedMeshRenderer smr in probe.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!smr.name.StartsWith(BodyPrefix)) continue;
                smr.BakeMesh(baked, true);
                Matrix4x4 toBody = probe.transform.worldToLocalMatrix * smr.transform.localToWorldMatrix;
                foreach (Vector3 v in baked.vertices)
                {
                    float y = toBody.MultiplyPoint3x4(v).y;
                    low = Mathf.Min(low, y);
                    high = Mathf.Max(high, y);
                }
            }
            Object.DestroyImmediate(baked);
            float span = Mathf.Max(b.size.x, b.size.z);
            bool measured = high > low;
            float scale = measured ? Height / (high - low) : Height / Mathf.Max(b.size.y, 0.0001f);
            bandit.ModelLength = scale * span;   // T-pose: the arm span is the longest side
            bandit.ModelSink = measured ? Mathf.Max(0f, (low - b.min.y) * scale) : 0f;
            bandit.ModelYaw = Mathf.Round(Vector3.SignedAngle(rig.Forward(), Vector3.forward, Vector3.up));
            // How tall it stands ready to fight (knees bent, shorter than the T-pose): the player is made the same.
            bandit.StanceHeight = 0f;
            var animation = probe.GetComponent<Animation>();
            AnimationState idle = null;
            if (animation != null) foreach (AnimationState st in animation) if (st.name.EndsWith("Bandit_Idle")) idle = st;
            if (measured && idle != null)
            {
                idle.enabled = true;
                idle.weight = 1f;
                idle.time = 0f;
                animation.Sample();
                foreach (Transform t in probe.GetComponentsInChildren<Transform>())
                    if (t.name.Contains("HeadTop_End"))
                        bandit.StanceHeight = (probe.transform.InverseTransformPoint(t.position).y - low) * scale;
            }
            Object.DestroyImmediate(probe);
            if (bandit.StanceHeight > 1.2f)
            {
                FighterConfig fighter = Step1GreyboxMenu.LoadOrCreate<FighterConfig>("FighterConfig");
                if (!Mathf.Approximately(fighter.StandingHeight, bandit.StanceHeight))
                {
                    fighter.StandingHeight = Mathf.Round(bandit.StanceHeight * 100f) / 100f;
                    EditorUtility.SetDirty(fighter);
                }
            }
            bandit.IdleClip = "Bandit_Idle";
            bandit.WalkClip = "Bandit_Walk";
            bandit.RunClip = "Bandit_Run";
            bandit.AttackClip = "Bandit_Attack";
            bandit.HitClip = "Bandit_Hit";
            bandit.DeathClip = "Bandit_Death";
            EditorUtility.SetDirty(bandit);
        }

        /// <summary>For -batchmode -executeMethod: rebuild the prefab, set the config, render every clip, exit.</summary>
        public static void BuildFromCommandLine()
        {
            GameObject prefab = Build();
            if (prefab != null)
            {
                Fill(Step1GreyboxMenu.LoadOrCreate<BanditConfig>("BanditConfig"));
                AssetDatabase.SaveAssets();
                Preview(prefab);
            }
            EditorApplication.Exit(prefab != null ? 0 : 1);
        }

        /// <summary>Renders four moments of every clip side by side into production/qa/evidence/bandit-model-*.png.</summary>
        private static void Preview(GameObject prefab) => Preview(prefab, "bandit", "Bandit_", null);

        /// <summary>As above for any rigged enemy: files <paramref name="prefix"/>-model-*.png and -hand-*.png.</summary>
        internal static void Preview(GameObject prefab, string prefix, string clipPrefix, System.Func<string, string> key)
        {
            const int Size = 384, Shots = 4;
            string dir = Path.Combine("production", "qa", "evidence");
            Directory.CreateDirectory(dir);
            GameObject probe = Object.Instantiate(prefab);
            float size = ModelFit(probe).size.y;
            Vector3 forward = new Rig(probe, key).Forward();
            var clips = new List<(string name, float length)>();
            foreach (AnimationState state in probe.GetComponent<Animation>()) clips.Add((state.name, state.length));
            Object.DestroyImmediate(probe);

            var camGo = new GameObject("PreviewCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.35f, 0.38f, 0.42f);
            cam.nearClipPlane = size * 0.01f;
            cam.farClipPlane = size * 20f;
            cam.fieldOfView = 35f;
            Vector3 from = (forward + Vector3.Cross(Vector3.up, forward) * 0.6f).normalized;
            camGo.transform.position = new Vector3(0f, size * 0.6f, 0f) + from * size * 3.2f;
            camGo.transform.LookAt(new Vector3(0f, size * 0.5f, 0f));
            var lightGo = new GameObject("PreviewLight");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 3f;
            lightGo.transform.rotation = Quaternion.LookRotation(-from + new Vector3(0.3f, -0.5f, 0.2f));

            var rt = new RenderTexture(Size, Size, 24);
            cam.targetTexture = rt;
            var sheet = new Texture2D(Size * Shots, Size, TextureFormat.RGB24, false);
            var hands = new Texture2D(Size * Shots, Size, TextureFormat.RGB24, false);
            Vector3 wholeBody = camGo.transform.position;
            Quaternion wholeBodyTurn = camGo.transform.rotation;
            for (int warm = 0; warm < 8; warm++) cam.Render();   // lets the exposure settle
            foreach ((string name, float length) in clips)
            {
                for (int i = 0; i < Shots; i++)
                {
                    // A fresh copy per shot: a skinned mesh is only posed once a frame in batch mode.
                    GameObject model = Object.Instantiate(prefab);
                    var animation = model.GetComponent<Animation>();
                    AnimationState state = animation[name];
                    state.enabled = true;
                    state.weight = 1f;
                    state.wrapMode = WrapMode.ClampForever;
                    state.time = length * i / (Shots - 1);
                    animation.Sample();
                    camGo.transform.SetPositionAndRotation(wholeBody, wholeBodyTurn);
                    cam.Render();
                    RenderTexture.active = rt;
                    sheet.ReadPixels(new Rect(0, 0, Size, Size), Size * i, 0);

                    // Close-up of the sword hand, to check the grip sits in the fist.
                    Vector3 hand = new Rig(model, key).Bones["RightHand"].position;
                    camGo.transform.position = hand + from * size * 0.45f + Vector3.up * size * 0.05f;
                    camGo.transform.LookAt(hand);
                    cam.Render();
                    hands.ReadPixels(new Rect(0, 0, Size, Size), Size * i, 0);
                    Object.DestroyImmediate(model);
                }
                sheet.Apply();
                hands.Apply();
                string clipName = name.Replace(clipPrefix, "").ToLowerInvariant();
                File.WriteAllBytes(Path.Combine(dir, prefix + "-model-" + clipName + ".png"), sheet.EncodeToPNG());
                File.WriteAllBytes(Path.Combine(dir, prefix + "-hand-" + clipName + ".png"), hands.EncodeToPNG());
            }
            camGo.transform.SetPositionAndRotation(wholeBody, wholeBodyTurn);
            Object.DestroyImmediate(hands);
            RenderTexture.active = null;
            Object.DestroyImmediate(camGo);
            Object.DestroyImmediate(lightGo);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(sheet);
        }
    }
}
