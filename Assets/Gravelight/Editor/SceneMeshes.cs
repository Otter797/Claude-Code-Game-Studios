using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The meshes a map is made of that no model file has: its vaults and dressed stones, and what lies outside its gates. Built
    /// into the scene they were part of its file, which is text, and in text every number takes twice its room: half of the
    /// manor's 60 MB was theirs. So they lie beside the scene, in a file of their own that is not text, and with them the picture
    /// that its torches shine through (see <see cref="Gravelight.Game.TorchShade"/>).
    /// </summary>
    [PreferBinarySerialization]
    internal sealed class SceneMeshes : ScriptableObject
    {
        /// <summary>Moves the meshes and the lights' pictures of everything under <paramref name="roots"/> that are in no file yet into the one beside the scene, in place of those of the last build. Call it before the scene is saved.</summary>
        internal static void Keep(string scenePath, IEnumerable<GameObject> roots)
        {
            string path = Path.ChangeExtension(scenePath, null) + "_Meshes.asset";
            var store = AssetDatabase.LoadAssetAtPath<SceneMeshes>(path);
            if (store == null)
            {
                store = CreateInstance<SceneMeshes>();
                AssetDatabase.CreateAsset(store, path);
            }
            foreach (Object old in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (!(old is Mesh) && !(old is Cubemap)) continue;
                AssetDatabase.RemoveObjectFromAsset(old);
                DestroyImmediate(old, true);
            }
            var kept = new HashSet<Object>();
            void Take(Object made)
            {
                if (made != null && !EditorUtility.IsPersistent(made) && kept.Add(made)) AssetDatabase.AddObjectToAsset(made, store);
            }
            foreach (GameObject root in roots)
            {
                foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>(true)) Take(f.sharedMesh);
                foreach (MeshCollider c in root.GetComponentsInChildren<MeshCollider>(true)) Take(c.sharedMesh);
                foreach (SkinnedMeshRenderer r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Take(r.sharedMesh);
                foreach (Light l in root.GetComponentsInChildren<Light>(true)) Take(l.cookie);
            }
            EditorUtility.SetDirty(store);
            AssetDatabase.SaveAssetIfDirty(store);
            Debug.Log($"[Gravelight] {kept.Count} meshes and lights' pictures of {scenePath} kept in {path}.");
        }
    }
}
