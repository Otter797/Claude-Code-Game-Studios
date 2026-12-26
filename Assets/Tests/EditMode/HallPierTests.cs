using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// What holds up the Great Hall's girders. It was four plain blocks, 1.2 m thick, in the boards of an old door (2026-12-25).
    /// This is the manor as it is built.
    /// </summary>
    public sealed class HallPierTests
    {
        private const int Piers = 4;
        // How far what stops one may lie from what one sees, metres: an arrow that strikes a pier must not hang in the air beside it.
        private const float Fit = 0.05f;
        private const float Touching = 0.01f;

        private Scene _scene;
        private readonly List<Transform> _piers = new List<Transform>();
        private readonly List<GameObject> _made = new List<GameObject>();

        [SetUp]
        public void OpenTheManor()
        {
            _scene = EditorSceneManager.OpenScene("Assets/Gravelight/Scenes/AshfordManorGreybox.unity", OpenSceneMode.Additive);
            Transform structure = _scene.GetRootGameObjects().Select(g => g.transform.Find("Structure")).First(t => t != null);
            _piers.AddRange(structure.Cast<Transform>().Where(t => t.name.StartsWith("Pillar")));
            Assert.AreEqual(Piers, _piers.Count, "piers in the hall");
        }

        [TearDown]
        public void Close()
        {
            _made.ForEach(Object.DestroyImmediate);
            _made.Clear();
            _piers.Clear();
            EditorSceneManager.CloseScene(_scene, true);
        }

        private static List<Renderer> Shown(Transform pier) => pier.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToList();

        [Test]
        public void AHallPier_IsDressedStone_NotABlockOfBoards()
        {
            foreach (Transform pier in _piers)
            {
                List<Renderer> shown = Shown(pier);
                Assert.IsNotEmpty(shown, pier.name + " can be seen");
                foreach (Renderer r in shown)
                {
                    foreach (Material m in r.sharedMaterials) StringAssert.DoesNotContain("Timber", m.name, pier.name);
                    Assert.Greater(r.GetComponent<MeshFilter>().sharedMesh.vertexCount, 200, pier.name + " has a shape: a foot, courses and a head");
                }
            }
        }

        [Test]
        public void AHallPier_StandsOnTheFloor_AndCarriesTheTimberAboveIt()
        {
            List<Renderer> all = _scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Renderer>()).Where(r => r.enabled).ToList();
            foreach (Transform pier in _piers)
            {
                Bounds b = Shown(pier).Select(r => r.bounds).Aggregate((a, c) => { a.Encapsulate(c); return a; });
                Assert.AreEqual(0f, b.min.y, Touching, pier.name + ": its foot");
                IEnumerable<Renderer> carried = all.Where(r => !r.transform.IsChildOf(pier) && Mathf.Abs(r.bounds.min.y - b.max.y) < Touching
                    && r.bounds.min.x < b.center.x && r.bounds.max.x > b.center.x && r.bounds.min.z < b.center.z && r.bounds.max.z > b.center.z);
                Assert.IsNotEmpty(carried, $"{pier.name} ends at {b.max.y:0.00} m: what rests on it?");
            }
        }

        [Test]
        public void WhatStopsYouAtAHallPier_IsWhatYouSee()
        {
            var wrong = new List<string>();
            foreach (Transform pier in _piers)
            {
                Collider[] stops = pier.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger && c.enabled).ToArray();
                Assert.IsNotEmpty(stops, pier.name + " stops one");
                List<Collider> seen = Shown(pier).Select(r =>
                {
                    var copy = new GameObject("Seen");
                    _made.Add(copy);
                    copy.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                    copy.transform.localScale = r.transform.lossyScale;
                    var c = copy.AddComponent<MeshCollider>();
                    c.sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
                    return (Collider)c;
                }).ToList();
                Physics.SyncTransforms();
                foreach (float height in new[] { 0.15f, 0.9f, 1.6f, 2.4f })
                    for (int way = 0; way < 16; way++)
                    {
                        Vector3 from = Quaternion.Euler(0f, way * 22.5f + 3f, 0f) * Vector3.forward * 3f, at = new Vector3(pier.position.x, height, pier.position.z);
                        float stopped = Nearest(stops, at + from, -from), looked = Nearest(seen, at + from, -from);
                        if (Mathf.Abs(stopped - looked) > Fit) wrong.Add($"{pier.name}, {height} m up, {way * 22.5f:0} degrees round: stopped {(looked - stopped) * 100f:0} cm before it");
                    }
            }
            Assert.IsEmpty(wrong, wrong.Count + " places:\n" + string.Join("\n", wrong));
        }

        private static float Nearest(IEnumerable<Collider> of, Vector3 from, Vector3 way)
        {
            float nearest = float.MaxValue;
            foreach (Collider c in of)
                if (c.Raycast(new Ray(from, way.normalized), out RaycastHit hit, way.magnitude)) nearest = Mathf.Min(nearest, hit.distance);
            return nearest;
        }
    }
}
