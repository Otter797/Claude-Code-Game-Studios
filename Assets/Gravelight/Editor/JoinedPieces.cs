using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Joins what never moves while the game is built: all parts of a house, of a piece of furniture or of the place behind a gate become one
    /// mesh. A house is made of some sixty blocks, a bookcase of as many books, and the manor's map of more than 7,000 such parts; to draw
    /// them one by one took a tenth of the time of every picture (2026-12-26). The saved maps keep their parts, for tests and tools to look
    /// at, and so does what one plays in the editor.
    /// </summary>
    public sealed class JoinedPieces : IPreprocessBuildWithReport, IProcessSceneWithReport
    {
        /// <summary>This file.</summary>
        public const string Code = "Assets/Gravelight/Editor/JoinedPieces.cs";

        // The groups under a map's root that this is done to. Doors, chests, enemies and torches are in others.
        private static readonly string[] Groups = { "City", "WaysOut", "Decor" };
        // A mesh with more corners than this stays as it is: joined, it is stored once more for each piece that it belongs to.
        private const int MostCorners = 5000;
        // The roof over a room of the manor goes by this name and stays a thing of its own: to show the rooms from above, the map tour lifts the roofs off.
        private const string RoofName = "Roof_";

        /// <summary>First of all: before Unity makes its own batches of what is marked as static.</summary>
        public int callbackOrder => -100;

        /// <summary>Called by Unity at the start of every build.</summary>
        public void OnPreprocessBuild(BuildReport report)
        {
            if (PackAgainIfChanged(Code, "Library/JoinedPieces.txt", "Library/PlayerDataCache")) Debug.Log("[Gravelight] Parts are joined in another way than in the last build: all maps are packed again.");
        }

        /// <summary>
        /// Unity packs the maps again only when a map, a model or a setting has changed. It does not look at the code that works on them in between:
        /// after a change in this file, the game went on with the maps of the build before (2026-12-26). So when <paramref name="code"/> is not what
        /// <paramref name="mark"/> says it was at the last build, the list by which Unity decides, somewhere under <paramref name="packed"/>, is thrown away.
        /// Returns whether it was so.
        /// </summary>
        public static bool PackAgainIfChanged(string code, string mark, string packed)
        {
            string now = Hash128.Compute(File.ReadAllText(code)).ToString();
            if (File.Exists(mark) && File.ReadAllText(mark) == now) return false;
            if (Directory.Exists(packed))
                foreach (string list in Directory.GetFiles(packed, "DataBuildDirtyInfo.json", SearchOption.AllDirectories)) File.Delete(list);
            File.WriteAllText(mark, now);
            return true;
        }

        /// <summary>Called by Unity for every scene of a build, and for every scene that is played in the editor.</summary>
        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null) return;
            (int parts, int pieces) = Join(scene);
            if (parts > 0) Debug.Log($"[Gravelight] {scene.name}: {parts} parts joined into {pieces}");
        }

        /// <summary>Joins a map's still parts in the open scene, without saving it. Returns how many there were and how many came of them.</summary>
        public static (int parts, int pieces) Join(Scene scene)
        {
            HashSet<Transform> held = HeldByScripts(scene);
            var things = new Dictionary<Transform, List<MeshRenderer>>();
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (string name in Groups)
                    if (root.transform.Find(name) is Transform group && group != null)
                        foreach (Transform thing in group) Gather(thing, thing, held, things);

            int parts = 0, pieces = 0;
            var made = new Dictionary<string, Mesh>();
            foreach (KeyValuePair<Transform, List<MeshRenderer>> thing in things)
                foreach (IGrouping<string, MeshRenderer> alike in thing.Value.GroupBy(Kind).ToArray())
                {
                    if (alike.Count() < 2) continue;
                    MeshRenderer[] all = alike.ToArray();
                    Put(thing.Key, all, made);
                    foreach (MeshRenderer part in all) Remove(part, thing.Key, held);
                    parts += all.Length;
                    pieces++;
                }
            return (parts, pieces);
        }

        // ---------------------------------------------------------------- what may be joined with what

        // Every part that may be joined, by the thing it belongs to. A thing with a script, a light or the like of its own stays a thing of its own, so that it can
        // be hidden or moved; what has a moving model, or several for near and far, is left alone.
        private static void Gather(Transform at, Transform thing, HashSet<Transform> held, Dictionary<Transform, List<MeshRenderer>> things)
        {
            if (!at.gameObject.activeSelf || at.TryGetComponent<Animator>(out _) || at.TryGetComponent<LODGroup>(out _)) return;
            if (held.Contains(at) || at.name.StartsWith(RoofName) || Array.Exists(at.GetComponents<Component>(), c => !(c is Transform || c is MeshFilter || c is MeshRenderer || c is Collider))) thing = at;
            else if (at != thing && at.TryGetComponent(out MeshRenderer part) && CanBeJoined(part))
            {
                if (!things.TryGetValue(thing, out List<MeshRenderer> parts)) things.Add(thing, parts = new List<MeshRenderer>());
                parts.Add(part);
            }
            foreach (Transform child in at) Gather(child, thing, held, things);
        }

        private static bool CanBeJoined(MeshRenderer part)
        {
            if (!part.enabled || !part.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null || part.additionalVertexStreams != null) return false;
            Mesh mesh = filter.sharedMesh;
            if (mesh.vertexCount == 0 || mesh.vertexCount > MostCorners || mesh.blendShapeCount > 0) return false;
            for (int i = 0; i < mesh.subMeshCount; i++)
                if (mesh.GetTopology(i) != MeshTopology.Triangles) return false;
            return part.sharedMaterials.Length > 0 && Array.TrueForAll(part.sharedMaterials, LooksTheSameJoined);
        }

        // Not what one sees through, which is drawn from the far to the near one; nor a picture that is laid on by the measure of the part itself.
        private static bool LooksTheSameJoined(Material stuff)
        {
            if (stuff == null || stuff.renderQueue > (int)RenderQueue.GeometryLast) return false;
            return !Is(stuff, "_ObjectSpaceUVMapping") && !Is(stuff, "_DisplacementMode");
        }

        private static bool Is(Material stuff, string setting) => stuff.HasProperty(setting) && stuff.GetFloat(setting) > 0.5f;

        // Parts of one kind differ in their mesh, their place and their material, and in nothing else.
        private static string Kind(MeshRenderer part) =>
            $"{part.shadowCastingMode} {part.receiveShadows} {part.renderingLayerMask} {part.gameObject.layer} {part.lightProbeUsage} {part.reflectionProbeUsage} {part.staticShadowCaster} {part.motionVectorGenerationMode}";

        // Everything in the scene that a script knows, and could move, hide or read.
        private static HashSet<Transform> HeldByScripts(Scene scene)
        {
            var held = new HashSet<Transform>();
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (MonoBehaviour script in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (script == null) continue;
                    SerializedProperty p = new SerializedObject(script).GetIterator();
                    while (p.Next(true))
                    {
                        if (p.propertyType != SerializedPropertyType.ObjectReference) continue;
                        if (p.objectReferenceValue is GameObject g && g.scene == scene) held.Add(g.transform);
                        else if (p.objectReferenceValue is Component c && c != null && c.gameObject.scene == scene) held.Add(c.transform);
                    }
                }
            return held;
        }

        // ---------------------------------------------------------------- joining

        private static void Put(Transform thing, MeshRenderer[] parts, Dictionary<string, Mesh> made)
        {
            var stuffs = new List<Material>();
            foreach (MeshRenderer part in parts)
                for (int i = 0; i < MeshOf(part).subMeshCount; i++)
                    if (!stuffs.Contains(StuffOf(part, i))) stuffs.Add(StuffOf(part, i));

            // Things that are alike, like the eight tall bookcases, share a mesh.
            var name = new StringBuilder();
            foreach (MeshRenderer part in parts)
            {
                Matrix4x4 at = thing.worldToLocalMatrix * part.localToWorldMatrix;
                name.Append(MeshOf(part).GetInstanceID());
                for (int i = 0; i < 12; i++) name.Append(' ').Append(Mathf.RoundToInt(at[i % 3, i / 3] * 2000f));
                for (int i = 0; i < MeshOf(part).subMeshCount; i++) name.Append(' ').Append(stuffs.IndexOf(StuffOf(part, i)));
                name.Append(';');
            }
            if (!made.TryGetValue(name.ToString(), out Mesh mesh)) made.Add(name.ToString(), mesh = Together(thing, parts, stuffs));

            var go = new GameObject("Joined") { layer = parts[0].gameObject.layer };
            go.transform.SetParent(thing, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            EditorUtility.CopySerialized(parts[0], renderer);
            renderer.sharedMaterials = stuffs.ToArray();
        }

        private static Mesh MeshOf(MeshRenderer part) => part.GetComponent<MeshFilter>().sharedMesh;

        private static Material StuffOf(MeshRenderer part, int piece) => part.sharedMaterials[Mathf.Min(piece, part.sharedMaterials.Length - 1)];

        // One mesh of all the parts, measured from the thing, in which every material has its own list of faces.
        private static Mesh Together(Transform thing, MeshRenderer[] parts, List<Material> stuffs)
        {
            var points = new List<Vector3>();
            var looks = new List<Vector3>();
            var along = new List<Vector4>();
            var pictures = new List<Vector4>[4];
            var faces = stuffs.ConvertAll(_ => new List<int>());
            for (int k = 0; k < pictures.Length; k++)
                if (Array.Exists(parts, p => MeshOf(p).HasVertexAttribute(VertexAttribute.TexCoord0 + k))) pictures[k] = new List<Vector4>();

            foreach (MeshRenderer part in parts)
            {
                Mesh mesh = MeshOf(part);
                Matrix4x4 at = thing.worldToLocalMatrix * part.localToWorldMatrix, turned = at.inverse.transpose;
                bool mirrored = at.determinant < 0f;
                int first = points.Count, corners = mesh.vertexCount;
                Vector3[] p = mesh.vertices, n = mesh.normals;
                Vector4[] t = mesh.tangents;
                for (int i = 0; i < corners; i++)
                {
                    points.Add(at.MultiplyPoint3x4(p[i]));
                    // What a mesh does not have is nought to the graphics card, and stays so.
                    looks.Add(n.Length > 0 ? turned.MultiplyVector(n[i]).normalized : Vector3.zero);
                    Vector3 way = t.Length > 0 ? at.MultiplyVector(t[i]).normalized : Vector3.zero;
                    along.Add(new Vector4(way.x, way.y, way.z, t.Length > 0 ? t[i].w * (mirrored ? -1f : 1f) : 0f));
                }
                for (int k = 0; k < pictures.Length; k++)
                {
                    if (pictures[k] == null) continue;
                    var own = new List<Vector4>();
                    mesh.GetUVs(k, own);
                    pictures[k].AddRange(own.Count == corners ? own : Enumerable.Repeat(Vector4.zero, corners));
                }
                for (int i = 0; i < mesh.subMeshCount; i++)
                {
                    List<int> to = faces[stuffs.IndexOf(StuffOf(part, i))];
                    int[] from = mesh.GetTriangles(i);
                    for (int c = 0; c < from.Length; c += 3)
                    {
                        to.Add(first + from[c]);
                        to.Add(first + from[mirrored ? c + 2 : c + 1]);
                        to.Add(first + from[mirrored ? c + 1 : c + 2]);
                    }
                }
            }

            var joined = new Mesh { name = thing.name + "_Joined", indexFormat = points.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            joined.SetVertices(points);
            joined.SetNormals(looks);
            if (along.Exists(t => t != Vector4.zero)) joined.SetTangents(along);
            for (int k = 0; k < pictures.Length; k++)
                if (pictures[k] != null) joined.SetUVs(k, pictures[k].ConvertAll(uv => new Vector2(uv.x, uv.y)));
            joined.subMeshCount = stuffs.Count;
            for (int i = 0; i < stuffs.Count; i++) joined.SetTriangles(faces[i], i);
            joined.RecalculateBounds();
            return joined;
        }

        // Takes a part's picture away, and then all that is empty without it.
        private static void Remove(MeshRenderer part, Transform thing, HashSet<Transform> held)
        {
            Transform at = part.transform;
            var filter = part.GetComponent<MeshFilter>();
            Object.DestroyImmediate(part);
            Object.DestroyImmediate(filter);
            while (at != thing && at.childCount == 0 && !held.Contains(at) && at.GetComponents<Component>().Length == 1)
            {
                Transform over = at.parent;
                Object.DestroyImmediate(at.gameObject);
                at = over;
            }
        }
    }
}
