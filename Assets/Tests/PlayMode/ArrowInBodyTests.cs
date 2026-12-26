using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>
    /// An arrow stays in whom it strikes. It used to be gone at once: one saw it fly, and the enemy flinch from nothing (model
    /// audit, 2026-12-25). Each enemy is shot at from all sides, and the shaft must go in through the skin as it is drawn: the
    /// zones that decide what is hit are rougher than the body.
    /// </summary>
    public sealed class ArrowInBodyTests : EffectStage
    {
        private static readonly string[] Everyone = { "BanditConfig", "ThiefConfig", "SkeletonConfig", "GraveKnightConfig", "GhoulConfig", "CultistConfig", "HoundConfig" };
        private const string Longbow = Config + "LongbowConfig.asset";
        private const float From = 1.6f, Speed = 55f;
        // How much of an arrow may be in a body, metres: enough to hold, and not so much that its point must come out behind.
        private const float Least = 0.015f, Most = 0.42f;
        // Of those that were in it, how many may have lost hold of a body that has moved about since: where it folds, its skin slides over its bones.
        private const float MayComeLoose = 0.1f;

        private BanditConfig _type;

        private BanditAI Spawn(string who, float blocks = 0f)
        {
            _type = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<BanditConfig>(Config + who + ".asset"));
            Assume.That(_type.Model, Is.Not.Null, "its model may not be shared, so a copy of the project can be without it");
            Assume.That(EnemyModel.MissingMesh(_type.Model), Is.False);
            _type.AttackCooldown = new Vector2(100f, 100f);
            _type.DetectionRadius = 0.5f;   // it stands still
            _type.MaxHealth = 100000f;
            _type.BlockChance = blocks;
            _type.StaggerDuration = 0f;
            Build(PlayerClass.Ranger, new SkillId[0], new Vector3(0f, 0f, 14f));
            return Gravelight.Game.ArenaBuilder.SpawnBandit(_type, Make<ArenaConfig>(), Arena.Player, new Vector3(2.5f, 0f, 6f), Arena.Root.transform,
                new Material(Shader.Find("HDRP/Lit")), new Material(Shader.Find("HDRP/Lit")), false);
        }

        [TearDown]
        public void Forget() => Object.Destroy(_type);

        private static BowConfig Bow() => UnityEditor.AssetDatabase.LoadAssetAtPath<BowConfig>(Longbow);

        [UnityTest]
        public IEnumerator AnArrow_StaysInWhomItStrikes([ValueSource(nameof(Everyone))] string who)
        {
            BanditAI enemy = Spawn(who);
            yield return new WaitForSeconds(0.4f);
            var moves = enemy.GetComponentInChildren<Animation>();
            moves.enabled = false;   // it holds still until they are in it
            var arrows = new List<(ArrowProjectile arrow, string how)>();
            foreach (float round in new[] { 0f, 90f, 180f, 270f })
                foreach (float high in new[] { 0.2f, 0.45f, 0.66f, 0.8f, 0.93f })
                    foreach (float aside in new[] { -0.16f, 0f, 0.16f })
                    {
                        Quaternion turn = enemy.transform.rotation * Quaternion.Euler(0f, round, 0f);
                        Vector3 at = enemy.transform.position + Vector3.up * (high * enemy.HitHeight) + turn * Vector3.right * aside;
                        ArrowProjectile arrow = ArrowProjectile.Loose(Arena.Player, at + turn * Vector3.forward * From, turn * Vector3.back * Speed, 1f, Bow());
                        arrows.Add((arrow, $"from {round:0} degrees round, {high:0.00} of its height, {aside:0.00} m aside"));
                    }
            yield return new WaitForSeconds(0.25f);

            var struck = arrows.Where(a => a.arrow != null && a.arrow.transform.IsChildOf(enemy.transform)).ToList();
            Assert.Greater(struck.Count, 12, "arrows that are in it");
            List<string> wrong = Wrong(enemy, struck, true);
            Assert.IsEmpty(wrong, $"{wrong.Count} of {struck.Count}:\n" + string.Join("\n", wrong));

            moves.enabled = true;
            string blow = moves.Cast<AnimationState>().First(s => s.name.EndsWith(_type.AttackClip)).name;
            enemy.GetComponent<EnemyModel>().enabled = false;
            moves.Play(blow);
            yield return new WaitForSeconds(moves[blow].length * 0.45f);
            wrong = Wrong(enemy, struck, false);
            Assert.LessOrEqual(wrong.Count, struck.Count * MayComeLoose, $"in a blow, {wrong.Count} of {struck.Count}:\n" + string.Join("\n", wrong));
        }

        // The arrows that are not in a body as they should be. (An arm that swings may cross the shaft of one that is in the chest: how far one is in is only asked of a body that holds still.)
        private static List<string> Wrong(BanditAI enemy, List<(ArrowProjectile arrow, string how)> struck, bool holdsStill)
        {
            List<Vector3> skin = Skin(enemy.gameObject);
            Assert.Greater(skin.Count, 300, "the enemy shows its model");
            var wrong = new List<string>();
            foreach ((ArrowProjectile arrow, string how) in struck)
            {
                (Vector3 tail, Vector3 point) = Shaft(arrow);
                float inside = Inside(tail, point, skin);
                if (inside < (holdsStill ? Least : 0.0001f)) wrong.Add($"{how}: it hangs beside the body");
                else if (holdsStill && inside > Most) wrong.Add($"{how}: {inside:0.00} m of it is in the body");
            }
            return wrong;
        }

        [UnityTest]
        public IEnumerator AnArrow_GoesWhereTheBodyGoes_AndWithIt()
        {
            BanditAI enemy = Spawn("SkeletonConfig");
            yield return new WaitForSeconds(0.3f);
            Vector3 chest = enemy.transform.position + Vector3.up * (0.7f * enemy.HitHeight);
            ArrowProjectile arrow = ArrowProjectile.Loose(Arena.Player, chest + Vector3.back * From, Vector3.forward * Speed, 1f, Bow());
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(arrow != null && arrow.IsStuck, "it is in the body");
            Vector3 was = arrow.transform.position;

            enemy.GetComponent<CharacterController>().enabled = false;
            enemy.transform.position += Vector3.right * 2f;
            yield return null;
            Assert.AreEqual(2f, arrow.transform.position.x - was.x, 0.15f, "it goes where the body goes");

            enemy.gameObject.SetActive(false);
            yield return null;
            Assert.IsTrue(arrow == null, "and is gone with it: the body may be used again");
        }

        [UnityTest]
        public IEnumerator AnArrowCaughtWithAShield_StaysInTheShield()
        {
            BanditAI knight = Spawn("GraveKnightConfig", 1f);
            yield return new WaitForSeconds(0.4f);
            Transform shield = knight.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Shield" && t.GetComponentsInChildren<MeshRenderer>().Any(r => r.enabled));
            Assert.IsNotNull(shield, "the knight has a shield");
            Vector3 ahead = knight.transform.forward;
            Vector3 chest = knight.transform.position + Vector3.up * (0.65f * knight.HitHeight);
            ArrowProjectile arrow = ArrowProjectile.Loose(Arena.Player, chest + ahead * From, -ahead * Speed, 1f, Bow());
            yield return new WaitForSeconds(0.2f);

            Assert.AreEqual(1, knight.Blocks, "the shield took it");
            Assert.IsTrue(arrow != null && arrow.transform.IsChildOf(shield), "it is in the shield");
            (Vector3 tail, Vector3 point) = Shaft(arrow);
            var wood = new List<Vector3>();
            foreach (MeshFilter f in shield.GetComponentsInChildren<MeshFilter>())
            {
                if (f.GetComponentInParent<ArrowProjectile>() != null) continue;
                Vector3[] at = f.sharedMesh.vertices.Select(v => f.transform.TransformPoint(v)).ToArray();
                foreach (int i in f.sharedMesh.triangles) wood.Add(at[i]);
            }
            Assert.That(Inside(tail, point, wood), Is.InRange(0.005f, 0.2f), "metres of it that are in the wood");
        }

        // From the feathers to the point of what is drawn of it.
        private static (Vector3 tail, Vector3 point) Shaft(ArrowProjectile arrow)
        {
            Transform t = arrow.transform;
            float back = float.MaxValue, front = float.MinValue, x = 0f, y = 0f;
            int n = 0;
            foreach (Vector3 p in Points(arrow.gameObject, t))
            {
                back = Mathf.Min(back, p.z);
                front = Mathf.Max(front, p.z);
                x += p.x;
                y += p.y;
                n++;
            }
            Assert.Greater(n, 0, "an arrow is drawn");
            return (t.TransformPoint(new Vector3(x / n, y / n, back)), t.TransformPoint(new Vector3(x / n, y / n, front)));
        }

        // How far in front of the point the shaft first goes through a surface, coming from the feathers; 0 when it goes through none.
        private static float Inside(Vector3 tail, Vector3 point, List<Vector3> corners)
        {
            float length = (point - tail).magnitude, first = float.MaxValue;
            Vector3 way = (point - tail) / length;
            for (int i = 0; i + 2 < corners.Count; i += 3)
            {
                Vector3 a = corners[i], ab = corners[i + 1] - a, ac = corners[i + 2] - a, p = Vector3.Cross(way, ac);
                float det = Vector3.Dot(ab, p);
                if (Mathf.Abs(det) < 1e-12f) continue;
                Vector3 to = tail - a;
                float u = Vector3.Dot(to, p) / det;
                if (u < 0f || u > 1f) continue;
                Vector3 q = Vector3.Cross(to, ab);
                float v = Vector3.Dot(way, q) / det;
                if (v < 0f || u + v > 1f) continue;
                float s = Vector3.Dot(ac, q) / det;
                if (s >= 0f && s <= length) first = Mathf.Min(first, s);
            }
            return first > length ? 0f : length - first;
        }

        // The corners of every triangle of a body as it is posed now.
        private static List<Vector3> Skin(GameObject model)
        {
            var corners = new List<Vector3>();
            var pose = new Mesh();
            foreach (SkinnedMeshRenderer r in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!r.enabled || r.sharedMesh == null) continue;
                r.BakeMesh(pose, true);
                Vector3[] at = pose.vertices.Select(p => r.transform.TransformPoint(p)).ToArray();
                foreach (int i in pose.triangles) corners.Add(at[i]);
            }
            Object.Destroy(pose);
            return corners;
        }
    }
}
