using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// The plain blocks of a map as it is built (walls, floors, timbers), and where in it one can stand and look at them. For
    /// tests; call <see cref="Close"/> when done.
    /// </summary>
    internal sealed class BuiltBlocks
    {
        // How high eyes are, how far apart the places one looks from, how far from the walls, and how far off a thing still counts as seen, metres.
        private const float EyeHeight = 1.6f, Apart = 1.5f, FromWalls = 0.6f, Far = 45f;

        /// <summary>Every block that is drawn.</summary>
        public readonly List<Renderer> All;
        private readonly Scene _scene;
        private readonly List<Vector3> _eyes = new List<Vector3>();

        public BuiltBlocks(string map, string layout)
        {
            _scene = EditorSceneManager.OpenScene($"Assets/Gravelight/Scenes/{map}.unity", OpenSceneMode.Additive);
            List<Transform> things = _scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>()).ToList();
            All = things.Where(t => t.TryGetComponent(out MeshFilter f) && IsBlock(f.sharedMesh) && t.TryGetComponent(out Renderer r) && r.enabled)
                .Select(t => t.GetComponent<Renderer>()).ToList();
            // What is drawn hides what is behind it, and what is not drawn hides nothing.
            foreach (Transform t in things)
                if (t.TryGetComponent(out Collider c) && !(t.TryGetComponent(out Renderer r) && r.enabled)) c.enabled = false;
            foreach (Renderer r in All)
                if (!r.TryGetComponent(out Collider _)) r.gameObject.AddComponent<BoxCollider>();
            Physics.SyncTransforms();
            foreach (ManorRoom room in AssetDatabase.LoadAssetAtPath<ManorConfig>($"Assets/Gravelight/Config/{layout}.asset").Rooms)
            {
                Vector2 half = room.Size * 0.5f - Vector2.one * FromWalls;
                for (float x = -half.x; x <= half.x; x += Apart)
                    for (float z = -half.y; z <= half.y; z += Apart)
                    {
                        var eye = new Vector3(room.Center.x + x, EyeHeight, room.Center.y + z);
                        if (!Physics.CheckSphere(eye, 0.1f, ~0, QueryTriggerInteraction.Ignore)) _eyes.Add(eye);
                    }
            }
        }

        public void Close() => EditorSceneManager.CloseScene(_scene, true);

        /// <summary>The wood or stone on the sides of a block that face along a world axis.</summary>
        public static Material On(Renderer block, int axis)
        {
            Material[] all = block.sharedMaterials;
            return all.Length > 1 && axis == 1 ? all[1] : all[0];   // a timber has its top and underside apart
        }

        /// <summary>Whether someone in one of the rooms can see a place on something that faces <paramref name="normal"/>.</summary>
        public bool InSight(Vector3 place, Vector3 normal)
        {
            Vector3 before = place + normal * 0.01f;
            foreach (Vector3 eye in _eyes.OrderBy(e => (e - place).sqrMagnitude))
            {
                if ((eye - place).sqrMagnitude > Far * Far) return false;
                if (Vector3.Dot(eye - before, normal) > 0f && !Physics.Linecast(eye, before, ~0, QueryTriggerInteraction.Ignore)) return true;
            }
            return false;
        }

        private static bool IsBlock(Mesh mesh) =>
            mesh != null && (mesh.name == "Cube" || mesh.name == "Timber") && mesh.bounds.extents == Vector3.one * 0.5f;
    }
}
