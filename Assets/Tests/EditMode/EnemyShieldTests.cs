using System.Collections.Generic;
using System.Linq;
using Gravelight.Combat;
using Gravelight.Config;
using Gravelight.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// A shield is the right way round on the arm that carries it: its front to whoever it is held against, its straps behind it with
    /// the arm in them. The grave knight wore his inside out until 2026-12-29. Looked at on the enemies' models and on those in the maps.
    /// </summary>
    public sealed class EnemyShieldTests
    {
        private const string RosterPath = "Assets/Gravelight/Config/EnemyRoster.asset";
        // The straps of a shield are of this; one without any is held by a grip. The strap for the hand is another part, looked at in EnemyGripTests.
        private const string Straps = "Leather", HandStrap = "ShieldStrap";
        // What an enemy holds is under one of these in its hand.
        private static readonly string[] Holders = { "Weapon", "Sword", BodyHold.ShieldName };
        // How far the middle of a shield stands out before its rim, as a share of its length: at least so much.
        private const float Bulge = 0.01f;
        // How far the forearm may lie beside the middle of the straps, and how far its bone is from where the boards begin, as shares of its length:
        // so close, and it goes through them; so far, and they hang in the air.
        private const float BesideStraps = 0.2f, BoardsNear = 0.15f, BoardsFar = 0.35f;

        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject made in _made)
                if (made != null) Object.DestroyImmediate(made);
            _made.Clear();
        }

        [Test]
        public void AShield_IsTheRightWayRound_OnTheArmThatCarriesIt()
        {
            var roster = AssetDatabase.LoadAssetAtPath<EnemyRoster>(RosterPath);
            Assume.That(roster != null, "the enemy roster is not in this copy of the project");
            var wrong = new List<string>();
            int looked = 0;
            foreach (BanditConfig config in roster.Configs)
            {
                if (config == null || !config.Shield || config.Model == null || EnemyModel.MissingMesh(config.Model)) continue;
                var stand = new GameObject("Stand");
                _made.Add(stand);
                looked += Look(config.name, EnemyModel.Place(config, stand.transform).transform, wrong);
            }
            Assume.That(looked > 0, "no enemy model with a shield is in this copy of the project");
            Assert.IsEmpty(wrong, $"{looked} shields:\n" + string.Join("\n", wrong));
        }

        [TestCase("AshfordManorGreybox", 3)]
        [TestCase("UndercityGreybox", 4)]
        public void InTheMap_AnEnemyHoldsItsThings_AsItsModelDoes(string map, int shields)
        {
            Scene scene = EditorSceneManager.OpenScene($"Assets/Gravelight/Scenes/{map}.unity", OpenSceneMode.Additive);
            try
            {
                var wrong = new List<string>();
                int looked = 0;
                foreach (BanditAI enemy in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<BanditAI>(true)))
                {
                    string who = $"{enemy.name} at {enemy.transform.position}";
                    looked += Look(who, enemy.transform, wrong);
                    wrong.AddRange(Differs(enemy).Select(fault => $"{who}: {fault}. Build the map again"));
                }
                Assert.AreEqual(shields, looked, "enemies with a shield");
                Assert.IsEmpty(wrong, string.Join("\n", wrong));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // A body in a map is a copy of its model from when the map was built: what it holds must be where the model has it now.
        private static IEnumerable<string> Differs(BanditAI enemy)
        {
            GameObject model = enemy.Config != null ? enemy.Config.Model : null;
            if (model == null || EnemyModel.MissingMesh(model)) yield break;
            foreach (Transform holder in model.GetComponentsInChildren<Transform>(true).Where(t => Holders.Contains(t.name) && t.parent != null && t.parent.parent != null))
            {
                Transform here = enemy.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == holder.name && t.parent.name == holder.parent.name);
                Transform[] parts = holder.GetComponentsInChildren<Transform>(true), has = here != null ? here.GetComponentsInChildren<Transform>(true) : new Transform[0];
                if (!parts.Select(t => t.name).SequenceEqual(has.Select(t => t.name))) { yield return $"its {holder.name} is not made of the parts that its model's is"; continue; }
                for (int i = 0; i < parts.Length; i++)
                {
                    float off = Vector3.Distance(parts[i].localPosition, has[i].localPosition) * Mathf.Abs(has[i].parent.lossyScale.y), turned = Quaternion.Angle(parts[i].localRotation, has[i].localRotation);
                    if (off > 0.001f || turned > 0.5f) yield return $"{parts[i].name} is {off * 1000f:0} mm from where its model has it, and turned by {turned:0} degrees";
                }
            }
        }

        // Every shield under "body" that is shown; what is wrong with it goes on the list.
        private static int Look(string who, Transform body, List<string> wrong)
        {
            int looked = 0;
            foreach (Transform holder in body.GetComponentsInChildren<Transform>(true).Where(t => t.name == BodyHold.ShieldName))
            {
                MeshFilter[] parts = holder.GetComponentsInChildren<MeshFilter>(true)
                    .Where(f => f.sharedMesh != null && !f.name.StartsWith(HandStrap) && f.TryGetComponent(out Renderer r) && r.enabled).ToArray();
                if (parts.Length == 0) continue;   // the simple shapes that the model stands in for
                looked++;
                wrong.AddRange(Faults(holder, parts).Select(fault => $"{who}: {fault}"));
            }
            return looked;
        }

        private static IEnumerable<string> Faults(Transform holder, MeshFilter[] parts)
        {
            // Seen from the arm: across it, along it to the hand, and out through the shield.
            Vector3 elbow = holder.parent.parent.position, wrist = holder.parent.position, along = (wrist - elbow).normalized;
            float arm = Vector3.Distance(elbow, wrist);
            Vector3 middle = Vector3.zero;
            float all = 0f;
            var surfaces = new List<(Vector3 a, Vector3 b, Vector3 c, bool strap)>();
            foreach (MeshFilter part in parts)
            {
                bool strap = part.GetComponent<Renderer>().sharedMaterial.name.Contains(Straps);
                Vector3[] v = part.sharedMesh.vertices.Select(p => part.transform.TransformPoint(p)).ToArray();
                int[] t = part.sharedMesh.triangles;
                for (int i = 0; i < t.Length; i += 3)
                {
                    surfaces.Add((v[t[i]], v[t[i + 1]], v[t[i + 2]], strap));
                    float size = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]).magnitude;
                    middle += (v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3f * size;
                    all += size;
                }
            }
            Vector3 bone = elbow + along * Vector3.Dot(holder.position - elbow, along);
            Vector3 outward = Vector3.ProjectOnPlane(holder.forward, along).normalized;
            if (Vector3.Dot(middle / all - bone, outward) <= 0f) yield return "the arm is not behind it";
            Quaternion turn = Quaternion.Inverse(Quaternion.LookRotation(outward, along));
            Vector3 Seen(Vector3 p) => turn * (p - bone);
            surfaces = surfaces.Select(s => (Seen(s.a), Seen(s.b), Seen(s.c), s.strap)).ToList();

            // Its front is the side to which it bulges, told by how much of it there is and not by how finely it is made.
            var box = new Bounds(surfaces[0].a, Vector3.zero);
            foreach ((Vector3 a, Vector3 b, Vector3 c, bool _) in surfaces) { box.Encapsulate(a); box.Encapsulate(b); box.Encapsulate(c); }
            float From(Vector3 p) => new Vector2((p.x - box.center.x) / box.extents.x, (p.y - box.center.y) / box.extents.y).magnitude;
            float far = surfaces.Max(s => From((s.a + s.b + s.c) / 3f)), length = Mathf.Max(box.size.x, box.size.y);
            float Depth(float from, float to)
            {
                float sum = 0f, size = 0f;
                foreach ((Vector3 a, Vector3 b, Vector3 c, bool strap) in surfaces)
                {
                    Vector3 at = (a + b + c) / 3f;
                    float r = From(at) / far, s = Vector3.Cross(b - a, c - a).magnitude;
                    if (strap || r < from || r > to) continue;
                    sum += at.z * s;
                    size += s;
                }
                return sum / size;
            }
            float bulges = Depth(0f, 0.3f) - Depth(0.8f, 1f);
            if (bulges < Bulge * length) yield return $"its back is where its front should be: its middle is {bulges * 100f:0.0} cm further out than its rim";

            // The boards, all the way along the arm.
            float boards = Enumerable.Range(0, 41).Min(i => First(surfaces, 0f, Mathf.Lerp(box.min.y, box.max.y, i / 40f))) / arm;
            if (boards < BoardsNear || boards > BoardsFar) yield return $"its boards begin {boards:0.00} of the forearm's length from its bone";

            (Vector3 at, float size)[] straps = surfaces.Where(s => s.strap).Select(s => ((s.a + s.b + s.c) / 3f, Vector3.Cross(s.b - s.a, s.c - s.a).magnitude)).ToArray();
            if (straps.Length == 0) yield break;
            float whole = straps.Sum(s => s.size), shown = straps.Where(s => !(Last(surfaces, s.at.x, s.at.y) > s.at.z)).Sum(s => s.size);
            if (shown > 0.05f * whole) yield return $"{shown / whole:P0} of its straps are on the outside";
            float beside = Mathf.Abs(straps.Sum(s => s.at.x * s.size) / whole) / arm;
            if (beside > BesideStraps) yield return $"the arm lies {beside:0.00} of its length beside its straps";
        }

        // How far out a line from (x, y) on the arm first and last goes through the boards.
        private static float First(List<(Vector3 a, Vector3 b, Vector3 c, bool strap)> surfaces, float x, float y) => Through(surfaces, x, y).DefaultIfEmpty(float.MaxValue).Min();
        private static float Last(List<(Vector3 a, Vector3 b, Vector3 c, bool strap)> surfaces, float x, float y) => Through(surfaces, x, y).DefaultIfEmpty(float.MinValue).Max();

        private static IEnumerable<float> Through(List<(Vector3 a, Vector3 b, Vector3 c, bool strap)> surfaces, float x, float y)
        {
            foreach ((Vector3 a, Vector3 b, Vector3 c, bool strap) in surfaces)
            {
                if (strap) continue;
                Vector3 ab = b - a, ac = c - a;
                float d = ab.x * ac.y - ac.x * ab.y;
                if (Mathf.Abs(d) < 1e-12f) continue;
                float p = ((x - a.x) * ac.y - ac.x * (y - a.y)) / d, q = (ab.x * (y - a.y) - (x - a.x) * ab.y) / d;
                if (p >= 0f && q >= 0f && p + q <= 1f) yield return a.z + ab.z * p + ac.z * q;
            }
        }
    }
}
