using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Game;
using Gravelight.Player;
using Gravelight.Skills;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>
    /// What is shot, thrown, cast or set down is drawn with a model or a picture, with the game's own weapon settings and
    /// effects library. Plain balls, rods and blocks stood in for many of these, and looked like balls, rods and blocks.
    /// </summary>
    public sealed class BareShapeTests : EffectStage
    {
        private static readonly string[] Weapons =
        {
            "LongbowConfig", "Weapons/CrossbowConfig", "Weapons/HandCrossbowConfig", "Weapons/ThrowingKnivesConfig", "Weapons/WandConfig", "Weapons/SpellOrbConfig",
        };
        private static readonly string[] Pointed = Weapons.Take(4).ToArray();
        private static readonly SkillId[] Cast =
        {
            SkillId.Fireball, SkillId.FrostNova, SkillId.ChainLightning, SkillId.Volley, SkillId.SnareTrap, SkillId.SmokeBomb, SkillId.Caltrops,
        };

        // The plain shapes drawn now that were not drawn before (blood has a test of its own).
        private IEnumerable<string> Bare(ICollection<MeshRenderer> before) =>
            Drawn().Where(r => !before.Contains(r) && r.GetComponentInParent<BloodFx>() == null && r.TryGetComponent(out MeshFilter f) && Plain.Contains(f.sharedMesh))
                .Select(r => $"{r.transform.root.name}/{r.name}");

        [UnityTest]
        public IEnumerator AShot_IsNoBareShape([ValueSource(nameof(Weapons))] string weapon)
        {
            Build(PlayerClass.Ranger, new SkillId[0]);
            yield return null;
            List<MeshRenderer> before = Drawn();
            ArrowProjectile shot = Shoot(weapon);
            yield return null;
            CollectionAssert.IsEmpty(Bare(before));
            Assert.Greater(Drawn().Count(r => !before.Contains(r) && r.transform.IsChildOf(shot.transform)), 0, "and something is drawn");
        }

        [UnityTest]
        public IEnumerator ASkill_DrawsNoBareShape([ValueSource(nameof(Cast))] SkillId skill)
        {
            PlayerClass who = skill == SkillId.Volley || skill == SkillId.SnareTrap ? PlayerClass.Ranger : skill == SkillId.SmokeBomb || skill == SkillId.Caltrops ? PlayerClass.Rogue : PlayerClass.Wizard;
            Build(who, new[] { skill }, new Vector3(0f, 0f, 6f), new Vector3(2f, 0f, 7f));
            yield return null;
            List<MeshRenderer> before = Drawn();
            Keys.PressSkill(0);
            var bare = new HashSet<string>();
            bool drew = false;
            for (float until = Time.time + 1.3f; Time.time < until;)
            {
                yield return null;
                bare.UnionWith(Bare(before));
                drew |= Drawn().Any(r => !before.Contains(r) && r.GetComponentInParent<BloodFx>() == null && r.GetComponent<TextMesh>() == null);
            }
            CollectionAssert.IsEmpty(bare);
            Assert.IsTrue(drew, "and something is drawn");
        }

        [UnityTest]
        public IEnumerator AVolleyAimedAtSomeone_ComesDownAllRoundThem_AsItHurtsThem()
        {
            Build(PlayerClass.Ranger, new[] { SkillId.Volley }, new Vector3(0f, 0f, 6f));
            yield return null;
            RangerSkillsConfig tuning = Caster.RangerSkills;
            BanditAI aimedAt = BanditAI.Living[0];
            float unhurt = aimedAt.Health.Current, hurtAt = 0f, landedAt = 0f;
            Keys.PressSkill(0);
            for (float until = Time.time + tuning.VolleyDelay + tuning.VolleyWaveInterval * tuning.VolleyWaves + 0.4f; Time.time < until;)
            {
                yield return null;
                if (hurtAt == 0f && aimedAt.Health.Current < unhurt) hurtAt = Time.time;
                if (Landed().Count > 0 && landedAt == 0f) landedAt = Time.time;
            }
            List<Transform> arrows = Landed();
            Assert.Greater(arrows.Count, 4 * tuning.VolleyWaves, "they stand in the floor, but for those that struck someone");
            foreach (Transform a in arrows) Assert.That(a.position.y, Is.InRange(-0.12f, -0.02f), "its point is in the floor");
            Assert.AreEqual(landedAt, hurtAt, 0.12f, "it hurts when the arrows land");
        }

        // The arrows of a volley that have come to rest: those that are where they were when this was last asked.
        private readonly Dictionary<FallingArrow, Vector3> _fell = new Dictionary<FallingArrow, Vector3>();
        private List<Transform> Landed()
        {
            var landed = new List<Transform>();
            foreach (FallingArrow a in Object.FindObjectsByType<FallingArrow>(FindObjectsSortMode.None))
            {
                if (a.GetComponentInChildren<MeshRenderer>() != null && _fell.TryGetValue(a, out Vector3 was) && was == a.transform.position) landed.Add(a.transform);
                _fell[a] = a.transform.position;
            }
            return landed;
        }

        [UnityTest]
        public IEnumerator ACultistsBolt_IsNoBareShape()
        {
            Build(PlayerClass.Fighter, new SkillId[0]);
            yield return null;
            List<MeshRenderer> before = Drawn();
            EnemyBolt bolt = EnemyBolt.Launch(null, Arena.Player, new Vector3(0f, 1.5f, 8f), new Vector3(0f, 1.5f, 30f), 5f, 1f, Color.magenta);
            yield return null;
            CollectionAssert.IsEmpty(Bare(before));
            Assert.Greater(Drawn().Count(r => !before.Contains(r)), 0, "and something is drawn");
            Object.Destroy(bolt.gameObject);
        }

        [UnityTest]
        public IEnumerator AShot_IsAsLongAsItsWeaponSays_AndFliesPointFirst([ValueSource(nameof(Pointed))] string weapon)
        {
            Build(PlayerClass.Ranger, new SkillId[0]);
            yield return null;
            float length = 0f;
            ArrowProjectile shot = Shoot(weapon, b => length = b.ProjectileLength);
            List<Vector3> points = Points(shot.gameObject, shot.transform);
            float front = points.Max(p => p.z), back = points.Min(p => p.z);
            Assert.AreEqual(length, front - back, length * 0.03f, "its length");
            float Wide(float from, float to) => points.Where(p => p.z >= Mathf.Lerp(back, front, from) - 1e-4f && p.z <= Mathf.Lerp(back, front, to) + 1e-4f)
                .Select(p => new Vector2(p.x, p.y).magnitude).DefaultIfEmpty(0f).Max();
            Assert.Less(Wide(0.985f, 1f), Wide(0f, 0.25f) * 0.5f, "it comes to a point in front");
            Assert.Less(Wide(0f, 1f), length * 0.1f, "it lies along the way it flies, not across it");
        }

        [UnityTest]
        public IEnumerator WhatHitsAWall_StaysInItByItsPoint([ValueSource(nameof(Pointed))] string weapon, [Values(0f, 40f)] float slant)
        {
            Build(PlayerClass.Ranger, new SkillId[0]);
            Collider wall = Wall(slant).GetComponent<Collider>();
            yield return null;
            ArrowProjectile shot = Shoot(weapon);
            for (float until = Time.time + 2f; Time.time < until && !shot.IsStuck;) yield return null;
            Assert.IsTrue(shot.IsStuck);
            List<Vector3> points = Points(shot.gameObject, shot.transform);
            float front = points.Max(p => p.z), back = points.Min(p => p.z);
            Vector3 tail = shot.transform.TransformPoint(0f, 0f, back);
            Assert.IsTrue(wall.Raycast(new Ray(tail, shot.transform.forward), out RaycastHit into, 5f), "its tail is outside the wall");
            Assert.That(front - back - into.distance, Is.InRange(0.02f, 0.12f), "how much of it is in the wall, metres");
        }

        [UnityTest]
        public IEnumerator AKnife_LiesFlatOnTheFloor([Values("it hit someone", "it fell")] string why)
        {
            bool hits = why == "it hit someone";
            Build(PlayerClass.Rogue, new SkillId[0], hits ? new[] { new Vector3(0f, 0f, 4f) } : new Vector3[0]);
            yield return null;
            ArrowProjectile knife = Shoot("Weapons/ThrowingKnivesConfig", b => { if (!hits) b.Lifetime = 0.1f; });
            for (float until = Time.time + 2f; Time.time < until && !knife.IsStuck;) yield return null;
            Assert.IsTrue(knife.IsStuck, "it waits to be picked up");
            List<Vector3> points = Points(knife.gameObject, null);
            Assert.AreEqual(0f, points.Min(p => p.y), 0.006f, "it is on the floor");
            Assert.Less(points.Max(p => p.y), 0.03f, "and lies flat");
        }

        [UnityTest]
        public IEnumerator BloodFliesAsSmallDrops_AndLiesFlat()
        {
            Build(PlayerClass.Fighter, new SkillId[0]);
            yield return null;
            Assert.IsNotNull(BloodFx.Instance, "the blood starts with the game");
            foreach (Renderer old in BloodFx.Instance.GetComponentsInChildren<Renderer>()) old.enabled = false;   // what other tests left on the floor
            List<MeshRenderer> before = Drawn();
            BloodFx.Instance.Burst(new Vector3(0f, 1.4f, 3f), Vector3.forward, new Color(0.42f, 0.02f, 0.02f), 30f);
            yield return null;
            List<MeshRenderer> drops = Drawn().Where(r => !before.Contains(r)).ToList();
            Assert.Greater(drops.Count, 0);
            foreach (MeshRenderer d in drops)
            {
                Vector3 size = Vector3.Scale(d.GetComponent<MeshFilter>().sharedMesh.bounds.size, d.transform.lossyScale);
                Assert.Less(Mathf.Min(size.x, size.y, size.z), 0.022f, "a drop of blood is no berry");
                Assert.IsFalse(Plain.Contains(d.GetComponent<MeshFilter>().sharedMesh), "nor a bead");
            }
            yield return new WaitForSeconds(1.1f);
            List<MeshRenderer> spots = Drawn().Where(r => !before.Contains(r)).ToList();
            Assert.Greater(spots.Count, 0, "it leaves spots");
            foreach (MeshRenderer s in spots)
            {
                Assert.IsFalse(Plain.Contains(s.GetComponent<MeshFilter>().sharedMesh), "a spot is a picture on the floor, not a flat ball");
                Assert.AreEqual(0f, s.bounds.min.y, 0.02f);
                Assert.Less(s.bounds.size.y, 0.01f);
            }
        }
    }
}
