using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The decor's suit of armour was modelled with its arms held out to the sides, which on a stand
    /// reads as a broken model. This lowers them to hang beside the body. The suit is made of separate
    /// plates, so each arm plate is turned whole about the shoulder and nothing is bent; only the body
    /// under the plates is eased across the shoulder. Writes a posed copy of the mesh and a prefab that
    /// uses it; the file itself is untouched. ("Medieval Armour" by NE14ABJ is CC-BY: the change is
    /// noted in CREDITS.md.)
    /// </summary>
    public static class ArmourPose
    {
        private const string Source = "Assets/Gravelight/Models/Decor/armour.glb";
        private const string Folder = "Assets/Gravelight/Models/Decor/Posed";
        private const string MeshPath = Folder + "/armour_arms_down.asset";
        private const string PrefabPath = Folder + "/armour_arms_down.prefab";
        // Raised whenever a number below changes, so the posed copy is made again.
        private const int Version = 1;

        // Measured on the file, as fractions of the suit's height.
        private const float ShoulderOut = 0.117f;      // the shoulder joint, out from the middle
        private const float ShoulderUp = 0.757f;       // and up from the feet
        private const float ArmStart = 0.016f;         // a plate centred this far along the arm's line, or further,
        private const float ArmRadius = 0.08f;         // and this near it, is an arm plate
        private const float PauldronReach = 0.085f;    // a plate centred this near the joint is the shoulder plate
        private const float BodySpan = 2f;             // the body under the plates reaches this many shoulder widths each way
        private const float EaseFrom = -0.027f, EaseTo = 0.037f;      // the body turns with the arm over this stretch of the arm's line
        private const float EaseNear = 0.064f, EaseFar = 0.1f;        // and only this near to it
        private const float Weld = 0.00005f;           // points this close are one point

        private const float ModelledOut = 57f;         // degrees the arms stand out from straight down, as modelled
        private const float Lower = 39f;               // degrees they are lowered (18 left: the hands clear the hip plates)
        private const float PauldronShare = 0.35f;     // the shoulder plate follows by this much of it

        private static string MeshName => "armour_arms_down_v" + Version;

        /// <summary>Remakes the posed suit whatever is on disk (-executeMethod).</summary>
        public static void RebuildFromCommandLine()
        {
            GameObject made = Build(true);
            AssetDatabase.SaveAssets();
            Debug.Log(made != null ? $"[Gravelight] Armour posed: {PrefabPath}" : "[Gravelight] Armour pose FAILED.");
            EditorApplication.Exit(made != null ? 0 : 1);
        }

        /// <summary>
        /// The suit with its arms down, made when missing or out of date. Null when the model is not
        /// in the project or cannot be read (the caller then uses the file as it is).
        /// </summary>
        public static GameObject Build(bool force = false)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if (!force && prefab != null && saved != null && saved.name == MeshName) return prefab;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Source);
            if (model == null) return null;

            GameObject instance = Object.Instantiate(model);
            instance.name = "armour_arms_down";
            // The file's own top object carries the turn that stands the suit up: keep it, and measure through it.
            instance.transform.position = Vector3.zero;
            try
            {
                MeshFilter main = null;
                foreach (MeshFilter f in instance.GetComponentsInChildren<MeshFilter>())
                    if (f.sharedMesh != null && (main == null || f.sharedMesh.vertexCount > main.sharedMesh.vertexCount)) main = f;
                if (main == null) return null;
                Mesh posed = Pose(main.sharedMesh, main.transform.localToWorldMatrix);
                if (posed == null) return null;

                if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Gravelight/Models/Decor", "Posed");
                posed.name = MeshName;
                if (saved != null)
                {
                    EditorUtility.CopySerialized(posed, saved);   // keeps the asset's id, so scenes keep pointing at it
                    Object.DestroyImmediate(posed);
                    EditorUtility.SetDirty(saved);
                }
                else
                {
                    AssetDatabase.CreateAsset(posed, MeshPath);
                    saved = posed;
                }
                main.sharedMesh = saved;
                prefab = PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        /// <summary>
        /// A copy of <paramref name="source"/> with its arms lowered. <paramref name="toModel"/> takes the
        /// mesh's own points to the model's space, where up is +Y and the suit stands on its feet.
        /// </summary>
        public static Mesh Pose(Mesh source, Matrix4x4 toModel)
        {
            Vector3[] local = source.vertices;
            if (local == null || local.Length == 0)
            {
                Debug.LogError("[Gravelight] Armour pose: the mesh cannot be read.");
                return null;
            }
            Vector3[] normals = source.normals;
            Vector4[] tangents = source.tangents;
            int[] triangles = source.triangles;
            int n = local.Length;
            Matrix4x4 toLocal = toModel.inverse;

            var p = new Vector3[n];
            var bounds = new Bounds(toModel.MultiplyPoint3x4(local[0]), Vector3.zero);
            for (int i = 0; i < n; i++)
            {
                p[i] = toModel.MultiplyPoint3x4(local[i]);
                bounds.Encapsulate(p[i]);
            }
            float height = bounds.size.y;
            if (height <= 0f) return null;
            // The arms run along the wider of the two level axes.
            Vector3 across = bounds.size.x >= bounds.size.z ? Vector3.right : Vector3.forward;
            float middle = Vector3.Dot(bounds.center, across);
            float feet = bounds.min.y;

            // Plates: points joined by a triangle, or lying on each other (a seam in the texture splits a point in two).
            var parent = new int[n];
            for (int i = 0; i < n; i++) parent[i] = i;
            int Find(int a)
            {
                while (parent[a] != a)
                {
                    parent[a] = parent[parent[a]];
                    a = parent[a];
                }
                return a;
            }
            void Join(int a, int b)
            {
                int ra = Find(a), rb = Find(b);
                if (ra != rb) parent[ra] = rb;
            }
            float cell = Mathf.Max(height * Weld, 1e-6f);
            var seen = new Dictionary<Vector3Int, int>(n);
            for (int i = 0; i < n; i++)
            {
                var key = new Vector3Int(Mathf.RoundToInt(p[i].x / cell), Mathf.RoundToInt(p[i].y / cell), Mathf.RoundToInt(p[i].z / cell));
                if (seen.TryGetValue(key, out int other)) Join(i, other);
                else seen[key] = i;
            }
            for (int t = 0; t + 2 < triangles.Length; t += 3)
            {
                Join(triangles[t], triangles[t + 1]);
                Join(triangles[t], triangles[t + 2]);
            }
            var plates = new Dictionary<int, List<int>>();
            for (int i = 0; i < n; i++)
            {
                int root = Find(i);
                if (!plates.TryGetValue(root, out List<int> list)) plates[root] = list = new List<int>();
                list.Add(i);
            }

            // How far each point turns with the arm on its side: 0 stays, 1 turns all the way.
            var share = new float[n];
            var side = new int[n];
            int armPlates = 0, shoulderPlates = 0, eased = 0;
            foreach (List<int> plate in plates.Values)
            {
                float lo = float.MaxValue, hi = float.MinValue;
                Vector2 centre = Vector2.zero;
                foreach (int i in plate)
                {
                    float a = Vector3.Dot(p[i], across) - middle;
                    lo = Mathf.Min(lo, a);
                    hi = Mathf.Max(hi, a);
                    centre += new Vector2(a, p[i].y - feet);
                }
                centre /= plate.Count;
                bool body = lo < -ShoulderOut * BodySpan * height && hi > ShoulderOut * BodySpan * height;
                if (body)
                {
                    foreach (int i in plate)
                    {
                        float a = Vector3.Dot(p[i], across) - middle;
                        int s = a >= 0f ? 1 : -1;
                        Along(new Vector2(a, p[i].y - feet), s, height, out float t, out float off);
                        float w = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(EaseFrom * height, EaseTo * height, t))
                                  * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(EaseNear * height, EaseFar * height, off)));
                        if (w <= 0f) continue;
                        share[i] = w;
                        side[i] = s;
                        eased++;
                    }
                    continue;
                }
                int plateSide = centre.x >= 0f ? 1 : -1;
                Along(centre, plateSide, height, out float along, out float away);
                float turn;
                if (along > ArmStart * height && away < ArmRadius * height)
                {
                    turn = 1f;
                    armPlates++;
                }
                else if ((centre - Joint(plateSide, height)).magnitude < PauldronReach * height)
                {
                    turn = PauldronShare;
                    shoulderPlates++;
                }
                else continue;
                foreach (int i in plate)
                {
                    share[i] = turn;
                    side[i] = plateSide;
                }
            }
            if (armPlates == 0)
            {
                Debug.LogError("[Gravelight] Armour pose: found no arm plates (has the model changed?).");
                return null;
            }

            var outLocal = new Vector3[n];
            var outNormals = normals != null && normals.Length == n ? new Vector3[n] : null;
            var outTangents = tangents != null && tangents.Length == n ? new Vector4[n] : null;
            for (int i = 0; i < n; i++)
            {
                if (share[i] <= 0f)
                {
                    outLocal[i] = local[i];
                    if (outNormals != null) outNormals[i] = normals[i];
                    if (outTangents != null) outTangents[i] = tangents[i];
                    continue;
                }
                int s = side[i];
                Vector3 from = across * (s * Mathf.Sin(ModelledOut * Mathf.Deg2Rad)) + Vector3.down * Mathf.Cos(ModelledOut * Mathf.Deg2Rad);
                float left = (ModelledOut - Lower) * Mathf.Deg2Rad;
                Vector3 to = across * (s * Mathf.Sin(left)) + Vector3.down * Mathf.Cos(left);
                Quaternion q = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(from, to), share[i]);
                Vector3 joint = across * (middle + s * ShoulderOut * height) + Vector3.up * (feet + ShoulderUp * height);
                // The joint's place along the third axis does not matter: the turn is about that axis.
                Vector3 moved = joint + q * (p[i] - joint);
                outLocal[i] = toLocal.MultiplyPoint3x4(moved);
                if (outNormals != null)
                    outNormals[i] = toLocal.MultiplyVector(q * toModel.MultiplyVector(normals[i])).normalized;
                if (outTangents != null)
                {
                    Vector3 tan = toLocal.MultiplyVector(q * toModel.MultiplyVector(tangents[i])).normalized;
                    outTangents[i] = new Vector4(tan.x, tan.y, tan.z, tangents[i].w);
                }
            }

            Mesh posed = Object.Instantiate(source);
            posed.vertices = outLocal;
            if (outNormals != null) posed.normals = outNormals;
            if (outTangents != null) posed.tangents = outTangents;
            posed.RecalculateBounds();
            Debug.Log($"[Gravelight] Armour pose: {plates.Count} plates, {armPlates} arm plates lowered {Lower:0} degrees, {shoulderPlates} shoulder plates {Lower * PauldronShare:0} degrees, {eased} body points eased; height {height:0.###}.");
            return posed;
        }

        // The shoulder joint on side s, as (out from the middle, up from the feet).
        private static Vector2 Joint(int s, float height) => new Vector2(s * ShoulderOut * height, ShoulderUp * height);

        // Where a point (out from the middle, up from the feet) lies against the arm's line on side s:
        // how far along it from the joint, and how far off it.
        private static void Along(Vector2 point, int s, float height, out float along, out float off)
        {
            var line = new Vector2(s * Mathf.Sin(ModelledOut * Mathf.Deg2Rad), -Mathf.Cos(ModelledOut * Mathf.Deg2Rad));
            Vector2 d = point - Joint(s, height);
            along = Vector2.Dot(d, line);
            off = (d - line * along).magnitude;
        }
    }
}
