using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Enemies;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Takes the places of an enemy's skin (<see cref="BodySkin"/>) from its model, as it stands in a map. They lie with the
    /// enemies' prefabs, which are not shared: some of the models may not be, nor what is made from them.
    /// </summary>
    public static class BodySkins
    {
        private const string Folder = "Assets/Gravelight/Prefabs/Enemies/";
        // Raised when how they are taken changes.
        private const string Version = "body-skin-v2";
        // How far apart the places are, metres.
        private const float Spacing = 0.025f;
        // The most bones that hold one place; as many as are drawn.
        private const int MostPulls = 4;
        // Going in through the skin: layers with less air than this between them are one body, and no body is thicker than that, metres.
        private const float Air = 0.1f, Thickest = 0.7f, Skip = 0.0005f;
        // Posed, a place may be this much further from its bone than at rest, metres.
        private const float Give = 0.04f;
        // A blade or a shield is no part of the body: parts of the model by their name, bones by a part of it.
        private static readonly string[] Held = { "Weapon", "Shield" }, Worn = { "scabbard", "sword" };

        /// <summary>Gives <paramref name="enemy"/> its skin, made anew when its model has changed. Without the model it keeps what it has.</summary>
        public static void Fill(BanditConfig enemy)
        {
            if (enemy == null || enemy.Model == null || EnemyModel.MissingMesh(enemy.Model)) return;
            string model = AssetDatabase.GetAssetPath(enemy.Model), path = Folder + enemy.name.Replace("Config", "") + "_Skin.asset";
            string stamp = $"{Version} {AssetDatabase.GetAssetDependencyHash(model)} {enemy.ModelLength:0.000} {enemy.ModelMeasurePart}";
            var skin = AssetDatabase.LoadAssetAtPath<BodySkin>(path);
            if (skin == null || skin.Stamp != stamp)
            {
                bool made = skin == null;
                if (made) skin = ScriptableObject.CreateInstance<BodySkin>();
                Take(enemy, skin);
                skin.Stamp = stamp;
                if (made)
                {
                    System.IO.Directory.CreateDirectory(Folder);
                    AssetDatabase.CreateAsset(skin, path);
                }
                EditorUtility.SetDirty(skin);
                Debug.Log($"[Gravelight] {enemy.name}: a skin of {skin.Places.Length} places on {skin.Bones.Length} bones.");
            }
            if (enemy.Skin == skin) return;
            enemy.Skin = skin;
            EditorUtility.SetDirty(enemy);
        }

        /// <summary>Fills <paramref name="skin"/> with the places of <paramref name="enemy"/>'s model.</summary>
        public static void Take(BanditConfig enemy, BodySkin skin)
        {
            var stand = new GameObject("BodySkin").transform;
            var body = new Mesh { indexFormat = IndexFormat.UInt32 };
            bool backs = Physics.queriesHitBackfaces;
            try
            {
                Transform model = EnemyModel.Place(enemy, stand).transform;
                var taken = new Taken();
                foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
                    if (r.enabled && !IsHeld(r.transform, model)) taken.Add(r);

                body.SetVertices(taken.Corners);
                body.SetTriangles(taken.Triangles, 0);
                var solid = stand.gameObject.AddComponent<MeshCollider>();
                solid.cookingOptions = MeshColliderCookingOptions.UseFastMidphase;   // it keeps every triangle, and their order
                solid.sharedMesh = body;
                Physics.queriesHitBackfaces = true;
                Physics.SyncTransforms();
                taken.Write(skin, model, solid);

                Transform[] found = skin.Find(model);
                if (found == null || !found.SequenceEqual(taken.Bones)) Debug.LogError($"[Gravelight] {enemy.name}: two bones of its model have one name; its skin cannot tell them apart.");
            }
            finally
            {
                Physics.queriesHitBackfaces = backs;
                Object.DestroyImmediate(stand.gameObject);
                Object.DestroyImmediate(body);
            }
        }

        private static bool IsHeld(Transform part, Transform model)
        {
            for (; part != null && part != model; part = part.parent)
                if (Held.Contains(part.name)) return true;
            return false;
        }

        // What has been taken of a model so far: its surface as it stands, and the places on it.
        private sealed class Taken
        {
            public readonly List<Transform> Bones = new List<Transform>();
            public readonly List<Vector3> Corners = new List<Vector3>();
            public readonly List<int> Triangles = new List<int>();
            private readonly List<(Vector3 at, Vector3 outward, BodySkin.Pull[] pulls)> _places = new List<(Vector3, Vector3, BodySkin.Pull[])>();
            private readonly HashSet<(int, int, int, int)> _filled = new HashSet<(int, int, int, int)>();
            private readonly Dictionary<Transform, int> _index = new Dictionary<Transform, int>();

            // One place for every little cube of space the surface goes through, and for each way it faces there.
            public void Add(Renderer part)
            {
                Mesh own;
                Transform[] rig = null;
                Matrix4x4[] rest = null;
                Vector3[] stands;
                Transform at = part.transform;
                if (part is SkinnedMeshRenderer s && s.sharedMesh != null)
                {
                    own = s.sharedMesh;
                    rig = s.bones;
                    rest = own.bindposes;
                    var pose = new Mesh();
                    s.BakeMesh(pose, true);
                    stands = pose.vertices;
                    Object.DestroyImmediate(pose);
                }
                else if (part is MeshRenderer && part.TryGetComponent(out MeshFilter f) && f.sharedMesh != null)
                {
                    own = f.sharedMesh;
                    stands = own.vertices;
                }
                else return;

                Vector3[] corners = own.vertices;
                for (int i = 0; i < stands.Length; i++) stands[i] = at.TransformPoint(stands[i]);
                int[] triangles = own.triangles;
                int before = Corners.Count;
                Corners.AddRange(stands);
                // (In a mirrored model the triangles are drawn the other way round.)
                float side = at.localToWorldMatrix.determinant < 0f ? -1f : 1f;
                for (int i = 0; i + 2 < triangles.Length; i += 3)
                {
                    Triangles.Add(before + triangles[i]);
                    Triangles.Add(before + triangles[side > 0f ? i + 1 : i + 2]);
                    Triangles.Add(before + triangles[side > 0f ? i + 2 : i + 1]);
                }

                int[] first = null;
                BoneWeight1[] weights = null;
                if (rig != null)
                {
                    weights = own.GetAllBoneWeights().ToArray();
                    byte[] counts = own.GetBonesPerVertex().ToArray();
                    first = new int[counts.Length + 1];
                    for (int i = 0; i < counts.Length; i++) first[i + 1] = first[i] + counts[i];
                }
                var pulls = new Dictionary<Transform, (Vector3 at, float share)>();
                for (int i = 0; i + 2 < triangles.Length; i += 3)
                {
                    int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                    Vector3 pa = stands[a], pb = stands[b], pc = stands[c], outward = Vector3.Cross(pb - pa, pc - pa).normalized * side;
                    if (outward.sqrMagnitude < 0.5f) continue;
                    float longest = Mathf.Max((pb - pa).magnitude, Mathf.Max((pc - pb).magnitude, (pa - pc).magnitude));
                    int steps = Mathf.Max(1, Mathf.CeilToInt(longest / Spacing));
                    // It is cut into smaller ones, and the middle of each is a place: never on an edge, which two of them share.
                    for (int u = 0; u < steps; u++)
                        for (int v = 0; v < (steps - u) * 2 - 1; v++)
                        {
                            float third = v % 2 == 0 ? 1f / 3f : 2f / 3f;
                            float wb = (u + third) / steps, wc = (v / 2 + third) / steps, wa = 1f - wb - wc;
                            Vector3 p = pa * wa + pb * wb + pc * wc;
                            if (!_filled.Add((Mathf.FloorToInt(p.x / Spacing), Mathf.FloorToInt(p.y / Spacing), Mathf.FloorToInt(p.z / Spacing),
                                    (outward.x > 0f ? 1 : 0) | (outward.y > 0f ? 2 : 0) | (outward.z > 0f ? 4 : 0)))) continue;
                            pulls.Clear();
                            if (rig == null) pulls[at] = (corners[a] * wa + corners[b] * wb + corners[c] * wc, 1f);
                            else
                            {
                                Pull(a, wa);
                                Pull(b, wb);
                                Pull(c, wc);
                            }
                            if (pulls.Count > 0) _places.Add((p, outward, Strongest(pulls)));
                        }
                }

                void Pull(int corner, float share)
                {
                    for (int i = first[corner]; i < first[corner + 1]; i++)
                    {
                        Transform bone = rig[weights[i].boneIndex];
                        float w = weights[i].weight * share;
                        if (bone == null || w <= 0f) continue;
                        pulls.TryGetValue(bone, out (Vector3 at, float share) so);
                        pulls[bone] = (so.at + rest[weights[i].boneIndex].MultiplyPoint3x4(corners[corner]) * w, so.share + w);
                    }
                }
            }

            private BodySkin.Pull[] Strongest(Dictionary<Transform, (Vector3 at, float share)> pulls)
            {
                var kept = pulls.OrderByDescending(p => p.Value.share).Take(MostPulls).ToArray();
                float all = kept.Sum(p => p.Value.share);
                return kept.Select(p => new BodySkin.Pull { Bone = Index(p.Key), At = p.Value.at / p.Value.share, Share = p.Value.share / all }).ToArray();
            }

            private int Index(Transform bone)
            {
                if (_index.TryGetValue(bone, out int i)) return i;
                Bones.Add(bone);
                return _index[bone] = Bones.Count - 1;
            }

            public void Write(BodySkin skin, Transform model, MeshCollider solid)
            {
                var places = _places.Where(p => !Worn.Any(w => Bones[p.pulls[0].Bone].name.ToLowerInvariant().Contains(w))).OrderBy(p => p.pulls[0].Bone).ToList();
                skin.Bones = Bones.Select(b => AnimationUtility.CalculateTransformPath(b, model)).ToArray();
                skin.Pulls = places.SelectMany(p => p.pulls).ToArray();
                skin.Places = new BodySkin.Place[places.Count];
                skin.Parts = new BodySkin.Part[Bones.Count];
                for (int i = 0, pull = 0; i < places.Count; i++)
                {
                    (Vector3 at, Vector3 outward, BodySkin.Pull[] pulls) = places[i];
                    skin.Places[i] = new BodySkin.Place { Pull = pull, Pulls = pulls.Length, Out = Bones[pulls[0].Bone].InverseTransformDirection(outward), Deep = Deep(solid, at, -outward) };
                    pull += pulls.Length;
                }
                for (int bone = 0, i = 0; bone < Bones.Count; bone++)
                {
                    int first = i;
                    var round = new Bounds();
                    for (; i < places.Count && places[i].pulls[0].Bone == bone; i++)
                        if (i == first) round = new Bounds(places[i].at, Vector3.zero);
                        else round.Encapsulate(places[i].at);
                    float reach = 0f;
                    for (int j = first; j < i; j++) reach = Mathf.Max(reach, (places[j].at - round.center).magnitude);
                    skin.Parts[bone] = new BodySkin.Part { First = first, Count = i - first, Middle = Bones[bone].InverseTransformPoint(round.center), Reach = reach + Give };
                }
            }

            // How far on, going in, it comes out of the body again.
            private float Deep(MeshCollider solid, Vector3 at, Vector3 inward)
            {
                float on = Skip, deep = 0f;
                bool inside = true;
                while (solid.Raycast(new Ray(at + inward * on, inward), out RaycastHit hit, (inside ? Thickest : deep + Air) - on))
                {
                    on += hit.distance;
                    int t = hit.triangleIndex * 3;
                    Vector3 a = Corners[Triangles[t]];
                    inside = Vector3.Dot(Vector3.Cross(Corners[Triangles[t + 1]] - a, Corners[Triangles[t + 2]] - a), inward) < 0f;
                    if (!inside) deep = on;
                    on += Skip;
                    if (on >= (inside ? Thickest : deep + Air)) break;
                }
                return deep;
            }
        }
    }
}
