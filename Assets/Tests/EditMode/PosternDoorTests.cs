using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Raid;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// The treasury's postern door as it is built. Its model was fitted hinge pins and all: a hand's breadth of the locked
    /// doorway stood open beside it, its round head was up inside the wall, and it turned about the edge with the ring on
    /// it (model pass, 2026-12-25).
    /// </summary>
    public sealed class PosternDoorTests
    {
        // How close together the lines of sight are, how much of the threshold may be open, and the leaf's half thickness, metres.
        private const float Step = 0.02f, Threshold = 0.05f, Half = 0.05f;

        private Scene _scene;
        private LockedDoor _door;
        private Transform _hinge;
        private float _wide, _tall;

        [OneTimeSetUp]
        public void OpenTheManor()
        {
            _scene = EditorSceneManager.OpenScene("Assets/Gravelight/Scenes/AshfordManorGreybox.unity", OpenSceneMode.Additive);
            _door = _scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<LockedDoor>(true)).Single();
            _hinge = _door.transform.Find("Hinge");
            var layout = AssetDatabase.LoadAssetAtPath<ManorConfig>("Assets/Gravelight/Config/ManorConfig.asset");
            _wide = layout.WidthOf(layout.PosternDoors[0]);
            _tall = Mathf.Min(layout.DoorHeight, layout.WallHeight - 0.3f);
        }

        [OneTimeTearDown]
        public void CloseTheManor() => EditorSceneManager.CloseScene(_scene, true);

        [Test]
        public void Closed_NothingIsSeenPastIt()
        {
            List<Vector3> faces = Drawn(_door.transform);
            // From one step inside its left edge to one step inside its right, and from the threshold to a step under the lintel.
            int across = Mathf.RoundToInt(_wide / Step) - 2, up = Mathf.FloorToInt((_tall - Threshold - Step) / Step);
            var shut = new bool[across + 1, up + 1];
            for (int t = 0; t < faces.Count; t += 3)
            {
                Vector2 a = faces[t], b = faces[t + 1], c = faces[t + 2];
                Vector2 low = Vector2.Min(a, Vector2.Min(b, c)), high = Vector2.Max(a, Vector2.Max(b, c));
                for (int i = Mathf.Max(0, Column(low.x)); i <= Mathf.Min(across, Column(high.x) + 1); i++)
                    for (int j = Mathf.Max(0, Row(low.y)); j <= Mathf.Min(up, Row(high.y) + 1); j++)
                        if (!shut[i, j] && Inside(At(i, j), a, b, c)) shut[i, j] = true;
            }
            int open = 0;
            float left = float.MaxValue, right = float.MinValue;
            for (int i = 0; i <= across; i++)
                for (int j = 0; j <= up; j++)
                    if (!shut[i, j])
                    {
                        open++;
                        left = Mathf.Min(left, At(i, j).x);
                        right = Mathf.Max(right, At(i, j).x);
                    }
            Assert.AreEqual(0, open, $"{100f * open / shut.Length:0.0} % of the doorway is open beside the closed door, between {left:0.00} and {right:0.00} m from its middle");
        }

        [Test]
        public void ItIsNoBigger_ThanItsDoorway()
        {
            List<Vector3> faces = Drawn(_door.transform);
            Assert.LessOrEqual(faces.Max(p => p.y), _tall + 0.005f, "its head is not up inside the wall, to come out of it as the door opens");
            Assert.LessOrEqual(faces.Max(p => Mathf.Abs(p.x)), _wide * 0.5f + 0.005f, "nor its edges");
        }

        [Test]
        public void ItsRing_IsOnTheEdgeThatSwings()
        {
            List<Vector3> faces = Drawn(_hinge);
            // Between the irons and away from the ring there is only the leaf.
            float[] leaf = faces.Where(p => p.x > _wide * 0.4f && p.x < _wide * 0.6f && p.y > 1.2f && p.y < 1.8f).Select(p => p.z).ToArray();
            Assert.IsNotEmpty(leaf, "a leaf");
            // One face has the irons right across it; on the other nothing but the ring stands out.
            float[] before = faces.Where(p => p.z < leaf.Min() - 0.03f).Select(p => p.x).ToArray(), behind = faces.Where(p => p.z > leaf.Max() + 0.03f).Select(p => p.x).ToArray();
            Assert.IsNotEmpty(before, "irons or a ring on one face");
            Assert.IsNotEmpty(behind, "and on the other");
            float[] ring = before.Max() - before.Min() < behind.Max() - behind.Min() ? before : behind;
            Assert.Less(ring.Max() - ring.Min(), _wide * 0.3f, "a ring to pull it by");
            Assert.Greater(ring.Average(), _wide * 0.6f, "the ring's distance from the edge the door turns about");
        }

        [Test]
        public void Opening_ItMeetsNoFurniture()
        {
            Transform decor = _door.transform.parent.Find("Decor");
            if (decor == null) decor = _scene.GetRootGameObjects().Select(g => g.transform.Find("Decor")).First(d => d != null);
            var met = new HashSet<string>();
            foreach (MeshFilter part in decor.GetComponentsInChildren<MeshFilter>())
            {
                if (part.sharedMesh == null || (part.transform.position - _hinge.position).sqrMagnitude > 25f) continue;
                Transform piece = part.transform;
                while (piece.parent != decor) piece = piece.parent;
                foreach (Vector3 point in part.sharedMesh.vertices)
                {
                    Vector3 p = _door.transform.InverseTransformPoint(part.transform.TransformPoint(point)) - _hinge.localPosition;
                    float away = new Vector2(p.x, p.z).magnitude;
                    if (p.y > _tall || away > _wide || away < Half) continue;
                    float turned = Mathf.Atan2(Mathf.Abs(p.z), p.x) * Mathf.Rad2Deg, slack = Mathf.Asin(Half / away) * Mathf.Rad2Deg;
                    if (turned < 90f + slack) met.Add($"{piece.name} at {piece.position}");
                }
            }
            Assert.IsEmpty(met, "the door swings through: " + string.Join(", ", met));
        }

        private int Column(float x) => Mathf.FloorToInt((x + _wide * 0.5f - Step) / Step);
        private int Row(float y) => Mathf.FloorToInt((y - Threshold) / Step);
        private Vector2 At(int i, int j) => new Vector2(-_wide * 0.5f + Step + i * Step, Threshold + j * Step);

        private static bool Inside(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float x = Turn(a, b, p), y = Turn(b, c, p), z = Turn(c, a, p);
            return (x >= 0f && y >= 0f && z >= 0f) || (x <= 0f && y <= 0f && z <= 0f);
        }

        private static float Turn(Vector2 a, Vector2 b, Vector2 p) => (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);

        // Every face of the door that is drawn, three points each, as seen from "frame".
        private List<Vector3> Drawn(Transform frame)
        {
            var faces = new List<Vector3>();
            foreach (MeshRenderer r in _door.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled || !r.TryGetComponent(out MeshFilter f) || f.sharedMesh == null) continue;
                Vector3[] points = f.sharedMesh.vertices.Select(p => frame.InverseTransformPoint(r.transform.TransformPoint(p))).ToArray();
                faces.AddRange(f.sharedMesh.triangles.Select(i => points[i]));
            }
            Assert.IsNotEmpty(faces, "the door is drawn");
            return faces;
        }
    }
}
