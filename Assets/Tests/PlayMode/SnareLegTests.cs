using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Skills;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>A snare shuts on a leg of whoever walks into it, and not on the air between their legs (effects tour, 2026-12-25).</summary>
    public sealed class SnareLegTests : EffectStage
    {
        private static readonly string[] Everyone = { "BanditConfig", "ThiefConfig", "SkeletonConfig", "GraveKnightConfig", "GhoulConfig", "CultistConfig", "HoundConfig" };
        // The space a shut trap holds: how far from its middle, and how high over the floor from and to, metres.
        private const float Held = 0.09f, From = 0.05f, To = 0.24f;
        private const int Enough = 6;

        [UnityTest]
        public IEnumerator ASnare_ShutsRoundALeg([ValueSource(nameof(Everyone))] string who)
        {
            BanditConfig enemy = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<BanditConfig>(Config + who + ".asset"));
            Assume.That(enemy.Model, Is.Not.Null, "its model may not be shared, so a copy of the project can be without it");
            Assume.That(EnemyModel.MissingMesh(enemy.Model), Is.False);
            enemy.AttackCooldown = new Vector2(100f, 100f);
            enemy.DetectionRadius = 0.5f;   // it stands still
            Build(PlayerClass.Ranger, new SkillId[0], new Vector3(0f, 0f, 6f));
            BanditAI caught = Gravelight.Game.ArenaBuilder.SpawnBandit(enemy, Make<ArenaConfig>(), Arena.Player, new Vector3(2.5f, 0f, 4f), Arena.Root.transform,
                new Material(Shader.Find("HDRP/Lit")), new Material(Shader.Find("HDRP/Lit")), false);
            yield return new WaitForSeconds(0.3f);

            SnareTrap.Place(caught.transform.position + new Vector3(0.12f, 0f, -0.1f), 0.6f, 3f, 10f);
            for (float until = Time.time + 1f; Time.time < until && Object.FindFirstObjectByType<SprungSnare>() == null;) yield return null;
            SprungSnare snare = Object.FindFirstObjectByType<SprungSnare>();
            Assert.IsNotNull(snare, "it shuts");
            yield return new WaitForSeconds(0.4f);

            List<Vector3> skin = Skin(caught.gameObject);
            Assert.Greater(skin.Count, 100, "the enemy shows its model");
            Vector3 trap = snare.transform.position;
            int inside = skin.Count(p => p.y - trap.y > From && p.y - trap.y < To && Vector3.ProjectOnPlane(p - trap, Vector3.up).magnitude < Held);
            float nearest = skin.Where(p => p.y - trap.y > From && p.y - trap.y < To).Min(p => Vector3.ProjectOnPlane(p - trap, Vector3.up).magnitude);
            Assert.GreaterOrEqual(inside, Enough, $"points of its skin in the shut trap; the nearest is {nearest:0.00} m from the middle of it");
            Object.Destroy(enemy);
        }

        // Every point of a model as it is posed now.
        private static List<Vector3> Skin(GameObject model)
        {
            var points = new List<Vector3>();
            var pose = new Mesh();
            foreach (SkinnedMeshRenderer r in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!r.enabled || r.sharedMesh == null) continue;
                r.BakeMesh(pose, true);
                foreach (Vector3 p in pose.vertices) points.Add(r.transform.TransformPoint(p));
            }
            Object.Destroy(pose);
            return points;
        }
    }
}
