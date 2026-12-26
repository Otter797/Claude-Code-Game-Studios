using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Loot;
using Gravelight.Raid;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// What opens has room to: a chest's lid swings back over the ground behind it, and must not end up in the wall there.
    /// These are the maps as they are built, with everything in them that opens opened.
    /// </summary>
    public sealed class OpenedLidTests
    {
        // How deep in a wall counts as in it, and how far ahead of a thing to look for the wall behind it, metres.
        private const float In = 0.01f, Ahead = 1f;

        [TestCase("AshfordManorGreybox", 15)]
        [TestCase("UndercityGreybox", 15)]
        public void WhatIsOpened_DoesNotGoIntoTheWallBehindIt(string map, int atLeast)
        {
            Scene scene = EditorSceneManager.OpenScene($"Assets/Gravelight/Scenes/{map}.unity", OpenSceneMode.Additive);
            try
            {
                Transform root = scene.GetRootGameObjects().Select(g => g.transform).First(t => t.Find("Structure") != null), structure = root.Find("Structure");
                // The timbers of a wall stop nobody: here they are felt for, as they are drawn.
                foreach (MeshFilter part in structure.GetComponentsInChildren<MeshFilter>())
                    if (part.sharedMesh != null && !part.TryGetComponent(out Collider _) && part.TryGetComponent(out Renderer drawn) && drawn.enabled)
                        part.gameObject.AddComponent<MeshCollider>().sharedMesh = part.sharedMesh;
                Physics.SyncTransforms();

                var wrong = new List<string>();
                int opened = 0;
                foreach (Component thing in root.GetComponentsInChildren<LockedChest>().Cast<Component>().Concat(root.GetComponentsInChildren<LootInteractable>()))
                {
                    if (thing is LootInteractable pocket && pocket.Kind == LootKind.Pickpocket) continue;
                    float before = Depth(thing.transform, structure);
                    Open(thing);
                    float after = Depth(thing.transform, structure);
                    opened++;
                    if (after > Mathf.Max(before, In) + 0.001f) wrong.Add($"{thing.name} at {thing.transform.position} is {after * 100f:0.0} cm in the wall behind it once it is open ({before * 100f:0.0} cm while it is shut)");
                }
                Assert.GreaterOrEqual(opened, atLeast, "things that open");
                Assert.IsEmpty(wrong, $"{wrong.Count} of {opened}:\n" + string.Join("\n", wrong));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void Open(Component thing)
        {
            if (thing is LootInteractable loot)
            {
                loot.ShowOpened();
                return;
            }
            var lid = thing.GetComponentInChildren<Animation>(true);
            Assert.IsTrue(lid != null && lid.clip != null, thing.name + " has a lid that opens");
            lid.clip.SampleAnimation(lid.gameObject, lid.clip.length);
        }

        // How deep the deepest of all that is drawn of a thing lies behind the face of what is behind it, metres.
        private static float Depth(Transform thing, Transform structure)
        {
            Vector3 ahead = thing.forward;
            float deepest = 0f;
            foreach (Vector3 p in Points(thing))
                foreach (RaycastHit hit in Physics.RaycastAll(p + ahead * Ahead, -ahead, Ahead, ~0, QueryTriggerInteraction.Ignore))
                    if (hit.collider.transform.IsChildOf(structure)) deepest = Mathf.Max(deepest, Ahead - hit.distance);
            return deepest;
        }

        // Every centimetre that some of a thing is in.
        private static IEnumerable<Vector3> Points(Transform thing)
        {
            var seen = new HashSet<Vector3Int>();
            var shape = new Mesh();
            foreach (Renderer drawn in thing.GetComponentsInChildren<Renderer>())
            {
                if (!drawn.enabled) continue;
                Mesh mesh = drawn.TryGetComponent(out MeshFilter part) ? part.sharedMesh : null;
                if (drawn is SkinnedMeshRenderer skin) skin.BakeMesh(mesh = shape, true);
                if (mesh == null) continue;
                foreach (Vector3 v in mesh.vertices)
                {
                    Vector3 p = drawn.transform.TransformPoint(v);
                    if (seen.Add(Vector3Int.RoundToInt(p * 100f))) yield return p;
                }
            }
            Object.DestroyImmediate(shape);
        }
    }
}
