using System.Collections;
using Gravelight.Combat;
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
    /// <summary>The fighter's five skills and two perks in a fresh arena (no pillars, bandits never attack).</summary>
    public class FighterSkillTests
    {
        private const float Tolerance = 0.01f;

        private ArenaRefs _arena;
        private ArenaConfigs _configs;
        private ClassConfig _fighter;
        private ScriptedFighterInput _input;
        private SkillCaster _caster;

        [SetUp]
        public void SetUp()
        {
            _configs = new ArenaConfigs
            {
                Fighter = ScriptableObject.CreateInstance<FighterConfig>(),
                Longsword = ScriptableObject.CreateInstance<LongswordConfig>(),
                Bandit = ScriptableObject.CreateInstance<BanditConfig>(),
                Overwhelmed = ScriptableObject.CreateInstance<OverwhelmedConfig>(),
                Arena = ScriptableObject.CreateInstance<ArenaConfig>(),
                Hud = ScriptableObject.CreateInstance<HudConfig>(),
                Roster = ScriptableObject.CreateInstance<ClassRoster>(),
                FighterSkills = ScriptableObject.CreateInstance<FighterSkillsConfig>(),
                Perks = ScriptableObject.CreateInstance<PerkConfig>(),
            };
            _configs.Bandit.AttackCooldown = new Vector2(100f, 100f);
            _configs.Arena.Pillars = new Vector2[0];
            _configs.Arena.PlayerSpawn = Vector3.zero;
            _fighter = ScriptableObject.CreateInstance<ClassConfig>();
            _fighter.Class = PlayerClass.Fighter;
            _fighter.Weapon = _configs.Longsword;
            _configs.Roster.Classes = new[] { _fighter };
        }

        [TearDown]
        public void TearDown()
        {
            if (_arena?.Root != null) Object.Destroy(_arena.Root);
            foreach (Object o in new Object[]
                     {
                         _configs.Fighter, _configs.Longsword, _configs.Bandit, _configs.Overwhelmed, _configs.Arena,
                         _configs.Hud, _configs.Roster, _configs.FighterSkills, _configs.Perks, _fighter,
                     })
                Object.Destroy(o);
        }

        private void Build(Vector3[] bandits, SkillId[] skills, PerkId[] perks = null)
        {
            _configs.Arena.BanditSpawns = bandits;
            _arena = ArenaBuilder.Build(_configs, default);
            _input = new ScriptedFighterInput();
            _arena.Player.SetInput(_input);
            _arena.Player.SetViewAngles(0f, 0f);
            _caster = _arena.Player.GetComponent<SkillCaster>();
            _caster.ApplyClass(_fighter, skills, perks ?? new PerkId[0]);
        }

        private float Hp(int bandit) => _arena.Bandits[bandit].Health.Current;

        [UnityTest]
        public IEnumerator ShieldBash_StaggersFarLongerThanAHit()
        {
            Build(new[] { new Vector3(0f, 0f, 1.6f) }, new[] { SkillId.ShieldBash });
            yield return null;
            float before = Hp(0);
            _input.PressSkill(0);
            yield return new WaitForSeconds(_configs.Bandit.StaggerDuration + 0.25f);

            Assert.AreEqual(BanditAI.State.Stagger, _arena.Bandits[0].CurrentState, "still reeling after a normal stagger would end");
            Assert.AreEqual(before - _configs.FighterSkills.BashDamage, Hp(0), Tolerance);
        }

        [UnityTest]
        public IEnumerator Whirlwind_HitsEnemiesOnEverySide()
        {
            Build(new[] { new Vector3(0f, 0f, 1.8f), new Vector3(-1.8f, 0f, 0f), new Vector3(0f, 0f, -1.8f) }, new[] { SkillId.WhirlwindCleave });
            yield return null;
            float full = Hp(0);
            _input.PressSkill(0);
            yield return null;
            yield return null;
            for (int i = 0; i < 3; i++)
                Assert.AreEqual(full - _configs.FighterSkills.WhirlwindDamage, Hp(i), Tolerance, $"bandit {i}");
        }

        [UnityTest]
        public IEnumerator Charge_RushesForward_KnocksDownTheFirstEnemy()
        {
            Build(new[] { new Vector3(0f, 0f, 5f) }, new[] { SkillId.Charge });
            yield return null;
            float before = Hp(0);
            _input.PressSkill(0);
            yield return new WaitForSeconds(0.7f);

            // The bandit walks in to meet the charge, so they collide part-way: check that the fighter
            // covered ground at charge speed rather than a fixed distance.
            Assert.Greater(_arena.Player.transform.position.z, 1f, $"the fighter rushed forward (z {_arena.Player.transform.position.z:0.00})");
            Assert.AreEqual(BanditAI.State.Stagger, _arena.Bandits[0].CurrentState);
            Assert.AreEqual(before - _configs.FighterSkills.ChargeDamage, Hp(0), Tolerance);
        }

        [UnityTest]
        public IEnumerator IronStance_BlocksAHitFromBehind_AndReflects()
        {
            Build(new[] { new Vector3(0f, 0f, -1.5f) }, new[] { SkillId.IronStance });
            yield return null;
            FighterController player = _arena.Player;
            BanditAI behind = _arena.Bandits[0];
            float playerBefore = player.Health.Current;
            float banditBefore = Hp(0);
            const float hitDamage = 20f;

            _input.PressSkill(0);
            yield return null;
            yield return null;
            Assert.IsTrue(player.IsIronStance);
            player.ReceiveHit(new Hit(hitDamage, behind.transform.position, behind.gameObject));

            Assert.AreEqual(playerBefore, player.Health.Current, Tolerance, "no damage through Iron Stance");
            Assert.AreEqual(banditBefore - hitDamage * _configs.FighterSkills.IronStanceReflect, Hp(0), Tolerance);
        }

        [UnityTest]
        public IEnumerator BattleCry_OnlyWeakEnemiesFlee()
        {
            Build(new[] { new Vector3(-2f, 0f, 3f), new Vector3(2f, 0f, 3f) }, new[] { SkillId.BattleCry });
            yield return null;
            BanditAI weak = _arena.Bandits[0];
            BanditAI healthy = _arena.Bandits[1];
            weak.Health.TakeDamage(weak.Health.Max * 0.6f);
            yield return null;
            float startDistance = Vector3.Distance(weak.transform.position, _arena.Player.transform.position);

            _input.PressSkill(0);
            yield return null;
            yield return null;
            Assert.AreEqual(BanditAI.State.Flee, weak.CurrentState);
            Assert.AreNotEqual(BanditAI.State.Flee, healthy.CurrentState);

            yield return new WaitForSeconds(1f);
            Assert.Greater(Vector3.Distance(weak.transform.position, _arena.Player.transform.position), startDistance + 1f, "the weak bandit ran away");
        }

        [UnityTest]
        public IEnumerator ThickHide_ReducesDamageTaken()
        {
            Build(new Vector3[0], new SkillId[0], new[] { PerkId.ThickHide });
            yield return null;
            FighterController player = _arena.Player;
            const float hitDamage = 20f;
            float before = player.Health.Current;
            player.ReceiveHit(new Hit(hitDamage, player.transform.position + Vector3.forward, null));
            Assert.AreEqual(hitDamage * _configs.Perks.ThickHideDamageTaken, before - player.Health.Current, Tolerance);
        }

        [UnityTest]
        public IEnumerator SecondWind_HealsOnceWhenBadlyHurt()
        {
            Build(new Vector3[0], new SkillId[0], new[] { PerkId.SecondWind });
            yield return null;
            FighterController player = _arena.Player;
            float max = player.Health.Max;
            player.ReceiveHit(new Hit(max * 0.8f, player.transform.position + Vector3.forward, null));
            float expected = max * 0.2f + max * _configs.Perks.SecondWindHeal;
            Assert.AreEqual(expected, player.Health.Current, Tolerance);
            Assert.IsTrue(player.SecondWindUsed);
        }
    }
}
