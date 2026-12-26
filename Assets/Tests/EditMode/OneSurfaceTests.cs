using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// Wherever one looks in a map there is one surface to see. Where two of different stuff lie in one plane they show through
    /// each other in shreds, and these flicker as one walks: the crypt's end wall did, against the back of the hall's (2026-12-26).
    /// </summary>
    public sealed class OneSurfaceTests
    {
        // How close to each other two surfaces fight, metres, and how far from the eye it is worth looking for them.
        private const float Close = 0.002f, Far = 40f;
        // How far apart the places are one looks from, and how many ways one looks from each.
        private const float Apart = 3.5f;
        private const int Ways = 3000;
        private const float Eyes = 1.65f;
        // Fewer looks than this met the same two: a speck where two parts of a model touch.
        private const int Speck = 6;
        // From this place in the order of drawing on, a thing is looked through, and what it is laid over shows as it should.
        private const int SeenThrough = 2500;

        [TestCase("AshfordManorGreybox", "ManorConfig")]
        [TestCase("UndercityGreybox", "UndercityLayout")]
        public void NoTwoSurfaces_LieInOnePlace(string map, string config)
        {
            Scene scene = EditorSceneManager.OpenScene($"Assets/Gravelight/Scenes/{map}.unity", OpenSceneMode.Additive);
            try
            {
                Transform root = scene.GetRootGameObjects().Select(g => g.transform).First(t => t.Find("Structure") != null);
                var drawn = new Dictionary<Collider, Renderer>();
                foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!r.enabled || !r.TryGetComponent(out MeshFilter shape) || shape.sharedMesh == null || shape.sharedMesh.triangles.Length < 3) continue;
                    MeshCollider felt = r.gameObject.AddComponent<MeshCollider>();   // as it is drawn, not as one bumps into it
                    felt.sharedMesh = shape.sharedMesh;
                    drawn[felt] = r;
                }
                Physics.SyncTransforms();

                var layout = AssetDatabase.LoadAssetAtPath<ManorConfig>($"Assets/Gravelight/Config/{config}.asset");
                var fights = new Dictionary<string, (int count, Vector3 at)>();
                int looked = 0;
                foreach (ManorRoom room in layout.Rooms)
                    foreach (Vector2 stand in Stands(room))
                    {
                        var eye = new Vector3(stand.x, Eyes, stand.y);
                        for (int i = 0; i < Ways; i++)
                        {
                            RaycastHit[] hits = Physics.RaycastAll(eye, Way(i), Far, ~0, QueryTriggerInteraction.Ignore).Where(h => drawn.ContainsKey(h.collider)).OrderBy(h => h.distance).Take(2).ToArray();
                            looked++;
                            if (hits.Length < 2) continue;
                            float apart = (hits[1].distance - hits[0].distance) * Mathf.Abs(Vector3.Dot(hits[0].normal, Way(i)));
                            if (apart > Close || Vector3.Dot(hits[0].normal, hits[1].normal) < 0.995f) continue;
                            Renderer a = drawn[hits[0].collider], b = drawn[hits[1].collider];
                            if (a.sharedMaterials.Intersect(b.sharedMaterials).Any()) continue;   // of one stuff: it looks the same whichever is seen
                            if (a.sharedMaterials.Concat(b.sharedMaterials).Any(m => m != null && m.renderQueue > SeenThrough)) continue;
                            string pair = string.CompareOrdinal(Name(a), Name(b)) < 0 ? $"{Name(a)} and {Name(b)}" : $"{Name(b)} and {Name(a)}";
                            fights.TryGetValue(pair, out (int count, Vector3 at) known);
                            fights[pair] = (known.count + 1, hits[0].point);
                        }
                    }
                foreach (string speck in fights.Where(f => f.Value.count < Speck).Select(f => f.Key).ToList()) fights.Remove(speck);
                Assert.Greater(looked, 50000, "looked round in every room");
                Assert.IsEmpty(fights, $"{fights.Count} pairs:\n" + string.Join("\n", fights.OrderByDescending(f => f.Value.count).Select(f => $"{f.Value.count} x {f.Key}, last at {f.Value.at}")));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static string Name(Renderer r) => $"{r.transform.parent.name}/{r.name}";

        private static IEnumerable<Vector2> Stands(ManorRoom room)
        {
            Vector2 half = room.Size * 0.5f - Vector2.one * 1.2f;
            int nx = Mathf.Max(1, Mathf.RoundToInt(half.x * 2f / Apart)), nz = Mathf.Max(1, Mathf.RoundToInt(half.y * 2f / Apart));
            for (int x = 0; x < nx; x++)
                for (int z = 0; z < nz; z++)
                    yield return room.Center + new Vector2(half.x * ((x + 0.5f) / nx * 2f - 1f), half.y * ((z + 0.5f) / nz * 2f - 1f));
        }

        // Ways spread evenly over all directions.
        private static Vector3 Way(int i)
        {
            float up = 1f - (i + 0.5f) / Ways * 2f, round = i * 2.39996323f, across = Mathf.Sqrt(1f - up * up);
            return new Vector3(Mathf.Cos(round) * across, up, Mathf.Sin(round) * across);
        }
    }
}
