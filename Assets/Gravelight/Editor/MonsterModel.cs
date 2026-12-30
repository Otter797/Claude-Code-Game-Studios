using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Gravelight.Config;
using Gravelight.Game;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Gives the skeleton, the Grave Knight, the ghoul and the cultist real bodies: three rigged
    /// models by bumstrum (see CREDITS.md) that share one skeleton layout, each given the bandit's six
    /// Mixamo clips through <see cref="BanditModel"/>'s retargeting, with a weapon in the right hand
    /// and a shield on the left where the enemy blocks. Missing model files leave the greybox shapes.
    /// </summary>
    internal static class MonsterModel
    {
        private const string Models = "Assets/Gravelight/Models/";
        private const string Prefabs = "Assets/Gravelight/Prefabs/Enemies/";
        private const string BodyPrefix = "Body_";
        // Fraction of body height from the wrist to the middle of the palm, and of a weapon's length to its grip.
        private const float PalmFromWrist = 0.05f, GripAlongWeapon = 0.12f;

        private sealed class Spec
        {
            public string Name, ModelPath, Weapon, Shield;
            public float Height, WeaponLength, ShieldHeight;
            /// <summary>
            /// Where the arm lies on the back of its shield: so far above the shield's middle, as a share of its length.
            /// A kite shield's straps are high up, so it covers from chin to knee. 0 = its middle, where a round one's grip is.
            /// </summary>
            public float ShieldArm;
            /// <summary>A second weapon for the left hand (the thief's other knife). Null = none.</summary>
            public string LeftWeapon;
            /// <summary>Turns the model's bone names into Mixamo's.</summary>
            public System.Func<string, string> Key = BumstrumKey;
            /// <summary>Clips as (file, clip name, fallback file): a file not in the project yet uses the fallback. Null = the bandit's six.</summary>
            public (string file, string clip, string fallback)[] Clips;
            /// <summary>Sets up the model's import and material before it is built. Null = as imported.</summary>
            public System.Action<string> Prepare;
            /// <summary>Finds which end of the weapon is the handle (by its crossguard) instead of trusting the file's direction.</summary>
            public bool FindHandle;
            /// <summary>
            /// Closes the weapon hand into a fist from the model's own finger bones and puts the grip inside it
            /// (<see cref="Key"/> must name the fingers). Off, the weapon sits at the middle of the open hand.
            /// </summary>
            public bool Fists;
            /// <summary>With <see cref="Fists"/>: the left hand closes too (on a shield's grip).</summary>
            public bool LeftFist;
            /// <summary>How far the fingers close, as a share of the bandit's fist (bony fingers need less).</summary>
            public float FistCurl = 1f;
            /// <summary>
            /// Without <see cref="Fists"/>: wraps the thumbs of the closed hands over their fingers. The clips leave
            /// them to stick out of the fist on a body that stands with its arms down (the thief's).
            /// </summary>
            public bool Thumbs;
            /// <summary>Parts of the model to leave out, by renderer name (a sheathed sword on the hip of a body that holds another).</summary>
            public string Remove;
        }

        // The skeleton lord's own sword, sheathed on its hip: left out, since it holds another (the scabbard stays).
        private const string HipSword = "^sword_";

        private static readonly Spec Skeleton = new Spec
        {
            Name = "Skeleton", ModelPath = Models + "Enemies/SkeletonLord/SkeletonLord.glb", Height = 1.8f,
            Weapon = Models + "Decor/short_sword.glb", WeaponLength = 0.42f, Shield = Models + "Decor/round_shield.glb", ShieldHeight = 0.36f,
            Key = BumstrumHandsKey, Fists = true, LeftFist = true, Remove = HipSword,
        };
        private static readonly Spec Knight = new Spec
        {
            Name = "GraveKnight", ModelPath = Models + "Enemies/SkeletonLord/SkeletonLord.glb", Height = 1.8f,
            Weapon = Models + "Longsword/Longsword.glb", WeaponLength = 0.6f, Shield = Models + "KiteShield/KiteShield.glb", ShieldHeight = 0.5f, ShieldArm = 0.23f,
            Key = BumstrumHandsKey, Fists = true, LeftFist = true, Remove = HipSword,
        };
        private static readonly Spec Ghoul = new Spec { Name = "Ghoul", ModelPath = Models + "Enemies/Ghoul/Ghoul.glb", Height = 1.75f };
        private static readonly Spec Cultist = new Spec
        {
            Name = "Cultist", ModelPath = Models + "Enemies/Cultist/Cultist.glb", Height = 1.8f,
            Weapon = Models + "Decor/ritual_dagger.glb", WeaponLength = 0.2f,
            Key = BumstrumRightHandKey, Fists = true,
        };

        private const string ThiefFolder = Models + "Enemies/Thief/";
        // Poly Haven's Ornate Medieval Dagger (CC0, see CREDITS.md): about 37 cm, a real fighting dagger.
        private const string Dagger = Models + "DecorPH/ornate_medieval_dagger/ornate_medieval_dagger_2k.gltf";
        private const string Sword = BanditModel.AnimationFolder;
        /// <summary>
        /// The thief (the designer's own model, kept out of the public repo): a knife in each hand and
        /// Mixamo knife clips from Thief/Animations. Until those are downloaded the bandit's sword clips
        /// stand in, so the build works either way.
        /// </summary>
        private static readonly Spec Thief = new Spec
        {
            Name = "Thief", ModelPath = ThiefFolder + "Thief.fbx", Height = 1.78f, Key = PlainMixamoKey,
            Weapon = Dagger, LeftWeapon = Dagger, WeaponLength = 0.21f, FindHandle = true,
            // Not Fists: that seats each grip along the knuckles, as a sword is held, and the stabs then led
            // with the fist, the blade pointing up (tried 2026-12-25). The thumbs alone are wrapped over the fingers.
            Thumbs = true,
            Clips = new[]
            {
                (ThiefFolder + "Animations/KnifeIdle.fbx", "Thief_Idle", Sword + "SwordAndShieldIdle.fbx"),
                (Sword + "SwordAndShieldWalk.fbx", "Thief_Walk", null),
                (Sword + "SwordAndShieldRun.fbx", "Thief_Run", null),
                (ThiefFolder + "Animations/StabbingRearFore.fbx", "Thief_Attack", Sword + "SwordAndShieldSlash.fbx"),
                (ThiefFolder + "Animations/StabbingRearFore.fbx", "Thief_Stab", Sword + "SwordAndShieldSlash.fbx"),
                (ThiefFolder + "Animations/StabbingRearReverse.fbx", "Thief_StabReverse", Sword + "SwordAndShieldSlash.fbx"),
                (ThiefFolder + "Animations/StabbingLeadFore.fbx", "Thief_StabLead", Sword + "SwordAndShieldSlash.fbx"),
                (ThiefFolder + "Animations/DoubleDaggerStab.fbx", "Thief_TwinStab", Sword + "SwordAndShieldSlash.fbx"),
                (Sword + "SwordAndShieldImpact.fbx", "Thief_Hit", null),
                (Sword + "SwordAndShieldDeath.fbx", "Thief_Death", null),
            },
            Prepare = ThiefImport.Prepare,
        };

        private static readonly HashSet<string> MixamoBones = new HashSet<string>
        {
            "Hips", "Spine", "Spine1", "Spine2", "Neck", "Head", "HeadTop_End",
            "LeftShoulder", "LeftArm", "LeftForeArm", "LeftHand", "RightShoulder", "RightArm", "RightForeArm", "RightHand",
            "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToeBase", "RightUpLeg", "RightLeg", "RightFoot", "RightToeBase",
        };

        /// <summary>
        /// Mixamo bone names with or without the "mixamorig:" prefix ("LeftForeArm", "mixamorig:LeftForeArm").
        /// Fingers are included so the knife hand closes; anything else gives null.
        /// </summary>
        internal static string PlainMixamoKey(string name)
        {
            if (name == null) return null;
            string bare = BanditModel.Rig.MixamoKey(name) ?? Regex.Replace(name.Substring(name.LastIndexOf(':') + 1), @"(\.\d+|_\d+)$", "");
            if (MixamoBones.Contains(bare)) return bare;
            return Regex.IsMatch(bare, @"^(Left|Right)Hand(Thumb|Index|Middle|Ring|Pinky)[1-4]$") ? bare : null;
        }

        /// <summary>
        /// The bumstrum skeleton's bone names in Mixamo's terms: "L_elbow_016" is "LeftForeArm". Bones with
        /// no Mixamo match (fingers, cloth, eyes) give null and keep their bind pose.
        /// </summary>
        internal static string BumstrumKey(string name)
        {
            if (name == null) return null;
            Match m = Regex.Match(name, @"^(?:(L|R)_)?(hips|spine|chest|neck|head|shoulder|arm|elbow|wrist|leg|knee|ankle|foot)_\d+$");
            if (!m.Success) return null;
            string side = m.Groups[1].Value == "L" ? "Left" : m.Groups[1].Value == "R" ? "Right" : "";
            switch (m.Groups[2].Value)
            {
                case "hips": return side == "" ? "Hips" : null;
                case "spine": return side == "" ? "Spine" : null;
                case "chest": return side == "" ? "Spine2" : null;
                case "neck": return side == "" ? "Neck" : null;
                case "head": return side == "" ? "Head" : null;
            }
            if (side == "") return null;
            switch (m.Groups[2].Value)
            {
                case "shoulder": return side + "Shoulder";
                case "arm": return side + "Arm";
                case "elbow": return side + "ForeArm";
                case "wrist": return side + "Hand";
                case "leg": return side + "UpLeg";
                case "knee": return side + "Leg";
                case "ankle": return side + "Foot";
                case "foot": return side + "ToeBase";
            }
            return null;
        }

        /// <summary>
        /// As <see cref="BumstrumKey"/>, with both hands' finger bones: "R_point2_069" is "RightHandIndex2"
        /// (bone 1 is the knuckle, 4 the tip). For bodies whose hands close on a weapon and a shield.
        /// </summary>
        internal static string BumstrumHandsKey(string name) => BumstrumKey(name) ?? BumstrumFinger(name, true);

        /// <summary>As <see cref="BumstrumHandsKey"/>, the right hand only: the left keeps its modelled pose.</summary>
        internal static string BumstrumRightHandKey(string name) => BumstrumKey(name) ?? BumstrumFinger(name, false);

        private static string BumstrumFinger(string name, bool leftToo)
        {
            if (name == null) return null;
            Match m = Regex.Match(name, @"^(L|R)_(thumb|point|middle|ring|pink)([1-4])_\d+$");
            if (!m.Success || (!leftToo && m.Groups[1].Value == "L")) return null;
            string finger = m.Groups[2].Value == "thumb" ? "Thumb" : m.Groups[2].Value == "point" ? "Index" : m.Groups[2].Value == "middle" ? "Middle"
                : m.Groups[2].Value == "ring" ? "Ring" : "Pinky";
            return (m.Groups[1].Value == "L" ? "Left" : "Right") + "Hand" + finger + m.Groups[3].Value;
        }

        /// <summary>Builds every monster prefab (when its model is in the project) and points the roster's configs at them.</summary>
        public static void Fill(EnemyRoster roster)
        {
            if (roster == null) return;
            Give(roster.For(EnemyKind.Skeleton), Skeleton);
            Give(roster.For(EnemyKind.GraveKnight), Knight);
            Give(roster.For(EnemyKind.Ghoul), Ghoul);
            Give(roster.For(EnemyKind.Cultist), Cultist);
            Give(roster.For(EnemyKind.Thief), Thief);
        }

        private static void Give(BanditConfig config, Spec spec)
        {
            if (config == null) return;
            string prefabPath = Prefabs + spec.Name + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) prefab = Build(spec);
            if (prefab == null) return;
            FitConfig(config, prefab, spec);
        }

        /// <summary>Builds one monster's clips and prefab. Null when its model file is missing.</summary>
        private static GameObject Build(Spec spec)
        {
            if (!File.Exists(spec.ModelPath)) return null;
            spec.Prepare?.Invoke(spec.ModelPath);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(spec.ModelPath);
            if (source == null) return null;

            GameObject body = Object.Instantiate(source);
            body.name = spec.Name;
            body.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (Animation a in body.GetComponentsInChildren<Animation>(true)) Object.DestroyImmediate(a);
            foreach (Animator a in body.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
            if (!string.IsNullOrEmpty(spec.Remove))
                foreach (Renderer r in body.GetComponentsInChildren<Renderer>(true))
                    if (Regex.IsMatch(r.name, spec.Remove, RegexOptions.IgnoreCase)) Object.DestroyImmediate(r.gameObject);
            var rig = new BanditModel.Rig(body, spec.Key);
            // Some files are saved lying down (the cultist is Z-up): stand the body so hips-to-head is up.
            if (rig.Rest.ContainsKey("Hips") && rig.Rest.ContainsKey("Head"))
            {
                Vector3 up = rig.Position("Head") - rig.Position("Hips");
                if (Vector3.Angle(up, Vector3.up) > 30f)
                {
                    body.transform.rotation = Quaternion.FromToRotation(up, Vector3.up);
                    var stood = new GameObject(spec.Name);
                    body.transform.SetParent(stood.transform, true);
                    body.name = "Model";
                    body = stood;
                    rig = new BanditModel.Rig(body, spec.Key);
                }
            }
            if (!rig.Bones.ContainsKey("Hips") || !rig.Bones.ContainsKey("RightHand") || !rig.Bones.ContainsKey("LeftArm"))
            {
                Debug.LogError($"[Gravelight] {spec.Name} model: no recognisable skeleton in {spec.ModelPath}");
                Object.DestroyImmediate(body);
                return null;
            }
            foreach (string key in rig.Bones.Keys) rig.Bones[key].localRotation = rig.Local(key);
            var report = new System.Text.StringBuilder();
            report.AppendLine($"[Gravelight] {spec.Name} model built:");
            foreach (string k in new[] { "Hips", "Head", "LeftHand", "RightHand", "LeftFoot" })
                if (rig.Rest.ContainsKey(k)) report.AppendLine($"   rest {k} {rig.Position(k)}, node {rig.Bones[k].position}");
            foreach (SkinnedMeshRenderer smr in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.name = BodyPrefix + smr.name;
                FixBounds(smr, report);
            }

            var animation = body.AddComponent<Animation>();
            animation.playAutomatically = false;
            string clipFolder = Path.GetDirectoryName(spec.ModelPath).Replace('\\', '/') + "/Clips/";
            var clips = spec.Clips ?? BanditModel.Clips.Select(c => (BanditModel.AnimationFolder + c.file + ".fbx", c.clip.Replace("Bandit_", spec.Name + "_"), (string)null)).ToArray();
            // A second weapon needs its hand closed on it as well. The retarget closes the right hand of every
            // rig that has finger bones, whatever the spec says, so a body without Fists (the thief's) gets its
            // left closed the same way: its second dagger lay on an open palm (audit of 2026-12-25).
            bool leftFist = spec.Fists ? spec.LeftFist : spec.LeftWeapon != null;
            foreach ((string file, string name, string fallback) in clips)
            {
                string from = File.Exists(file) || fallback == null ? file : fallback;
                if (from != file) report.AppendLine($"   {name}: {Path.GetFileName(file)} not downloaded yet, using {Path.GetFileName(fallback)}");
                AnimationClip c = BanditModel.Retarget(from, name, body, rig, clipFolder, report, true, spec.Fists, leftFist, spec.FistCurl, spec.Thumbs);
                if (c == null) continue;
                animation.AddClip(c, c.name);
                if (animation.clip == null) animation.clip = c;
            }

            float height = Gravelight.Game.ModelFit.LocalBounds(body.transform, body, BodyPrefix).size.y;
            if (spec.Weapon != null)
                Hold(body, rig, "RightHand", "RightForeArm", spec.Weapon, height * spec.WeaponLength, height, false, report, findHandle: true,
                    fist: spec.Fists ? "Right" : null, fistCurl: spec.FistCurl);
            if (spec.LeftWeapon != null)
                Hold(body, rig, "LeftHand", "LeftForeArm", spec.LeftWeapon, height * spec.WeaponLength, height, false, report, findHandle: true,
                    fist: spec.Fists && spec.LeftFist ? "Left" : null, fistCurl: spec.FistCurl);
            if (spec.Shield != null) Hold(body, rig, "LeftHand", "LeftForeArm", spec.Shield, height * spec.ShieldHeight, height, true, report, spec.ShieldArm);

            Directory.CreateDirectory(Prefabs);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(body, Prefabs + spec.Name + ".prefab");
            Object.DestroyImmediate(body);
            AssetDatabase.SaveAssets();
            Debug.Log(report.ToString());
            return prefab;
        }

        /// <summary>
        /// Resets a skinned body's culling bounds from its real vertices when the file's are far off.
        /// A Blender FBX (the thief) gives every bone a x100 scale, so its stored bounds, which are in
        /// the root bone's space, come out 100 times too big: everything sized from them (the camera,
        /// the hand weapons, the in-game fit) shrank the body to a speck.
        /// </summary>
        private static void FixBounds(SkinnedMeshRenderer smr, System.Text.StringBuilder report)
        {
            Transform root = smr.rootBone != null ? smr.rootBone : smr.transform;
            var baked = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            smr.BakeMesh(baked, true);   // as FitConfig: the vertices come back unscaled here, so the full transform is applied
            Vector3[] verts = baked.vertices;
            Object.DestroyImmediate(baked);
            if (verts.Length == 0) return;
            var real = new Bounds(root.InverseTransformPoint(smr.transform.TransformPoint(verts[0])), Vector3.zero);
            foreach (Vector3 v in verts) real.Encapsulate(root.InverseTransformPoint(smr.transform.TransformPoint(v)));
            float stored = smr.localBounds.size.magnitude, actual = real.size.magnitude;
            if (actual <= 0f || (stored < actual * 2f && stored > actual * 0.5f)) return;
            real.Expand(real.size * 0.1f);   // room for the limbs to swing
            smr.localBounds = real;
            report.AppendLine($"   {smr.name}: culling bounds were {stored / actual:0.#} times the body, reset from its {verts.Length} vertices");
        }

        /// <summary>
        /// Puts a weapon or shield in a hand, in the T-pose: a weapon's grip in the palm with the blade
        /// pointing the way the body faces, a shield's face outward from the forearm.
        /// </summary>
        /// <param name="fist">"Right" or "Left" when that hand closes into a fist (<see cref="Spec.Fists"/>): the grip goes inside it. Null = the open hand.</param>
        private static void Hold(GameObject body, BanditModel.Rig rig, string hand, string forearm, string modelPath, float size, float height, bool shield,
            System.Text.StringBuilder report, float shieldArm = 0f, bool findHandle = false, string fist = null, float fistCurl = 1f)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model == null) { report.AppendLine($"   {Path.GetFileName(modelPath)}: MISSING"); return; }
            // Where the hand really is: the rest pose may have been turned to the clips' T-pose for
            // retargeting (an A-posed model like the thief's, 41 degrees), but the bones have not moved.
            Vector3 wrist = rig.Bones[hand].position, elbow = rig.Bones[forearm].position;
            Vector3 along = (wrist - elbow).normalized;   // out along the arm
            Vector3 forward = rig.Forward();
            var holder = new GameObject(shield ? "Shield" : "Weapon").transform;
            if (shield)
            {
                // Strapped across the forearm: its centre on the arm, its face out from the back of the
                // forearm (up in the T-pose, out to the side when the arm hangs, forward when it guards).
                // Playtest 2026-12-13: the old fit stood the shield's bottom edge on the arm and faced it
                // along the arm, so shields floated beside the shoulder.
                Vector3 outward = Vector3.ProjectOnPlane(Vector3.up, along).normalized;
                holder.SetPositionAndRotation(Vector3.Lerp(elbow, wrist, 0.55f), Quaternion.LookRotation(outward, along));
                Strap(model, holder, size, height, shieldArm, report);
            }
            else
            {
                // The grip goes where the hand's own mesh is: rigs without finger bones (the skeleton's,
                // the cultist's) bend their hands, so a fixed distance along the forearm put the weapon
                // past the fingertips (playtest 2026-12-14).
                Vector3 palm = HandCentre(body, rig.Bones[hand]) ?? wrist + along * height * PalmFromWrist;
                Quaternion turn = Quaternion.LookRotation(forward, Vector3.up);
                // A hand that closes (see BanditModel.FistPose) holds the grip inside its fingers: the handle
                // runs through the fist from the little finger out past the index, the blade's edges in line
                // with the knuckles. Measured on the bones as they stand, since the holder goes on the hand.
                bool inFist = false;
                System.Func<string, Vector3?> posed = BanditModel.AsPosed(rig);
                if (fist != null && BanditModel.HandFrame(posed, fist, out _, out Vector3 fingers, out Vector3 across, out Vector3 palmSide)
                    && BanditModel.FistHole(posed, fist, fingers, palmSide, out _, fistCurl) is Vector3 hole)
                {
                    palm = hole;
                    turn = Quaternion.LookRotation(across, -palmSide);
                    inFist = true;
                }
                report.AppendLine($"   {hand}: grip {Vector3.Distance(palm, wrist) / height:0.000} body heights from the wrist{(inFist ? ", inside the fist" : "")}");
                holder.SetPositionAndRotation(palm, turn);
                GameObject blade = Object.Instantiate(model, holder);
                blade.name = "BladeModel";
                foreach (Animation a in blade.GetComponentsInChildren<Animation>(true)) Object.DestroyImmediate(a);
                // A drawn blade leaves its sheath behind (Poly Haven's dagger comes with its scabbard).
                foreach (Transform part in blade.GetComponentsInChildren<Transform>(true))
                    if (part != null && part != blade.transform && Regex.IsMatch(part.name, "scabbard|sheath", RegexOptions.IgnoreCase))
                        Object.DestroyImmediate(part.gameObject);
                // Lay the weapon's length along the holder's forward. The length is the main direction
                // of its vertices, not the longest side of a box: the skeleton's short sword is saved
                // at a slant, and a box put its handle above the fist (playtest 2026-12-14).
                Vector3 length = LengthAxis(holder, blade);
                blade.transform.localRotation = Quaternion.FromToRotation(length, Vector3.forward) * blade.transform.localRotation;
                Bounds b = VertexBounds(holder, blade);
                // The guard (the wide way across) upright, so the edges cut up and down; in a fist it lies
                // along the knuckles' line (the holder's X), as a hand holds a sword.
                if (inFist ? b.size.y > b.size.x : b.size.x > b.size.y)
                {
                    blade.transform.localRotation = Quaternion.AngleAxis(90f, Vector3.forward) * blade.transform.localRotation;
                    b = VertexBounds(holder, blade);
                }
                blade.transform.localScale *= size / Mathf.Max(b.size.z, 0.0001f);
                b = VertexBounds(holder, blade);
                float grip = b.min.z + b.size.z * GripAlongWeapon;
                if (findHandle && Crossguard(holder, blade, b) is float guard)
                {
                    // The handle is the short side of the guard: turn it to the hand (-Z) if it was saved the other way.
                    if (guard > b.center.z)
                    {
                        blade.transform.localRotation = Quaternion.AngleAxis(180f, Vector3.up) * blade.transform.localRotation;
                        b = VertexBounds(holder, blade);
                        guard = Crossguard(holder, blade, b) ?? b.min.z;
                    }
                    grip = (b.min.z + guard) * 0.5f;   // the fist closes on the middle of the handle
                    report.AppendLine($"   {hand}: guard {(guard - b.min.z) / b.size.z:0.00} of the way up the weapon, fist on the handle below it");
                }
                blade.transform.localPosition -= new Vector3(b.center.x, b.center.y, grip);
            }
            holder.SetParent(rig.Bones[hand], true);
            report.AppendLine($"   {holder.name}: {Path.GetFileName(modelPath)}, {size / height:0.00} of body height");
        }

        /// <summary>
        /// The direction a weapon's vertices spread furthest along, in <paramref name="space"/>'s axes
        /// (the main axis of their spread). Falls back to the box's longest side without a mesh.
        /// </summary>
        private static Vector3 LengthAxis(Transform space, GameObject model)
        {
            var points = new List<Vector3>();
            foreach (MeshFilter mf in model.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                Matrix4x4 m = space.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                foreach (Vector3 v in mf.sharedMesh.vertices) points.Add(m.MultiplyPoint3x4(v));
            }
            Bounds box = VertexBounds(space, model);
            Vector3 longest = box.size.x >= box.size.y && box.size.x >= box.size.z ? Vector3.right
                : box.size.y >= box.size.z ? Vector3.up : Vector3.forward;
            if (points.Count < 4) return longest;
            Vector3 mean = Vector3.zero;
            foreach (Vector3 p in points) mean += p;
            mean /= points.Count;
            float xx = 0, xy = 0, xz = 0, yy = 0, yz = 0, zz = 0;
            foreach (Vector3 p in points)
            {
                Vector3 d = p - mean;
                xx += d.x * d.x; xy += d.x * d.y; xz += d.x * d.z; yy += d.y * d.y; yz += d.y * d.z; zz += d.z * d.z;
            }
            Vector3 axis = longest;   // power iteration on the spread
            for (int i = 0; i < 64; i++)
            {
                var next = new Vector3(xx * axis.x + xy * axis.y + xz * axis.z, xy * axis.x + yy * axis.y + yz * axis.z, xz * axis.x + yz * axis.y + zz * axis.z);
                if (next.sqrMagnitude < 1e-12f) return longest;
                axis = next.normalized;
            }
            return Vector3.Dot(axis, longest) < 0f ? -axis : axis;
        }

        /// <summary>
        /// The middle of the part of the mesh a hand bone (and its finger bones) moves, as posed now:
        /// where a fist would close. Null when no vertex follows the hand.
        /// </summary>
        private static Vector3? HandCentre(GameObject body, Transform hand)
        {
            Vector3 sum = Vector3.zero;
            int count = 0;
            foreach (SkinnedMeshRenderer smr in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null) continue;
                Transform[] bones = smr.bones;
                var follows = new bool[bones.Length];
                for (int i = 0; i < bones.Length; i++) follows[i] = bones[i] != null && bones[i].IsChildOf(hand);
                BoneWeight[] weights = smr.sharedMesh.boneWeights;
                if (weights.Length == 0) continue;
                var baked = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                smr.BakeMesh(baked, true);
                Vector3[] v = baked.vertices;
                for (int i = 0; i < v.Length && i < weights.Length; i++)
                {
                    BoneWeight w = weights[i];
                    float onHand = (follows[w.boneIndex0] ? w.weight0 : 0f) + (follows[w.boneIndex1] ? w.weight1 : 0f)
                        + (follows[w.boneIndex2] ? w.weight2 : 0f) + (follows[w.boneIndex3] ? w.weight3 : 0f);
                    if (onHand < 0.6f) continue;
                    sum += smr.transform.TransformPoint(v[i]);
                    count++;
                }
                Object.DestroyImmediate(baked);
            }
            return count > 20 ? sum / count : (Vector3?)null;
        }

        /// <summary>
        /// Puts a shield model on <paramref name="holder"/> (Z = out from the arm, Y = along the forearm
        /// toward the hand).
        /// </summary>
        private static void Strap(GameObject model, Transform holder, float size, float height, float arm, System.Text.StringBuilder report)
        {
            GameObject s = Object.Instantiate(model, holder);
            s.name = "ShieldModel";
            foreach (Animation a in s.GetComponentsInChildren<Animation>(true)) Object.DestroyImmediate(a);
            FitShield(s, holder, size, height, arm, report);
        }

        /// <summary>
        /// Turns, sizes and sets a shield on its <paramref name="holder"/>: its thinnest side becomes its face, the side it
        /// bulges to faces out, a long shield's narrow end hangs down from the arm, and it is sized so its longest side is
        /// <paramref name="size"/>. The arm lies on its back, <paramref name="arm"/> of its length above its middle.
        /// </summary>
        private static void FitShield(GameObject s, Transform holder, float size, float height, float arm, System.Text.StringBuilder report)
        {
            s.transform.localScale = Vector3.one;
            s.transform.localPosition = Vector3.zero;
            s.transform.localRotation = Quaternion.identity;
            // 1. The thinnest side onto Z.
            Bounds b = VertexBounds(holder, s);
            if (b.size.x <= b.size.y && b.size.x <= b.size.z) s.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            else if (b.size.y <= b.size.z) s.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            // 2. The long side of the face across the forearm (X): a kite shield hangs point-down from a
            //    forearm held across the body.
            b = VertexBounds(holder, s);
            if (b.size.y > b.size.x * 1.1f) s.transform.localRotation = Quaternion.Euler(0f, 0f, 90f) * s.transform.localRotation;
            // 3. Size by its longest side.
            b = VertexBounds(holder, s);
            s.transform.localScale *= size / Mathf.Max(Mathf.Max(b.size.x, b.size.y), 0.0001f);
            // 4. Its front out (+Z): the rim sits at the back, so the face bulges away from the rim's depth.
            if (ShieldShape(holder, s, out float rimDepth, out float centreDepth, out float topWidth, out float bottomWidth))
            {
                if (centreDepth < rimDepth) s.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * s.transform.localRotation;
                // Its narrow end to +X, which is down when the left forearm guards across the body.
                b = VertexBounds(holder, s);
                if (b.size.x > b.size.y * 1.15f && ShieldShape(holder, s, out _, out _, out float rightWidth, out float leftWidth, acrossX: true) && rightWidth > leftWidth)
                    s.transform.localRotation = Quaternion.Euler(0f, 0f, 180f) * s.transform.localRotation;
            }
            // 5. The arm where its straps are, its boards just clear of the forearm and the fist.
            b = VertexBounds(holder, s);
            s.transform.localPosition -= new Vector3(b.center.x - arm * b.size.x, b.center.y, 0f);
            s.transform.localPosition -= Vector3.forward * ((Boards(holder, s) ?? b.min.z) - height * 0.035f);
            report.AppendLine($"   Shield strapped: {b.size.x / height:0.00} x {b.size.y / height:0.00} of body height, {b.size.z / height:0.000} thick");
        }

        /// <summary>
        /// The box around a model's mesh vertices in <paramref name="space"/>'s axes. Unlike renderer
        /// bounds (world-aligned boxes) it stays tight when the space is turned, as a forearm is.
        /// </summary>
        private static Bounds VertexBounds(Transform space, GameObject model)
        {
            bool any = false;
            var b = new Bounds();
            foreach (MeshFilter mf in model.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                Matrix4x4 m = space.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                foreach (Vector3 v in mf.sharedMesh.vertices)
                {
                    Vector3 p = m.MultiplyPoint3x4(v);
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                    else b.Encapsulate(p);
                }
            }
            return any ? b : Gravelight.Game.ModelFit.LocalBounds(space, model);
        }

        /// <summary>
        /// A shield's shape on the holder: the mean depth (Z) of its rim (outer fifth by distance from
        /// the centre) and of its middle, and the width of its top (+Y) and bottom quarters (with
        /// <paramref name="acrossX"/>, of its +X and -X quarters). False without a readable mesh.
        /// The depths are told by how much surface lies there, not by how many vertices: the straps and studs behind a kite
        /// shield have ten times those of its boards, and the grave knight wore it inside out (playtest 2026-12-29).
        /// </summary>
        private static bool ShieldShape(Transform holder, GameObject shield, out float rimDepth, out float centreDepth, out float topWidth, out float bottomWidth, bool acrossX = false)
        {
            rimDepth = centreDepth = topWidth = bottomWidth = 0f;
            var points = new List<Vector3>();
            var surface = new List<(Vector3 at, float size)>();
            foreach ((Vector3[] at, int[] corners) in Parts(holder, shield))
            {
                if (acrossX)
                    for (int i = 0; i < at.Length; i++) at[i] = new Vector3(at[i].y, at[i].x, at[i].z);   // swap so "top" reads +X
                points.AddRange(at);
                for (int i = 0; i < corners.Length; i += 3)
                {
                    Vector3 a = at[corners[i]], u = at[corners[i + 1]], v = at[corners[i + 2]];
                    surface.Add(((a + u + v) / 3f, Vector3.Cross(u - a, v - a).magnitude));
                }
            }
            if (points.Count < 8) return false;
            Bounds b = new Bounds(points[0], Vector3.zero);
            foreach (Vector3 p in points) b.Encapsulate(p);
            float far = 0f;
            foreach (Vector3 p in points) far = Mathf.Max(far, new Vector2((p.x - b.center.x) / b.extents.x, (p.y - b.center.y) / Mathf.Max(b.extents.y, 1e-6f)).magnitude);
            float rimSum = 0f, midSum = 0f, rim = 0f, mid = 0f;
            foreach ((Vector3 p, float piece) in surface)
            {
                float r = new Vector2((p.x - b.center.x) / Mathf.Max(b.extents.x, 1e-6f), (p.y - b.center.y) / Mathf.Max(b.extents.y, 1e-6f)).magnitude / Mathf.Max(far, 1e-6f);
                if (r > 0.8f) { rimSum += p.z * piece; rim += piece; }
                else if (r < 0.3f) { midSum += p.z * piece; mid += piece; }
            }
            float topMin = float.MaxValue, topMax = float.MinValue, botMin = float.MaxValue, botMax = float.MinValue;
            foreach (Vector3 p in points)
            {
                if (p.y > b.max.y - b.size.y * 0.25f) { topMin = Mathf.Min(topMin, p.x); topMax = Mathf.Max(topMax, p.x); }
                if (p.y < b.min.y + b.size.y * 0.25f) { botMin = Mathf.Min(botMin, p.x); botMax = Mathf.Max(botMax, p.x); }
            }
            if (rim <= 0f || mid <= 0f) return false;
            rimDepth = rimSum / rim;
            centreDepth = midSum / mid;
            topWidth = topMax - topMin;
            bottomWidth = botMax - botMin;
            return true;
        }

        /// <summary>
        /// How far out (Z on the holder) the boards of a shield begin along the arm on its back (X = 0, all the way along Y).
        /// They are its largest part: straps and grip stand out behind them. Null without a readable mesh there.
        /// </summary>
        private static float? Boards(Transform holder, GameObject shield)
        {
            const int Steps = 40;
            float most = 0f;
            (Vector3[] at, int[] corners) boards = default;
            foreach ((Vector3[] at, int[] corners) in Parts(holder, shield))
            {
                float size = 0f;
                for (int i = 0; i < corners.Length; i += 3)
                    size += Vector3.Cross(at[corners[i + 1]] - at[corners[i]], at[corners[i + 2]] - at[corners[i]]).magnitude;
                if (size > most) (most, boards) = (size, (at, corners));
            }
            if (most <= 0f) return null;
            float low = float.MaxValue, high = float.MinValue;
            foreach (Vector3 p in boards.at) (low, high) = (Mathf.Min(low, p.y), Mathf.Max(high, p.y));
            float? nearest = null;
            for (int step = 0; step <= Steps; step++)
            {
                float y = Mathf.Lerp(low, high, step / (float)Steps);
                for (int i = 0; i < boards.corners.Length; i += 3)
                {
                    Vector3 a = boards.at[boards.corners[i]], u = boards.at[boards.corners[i + 1]] - a, v = boards.at[boards.corners[i + 2]] - a;
                    float d = u.x * v.y - v.x * u.y;
                    if (Mathf.Abs(d) < 1e-9f) continue;
                    float p = (v.x * (a.y - y) - a.x * v.y) / d, q = (a.x * u.y - u.x * (a.y - y)) / d;
                    if (p < 0f || q < 0f || p + q > 1f) continue;
                    float z = a.z + u.z * p + v.z * q;
                    if (nearest == null || z < nearest) nearest = z;
                }
            }
            return nearest;
        }

        /// <summary>The meshes of a model: where their vertices are on <paramref name="holder"/>, and their triangles.</summary>
        private static IEnumerable<(Vector3[] at, int[] corners)> Parts(Transform holder, GameObject model)
        {
            foreach (MeshFilter mf in model.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                Matrix4x4 m = holder.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                yield return (mf.sharedMesh.vertices.Select(v => m.MultiplyPoint3x4(v)).ToArray(), mf.sharedMesh.triangles);
            }
        }

        /// <summary>
        /// Where along a weapon laid on the holder's Z its crossguard is: the widest slice across it.
        /// A dagger's blade runs from the guard to the narrow tip, its handle from the guard to the pommel,
        /// so the guard sits nearer the handle end. Null when the weapon has no readable mesh.
        /// </summary>
        private static float? Crossguard(Transform holder, GameObject weapon, Bounds b)
        {
            const int Slices = 24;
            var minX = new float[Slices]; var maxX = new float[Slices]; var minY = new float[Slices]; var maxY = new float[Slices];
            for (int i = 0; i < Slices; i++) { minX[i] = minY[i] = float.MaxValue; maxX[i] = maxY[i] = float.MinValue; }
            bool any = false;
            foreach (MeshFilter mf in weapon.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                Matrix4x4 toHolder = holder.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                foreach (Vector3 v in mf.sharedMesh.vertices)
                {
                    Vector3 p = toHolder.MultiplyPoint3x4(v);
                    int i = Mathf.Clamp((int)((p.z - b.min.z) / Mathf.Max(b.size.z, 1e-6f) * Slices), 0, Slices - 1);
                    minX[i] = Mathf.Min(minX[i], p.x); maxX[i] = Mathf.Max(maxX[i], p.x);
                    minY[i] = Mathf.Min(minY[i], p.y); maxY[i] = Mathf.Max(maxY[i], p.y);
                    any = true;
                }
            }
            if (!any) return null;
            int widest = 0;
            float most = -1f;
            for (int i = 0; i < Slices; i++)
            {
                if (maxX[i] < minX[i]) continue;
                float width = (maxX[i] - minX[i]) + (maxY[i] - minY[i]);
                if (width > most) { most = width; widest = i; }
            }
            return b.min.z + (widest + 0.5f) * b.size.z / Slices;
        }

        /// <summary>Points <paramref name="config"/> at the prefab, sized by its skinned vertices so it stands <see cref="Spec.Height"/> tall.</summary>
        private static void FitConfig(BanditConfig config, GameObject prefab, Spec spec)
        {
            GameObject probe = Object.Instantiate(prefab);
            Bounds b = Gravelight.Game.ModelFit.LocalBounds(probe.transform, probe, BodyPrefix);
            var rig = new BanditModel.Rig(probe, spec.Key);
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
            bool measured = high > low;
            float scale = measured ? spec.Height / (high - low) : spec.Height / Mathf.Max(b.size.y, 0.0001f);
            config.Model = prefab;
            config.ModelMeasurePart = BodyPrefix;
            config.ModelLength = scale * Mathf.Max(b.size.x, b.size.z);
            config.ModelSink = measured ? Mathf.Max(0f, (low - b.min.y) * scale) : 0f;
            config.ModelYaw = Mathf.Round(Vector3.SignedAngle(rig.Forward(), Vector3.forward, Vector3.up));
            config.ModelDeathRise = measured ? Mathf.Round(DeathDrop(probe, spec.Name + "_Death", low) * scale * 1000f) / 1000f : 0f;
            Object.DestroyImmediate(probe);
            config.IdleClip = spec.Name + "_Idle";
            config.WalkClip = spec.Name + "_Walk";
            config.RunClip = spec.Name + "_Run";
            config.AttackClip = spec.Name + "_Attack";
            config.HitClip = spec.Name + "_Hit";
            config.DeathClip = spec.Name + "_Death";
            EditorUtility.SetDirty(config);
        }

        /// <summary>
        /// How far under its soles' level (<paramref name="feet"/>, in the body's own units) a body ends
        /// when <paramref name="clip"/> has played out: the height that all but the lowest 3% of its
        /// vertices lie above, so a trailing hand or hem does not count. 0 without the clip.
        /// </summary>
        private static float DeathDrop(GameObject probe, string clip, float feet)
        {
            var animation = probe.GetComponentInChildren<Animation>();
            if (animation == null) return 0f;
            AnimationState state = null;
            foreach (AnimationState s in animation)
            {
                s.enabled = false;
                s.weight = 0f;
                if (s.name.EndsWith(clip)) state = s;
            }
            if (state == null) return 0f;
            state.enabled = true;
            state.weight = 1f;
            state.time = state.length;
            animation.Sample();
            var heights = new List<float>();
            var baked = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            foreach (SkinnedMeshRenderer smr in probe.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!smr.name.StartsWith(BodyPrefix)) continue;
                smr.BakeMesh(baked, true);
                Matrix4x4 toBody = probe.transform.worldToLocalMatrix * smr.transform.localToWorldMatrix;
                foreach (Vector3 v in baked.vertices) heights.Add(toBody.MultiplyPoint3x4(v).y);
            }
            Object.DestroyImmediate(baked);
            state.enabled = false;
            if (heights.Count == 0) return 0f;
            heights.Sort();
            return Mathf.Max(0f, feet - heights[Mathf.Min(heights.Count - 1, Mathf.FloorToInt(heights.Count * 0.03f))]);
        }

        /// <summary>
        /// For each attack with its own clip, finds when in the clip the blow lands, the frame a hand
        /// is furthest out from the chest, and stores it as the attack's ClipStrikeTime, so the game can
        /// speed the clip up to land that frame on the end of the windup.
        /// </summary>
        internal static void TimeStrikes(BanditConfig config, GameObject prefab, System.Func<string, string> key)
        {
            if (config.Attacks == null) return;
            GameObject probe = Object.Instantiate(prefab);
            var animation = probe.GetComponent<Animation>();
            var rig = new BanditModel.Rig(probe, key);
            var report = new System.Text.StringBuilder($"[Gravelight] {config.name} strike times:\n");
            for (int i = 0; i < config.Attacks.Length; i++)
            {
                string clip = config.Attacks[i].Clip;
                AnimationState state = null;
                if (!string.IsNullOrEmpty(clip) && animation != null)
                    foreach (AnimationState s in animation) if (s.name.EndsWith(clip)) state = s;
                if (state == null || !rig.Bones.ContainsKey("Spine2") || !rig.Bones.ContainsKey("RightHand")) continue;
                float best = -1f, at = 0f;
                for (float t = 0f; t <= state.length; t += 1f / 30f)
                {
                    foreach (AnimationState s in animation) { s.enabled = false; s.weight = 0f; }
                    state.enabled = true;
                    state.weight = 1f;
                    state.time = t;
                    animation.Sample();
                    Vector3 chest = rig.Bones["Spine2"].position;
                    foreach (string hand in new[] { "RightHand", "LeftHand" })
                    {
                        if (!rig.Bones.ContainsKey(hand)) continue;
                        Vector3 out_ = rig.Bones[hand].position - chest;
                        out_.y = 0f;
                        if (out_.magnitude > best) { best = out_.magnitude; at = t; }
                    }
                }
                config.Attacks[i].ClipStrikeTime = Mathf.Round(at * 100f) / 100f;
                report.AppendLine($"   {config.Attacks[i].Name}: {clip} lands at {at:0.00}s of {state.length:0.00}s, played at x{Gravelight.Enemies.EnemyModel.StrikeSpeed(at, config.Attacks[i].Windup):0.0}");
            }
            Object.DestroyImmediate(probe);
            EditorUtility.SetDirty(config);
            Debug.Log(report.ToString());
        }

        /// <summary>For -batchmode -executeMethod: rebuild only the thief, point its config at it, render previews, exit.</summary>
        public static void BuildThiefFromCommandLine()
        {
            GameObject prefab = Build(Thief);
            var roster = AssetDatabase.LoadAssetAtPath<EnemyRoster>("Assets/Gravelight/Config/EnemyRoster.asset");
            BanditConfig config = roster != null ? roster.For(EnemyKind.Thief) : null;
            if (prefab != null && config != null)
            {
                FitConfig(config, prefab, Thief);
                TimeStrikes(config, prefab, Thief.Key);
            }
            AssetDatabase.SaveAssets();
            if (prefab != null) BanditModel.Preview(prefab, "thief", "Thief_", Thief.Key);
            EditorApplication.Exit(prefab != null && config != null ? 0 : 1);
        }

        /// <summary>For -batchmode -executeMethod: rebuild every monster, point the configs at them, render previews, exit.</summary>
        public static void BuildFromCommandLine()
        {
            int built = 0;
            var roster = AssetDatabase.LoadAssetAtPath<EnemyRoster>("Assets/Gravelight/Config/EnemyRoster.asset");
            foreach (Spec spec in new[] { Skeleton, Knight, Ghoul, Cultist, Thief })
            {
                GameObject prefab = Build(spec);
                if (prefab == null) continue;
                built++;
                if (roster != null)
                {
                    EnemyKind kind = spec == Skeleton ? EnemyKind.Skeleton : spec == Knight ? EnemyKind.GraveKnight : spec == Ghoul ? EnemyKind.Ghoul
                        : spec == Thief ? EnemyKind.Thief : EnemyKind.Cultist;
                    BanditConfig config = roster.For(kind);
                    if (config != null) FitConfig(config, prefab, spec);
                }
                BanditModel.Preview(prefab, spec.Name.ToLowerInvariant(), spec.Name + "_", spec.Key);
            }
            AssetDatabase.SaveAssets();
            EditorApplication.Exit(built > 0 ? 0 : 1);
        }
    }
}
