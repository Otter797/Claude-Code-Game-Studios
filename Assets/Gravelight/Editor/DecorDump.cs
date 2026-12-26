using System.Text;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>Lists what each decor model holds (parts, size, triangles), for writing the decor catalogue.</summary>
    internal static class DecorDump
    {
        /// <summary>Batch entry: <c>-executeMethod Gravelight.EditorTools.DecorDump.Run</c>. Writes Temp/../decor-dump.txt beside the project.</summary>
        public static void Run()
        {
            var sb = new StringBuilder();
            foreach (string guid in AssetDatabase.FindAssets("t:GameObject", new[] { "Assets/Gravelight/Models/Decor", "Assets/Gravelight/Models/DecorPH" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;
                var go = (GameObject)Object.Instantiate(prefab);
                Bounds all = Game.ModelFit.LocalBounds(go.transform, go);
                int tris = 0, clips = 0;
                foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path)) if (o is AnimationClip) clips++;
                var parts = new StringBuilder();
                int n = 0;
                foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
                {
                    Mesh mesh = r is SkinnedMeshRenderer s ? s.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                    if (mesh != null) tris += mesh.triangles.Length / 3;
                    if (n++ < 40)
                    {
                        Bounds b = r.bounds;
                        parts.Append($"\n    {r.name} [{b.size.x:0.00},{b.size.y:0.00},{b.size.z:0.00}] @({b.center.x:0.00},{b.center.y:0.00},{b.center.z:0.00})");
                    }
                }
                sb.Append($"{path.Replace("Assets/Gravelight/Models/", "")} size[{all.size.x:0.00},{all.size.y:0.00},{all.size.z:0.00}] tris={tris} renderers={n} clips={clips}{parts}\n");
                Object.DestroyImmediate(go);
            }
            System.IO.File.WriteAllText("decor-dump.txt", sb.ToString());
            EditorApplication.Exit(0);
        }
    }
}
